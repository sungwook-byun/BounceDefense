using System.Collections.Generic;
using UnityEngine;

public class BallController : MonoBehaviour
{
    [SerializeField] private Rigidbody2D ballRigidbody;
    [SerializeField] private Collider2D ballCollider;
    private const float MinBounceSpeed = 0.1f;
    private const float CollisionSeparationOffset = 0.015f;
    private const float StuckSeparationOffset = 0.04f;
    private const float GhostIgnoreDuration = 0.08f;
    private const float MinimumNormalBounce = 0.18f;
    [SerializeField] private LayerMask damageLayerMask;
    [SerializeField] private int collisionDamage = 8;
    [SerializeField, Range(0f, 1f)] private float criticalChance;
    [SerializeField] private float criticalDamageRate = 0.5f;
    [SerializeField, Range(0f, 1f)] private float comboDamageRate = 0.1f;

    public bool IsFlying { get; private set; }
    public bool IsReturning { get; private set; }
    public bool IsTemporary => temporaryDamageOverride > 0;
    public BallType BallType => ballType;

    private float currentSpeed;
    private Vector2 lastVelocity;
    private int baseCollisionDamage;
    private float baseCriticalChance;
    private float baseCriticalDamageRate;
    private BallLauncher owner;
    private DamageTextSpawner damageTextSpawner;
    private SkillVfx skillVfx;
    private AudioController audioController;
    private BallType ballType;
    private int skillLevel;
    private int warmHeartLevel;
    private int magicMirrorLevel;
    private int amethystDaggerLevel;
    private int emeraldDaggerLevel;
    private float nextHitDamageRateBonus;
    private int comboCount;
    private int temporaryDamageOverride = -1;
    private Vector2 returnTargetPosition;
    private float returnSpeed;
    private float returnStopDistance;
    private readonly Collider2D[] ignoredColliders = new Collider2D[8];
    private readonly float[] ignoredColliderTimers = new float[8];
    private readonly Dictionary<Collider2D, MonsterController> monsterCache = new();

    private void Awake()
    {
        baseCollisionDamage = collisionDamage;
        baseCriticalChance = criticalChance;
        baseCriticalDamageRate = criticalDamageRate;
    }

    private void Update()
    {
        MoveToReturnPoint();
    }

    // 회수 중인 공을 목표 지점까지 이동시키는 함수
    private void MoveToReturnPoint()
    {
        if (IsReturning == false)
        {
            return;
        }

        Vector2 currentPosition = transform.position;
        Vector2 nextPosition = Vector2.MoveTowards(currentPosition, returnTargetPosition, returnSpeed * Time.deltaTime);
        transform.position = nextPosition;

        if (ballRigidbody != null)
        {
            ballRigidbody.position = nextPosition;
        }

        if ((returnTargetPosition - nextPosition).sqrMagnitude > returnStopDistance * returnStopDistance)
        {
            return;
        }

        IsReturning = false;

        if (owner != null)
        {
            owner.ShootReturnedBall(this);
            return;
        }

        StopAndHide(returnTargetPosition);
    }

    // 공을 지정한 위치와 방향으로 발사하고 물리 속도를 초기화하는 함수
    public void Launch(Vector2 position, Vector2 direction, float speed)
    {
        gameObject.SetActive(true);
        transform.position = position;
        IsFlying = true;
        IsReturning = false;
        currentSpeed = speed;
        ResetCombo();

        if (ballCollider != null)
        {
            ballCollider.enabled = true;
        }

        if (ballRigidbody == null)
        {
            return;
        }

        ballRigidbody.linearVelocity = Vector2.zero;
        ballRigidbody.angularVelocity = 0f;
        ballRigidbody.position = position;
        ballRigidbody.linearVelocity = direction.normalized * speed;
        ballRigidbody.WakeUp();
        lastVelocity = ballRigidbody.linearVelocity;
    }

    // 공을 회수 지점으로 이동시키는 함수
    public void BeginReturn(Vector2 targetPosition, float moveSpeed, float arriveDistance)
    {
        gameObject.SetActive(true);
        IsFlying = false;
        IsReturning = true;
        currentSpeed = 0f;
        lastVelocity = Vector2.zero;
        nextHitDamageRateBonus = 0f;
        ResetCombo();
        returnTargetPosition = targetPosition;
        returnSpeed = Mathf.Max(0.1f, moveSpeed);
        returnStopDistance = Mathf.Max(0.001f, arriveDistance);
        RestoreIgnoredHits();

        if (ballCollider != null)
        {
            ballCollider.enabled = false;
        }

        if (ballRigidbody != null)
        {
            ballRigidbody.linearVelocity = Vector2.zero;
            ballRigidbody.angularVelocity = 0f;
            ballRigidbody.Sleep();
        }
    }

