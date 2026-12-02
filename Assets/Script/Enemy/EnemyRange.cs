using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyRange : MonoBehaviour, IDamageable, IPoolable
{
    public static readonly List<EnemyRange> ActiveInstances = new List<EnemyRange>();

    public float moveSpeed = 2.2f;
    public float health, maxHealth = 4f;
    public int damageCaused = 2;
    public int score = 15;
    public float shootingRange = 6f;
    public GameObject bullet;
    public GameObject bulletParent;
    public float fireRate = 1.8f;

    private Transform target;
    private Vector2 moveDirection;
    private Rigidbody2D rb;
    private Collider2D col;
    private Animator animator;
    private HitFlash2D hitFlash;
    private LootBag lootBag;

    private bool facingLeft = true;
    private float lastFlipTime = -10f;
    private float nextFireTime;
    private float baseMoveSpeed;
    private float baseMaxHealth;
    private int baseDamageCaused;
    private int baseScore;
    private float baseFireRate;
    private Vector3 baseLocalScale;
    private bool isDead;
    private bool inShootingRange;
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
        hitFlash = GetComponent<HitFlash2D>() ?? gameObject.AddComponent<HitFlash2D>();

        baseMoveSpeed = moveSpeed > 0.1f ? moveSpeed : 2.2f;
        baseMaxHealth = maxHealth > 0.5f ? maxHealth : 4f;
        baseDamageCaused = damageCaused > 0 ? damageCaused : 1;
        baseScore = score > 0 ? score : 15;
        baseFireRate = fireRate > 0.2f ? fireRate : 1.8f;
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
        inShootingRange = false;
        moveSpeed = baseMoveSpeed;
        maxHealth = baseMaxHealth;
        health = maxHealth;
        damageCaused = baseDamageCaused;
        score = baseScore;
        fireRate = baseFireRate;
        knockbackVelocity = Vector2.zero;
        slowMultiplier = 1f;
        slowTimer = 0f;
        lastFlipTime = -10f;
        nextFireTime = Time.time + Random.Range(0.55f, Mathf.Max(0.8f, fireRate));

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
        // Enemy attributes step up once every 10 waves (Wave 1-9 = Tier 0, Wave 10-19 = Tier 1, Wave 20-29 = Tier 2...)
        int tier = Mathf.Max(0, wave / 10);
        float hpScale = 1f + tier * 0.70f + tier * tier * 0.12f;
        float dmgScale = 1f + tier * 0.50f;
        float speedScale = Mathf.Min(1.65f, 1f + tier * 0.12f);

        maxHealth = baseMaxHealth * hpScale;
        health = maxHealth;
        damageCaused = Mathf.Max(1, Mathf.RoundToInt(baseDamageCaused * dmgScale));
        moveSpeed = baseMoveSpeed * speedScale;
        fireRate = Mathf.Max(0.55f, baseFireRate / (1f + tier * 0.22f));
        score = Mathf.RoundToInt(baseScore * (1f + tier * 0.60f));
    }

    public void ApplySlow(float multiplier, float duration)
    {
        slowMultiplier = Mathf.Min(slowMultiplier, Mathf.Clamp(multiplier, 0.25f, 1f));
        slowTimer = Mathf.Max(slowTimer, duration);
        if (hitFlash != null) hitFlash.SetBaseColor(new Color(0.65f, 0.9f, 1f, 1f));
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
        float dist = delta.magnitude;
        moveDirection = dist > 0.01f ? delta / dist : Vector2.right;
        inShootingRange = dist <= shootingRange;

        if (inShootingRange)
        {
            TryShoot();
        }

        FlipSprite(delta.x);
    }

    private void FixedUpdate()
    {
        if (isDead || rb == null) return;

        knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, Time.fixedDeltaTime * 12f);
        if (target != null && !inShootingRange)
        {
            rb.linearVelocity = moveDirection * (moveSpeed * slowMultiplier) + knockbackVelocity;
        }
        else
        {
            rb.linearVelocity = knockbackVelocity;
        }
    }

    private void TryShoot()
    {
        if (Time.time < nextFireTime || bullet == null || target == null) return;

        Vector3 spawnPos = bulletParent != null ? bulletParent.transform.position : transform.position;
        Vector2 aimDir = ((Vector2)(target.position - spawnPos)).normalized;
        if (aimDir.sqrMagnitude < 0.001f) aimDir = Vector2.right;

        GameObject proj = PoolManager.EnsureInstance().Spawn(bullet, spawnPos, Quaternion.identity);
        if (proj != null)
        {
            if (proj.TryGetComponent<EnemyBullet>(out var eb))
            {
                eb.LaunchInDirection(aimDir);
            }
            else if (proj.TryGetComponent<EnemyBulletGolem>(out var ebg))
            {
                ebg.SetMoveDirection(aimDir);
            }
            else if (proj.TryGetComponent<BulletBasicFireworm>(out var fw))
            {
                fw.LaunchInDirection(aimDir);
            }
        }

        nextFireTime = Time.time + Mathf.Max(0.75f, fireRate);
    }

    private void FlipSprite(float horizontalDelta)
    {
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

        // Check death BEFORE triggering Hurt so DemonEye/Slime never lock in Hurt state!
        if (health <= 0f)
        {
            Die();
            return;
        }

        knockbackVelocity = Vector2.ClampMagnitude(knockbackVelocity + knockback, 5.5f);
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
            GameFeelManager.Instance.SpawnDeathBurst(transform.position, GameFeelManager.PaletteVoidViolet, false);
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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, shootingRange);
    }
}
