using UnityEngine;

public class MonsterController : MonoBehaviour
{
    [SerializeField] private MonsterHpBar hpBarView;
    [SerializeField] private Collider2D[] hitColliders;
    private Transform hitEffectRoot;
    private Color hitFlashColor = new Color(1.8f, 1.8f, 1.8f, 1f);
    private float hitFlashDuration = 0.14f;
    private float hitShakeDistance = 0.08f;
    private float hitShakeDuration = 0.12f;

    private MonsterData data;
    private MonsterSpawner owner;
    private int currentHealth;
    private Vector2Int gridPosition;
    private float moveSpeed;
    private bool isSpawning;
    private bool isBaseAttacking;
    private bool isColumnBlocking;
    private BaseAttackPhase baseAttackPhase;
    private PlayerHp baseAttackTarget;
    private Vector3 baseAttackStartPosition;
    private Vector3 baseAttackTargetPosition;
    private float baseAttackTimer;
    private float baseAttackShakeDuration;
    private float baseAttackLungeDuration;
    private float baseAttackShakeMagnitude;
    private float baseAttackShakeFrequency;
    private int baseAttackDamage;
    private DamageTextSpawner baseAttackDamageTextSpawner;
    private Vector3 hitEffectRootBaseLocalPosition;
    private float hitEffectTimer;
    private Vector3 hitShakeOffset;
    private SpriteRenderer[] hitFlashRenderers;
    private Color[] hitFlashOriginalColors;
    private bool hitEffectStateCached;
    private readonly System.Collections.Generic.List<BurnStack> burnStacks = new();
    private float freezeTimer;
    private float freezeSlowRate;
    private float frozenExtraDamageRate;

    public MonsterData Data => data;
    public Vector2Int GridPosition => gridPosition;
    public Vector2Int GridSize => data != null ? data.GridSize : Vector2Int.one;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => data != null ? data.MaxHealth : 1;
    public MonsterSpawner Owner => owner;
    public bool IsColumnBlocking => isColumnBlocking;
    public bool IsAlive => gameObject.activeSelf && data != null && currentHealth > 0;
    public bool CanReceiveHit => IsAlive && isSpawning == false && isBaseAttacking == false;
    public Collider2D[] HitColliders => hitColliders;

    private void Awake()
    {
        CacheHitEffect();
    }

    public void Init(MonsterData monsterData, MonsterSpawner spawner, Vector2Int position, Vector3 worldPosition)
    {
        data = monsterData;
        owner = spawner;
        gridPosition = position;
        currentHealth = data != null ? data.MaxHealth : 1;
        moveSpeed = 0f;
        isSpawning = false;
        isBaseAttacking = false;
        isColumnBlocking = false;
        baseAttackTarget = null;
        burnStacks.Clear();
        freezeTimer = 0f;
        freezeSlowRate = 0f;
        frozenExtraDamageRate = 0f;
        transform.position = worldPosition;
        SetHitColliders(true);
        gameObject.SetActive(true);

        if (hpBarView != null)
        {
            hpBarView.SetHealth(currentHealth, MaxHealth);
        }

        CacheHitEffect();
        ResetHitMotion();
    }

    public void SetGridPosition(Vector2Int position)
    {
        gridPosition = position;
    }

    public void StartMovingDown(float speed)
    {
        moveSpeed = Mathf.Max(0f, speed);
    }

    public void StartFall(Vector3 startPosition)
    {
        isSpawning = true;
        moveSpeed = 0f;
        transform.position = startPosition;
        SetHitColliders(false);
    }

    public void EndFall(Vector3 worldPosition, float speed)
    {
        if (IsAlive == false)
        {
            return;
        }

        transform.position = worldPosition;
        isSpawning = false;
        SetHitColliders(true);
        StartMovingDown(speed);
    }