    public void ResolveSpawnOverlap(Collider2D[] spawnColliders, float separationPadding)
    {
        if (IsFlying == false || IsReturning || ballCollider == null || ballRigidbody == null || spawnColliders == null)
        {
            return;
        }

        Vector2 position = ballRigidbody.position;
        bool moved = false;

        for (int i = 0; i < spawnColliders.Length; i++)
        {
            Collider2D spawnCollider = spawnColliders[i];

            if (spawnCollider == null || spawnCollider.enabled == false)
            {
                continue;
            }

            ColliderDistance2D distance = ballCollider.Distance(spawnCollider);

            if (distance.isOverlapped == false)
            {
                continue;
            }

            Vector2 pushDirection = -distance.normal;

            if (pushDirection.sqrMagnitude <= 0.0001f)
            {
                pushDirection = position - (Vector2)spawnCollider.bounds.center;
            }

            if (pushDirection.sqrMagnitude <= 0.0001f)
            {
                pushDirection = lastVelocity.sqrMagnitude > 0.0001f ? lastVelocity.normalized : Vector2.up;
            }

            float pushDistance = Mathf.Abs(distance.distance) + separationPadding;
            position += pushDirection.normalized * pushDistance;
            moved = true;
        }

        if (moved == false)
        {
            return;
        }

        ballRigidbody.position = position;
        transform.position = position;
        KeepFlightSpeed();
    }

    public void SetOwner(BallLauncher launcher)
    {
        owner = launcher;
    }

    public void SetBallType(BallType type, int level)
    {
        ballType = type;
        skillLevel = Mathf.Clamp(level, 0, 3);
    }

    public void SetTemporaryDamage(int damage)
    {
        temporaryDamageOverride = Mathf.Max(1, damage);
    }

    public void SetDamageTextSpawner(DamageTextSpawner spawner)
    {
        damageTextSpawner = spawner;
    }

    public void SetSkillVfx(SkillVfx vfx)
    {
        skillVfx = vfx;
    }

    public void SetAudioController(AudioController controller)
    {
        audioController = controller;
    }

    public void SetStatBonus(int damageBonus, float criticalChanceBonus, float criticalDamageRateBonus, int warmHeart, int magicMirror, int amethystDagger, int emeraldDagger)
    {
        collisionDamage = Mathf.Max(1, baseCollisionDamage + damageBonus);
        criticalChance = Mathf.Clamp01(baseCriticalChance + criticalChanceBonus);
        criticalDamageRate = Mathf.Max(0f, baseCriticalDamageRate + criticalDamageRateBonus);
        warmHeartLevel = Mathf.Clamp(warmHeart, 0, 3);
        magicMirrorLevel = Mathf.Clamp(magicMirror, 0, 3);
        amethystDaggerLevel = Mathf.Clamp(amethystDagger, 0, 3);
        emeraldDaggerLevel = Mathf.Clamp(emeraldDagger, 0, 3);
    }

    private void FixedUpdate()
    {
        if (IsFlying == false || IsReturning || ballRigidbody == null)
        {
            return;
        }

        float minSpeedSqr = MinBounceSpeed * MinBounceSpeed;

        if (ballRigidbody.linearVelocity.sqrMagnitude > minSpeedSqr)
        {
            lastVelocity = ballRigidbody.linearVelocity;
        }
        else if (currentSpeed > 0f)
        {
            KeepFlightSpeed();
        }

        UpdateIgnoredHits();
    }

    private void KeepFlightSpeed()
    {
        float minSpeedSqr = MinBounceSpeed * MinBounceSpeed;
        Vector2 restoreDirection = lastVelocity.sqrMagnitude > minSpeedSqr
            ? lastVelocity.normalized
            : Vector2.up;

        ballRigidbody.linearVelocity = restoreDirection * currentSpeed;
        ballRigidbody.WakeUp();
        lastVelocity = ballRigidbody.linearVelocity;
    }

