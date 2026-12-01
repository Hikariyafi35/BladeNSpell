using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public abstract class BossBase : MonoBehaviour, IBoss, IDamageable
{
    [Header("Boss Identity")]
    public string bossName = "Boss";
    public float moveSpeed = 2.6f;
    public float health = 75f;
    public float maxHealth = 75f;
    public int contactDamage = 3;
    public int scoreReward = 250;
    public Color bossThemeColor = new Color(1f, 0.35f, 0.35f, 1f);
    public Color phaseTwoTint = new Color(1f, 0.65f, 0.65f, 1f);

    [Header("Sprite Orientation")]
    [SerializeField] protected bool spriteFacesLeftByDefault = true;

    protected Transform player;
    protected Rigidbody2D rb;
    protected Collider2D mainCollider;
    protected Animator animator;
    protected SpriteRenderer spriteRenderer;
    protected HitFlash2D hitFlash;
    protected LootBag lootBag;
    protected GamaManager gameManager;

    protected bool facingLeft;
    private float baseAbsScaleX = 1f;
    private float lastFlipTime = -10f;
    protected bool isDead;
    protected bool isPhaseTwo;
    protected bool isPerformingAction;
    protected Vector2 knockbackVelocity;

    private readonly HashSet<string> animatorTriggerNames = new HashSet<string>();
    private Coroutine brainRoutine;

    public bool IsAlive => !isDead && gameObject.activeInHierarchy;
    public Transform DamageTransform => transform;

    public virtual void InitializeBoss(TMP_Text bossNameUI)
    {
        if (bossNameUI != null)
        {
            bossNameUI.text = string.IsNullOrEmpty(bossName) ? gameObject.name : bossName;
        }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.freezeRotation = true;
        mainCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        lootBag = GetComponent<LootBag>();
        hitFlash = GetComponent<HitFlash2D>() ?? gameObject.AddComponent<HitFlash2D>();
        gameManager = GamaManager.Instance != null ? GamaManager.Instance : FindFirstObjectByType<GamaManager>();

        baseAbsScaleX = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x));
        facingLeft = spriteFacesLeftByDefault;
        ApplyFacingScale();
        CacheAnimatorParameters();

        // Ensure sensible boss HP baseline even if legacy prefab had tiny maxHealth=10
        if (maxHealth < 55f) maxHealth = 65f;
        health = maxHealth;

        if (!CompareTag("Enemy")) tag = "Enemy";
    }

    protected virtual void Start()
    {
        FindPlayer();
        health = maxHealth;
        brainRoutine = StartCoroutine(BossBrainLoop());
    }

    public virtual void ApplyWaveScaling(int wave)
    {
        int w = Mathf.Max(1, wave);
        float scaledMax = Mathf.Max(maxHealth, 65f) * (1f + (w - 1) * 0.25f);
        maxHealth = scaledMax;
        health = maxHealth;
    }

    private void CacheAnimatorParameters()
    {
        animatorTriggerNames.Clear();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (var param in animator.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger)
            {
                animatorTriggerNames.Add(param.name);
            }
        }
    }

    protected void SafeSetTrigger(string triggerName)
    {
        if (animator != null && animatorTriggerNames.Contains(triggerName))
        {
            animator.SetTrigger(triggerName);
        }
    }

    protected void FindPlayer()
    {
        if (player != null) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    protected virtual void FixedUpdate()
    {
        if (isDead || rb == null) return;

        transform.rotation = Quaternion.identity;
        knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, Time.fixedDeltaTime * 14f);
        if (!isPerformingAction && player != null)
        {
            Vector2 delta = player.position - transform.position;
            float dist = delta.magnitude;
            // Stop micro-shoving when player is directly inside the boss center
            Vector2 dir = dist > 0.35f ? delta / dist : Vector2.zero;
            float phaseSpeed = isPhaseTwo ? moveSpeed * 1.22f : moveSpeed;
            rb.linearVelocity = dir * phaseSpeed + knockbackVelocity;
            FaceDirection(delta.x);
        }
    }

    protected void FaceDirection(float horizontalDelta)
    {
        // Wide hysteresis deadzone + flip cooldown prevents left-right jitter when player pushes through boss center
        if (Mathf.Abs(horizontalDelta) < 0.6f) return;
        if (Time.time - lastFlipTime < 0.25f) return;

        bool wantLeft = horizontalDelta < 0f;
        if (wantLeft != facingLeft)
        {
            lastFlipTime = Time.time;
            facingLeft = wantLeft;
            ApplyFacingScale();
        }
    }

    protected void ApplyFacingScale()
    {
        bool shouldFlip = facingLeft != spriteFacesLeftByDefault;
        Vector3 s = transform.localScale;
        s.x = shouldFlip ? -baseAbsScaleX : baseAbsScaleX;
        transform.localScale = s;
    }

    protected abstract IEnumerator BossBrainLoop();

    protected virtual void OnEnterPhaseTwo()
    {
        isPhaseTwo = true;
        if (hitFlash != null) hitFlash.SetBaseColor(phaseTwoTint);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(transform.position, bossThemeColor, 0.5f, 5.5f, 0.45f);
            GameFeelManager.Instance.SpawnBurst(transform.position, bossThemeColor, 26, 2f, 6f, 0.28f, 0.6f);
            GameFeelManager.Instance.Shake(0.42f, 0.28f);
            GameFeelManager.Instance.ShowBanner($"{bossName.ToUpper()} ENRAGED!", bossThemeColor, 1.3f);
        }
    }

    protected IEnumerator PerformTelegraphedSlam(Vector3 center, float radius, float windup, int damage, Color color)
    {
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnTelegraphCircle(center, radius, windup, color);
        }

        yield return new WaitForSeconds(windup);
        if (isDead) yield break;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(center, color, 0.3f, radius * 2.1f, 0.32f);
            GameFeelManager.Instance.SpawnBurst(center, color, 18, 2f, 5.5f, 0.24f, 0.45f);
            GameFeelManager.Instance.Shake(0.35f, 0.2f);
        }

        DamagePlayerInRadius(center, radius, damage);
    }

    protected void DamagePlayerInRadius(Vector3 center, float radius, int damage)
    {
        if (player == null) return;
        float dist = Vector2.Distance(center, player.position);
        if (dist <= radius && player.TryGetComponent<Healthbar>(out var hb))
        {
            hb.TakeDamage(damage);
        }
    }

    protected void FireBossProjectile(GameObject prefab, Vector3 spawnPos, Vector2 dir, float speed, int damage, Color fallbackColor)
    {
        dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;

        if (prefab != null)
        {
            GameObject proj = PoolManager.EnsureInstance().Spawn(prefab, spawnPos, Quaternion.identity);
            if (proj == null) return;

            if (proj.TryGetComponent<EnemyBulletGolem>(out var golemBullet))
            {
                golemBullet.bulletSpeed = speed;
                golemBullet.bulletDamage = damage;
                golemBullet.SetMoveDirection(dir);
            }
            else if (proj.TryGetComponent<EnemyBullet>(out var enemyBullet))
            {
                enemyBullet.LaunchInDirection(dir, speed, damage);
            }
            else if (proj.TryGetComponent<BulletBasicFireworm>(out var fwBullet))
            {
                fwBullet.bulletDamage = damage;
                fwBullet.LaunchInDirection(dir, speed);
            }
            else if (proj.TryGetComponent<Rigidbody2D>(out var prb))
            {
                prb.linearVelocity = dir * speed;
            }
            return;
        }

        // Procedural glowing boss orb fallback if no bullet prefab is wired
        StartCoroutine(ProceduralBossOrbCoroutine(spawnPos, dir, speed, damage, fallbackColor));
    }

    private IEnumerator ProceduralBossOrbCoroutine(Vector3 startPos, Vector2 dir, float speed, int damage, Color color)
    {
        var go = new GameObject("BossOrb");
        go.transform.position = startPos;
        go.transform.localScale = Vector3.one * 0.58f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GameFeelManager.EnsureInstance().GetSoftCircleSprite();
        sr.color = color;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 20;

        float elapsed = 0f;
        while (elapsed < 3.6f && go != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            go.transform.position += (Vector3)(dir * (speed * dt));

            if (player != null && Vector2.Distance(go.transform.position, player.position) <= 0.65f)
            {
                if (player.TryGetComponent<Healthbar>(out var hb))
                {
                    hb.TakeDamage(damage);
                }
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.SpawnBurst(go.transform.position, color, 8, 1.5f, 3.5f, 0.16f, 0.25f);
                }
                Destroy(go);
                yield break;
            }
            yield return null;
        }

        if (go != null) Destroy(go);
    }

    public virtual void TakeDamage(float damage)
    {
        TakeDamage(damage, Vector2.zero, false);
    }

    public virtual void TakeDamage(float damage, Vector2 knockback, bool isCrit = false)
    {
        if (isDead) return;

        health -= damage;
        // Bosses resist most knockback so they feel heavy and menacing
        knockbackVelocity += knockback * 0.2f;

        if (hitFlash != null) hitFlash.FlashWhite(0.07f);
        SafeSetTrigger("Hurt");

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnDamageNumber(transform.position + new Vector3(0f, 0.6f, 0f), damage, isCrit);
            GameFeelManager.Instance.SpawnHitBurst(transform.position, isCrit);
        }

        if (!isPhaseTwo && health > 0f && health <= maxHealth * 0.5f)
        {
            OnEnterPhaseTwo();
        }

        if (health <= 0f)
        {
            health = 0f;
            Die();
        }
    }

    public virtual void Die()
    {
        if (isDead) return;
        isDead = true;

        if (brainRoutine != null) StopCoroutine(brainRoutine);
        StopAllCoroutines();

        SafeSetTrigger("Die");
        SafeSetTrigger("Death");

        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (mainCollider != null) mainCollider.enabled = false;

        if (GamaManager.Instance != null)
        {
            GamaManager.Instance.RegisterKill(scoreReward);
        }
        else if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(scoreReward);
        }

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnDeathBurst(transform.position, bossThemeColor, true);
        }

        if (lootBag != null)
        {
            lootBag.InstantiateLoot(transform.position, 8);
        }

        OnBossCleanup();

        if (gameManager != null)
        {
            gameManager.OnBossDeath(this);
        }
        else if (GamaManager.Instance != null)
        {
            GamaManager.Instance.OnBossDeath(this);
        }

        Destroy(gameObject, 1.35f);
    }

    public void ForceEnterPhaseTwo(string customBanner = null)
    {
        if (isPhaseTwo || isDead) return;
        OnEnterPhaseTwo();
        if (!string.IsNullOrEmpty(customBanner) && GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ShowBanner(customBanner, bossThemeColor, 1.6f);
        }
    }

    protected virtual void OnBossCleanup() { }

    protected virtual void OnDestroy()
    {
        OnBossCleanup();
    }

    public float GetCurrentHealth() => health;
    public float GetMaxHealth() => maxHealth;
}
