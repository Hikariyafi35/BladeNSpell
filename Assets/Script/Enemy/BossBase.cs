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
    protected float waveDamageMultiplier = 1f;
    protected float waveSpeedMultiplier = 1f;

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
        if (maxHealth < 140f) maxHealth = 150f;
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
        int tier = Mathf.Max(0, w / 10);

        // Super-linear HP curve matching a 17-skill roguelike player build (epic fights from Wave 5 to Wave 30-50+!)
        // Wave 5 ~560 HP, Wave 10 ~1,750 HP, Wave 20 ~6,100 HP, Wave 30 ~14,300 HP
        float baseHp = Mathf.Max(maxHealth, 150f);
        float hpMult = (1f + (w - 1) * 0.45f + (w * w) * 0.036f) * (1f + tier * 0.35f);
        maxHealth = Mathf.Round(baseHp * hpMult);
        health = maxHealth;

        // Scale Boss threat (damage, projectile speed, movement speed, and score reward)
        waveDamageMultiplier = 1f + tier * 0.55f + (w / 5) * 0.22f;
        waveSpeedMultiplier = Mathf.Min(1.45f, 1f + tier * 0.12f);

        contactDamage = Mathf.RoundToInt(Mathf.Max(3, contactDamage) * waveDamageMultiplier);
        moveSpeed *= waveSpeedMultiplier;
        scoreReward = Mathf.RoundToInt(Mathf.Max(250, scoreReward) * (1f + w * 0.20f));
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
            int scaledDmg = Mathf.Max(1, Mathf.RoundToInt(damage * waveDamageMultiplier));
            hb.TakeDamage(scaledDmg);
        }
    }

    protected void FireBossProjectile(GameObject prefab, Vector3 spawnPos, Vector2 dir, float speed, int damage, Color fallbackColor)
    {
        dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        int scaledDmg = Mathf.Max(1, Mathf.RoundToInt(damage * waveDamageMultiplier));
        float scaledSpeed = speed * waveSpeedMultiplier;

        if (prefab != null)
        {
            GameObject proj = PoolManager.EnsureInstance().Spawn(prefab, spawnPos, Quaternion.identity);
            if (proj == null) return;

            if (proj.TryGetComponent<EnemyBulletGolem>(out var golemBullet))
            {
                golemBullet.bulletSpeed = scaledSpeed;
                golemBullet.bulletDamage = scaledDmg;
                golemBullet.SetMoveDirection(dir);
            }
            else if (proj.TryGetComponent<EnemyBullet>(out var enemyBullet))
            {
                enemyBullet.LaunchInDirection(dir, scaledSpeed, scaledDmg);
            }
            else if (proj.TryGetComponent<BulletBasicFireworm>(out var fwBullet))
            {
                fwBullet.bulletDamage = scaledDmg;
                fwBullet.LaunchInDirection(dir, scaledSpeed);
            }
            else if (proj.TryGetComponent<Rigidbody2D>(out var prb))
            {
                prb.linearVelocity = dir * scaledSpeed;
            }
            return;
        }

        // Procedural glowing boss orb fallback if no bullet prefab is wired
        StartCoroutine(ProceduralBossOrbCoroutine(spawnPos, dir, scaledSpeed, scaledDmg, fallbackColor));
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

        // Per-hit burst cap (max 15% of Max HP per single hit) prevents instant 1-frame boss deletion from overlapping AoE spikes
        float cappedDamage = Mathf.Min(damage, Mathf.Max(25f, maxHealth * 0.15f));
        health -= cappedDamage;
        // Bosses strongly resist knockback so they feel heavy and menacing
        knockbackVelocity += knockback * 0.14f;

        if (health <= 0f)
        {
            health = 0f;
            Die();
            return;
        }

        if (hitFlash != null) hitFlash.FlashWhite(0.07f);
        SafeSetTrigger("Hurt");

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnDamageNumber(transform.position + new Vector3(0f, 0.6f, 0f), cappedDamage, isCrit);
            GameFeelManager.Instance.SpawnHitBurst(transform.position, isCrit);
        }

        if (!isPhaseTwo && health > 0f && health <= maxHealth * 0.5f)
        {
            OnEnterPhaseTwo();
        }
    }

    public virtual void Die()
    {
        if (isDead) return;
        isDead = true;

        if (brainRoutine != null) StopCoroutine(brainRoutine);
        StopAllCoroutines();

        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (mainCollider != null) mainCollider.enabled = false;
        // Disable any child triggers/colliders too so dead boss cannot damage player during death animation
        foreach (var col in GetComponentsInChildren<Collider2D>(true))
        {
            col.enabled = false;
        }

        float destroyDelay = PlayBossDeathAnimation();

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

        StartCoroutine(FadeAndDestroyAfterDeath(destroyDelay));
    }

    private float PlayBossDeathAnimation()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return 0.55f;

        // Clear any pending combat triggers so nothing interrupts the Death animation
        foreach (var trig in animatorTriggerNames)
        {
            animator.ResetTrigger(trig);
        }

        float clipLen = 1.05f;
        string deathStateName = null;
        if (animator.HasState(0, Animator.StringToHash("Die"))) deathStateName = "Die";
        else if (animator.HasState(0, Animator.StringToHash("Death"))) deathStateName = "Death";

        if (animator.runtimeAnimatorController.animationClips != null)
        {
            foreach (var c in animator.runtimeAnimatorController.animationClips)
            {
                if (c == null) continue;
                string low = c.name.ToLowerInvariant();
                if (low.Contains("die") || low.Contains("death"))
                {
                    clipLen = Mathf.Max(0.45f, c.length);
                    break;
                }
            }
        }

        if (!string.IsNullOrEmpty(deathStateName))
        {
            animator.Play(deathStateName, 0, 0f);
            animator.Update(0f);
            return clipLen + 0.25f;
        }

        SafeSetTrigger("Die");
        SafeSetTrigger("Death");
        return clipLen + 0.25f;
    }

    private IEnumerator FadeAndDestroyAfterDeath(float totalDelay)
    {
        float fadeTime = 0.25f;
        float waitTime = Mathf.Max(0.1f, totalDelay - fadeTime);
        yield return new WaitForSeconds(waitTime);

        if (spriteRenderer != null)
        {
            Color startCol = spriteRenderer.color;
            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(startCol.a, 0f, Mathf.Clamp01(t / fadeTime));
                spriteRenderer.color = new Color(startCol.r, startCol.g, startCol.b, a);
                yield return null;
            }
        }
        Destroy(gameObject);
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