    // 충돌한 대상이 벽인지 몬스터인지 판단하고 반사와 데미지를 처리하는 함수
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsFlying == false || ballRigidbody == null || collision.contactCount == 0)
        {
            return;
        }

        Vector2 incomingVelocity = lastVelocity.sqrMagnitude > MinBounceSpeed * MinBounceSpeed
            ? lastVelocity
            : ballRigidbody.linearVelocity;
        Vector2 normal = PickHitNormal(collision, incomingVelocity);
        bool hitDamageLayer = IsInLayer(collision.collider.gameObject.layer, damageLayerMask);

        BounceOrPierce(hitDamageLayer, incomingVelocity, normal, collision.collider);

        if (hitDamageLayer == false)
        {
            AddWallBonus();
            ResetCombo();
            return;
        }

        if (TryGetMonster(collision.collider, out MonsterController monster))
        {
            Vector2 hitPoint = collision.GetContact(0).point;
            DamageResult damageResult = GetHitDamage(incomingVelocity);

            if (monster.TakeDamage(damageResult.Damage))
            {
                ApplySkillHit(monster, incomingVelocity, hitPoint, normal);
                monster.PlayHit(incomingVelocity);
                PlayHitSound();

                if (damageTextSpawner != null)
                {
                    damageTextSpawner.ShowMonsterHit(hitPoint, damageResult.Damage, damageResult.IsCritical, damageResult.ComboCount);
                }

                if (CanUseCombo())
                {
                    IncreaseCombo();
                }
            }
        }
    }

    // 공이 충돌면에 붙어 멈추는 상황을 감지하고 다시 튕겨내는 함수
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (IsFlying == false || ballRigidbody == null || collision.contactCount == 0)
        {
            return;
        }

        float minSpeedSqr = MinBounceSpeed * MinBounceSpeed;

        if (ballRigidbody.linearVelocity.sqrMagnitude > minSpeedSqr)
        {
            return;
        }

        Vector2 incomingVelocity = lastVelocity.sqrMagnitude > minSpeedSqr
            ? lastVelocity
            : -collision.GetContact(0).normal * Mathf.Max(currentSpeed, MinBounceSpeed);
        Vector2 normal = PickHitNormal(collision, incomingVelocity);
        Vector2 nextVelocity = ReflectVelocity(incomingVelocity, normal);

        ballRigidbody.position += normal * StuckSeparationOffset;
        transform.position = ballRigidbody.position;
        ballRigidbody.linearVelocity = nextVelocity;
        ballRigidbody.WakeUp();
        lastVelocity = nextVelocity;
    }

    // 고스트 볼 관통과 일반 반사를 구분해 다음 속도를 정하는 함수
    private void BounceOrPierce(bool hitDamageLayer, Vector2 incomingVelocity, Vector2 normal, Collider2D hitCollider)
    {
        bool ghostPierce = ballType == BallType.Ghost && hitDamageLayer;

        if (ghostPierce)
        {
            Vector2 direction = incomingVelocity.sqrMagnitude > MinBounceSpeed * MinBounceSpeed
                ? incomingVelocity.normalized
                : Vector2.up;
            IgnoreHitForMoment(ballCollider, hitCollider);
            ballRigidbody.position += direction * CollisionSeparationOffset;
            transform.position = ballRigidbody.position;
            ballRigidbody.linearVelocity = direction * currentSpeed;
            ballRigidbody.WakeUp();
            lastVelocity = ballRigidbody.linearVelocity;
            return;
        }

        Vector2 reflectedVelocity = ReflectVelocity(incomingVelocity, normal);
        ballRigidbody.position += normal * CollisionSeparationOffset;
        transform.position = ballRigidbody.position;
        ballRigidbody.linearVelocity = reflectedVelocity;
        ballRigidbody.WakeUp();
        lastVelocity = reflectedVelocity;
    }

    // 여러 충돌점 중 공의 진행 방향에 가장 맞는 반사 법선을 고르는 함수
    private Vector2 PickHitNormal(Collision2D collision, Vector2 incomingVelocity)
    {
        Vector2 incomingDirection = incomingVelocity.sqrMagnitude > 0.0001f
            ? incomingVelocity.normalized
            : -collision.GetContact(0).normal;
        Vector2 selectedNormal = collision.GetContact(0).normal;
        float bestDot = Vector2.Dot(incomingDirection, selectedNormal);

        for (int i = 1; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;
            float dot = Vector2.Dot(incomingDirection, normal);

            if (dot < bestDot)
            {
                bestDot = dot;
                selectedNormal = normal;
            }
        }

        return selectedNormal.normalized;
    }

    // 물리 반사 방향을 계산하고 너무 미끄러지는 각도를 보정하는 함수
    private Vector2 ReflectVelocity(Vector2 incomingVelocity, Vector2 normal)
    {
        Vector2 incomingDirection = incomingVelocity.sqrMagnitude > 0.0001f
            ? incomingVelocity.normalized
            : -normal;
        Vector2 reflectedDirection = Vector2.Reflect(incomingDirection, normal).normalized;
        float normalDot = Vector2.Dot(reflectedDirection, normal);

        if (normalDot < MinimumNormalBounce)
        {
            reflectedDirection = (reflectedDirection + normal * (MinimumNormalBounce - normalDot)).normalized;
        }

        return reflectedDirection * currentSpeed;
    }

    // 기본 데미지와 패시브와 치명타를 합쳐 최종 피해량을 계산하는 함수
    private DamageResult GetHitDamage(Vector2 incomingVelocity)
    {
        float damage = GetBaseHitDamage();
        float finalCriticalChance = criticalChance + GetSideCritChance(incomingVelocity);

        if (ballType == BallType.Normal)
        {
            damage *= 1f + BallSkillStats.GetWarmHeartRate(warmHeartLevel);
        }

        damage *= 1f + nextHitDamageRateBonus;
        nextHitDamageRateBonus = 0f;
        damage += GetComboBonus(damage);

        bool isCritical = finalCriticalChance > 0f && Random.value < Mathf.Clamp01(finalCriticalChance);

        if (isCritical)
        {
            damage += damage * criticalDamageRate;
        }

        int resultComboCount = CanUseCombo() ? comboCount : 0;
        return new DamageResult(Mathf.Max(1, Mathf.RoundToInt(damage)), isCritical, resultComboCount);
    }

    private int GetComboBonus(float currentDamage)
    {
        if (CanUseCombo() == false || comboCount <= 0 || comboDamageRate <= 0f)
        {
            return 0;
        }

        int bonusPerCombo = Mathf.Max(1, Mathf.RoundToInt(currentDamage * comboDamageRate));
        return bonusPerCombo * comboCount;
    }

    private void IncreaseCombo()
    {
        comboCount++;
    }

    private void ResetCombo()
    {
        comboCount = 0;
    }

    private bool CanUseCombo()
    {
        return ballType == BallType.Normal && temporaryDamageOverride <= 0;
    }

    private void PlayHitSound()
    {
        if (audioController == null)
        {
            return;
        }

        audioController.PlayBallHit(ballType, temporaryDamageOverride > 0);
    }

    private int GetBaseHitDamage()
    {
        if (temporaryDamageOverride > 0)
        {
            return temporaryDamageOverride;
        }

        if (ballType == BallType.Normal)
        {
            return collisionDamage;
        }

        return BallSkillStats.GetActiveBallStats(ballType, skillLevel).Damage;
    }

    private float GetSideCritChance(Vector2 incomingVelocity)
    {
        if (incomingVelocity.y > Mathf.Abs(incomingVelocity.x))
        {
            return BallSkillStats.GetAmethystCritChance(amethystDaggerLevel);
        }

        if (-incomingVelocity.y > Mathf.Abs(incomingVelocity.x))
        {
            return BallSkillStats.GetEmeraldCritChance(emeraldDaggerLevel);
        }

        return 0f;
    }

    // 액티브 볼 종류에 맞는 추가 효과와 이펙트를 실행하는 함수
    private void ApplySkillHit(MonsterController monster, Vector2 incomingVelocity, Vector2 hitPoint, Vector2 normal)
    {
        ActiveBallStats stats = BallSkillStats.GetActiveBallStats(ballType, skillLevel);

        switch (ballType)
        {
            case BallType.Fire:
                monster.Burn(stats.Duration, stats.MaxStack, stats.TickDamage);
                if (skillVfx != null)
                {
                    skillVfx.PlayFire(monster, stats.Duration);
                }
                break;

            case BallType.Ice:
                if (Random.value < stats.Chance)
                {
                    monster.Freeze(stats.Duration, stats.SlowRate, stats.ExtraDamageRate);
                    if (skillVfx != null)
                    {
                        skillVfx.PlayIce(monster, stats.Duration);
                    }
                }
                break;

            case BallType.Laser:
                if (monster.Owner != null)
                {
                    monster.Owner.DamageRow(monster, stats.AreaDamage);
                }
                if (skillVfx != null)
                {
                    skillVfx.PlayLaser(monster.transform.position.y);
                }
                break;

            case BallType.Cluster:
                if (skillVfx != null)
                {
                    skillVfx.PlayCluster(hitPoint);
                }
                if (Random.value < stats.Chance && owner != null)
                {
                    Vector2 reflectedDirection = Vector2.Reflect(incomingVelocity.normalized, normal);
                    Vector2 spawnPosition = hitPoint + normal.normalized * CollisionSeparationOffset;
                    owner.ShootClusterPiece(spawnPosition, reflectedDirection, stats.AreaDamage);
                }
                break;

            case BallType.Ghost:
                if (skillVfx != null)
                {
                    skillVfx.PlayGhost(hitPoint);
                }
                break;
        }
    }

    private void AddWallBonus()
    {
        nextHitDamageRateBonus += BallSkillStats.GetMagicMirrorRate(magicMirrorLevel);
    }

    private bool IsInLayer(int layer, LayerMask layerMask)
    {
        return (layerMask.value & (1 << layer)) != 0;
    }

    // 몬스터 콜라이더 탐색 결과를 캐싱해 반복 충돌 비용을 줄이는 함수
    private bool TryGetMonster(Collider2D hitCollider, out MonsterController monster)
    {
        monster = null;

        if (hitCollider == null)
        {
            return false;
        }

        if (monsterCache.TryGetValue(hitCollider, out monster) && monster != null)
        {
            return true;
        }

        if (hitCollider.TryGetComponent(out monster) == false)
        {
            monster = hitCollider.GetComponentInParent<MonsterController>();
        }

        if (monster == null)
        {
            monsterCache.Remove(hitCollider);
            return false;
        }

        monsterCache[hitCollider] = monster;
        return true;
    }

    public void StopAndHide(Vector2 hidePosition)
    {
        IsFlying = false;
        IsReturning = false;
        currentSpeed = 0f;
        lastVelocity = Vector2.zero;
        nextHitDamageRateBonus = 0f;
        ResetCombo();
        temporaryDamageOverride = -1;
        RestoreIgnoredHits();

        if (ballCollider != null)
        {
            ballCollider.enabled = true;
        }

        if (ballRigidbody != null)
        {
            ballRigidbody.linearVelocity = Vector2.zero;
            ballRigidbody.angularVelocity = 0f;
            ballRigidbody.position = hidePosition;
        }

        transform.position = hidePosition;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        IsReturning = false;
        RestoreIgnoredHits();
    }

    private void IgnoreHitForMoment(Collider2D source, Collider2D target)
    {
        if (source == null || target == null)
        {
            return;
        }

        Physics2D.IgnoreCollision(source, target, true);

        for (int i = 0; i < ignoredColliders.Length; i++)
        {
            if (ignoredColliders[i] == target)
            {
                ignoredColliderTimers[i] = GhostIgnoreDuration;
                return;
            }
        }

        for (int i = 0; i < ignoredColliders.Length; i++)
        {
            if (ignoredColliders[i] == null)
            {
                ignoredColliders[i] = target;
                ignoredColliderTimers[i] = GhostIgnoreDuration;
                return;
            }
        }
    }

    private void UpdateIgnoredHits()
    {
        if (ballCollider == null)
        {
            return;
        }

        for (int i = 0; i < ignoredColliders.Length; i++)
        {
            Collider2D ignoredCollider = ignoredColliders[i];

            if (ignoredCollider == null)
            {
                continue;
            }

            ignoredColliderTimers[i] -= Time.fixedDeltaTime;

            if (ignoredColliderTimers[i] > 0f)
            {
                continue;
            }

            Physics2D.IgnoreCollision(ballCollider, ignoredCollider, false);
            ignoredColliders[i] = null;
            ignoredColliderTimers[i] = 0f;
        }
    }

    private void RestoreIgnoredHits()
    {
        if (ballCollider == null)
        {
            return;
        }

        for (int i = 0; i < ignoredColliders.Length; i++)
        {
            if (ignoredColliders[i] != null)
            {
                Physics2D.IgnoreCollision(ballCollider, ignoredColliders[i], false);
                ignoredColliders[i] = null;
            }

            ignoredColliderTimers[i] = 0f;
        }
    }

    private readonly struct DamageResult
    {
        public readonly int Damage;
        public readonly bool IsCritical;
        public readonly int ComboCount;

        public DamageResult(int damage, bool isCritical, int comboCount)
        {
            Damage = damage;
            IsCritical = isCritical;
            ComboCount = comboCount;
        }
    }
}