    public void StartAttack(PlayerHp target, Vector3 targetPosition, float shakeDuration, float lungeDuration, float shakeMagnitude, float shakeFrequency, DamageTextSpawner damageTextSpawner)
    {
        if (IsAlive == false || isBaseAttacking || target == null)
        {
            return;
        }

        isBaseAttacking = true;
        baseAttackPhase = BaseAttackPhase.Shake;
        baseAttackTarget = target;
        baseAttackStartPosition = transform.position;
        baseAttackTargetPosition = targetPosition;
        baseAttackTimer = 0f;
        baseAttackShakeDuration = Mathf.Max(0f, shakeDuration);
        baseAttackLungeDuration = Mathf.Max(0.01f, lungeDuration);
        baseAttackShakeMagnitude = Mathf.Max(0f, shakeMagnitude);
        baseAttackShakeFrequency = Mathf.Max(0f, shakeFrequency);
        baseAttackDamage = data != null ? data.AttackDamage : 1;
        baseAttackDamageTextSpawner = damageTextSpawner;
        moveSpeed = 0f;
        SetHitColliders(false);

        if (owner != null)
        {
            owner.AddColumnBlock(this);
        }
    }

    public void BlockColumn(bool value)
    {
        isColumnBlocking = value;
    }

    private void Update()
    {
        if (IsAlive == false)
        {
            return;
        }

        if (isBaseAttacking)
        {
            UpdateStates();
            UpdateAttack();
            UpdateHitMotion();
            return;
        }

        if (isSpawning)
        {
            UpdateStates();
            UpdateHitMotion();
            return;
        }

        if (moveSpeed <= 0f || owner != null && owner.CanMonsterMove(this) == false)
        {
            UpdateStates();
            UpdateHitMotion();
            return;
        }

        UpdateStates();
        transform.position += Vector3.down * (moveSpeed * GetSpeedRate() * Time.deltaTime);
        UpdateHitMotion();
    }

