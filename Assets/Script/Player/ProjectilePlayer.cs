using System.Collections.Generic;
using UnityEngine;

public class ProjectilePlayer : MonoBehaviour, IPoolable
{
    public float damage = 2.5f;
    public float bulletSpeed = 13.5f;
    [SerializeField] private float maxLifetime = 2.2f;
    [SerializeField] private float knockbackForce = 2.5f;

    private Rigidbody2D rb;
    private Collider2D bulletCol;
    private Animator nativeAnimator;
    private SpriteRenderer sr;
    private Vector3 baseLocalScale;

    private float lifeTimer;
    private int remainingPierce = 1;
    private int currentArrowTier = 1;
    private Character ownerCharacter;
    private Vector2 moveDir = Vector2.right;
    private readonly HashSet<int> hitIds = new HashSet<int>();
    private bool ignoredPlayerCollision;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bulletCol = GetComponent<Collider2D>();
        nativeAnimator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        baseLocalScale = transform.localScale;
        if (baseLocalScale == Vector3.zero) baseLocalScale = Vector3.one;
    }

    private void Start()
    {
        EnsureIgnorePlayer();
        if (rb != null && rb.linearVelocity.sqrMagnitude < 0.01f)
        {
            moveDir = transform.right;
            ApplyDirectionRotation(moveDir);
            rb.linearVelocity = moveDir * bulletSpeed;
        }
    }

    public void OnSpawnFromPool()
    {
        lifeTimer = maxLifetime;
        remainingPierce = 1;
        currentArrowTier = 1;
        hitIds.Clear();
        transform.localScale = baseLocalScale;
        if (sr != null) sr.color = Color.white;
        EnsureIgnorePlayer();
    }

    public void OnReturnToPool()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
        transform.localScale = baseLocalScale;
        if (sr != null) sr.color = Color.white;
        hitIds.Clear();
    }

    public void Launch(Vector2 direction, float speed, float baseDamage, int pierce, Character owner, int arrowLevel = 1)
    {
        moveDir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        bulletSpeed = speed;
        damage = baseDamage;
        remainingPierce = Mathf.Max(1, pierce);
        ownerCharacter = owner;
        lifeTimer = maxLifetime;
        hitIds.Clear();

        ApplyDirectionRotation(moveDir);
        ApplyArrowLevelAnimation(arrowLevel);

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.angularVelocity = 0f;
            rb.linearVelocity = moveDir * bulletSpeed;
        }
        EnsureIgnorePlayer();
    }

    private void ApplyDirectionRotation(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void ApplyArrowLevelAnimation(int arrowLevel)
    {
        // Native Magic Arrow.controller states created by user:
        // Level 1 -> "lvl1" (default)
        // Level 2 -> "Idle"
        // Level 3+ -> "lvl3"
        currentArrowTier = arrowLevel >= 3 ? 3 : (arrowLevel == 2 ? 2 : 1);

        if (sr != null)
        {
            sr.color = Color.white;
            sr.flipX = false;
            sr.flipY = false;
        }

        if (nativeAnimator != null && nativeAnimator.runtimeAnimatorController != null)
        {
            nativeAnimator.enabled = true;
            string stateName = currentArrowTier switch
            {
                1 => "lvl1",
                2 => "Idle",
                _ => "lvl3"
            };
            nativeAnimator.Play(stateName, 0, 0f);
            nativeAnimator.Update(0f);
        }

        transform.localScale = baseLocalScale * (1f + (currentArrowTier - 1) * 0.14f);
    }

    private void EnsureIgnorePlayer()
    {
        if (ignoredPlayerCollision || bulletCol == null) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && player.TryGetComponent<Collider2D>(out var playerCol))
        {
            Physics2D.IgnoreCollision(bulletCol, playerCol, true);
            ignoredPlayerCollision = true;
        }
    }

    private void Update()
    {
        // Always keep arrow nose aligned with velocity vector
        if (rb != null && rb.linearVelocity.sqrMagnitude > 0.05f)
        {
            ApplyDirectionRotation(rb.linearVelocity);
        }

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            DespawnSelf();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void HandleHit(Collider2D col)
    {
        if (col == null || col.CompareTag("Player")) return;

        // Ignore child attack-sensor triggers on bosses/enemies (e.g. MeleeAttackArea, melee aim)
        // so arrows only register impact on the actual enemy/boss body collider!
        if (col.isTrigger && col.GetComponent<IDamageable>() == null)
        {
            if (col.CompareTag("wall")) DespawnSelf();
            return;
        }

        IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
        if (target == null || !target.IsAlive)
        {
            if (col.CompareTag("wall")) DespawnSelf();
            return;
        }

        int id = target.DamageTransform.gameObject.GetInstanceID();
        if (!hitIds.Add(id)) return;

        bool isCrit = false;
        float finalDmg = ownerCharacter != null ? ownerCharacter.RollDamage(damage, out isCrit) : damage;
        target.TakeDamage(finalDmg, moveDir * knockbackForce, isCrit);

        if (GameFeelManager.Instance != null)
        {
            Color burstCol = currentArrowTier == 3
                ? GameFeelManager.PaletteVoidViolet
                : (currentArrowTier == 2 ? GameFeelManager.PaletteArcaneCyan : new Color(1f, 0.52f, 0.14f, 1f));
            GameFeelManager.Instance.SpawnBurst(transform.position, burstCol, 7, 1.5f, 3.8f, 0.15f, 0.26f);
        }

        // Bosses (King Slime, Bringer of Death, Evil Creatures, Golem, etc.) have heavy bodies
        // that ALWAYS stop and destroy arrows on impact instead of letting arrows pass straight through!
        bool isBoss = target is IBoss || target.DamageTransform.GetComponent<BossBase>() != null;
        if (isBoss)
        {
            DespawnSelf();
            return;
        }

        remainingPierce--;
        if (remainingPierce <= 0)
        {
            DespawnSelf();
        }
    }

    private void DespawnSelf()
    {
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
