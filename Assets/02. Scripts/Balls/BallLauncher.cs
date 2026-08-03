using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallLauncher : MonoBehaviour
{
    [SerializeField] private AimInputController aimInput;
    [SerializeField] private Transform shootPoint;
    [SerializeField] private BallController normalBallPrefab;
    [SerializeField] private ActiveBallPrefab[] activeSkillBallPrefabs;
    [SerializeField] private BallController clusterPieceBallPrefab;
    [SerializeField] private DamageTextSpawner damageTextSpawner;
    [SerializeField] private SkillVfx skillVfx;
    [SerializeField] private AudioController audioController;
    [SerializeField] private PlayerHp playerHealth;
    [SerializeField] private Transform ballReturnPoint;
    [SerializeField] private int initialNormalBallCount = 5;
    [SerializeField] private int maxBallCount = 20;
    [SerializeField] private float shootSpeed = 8f;

    private const int ClusterPiecePoolSize = 10;
    private const float ShootSpacing = 0.16f;
    private const float ReturnSpeed = 12f;
    private const float ReturnStopDistance = 0.05f;
    private const float SpawnOverlapSeparation = 0.08f;

    private readonly List<BallController> normalBalls = new();
    private readonly List<SpecialBallSlot> activeBalls = new();
    private readonly List<BallController> clusterPieceBalls = new();
    private readonly Queue<BallController> shootQueue = new();
    private readonly HashSet<BallController> queuedBalls = new();
    private Coroutine shootRoutine;
    private WaitForSeconds shootSpacingWait;
    private float cachedShootSpacing = -1f;
    private ShooterFireFeedback fireFeedback;
    private Vector2 lastAimDirection = Vector2.up;
    private bool hasAimDirection;
    private bool shootBlocked;
    private bool shootLocked;
    private int normalBallCount;
    private int warmHeartLevel;
    private int magicMirrorLevel;
    private int amethystDaggerLevel;
    private int emeraldDaggerLevel;

    public int ActiveBallCount => normalBallCount + activeBalls.Count;
    public int MaxBallCount => maxBallCount;
    public bool LaunchLocked => shootLocked;
    public Vector2 AimDirection => hasAimDirection ? lastAimDirection : Vector2.up;
    public bool HasAimDirection => hasAimDirection;
    public event System.Action<Vector2, float> NormalBallLaunched;
    public event System.Action<Vector2> AimDirectionChanged;

    private void Awake()
    {
        maxBallCount = Mathf.Max(1, maxBallCount);
        normalBallCount = Mathf.Clamp(initialNormalBallCount, 0, maxBallCount);
        EnsureNormalPoolSize(normalBallCount);
        EnsureClusterPiecePoolSize(ClusterPiecePoolSize);
        ApplyStatsToAllBalls();
        fireFeedback = GetComponent<ShooterFireFeedback>();

        HideBalls();
    }

    private void OnValidate()
    {
        maxBallCount = Mathf.Max(1, maxBallCount);
        initialNormalBallCount = Mathf.Clamp(initialNormalBallCount, 0, maxBallCount);
        normalBallCount = Mathf.Clamp(normalBallCount, 0, maxBallCount);
    }

    private void OnEnable()
    {
        if (aimInput != null)
        {
            aimInput.AimChanged += SaveAim;
            aimInput.AimReleased += ShootAim;
        }

        if (playerHealth != null)
        {
            playerHealth.Died += OnPlayerDied;
        }
    }

    private void OnDisable()
    {
        if (aimInput != null)
        {
            aimInput.AimChanged -= SaveAim;
            aimInput.AimReleased -= ShootAim;
        }

        if (playerHealth != null)
        {
            playerHealth.Died -= OnPlayerDied;
        }

    }

    public void ReturnBall(BallController ball)
    {
        if (ball == null || ball.IsFlying == false || IsOwnedBall(ball) == false)
        {
            return;
        }

        bool isTemporary = ball.IsTemporary;

        if (isTemporary || hasAimDirection == false || shootBlocked)
        {
            ball.StopAndHide(GetShootPosition());
            return;
        }

        ball.BeginReturn(GetReturnPosition(), ReturnSpeed, ReturnStopDistance);
    }

    public void ShootReturnedBall(BallController ball)
    {
        if (ball == null)
        {
            return;
        }

        if (shootBlocked || hasAimDirection == false)
        {
            ball.StopAndHide(GetShootPosition());
            return;
        }

        if (shootLocked)
        {
            ball.StopAndHide(GetShootPosition());
            QueueBall(ball);
            StartShootRoutine();
            return;
        }

        ShootBall(ball, lastAimDirection);
    }

    public void AddBallAndShoot(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int previousCount = normalBallCount;
        SetNormalBallCount(normalBallCount + amount);

        if (normalBallCount <= previousCount)
        {
            return;
        }

        for (int i = previousCount; i < normalBallCount && i < normalBalls.Count; i++)
        {
            ShootNow(normalBalls[i]);
        }
    }

    // 노멀 볼 개수를 최대 공 제한 안에서 늘리거나 줄이는 함수
    public void SetNormalBallCount(int count)
    {
        normalBallCount = Mathf.Clamp(count, 0, GetMaxNormalBallCount());
        EnsureNormalPoolSize(normalBallCount);
    }

    // 액티브 스킬 볼을 새로 만들거나 레벨을 갱신하고 신규 획득 시 즉시 발사하는 함수
    public void SetSkillBall(BallType ballType, int level, bool launchImmediately)
    {
        if (ballType == BallType.Normal)
        {
            return;
        }

        SpecialBallSlot slot = GetSpecialSlot(ballType);

        if (slot == null)
        {
            slot = CreateSpecialSlot(ballType, level);
            activeBalls.Add(slot);
            normalBallCount = Mathf.Clamp(normalBallCount, 0, GetMaxNormalBallCount());
            EnsureNormalPoolSize(normalBallCount);
        }

        slot.Level = Mathf.Clamp(level, 1, 3);
        slot.Ball.SetBallType(ballType, slot.Level);
        ApplyStatsToBall(slot.Ball);

        if (launchImmediately)
        {
            ShootNow(slot.Ball);
        }
    }

    // 패시브 스킬 레벨을 공 능력치 계산에 반영하는 함수
    public void SetPassive(PassiveEffectType effectType, int level)
    {
        int value = Mathf.Clamp(level, 0, 3);

        switch (effectType)
        {
            case PassiveEffectType.WarmHeart:
                warmHeartLevel = value;
                break;

            case PassiveEffectType.MagicMirror:
                magicMirrorLevel = value;
                break;

            case PassiveEffectType.AmethystDagger:
                amethystDaggerLevel = value;
                break;

            case PassiveEffectType.EmeraldDagger:
                emeraldDaggerLevel = value;
                break;
        }

        ApplyStatsToAllBalls();
    }

    public void ShootClusterPiece(Vector2 position, Vector2 incomingVelocity, int damage)
    {
        if (shootBlocked)
        {
            return;
        }

        BallController ball = GetIdleClusterPiece();

        if (ball == null)
        {
            return;
        }

        Vector2 direction = incomingVelocity.sqrMagnitude > 0.0001f
            ? Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * incomingVelocity.normalized
            : Vector2.up;

        ball.SetBallType(BallType.Normal, 0);
        ball.SetTemporaryDamage(damage);
        ApplyStatsToBall(ball);
        ball.Launch(position, direction, GetShootSpeed());
        PlayShootSound();
    }

    // 몬스터 스폰 위치와 겹친 공을 바깥으로 밀어내는 함수
    public void ResolveSpawnOverlap(Collider2D[] spawnColliders)
    {
        if (spawnColliders == null)
        {
            return;
        }

        ResolveSpawnOverlap(normalBalls, spawnColliders);

        for (int i = 0; i < activeBalls.Count; i++)
        {
            BallController ball = activeBalls[i].Ball;

            if (ball != null)
            {
                ball.ResolveSpawnOverlap(spawnColliders, SpawnOverlapSeparation);
            }
        }

        ResolveSpawnOverlap(clusterPieceBalls, spawnColliders);
    }

    private void ResolveSpawnOverlap(List<BallController> balls, Collider2D[] spawnColliders)
    {
        for (int i = 0; i < balls.Count; i++)
        {
            BallController ball = balls[i];

            if (ball != null)
            {
                ball.ResolveSpawnOverlap(spawnColliders, SpawnOverlapSeparation);
            }
        }
    }

    public void SetLaunchLocked(bool locked)
    {
        if (shootBlocked)
        {
            shootLocked = true;
            return;
        }

        bool wasLocked = shootLocked;
        shootLocked = locked;

        if (shootLocked)
        {
            return;
        }

        if (wasLocked)
        {
            QueueIdleBallsWithAim();
        }

        StartShootRoutine();
    }

    // 승리나 게임 종료 시 모든 공을 숨기고 재발사를 막는 함수
    public void StopAllBallsAndLock()
    {
        shootBlocked = true;
        shootLocked = true;

        if (shootRoutine != null)
        {
            StopCoroutine(shootRoutine);
            shootRoutine = null;
        }

        shootQueue.Clear();
        queuedBalls.Clear();
        HideBalls();
    }

    private void ShootAim(Vector2 direction)
    {
        if (shootBlocked)
        {
            return;
        }

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        SetAim(direction);

        if (shootLocked)
        {
            return;
        }

        if (HasMovingBall())
        {
            return;
        }

        QueueIdleBalls();
        StartShootRoutine();
    }

    private void SaveAim(Vector2 direction)
    {
        SetAim(direction);
    }

    private void SetAim(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        lastAimDirection = direction.normalized;
        hasAimDirection = true;
        AimDirectionChanged?.Invoke(lastAimDirection);
    }

    // 발사 대기열에 있는 공을 설정된 간격으로 순서대로 발사하는 함수
    private IEnumerator ShootQueue()
    {
        while (shootQueue.Count > 0)
        {
            if (shootBlocked)
            {
                break;
            }

            BallController ball = shootQueue.Dequeue();
            queuedBalls.Remove(ball);

            if (ball != null && ball.IsFlying == false)
            {
                ShootBall(ball, lastAimDirection);
                yield return GetShootSpacingWait();
            }
        }

        shootRoutine = null;
    }

    // 현재 대기 중인 노멀 볼과 액티브 볼을 발사 대기열에 넣는 함수
    private void QueueIdleBalls()
    {
        EnsureNormalPoolSize(normalBallCount);
        int count = GetNormalActiveLimit();

        for (int i = 0; i < count; i++)
        {
            BallController ball = normalBalls[i];

            if (ball != null && ball.IsFlying == false && ball.IsReturning == false)
            {
                QueueBall(ball);
            }
        }

        for (int i = 0; i < activeBalls.Count; i++)
        {
            BallController ball = activeBalls[i].Ball;

            if (ball != null && ball.IsFlying == false && ball.IsReturning == false)
            {
                QueueBall(ball);
            }
        }
    }

    private void QueueIdleBallsWithAim()
    {
        if (hasAimDirection == false || HasMovingBall())
        {
            return;
        }

        QueueIdleBalls();
    }

    // 중복 발사를 막으면서 공을 발사 대기열에 등록하는 함수
    private void QueueBall(BallController ball)
    {
        if (shootBlocked)
        {
            return;
        }

        if (ball == null || ball.IsFlying || ball.IsReturning || queuedBalls.Contains(ball))
        {
            return;
        }

        shootQueue.Enqueue(ball);
        queuedBalls.Add(ball);
    }

    // 새로 획득한 액티브 볼을 조준 방향으로 바로 발사하는 함수
    private void ShootNow(BallController ball)
    {
        if (shootBlocked)
        {
            return;
        }

        if (ball == null || ball.IsFlying || ball.IsReturning)
        {
            return;
        }

        if (queuedBalls.Contains(ball))
        {
            queuedBalls.Remove(ball);
        }

        Vector2 direction = hasAimDirection ? lastAimDirection : Vector2.up;

        if (shootLocked)
        {
            QueueBall(ball);
            return;
        }

        ShootBall(ball, direction);
    }

    // 공을 현재 발사지점에서 지정한 방향으로 발사하는 함수
    private void ShootBall(BallController ball, Vector2 direction)
    {
        if (ball == null)
        {
            return;
        }

        float speed = GetShootSpeed();
        ball.Launch(GetShootPosition(), direction, speed);
        PlayShootMotion(direction);
        PlayShootSound();

        if (ball.BallType == BallType.Normal && ball.IsTemporary == false)
        {
            NormalBallLaunched?.Invoke(direction, speed);
        }
    }

    private void StartShootRoutine()
    {
        if (shootBlocked)
        {
            return;
        }

        if (shootLocked)
        {
            return;
        }

        if (shootRoutine == null && shootQueue.Count > 0)
        {
            shootRoutine = StartCoroutine(ShootQueue());
        }
    }

    private bool HasMovingBall()
    {
        for (int i = 0; i < normalBalls.Count; i++)
        {
            if (normalBalls[i] != null && (normalBalls[i].IsFlying || normalBalls[i].IsReturning))
            {
                return true;
            }
        }

        for (int i = 0; i < activeBalls.Count; i++)
        {
            if (activeBalls[i].Ball != null && (activeBalls[i].Ball.IsFlying || activeBalls[i].Ball.IsReturning))
            {
                return true;
            }
        }

        for (int i = 0; i < clusterPieceBalls.Count; i++)
        {
            if (clusterPieceBalls[i] != null && (clusterPieceBalls[i].IsFlying || clusterPieceBalls[i].IsReturning))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsOwnedBall(BallController ball)
    {
        for (int i = 0; i < normalBalls.Count; i++)
        {
            if (normalBalls[i] == ball)
            {
                return true;
            }
        }

        for (int i = 0; i < activeBalls.Count; i++)
        {
            if (activeBalls[i].Ball == ball)
            {
                return true;
            }
        }

        for (int i = 0; i < clusterPieceBalls.Count; i++)
        {
            if (clusterPieceBalls[i] == ball)
            {
                return true;
            }
        }

        return false;
    }

    // 필요한 만큼 노멀 볼 풀을 늘려 런타임 생성 비용을 줄이는 함수
    private void EnsureNormalPoolSize(int targetCount)
    {
        int count = Mathf.Clamp(targetCount, 0, maxBallCount);

        while (normalBalls.Count < count)
        {
            BallController ball = CreateBall(normalBallPrefab, BallType.Normal, 0, $"NormalBall_{normalBalls.Count + 1:00}");
            normalBalls.Add(ball);
        }
    }

    private void EnsureClusterPiecePoolSize(int targetCount)
    {
        while (clusterPieceBalls.Count < targetCount)
        {
            BallController prefab = clusterPieceBallPrefab != null ? clusterPieceBallPrefab : normalBallPrefab;
            BallController ball = CreateBall(prefab, BallType.Normal, 0, $"ClusterPieceBall_{clusterPieceBalls.Count + 1:00}");
            clusterPieceBalls.Add(ball);
        }
    }

    private SpecialBallSlot CreateSpecialSlot(BallType type, int level)
    {
        BallController prefab = GetSkillBallPrefab(type);
        BallController ball = CreateBall(prefab, type, level, $"{type}Ball");
        return new SpecialBallSlot(type, Mathf.Clamp(level, 1, 3), ball);
    }

    private BallController CreateBall(BallController prefab, BallType type, int level, string ballName)
    {
        BallController source = prefab != null ? prefab : normalBallPrefab;

        if (source == null)
        {
            return null;
        }

        BallController ball = Instantiate(source, GetShootPosition(), Quaternion.identity, GetPoolRoot());
        ball.name = ballName;
        ball.SetOwner(this);
        ball.SetDamageTextSpawner(damageTextSpawner);
        ball.SetSkillVfx(skillVfx);
        ball.SetAudioController(audioController);
        ball.SetBallType(type, level);
        ApplyStatsToBall(ball);
        ball.StopAndHide(GetShootPosition());
        return ball;
    }

    private BallController GetSkillBallPrefab(BallType type)
    {
        if (activeSkillBallPrefabs != null)
        {
            for (int i = 0; i < activeSkillBallPrefabs.Length; i++)
            {
                if (activeSkillBallPrefabs[i].BallType == type && activeSkillBallPrefabs[i].Prefab != null)
                {
                    return activeSkillBallPrefabs[i].Prefab;
                }
            }
        }

        return normalBallPrefab;
    }

    private BallController GetIdleClusterPiece()
    {
        EnsureClusterPiecePoolSize(ClusterPiecePoolSize);

        for (int i = 0; i < clusterPieceBalls.Count; i++)
        {
            if (clusterPieceBalls[i] != null && clusterPieceBalls[i].IsFlying == false && clusterPieceBalls[i].IsReturning == false)
            {
                return clusterPieceBalls[i];
            }
        }

        return null;
    }

    private SpecialBallSlot GetSpecialSlot(BallType type)
    {
        for (int i = 0; i < activeBalls.Count; i++)
        {
            if (activeBalls[i].BallType == type)
            {
                return activeBalls[i];
            }
        }

        return null;
    }

    // 현재 보유한 패시브 보너스를 모든 공에 다시 적용하는 함수
    private void ApplyStatsToAllBalls()
    {
        for (int i = 0; i < normalBalls.Count; i++)
        {
            ApplyStatsToBall(normalBalls[i]);
        }

        for (int i = 0; i < activeBalls.Count; i++)
        {
            ApplyStatsToBall(activeBalls[i].Ball);
        }

        for (int i = 0; i < clusterPieceBalls.Count; i++)
        {
            ApplyStatsToBall(clusterPieceBalls[i]);
        }
    }

    private void ApplyStatsToBall(BallController ball)
    {
        if (ball != null)
        {
            ball.SetStatBonus(0, 0f, 0f, warmHeartLevel, magicMirrorLevel, amethystDaggerLevel, emeraldDaggerLevel);
        }
    }

    // 분신이 발사할 공에 본체와 같은 데미지 보너스를 적용하는 함수
    public void SetupCloneBall(BallController ball)
    {
        if (ball == null)
        {
            return;
        }

        ball.SetDamageTextSpawner(damageTextSpawner);
        ball.SetSkillVfx(skillVfx);
        ball.SetAudioController(audioController);
        ball.SetBallType(BallType.Normal, 0);
        ApplyStatsToBall(ball);
    }

    public void PlayShootSfx()
    {
        PlayShootSound();
    }

    private void HideBalls()
    {
        for (int i = 0; i < normalBalls.Count; i++)
        {
            if (normalBalls[i] != null)
            {
                normalBalls[i].StopAndHide(GetShootPosition());
            }
        }

        for (int i = 0; i < clusterPieceBalls.Count; i++)
        {
            if (clusterPieceBalls[i] != null)
            {
                clusterPieceBalls[i].StopAndHide(GetShootPosition());
            }
        }

        for (int i = 0; i < activeBalls.Count; i++)
        {
            if (activeBalls[i].Ball != null)
            {
                activeBalls[i].Ball.StopAndHide(GetShootPosition());
            }
        }
    }

    private float GetShootSpeed()
    {
        return Mathf.Max(0.1f, shootSpeed);
    }

    private float GetShootSpacing()
    {
        return ShootSpacing;
    }

    private WaitForSeconds GetShootSpacingWait()
    {
        float spacing = GetShootSpacing();

        if (shootSpacingWait == null || Mathf.Approximately(cachedShootSpacing, spacing) == false)
        {
            cachedShootSpacing = spacing;
            shootSpacingWait = new WaitForSeconds(spacing);
        }

        return shootSpacingWait;
    }

    private int GetNormalActiveLimit()
    {
        return Mathf.Clamp(normalBallCount, 0, normalBalls.Count);
    }

    // 액티브 볼 개수를 제외하고 노멀 볼이 늘어날 수 있는 최대치를 계산하는 함수
    private int GetMaxNormalBallCount()
    {
        return Mathf.Max(0, maxBallCount - activeBalls.Count);
    }

    private Transform GetPoolRoot()
    {
        return transform;
    }

    private void PlayShootMotion(Vector2 direction)
    {
        if (fireFeedback != null)
        {
            fireFeedback.Play(direction);
        }
    }

    private void PlayShootSound()
    {
        if (audioController != null)
        {
            audioController.PlayShoot();
        }
    }

    private void OnPlayerDied()
    {
        shootBlocked = true;
        shootLocked = true;

        if (shootRoutine != null)
        {
            StopCoroutine(shootRoutine);
            shootRoutine = null;
        }

        shootQueue.Clear();
        queuedBalls.Clear();
    }

    private Vector2 GetShootPosition()
    {
        return shootPoint != null ? shootPoint.position : transform.position;
    }

    private Vector2 GetReturnPosition()
    {
        return ballReturnPoint != null ? ballReturnPoint.position : GetShootPosition();
    }

    [System.Serializable]
    private class ActiveBallPrefab
    {
        [SerializeField] private BallType ballType;
        [SerializeField] private BallController prefab;

        public BallType BallType => ballType;
        public BallController Prefab => prefab;
    }

    private class SpecialBallSlot
    {
        public readonly BallType BallType;
        public readonly BallController Ball;
        public int Level;

        public SpecialBallSlot(BallType ballType, int level, BallController ball)
        {
            BallType = ballType;
            Level = level;
            Ball = ball;
        }
    }

}





