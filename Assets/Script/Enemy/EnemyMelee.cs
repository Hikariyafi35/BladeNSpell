using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyMelee : MonoBehaviour, IDamageable, IPoolable
{
    public static readonly List<EnemyMelee> ActiveInstances = new List<EnemyMelee>();

    public float moveSpeed = 2.4f;
    public float health, maxHealth = 5f;
    public int damageCaused = 2;
    public int score = 10;

    private Transform target;
    private Vector2 moveDirection;
    private Rigidbody2D rb;
    private Collider2D col;
    private Animator animator;
    private HitFlash2D hitFlash;
    private LootBag lootBag;
    private SpriteRenderer spriteRenderer;

    private bool facingLeft = true;
    private float lastFlipTime = -10f;
    private float baseMoveSpeed;
    private float baseMaxHealth;
    private int baseDamageCaused;
    private int baseScore;
    private Vector3 baseLocalScale;
    private bool isDead;
    private Vector2 knockbackVelocity;
    private float slowMultiplier = 1f;
    private float slowTimer;
    private Coroutine deathRoutine;

    public bool IsAlive => !isDead && gameObject.activeInHierarchy;
    public Transform DamageTransform => transform;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.freezeRotation = true;
        col = GetComponent<Collider2D>();
        lootBag = GetComponent<LootBag>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        hitFlash = GetComponent<HitFlash2D>() ?? gameObject.AddComponent<HitFlash2D>();

        baseMoveSpeed = moveSpeed > 0.1f ? moveSpeed : 2.4f;
        baseMaxHealth = maxHealth > 0.5f ? maxHealth : 5f;
        baseDamageCaused = damageCaused > 0 ? damageCaused : 1;
        baseScore = score > 0 ? score : 10;
        baseLocalScale = transform.localScale;
    }

    private void Start()
    {
        FindPlayer();
        if (health <= 0f) health = baseMaxHealth;
    }

    private void OnEnable()
    {
        if (!ActiveInstances.Contains(this)) ActiveInstances.Add(this);
        ResetEnemyState();
    }

    private void OnDisable()
    {
        ActiveInstances.Remove(this);
        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }
    }

    public void OnSpawnFromPool()
    {
        ResetEnemyState();
    }

    public void OnReturnToPool()
    {
        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }
        if (rb != null) rb.linearVelocity = Vector2.zero;
        knockbackVelocity = Vector2.zero;
        if (hitFlash != null) hitFlash.ResetVisuals();
    }

    private void ResetEnemyState()
    {
        isDead = false;
        moveSpeed = baseMoveSpeed;
        maxHealth = baseMaxHealth;
        health = maxHealth;
        damageCaused = baseDamageCaused;
        score = baseScore;
        knockbackVelocity = Vector2.zero;
        slowMultiplier = 1f;
        slowTimer = 0f;
        lastFlipTime = -10f;

        transform.localScale = baseLocalScale;
        transform.rotation = Quaternion.identity;
        facingLeft = true;

        if (col != null) col.enabled = true;
        if (rb != null)
        {
            rb.freezeRotation = true;
            rb.linearVelocity = Vector2.zero;
        }
        if (hitFlash != null)
        {
            hitFlash.ResetVisuals();
            hitFlash.SetBaseColor(Color.white);
        }
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.ResetTrigger("Hurt");
            animator.ResetTrigger("Death");
            animator.Rebind();
            animator.Update(0f);
        }

        FindPlayer();
    }

    public void ApplyWaveScaling(int wave)
    {
        int w = Mathf.Max(1, wave);
        float delta = w - 1;
        // Progressive wave scaling: enemies grow tougher & deadlier smoothly without unfair early spikes
        float hpScale = 1f + delta * 0.28f + delta * delta * 0.02f;
        float dmgScale = 1f + delta * 0.10f;
        float speedScale = Mathf.Min(1.75f, 1f + delta * 0.045f);

        maxHealth = baseMaxHealth * hpScale;
        health = maxHealth;
        damageCaused = Mathf.Max(1, Mathf.RoundToInt(baseDamageCaused * dmgScale));
        moveSpeed = baseMoveSpeed * speedScale;
        score = Mathf.RoundToInt(baseScore * (1f + delta * 0.25f));
    }

    public void ApplySlow(float multiplier, float duration)
    {
        slowMultiplier = Mathf.Min(slowMultiplier, Mathf.Clamp(multiplier, 0.25f, 1f));
        slowTimer = Mathf.Max(slowTimer, duration);
        if (hitFlash != null)
        {
            hitFlash.SetBaseColor(new Color(0.65f, 0.9f, 1f, 1f));
        }
    }

    private void FindPlayer()
    {
        if (target != null) return;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) target = playerObj.transform;
    }

    private void Update()
    {
        if (isDead) return;
        if (target == null)
        {
            FindPlayer();
            return;
        }

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
            {
                slowMultiplier = 1f;
                if (hitFlash != null) hitFlash.SetBaseColor(Color.white);
            }
        }

        Vector2 delta = target.position - transform.position;
        moveDirection = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.zero;
        FlipSprite(delta.x);
    }

    private void FixedUpdate()
    {
        if (isDead || rb == null) return;

        knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, Time.fixedDeltaTime * 12f);
        if (target != null)
        {
            rb.linearVelocity = moveDirection * (moveSpeed * slowMultiplier) + knockbackVelocity;
        }
        else
        {
            rb.linearVelocity = knockbackVelocity;
        }
    }

    private void FlipSprite(float horizontalDelta)
    {
        // Anti-jitter deadzone & cooldown when overlapping player center
        if (Mathf.Abs(horizontalDelta) < 0.3f) return;
        if (Time.time - lastFlipTime < 0.18f) return;

        if (horizontalDelta > 0f && facingLeft) Flip();
        else if (horizontalDelta < 0f && !facingLeft) Flip();
    }

    private void Flip()
    {
        lastFlipTime = Time.time;
        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
        facingLeft = !facingLeft;
    }

    public void TakeDamage(float damage)
    {
        TakeDamage(damage, Vector2.zero, false);
    }

    public void TakeDamage(float damage, Vector2 knockback, bool isCrit = false)
    {
        if (isDead) return;

        health -= damage;

        if (hitFlash != null) hitFlash.FlashWhite(0.08f);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnDamageNumber(transform.position, damage, isCrit);
            GameFeelManager.Instance.SpawnHitBurst(transform.position, isCrit);
        }

        // Check death BEFORE triggering Hurt so animator never gets stuck in Hurt state
        if (health <= 0f)
        {
            Die();
            return;
        }

        knockbackVelocity = Vector2.ClampMagnitude(knockbackVelocity + knockback, 6f);
        if (animator != null) animator.SetTrigger("Hurt");
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        knockbackVelocity = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        moveSpeed = 0f;
        if (col != null) col.enabled = false;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.ResetTrigger("Hurt");
            animator.SetTrigger("Death");
        }

        if (GamaManager.Instance != null)
        {
            GamaManager.Instance.RegisterKill(score);
        }
        else if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(score);
        }

        if (GameFeelManager.Instance != null)
        {
            Color deathTint = spriteRenderer != null ? spriteRenderer.color : GameFeelManager.PaletteCrimson;
            if (deathTint == Color.white) deathTint = new Color(0.95f, 0.35f, 0.35f, 1f);
            GameFeelManager.Instance.SpawnDeathBurst(transform.position, deathTint, false);
        }

        if (lootBag != null)
        {
            lootBag.InstantiateLoot(transform.position);
        }

        deathRoutine = StartCoroutine(DespawnAfterDeathAnimation());
    }

    private IEnumerator DespawnAfterDeathAnimation()
    {
        yield return new WaitForSeconds(0.35f);
        deathRoutine = null;

        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