    public bool TakeDamage(int damage)
    {
        if (CanReceiveHit == false)
        {
            return false;
        }

        float damageRate = 1f + Mathf.Max(0f, frozenExtraDamageRate);
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, damage) * damageRate));
        currentHealth -= finalDamage;
        currentHealth = Mathf.Max(0, currentHealth);

        if (hpBarView != null)
        {
            hpBarView.SetHealth(currentHealth, MaxHealth);
        }

        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }

    public void Burn(float duration, int maxStack, int tickDamage)
    {
        if (CanReceiveHit == false || duration <= 0f || maxStack <= 0 || tickDamage <= 0)
        {
            return;
        }

        while (burnStacks.Count >= maxStack)
        {
            burnStacks.RemoveAt(0);
        }

        burnStacks.Add(new BurnStack(duration, tickDamage));
    }

    public void Freeze(float duration, float slowRate, float extraDamageRate)
    {
        if (CanReceiveHit == false || duration <= 0f)
        {
            return;
        }

        freezeTimer = Mathf.Max(freezeTimer, duration);
        freezeSlowRate = Mathf.Max(freezeSlowRate, slowRate);
        frozenExtraDamageRate = Mathf.Max(frozenExtraDamageRate, extraDamageRate);
    }

    public void PlayHit(Vector2 incomingVelocity)
    {
        if (IsAlive == false)
        {
            return;
        }

        hitEffectTimer = Mathf.Max(hitFlashDuration, hitShakeDuration);
        hitShakeOffset = GetHitOffset(incomingVelocity);
        SetHitColor(hitFlashColor);
    }

    public void Despawn()
    {
        moveSpeed = 0f;
        currentHealth = 0;
        isSpawning = false;
        isBaseAttacking = false;
        isColumnBlocking = false;
        baseAttackTarget = null;
        baseAttackDamageTextSpawner = null;
        burnStacks.Clear();
        freezeTimer = 0f;
        freezeSlowRate = 0f;
        frozenExtraDamageRate = 0f;
        SetHitColliders(true);
        ResetHitMotion();

        if (hpBarView != null)
        {
            hpBarView.SetFillAmount(0f);
        }

        gameObject.SetActive(false);
    }

    private void Die()
    {
        SetHitColliders(false);

        if (owner != null)
        {
            owner.ReturnMonster(this, true);
        }
        else
        {
            Despawn();
        }
    }

    private void UpdateStates()
    {
        UpdateFreeze();
        UpdateBurn();
    }

    private void UpdateFreeze()
    {
        if (freezeTimer <= 0f)
        {
            return;
        }

        freezeTimer -= Time.deltaTime;

        if (freezeTimer <= 0f)
        {
            freezeSlowRate = 0f;
            frozenExtraDamageRate = 0f;
        }
    }

    private void UpdateBurn()
    {
        for (int i = burnStacks.Count - 1; i >= 0; i--)
        {
            BurnStack stack = burnStacks[i];
            stack.RemainingTime -= Time.deltaTime;
            stack.TickTimer += Time.deltaTime;

            while (stack.TickTimer >= 1f && IsAlive)
            {
                stack.TickTimer -= 1f;
                TakeDamage(stack.TickDamage);
            }

            if (IsAlive == false)
            {
                return;
            }

            if (stack.RemainingTime <= 0f || IsAlive == false)
            {
                burnStacks.RemoveAt(i);
                continue;
            }

            burnStacks[i] = stack;
        }
    }

    private float GetSpeedRate()
    {
        return Mathf.Clamp01(1f - freezeSlowRate);
    }

    private void UpdateAttack()
    {
        baseAttackTimer += Time.deltaTime;

        if (baseAttackPhase == BaseAttackPhase.Shake)
        {
            UpdateAttackShake();
            return;
        }

        UpdateAttackMove();
    }

    private void UpdateAttackShake()
    {
        if (baseAttackShakeDuration <= 0f)
        {
            StartAttackMove();
            return;
        }

        float offsetX = Mathf.Sin(baseAttackTimer * baseAttackShakeFrequency * Mathf.PI * 2f) * baseAttackShakeMagnitude;
        transform.position = baseAttackStartPosition + Vector3.right * offsetX;

        if (baseAttackTimer >= baseAttackShakeDuration)
        {
            StartAttackMove();
        }
    }

    private void StartAttackMove()
    {
        baseAttackPhase = BaseAttackPhase.Lunge;
        baseAttackTimer = 0f;
        transform.position = baseAttackStartPosition;
    }

    private void UpdateAttackMove()
    {
        float progress = Mathf.Clamp01(baseAttackTimer / baseAttackLungeDuration);
        transform.position = Vector3.Lerp(baseAttackStartPosition, baseAttackTargetPosition, progress);

        if (progress < 1f)
        {
            return;
        }

        if (baseAttackTarget != null)
        {
            baseAttackTarget.TakeDamage(baseAttackDamage);

            if (baseAttackDamageTextSpawner != null)
            {
                baseAttackDamageTextSpawner.ShowPlayerHit(baseAttackTargetPosition, baseAttackDamage);
            }
        }

        if (owner != null)
        {
            owner.ReturnMonster(this);
            return;
        }

        Despawn();
    }

    private void SetHitColliders(bool value)
    {
        if (hitColliders == null)
        {
            return;
        }

        for (int i = 0; i < hitColliders.Length; i++)
        {
            if (hitColliders[i] != null)
            {
                hitColliders[i].enabled = value;
            }
        }
    }

    private void CacheHitEffect()
    {
        if (hitEffectStateCached)
        {
            return;
        }

        AutoAssignHitTargets();

        if (hitEffectRoot != null)
        {
            hitEffectRootBaseLocalPosition = hitEffectRoot.localPosition;
        }

        if (hitFlashRenderers == null)
        {
            hitEffectStateCached = true;
            return;
        }

        hitFlashOriginalColors = new Color[hitFlashRenderers.Length];

        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            hitFlashOriginalColors[i] = hitFlashRenderers[i] != null ? hitFlashRenderers[i].color : Color.white;
        }

        hitEffectStateCached = true;
    }

    private Vector3 GetHitOffset(Vector2 incomingVelocity)
    {
        if (Mathf.Abs(incomingVelocity.x) > Mathf.Abs(incomingVelocity.y))
        {
            return incomingVelocity.x > 0f ? Vector3.right * hitShakeDistance : Vector3.left * hitShakeDistance;
        }

        return Vector3.down * hitShakeDistance;
    }

    private void UpdateHitMotion()
    {
        if (hitEffectTimer <= 0f)
        {
            return;
        }

        hitEffectTimer -= Time.deltaTime;
        float shakeRatio = hitShakeDuration > 0f ? Mathf.Clamp01(hitEffectTimer / hitShakeDuration) : 0f;
        float flashRatio = hitFlashDuration > 0f ? Mathf.Clamp01(hitEffectTimer / hitFlashDuration) : 0f;

        if (hitEffectRoot != null)
        {
            hitEffectRoot.localPosition = hitEffectRootBaseLocalPosition + hitShakeOffset * shakeRatio;
        }

        LerpHitColor(flashRatio);

        if (hitEffectTimer <= 0f)
        {
            ResetHitMotion();
        }
    }

    private void SetHitColor(Color color)
    {
        if (hitFlashRenderers == null)
        {
            return;
        }

        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            if (hitFlashRenderers[i] != null)
            {
                hitFlashRenderers[i].color = color;
            }
        }
    }

    private void AutoAssignHitTargets()
    {
        bool hasRenderers = hitFlashRenderers != null && hitFlashRenderers.Length > 0;

        if (hasRenderers && hitEffectRoot != null)
        {
            return;
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);

        if (hasRenderers == false)
        {
            int count = 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (IsHitRenderer(renderers[i]))
                {
                    count++;
                }
            }

            hitFlashRenderers = new SpriteRenderer[count];
            int index = 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (IsHitRenderer(renderers[i]))
                {
                    hitFlashRenderers[index] = renderers[i];
                    index++;
                }
            }
        }

        if (hitEffectRoot != null)
        {
            return;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (IsHitRenderer(renderers[i]) && renderers[i].transform != transform)
            {
                hitEffectRoot = renderers[i].transform;
                break;
            }
        }
    }

    private bool IsHitRenderer(SpriteRenderer spriteRenderer)
    {
        if (spriteRenderer == null)
        {
            return false;
        }

        if (hpBarView != null && spriteRenderer.transform.IsChildOf(hpBarView.transform))
        {
            return false;
        }

        return true;
    }

    private void LerpHitColor(float ratio)
    {
        if (hitFlashRenderers == null || hitFlashOriginalColors == null)
        {
            return;
        }

        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            if (hitFlashRenderers[i] != null)
            {
                hitFlashRenderers[i].color = Color.Lerp(hitFlashOriginalColors[i], hitFlashColor, ratio);
            }
        }
    }

    private void ResetHitMotion()
    {
        hitEffectTimer = 0f;

        if (hitEffectRoot != null)
        {
            hitEffectRoot.localPosition = hitEffectRootBaseLocalPosition;
        }

        if (hitFlashRenderers == null || hitFlashOriginalColors == null)
        {
            return;
        }

        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            if (hitFlashRenderers[i] != null)
            {
                hitFlashRenderers[i].color = hitFlashOriginalColors[i];
            }
        }
    }

    private enum BaseAttackPhase
    {
        Shake,
        Lunge
    }

    private struct BurnStack
    {
        public float RemainingTime;
        public float TickTimer;
        public int TickDamage;

        public BurnStack(float remainingTime, int tickDamage)
        {
            RemainingTime = remainingTime;
            TickTimer = 0f;
            TickDamage = tickDamage;
        }
    }
}





