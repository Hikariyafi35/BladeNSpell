using System.Collections.Generic;
using UnityEngine;

public class ProjectilePlayer : MonoBehaviour, IPoolable
{
    public float damage = 2.5f;
    public float bulletSpeed = 13f;
    [SerializeField] private float maxLifetime = 2.2f;
    [SerializeField] private float knockbackForce = 2.5f;

    private Rigidbody2D rb;
    private Collider2D bulletCol;
    private float lifeTimer;
    private int remainingPierce = 1;
    private Character ownerCharacter;
    private Vector2 moveDir = Vector2.right;
    private readonly HashSet<int> hitIds = new HashSet<int>();
    private bool ignoredPlayerCollision;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bulletCol = GetComponent<Collider2D>();
    }

    private void Start()
    {
        EnsureIgnorePlayer();
        if (rb != null && rb.linearVelocity.sqrMagnitude < 0.01f)
        {
            moveDir = transform.right;
            rb.linearVelocity = moveDir * bulletSpeed;
        }
    }

    public void OnSpawnFromPool()
    {
        lifeTimer = maxLifetime;
        remainingPierce = 1;
        hitIds.Clear();
        EnsureIgnorePlayer();
    }

    public void OnReturnToPool()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
        hitIds.Clear();
    }

    public void Launch(Vector2 direction, float speed, float baseDamage, int pierce, Character owner)
    {
        moveDir = direction.normalized;
        bulletSpeed = speed;
        damage = baseDamage;
        remainingPierce = Mathf.Max(1, pierce);
        ownerCharacter = owner;
        lifeTimer = maxLifetime;
        hitIds.Clear();

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = moveDir * bulletSpeed;
        }
        EnsureIgnorePlayer();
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

        IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
        if (target == null || !target.IsAlive)
        {
            if (col.CompareTag("wall"))
            {
                DespawnSelf();
            }
            return;
        }

        int id = target.DamageTransform.gameObject.GetInstanceID();
        if (!hitIds.Add(id)) return;

        bool isCrit = false;
        float finalDmg = ownerCharacter != null ? ownerCharacter.RollDamage(damage, out isCrit) : damage;
        target.TakeDamage(finalDmg, moveDir * knockbackForce, isCrit);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnBurst(transform.position, GameFeelManager.PaletteArcaneCyan, 6, 1.5f, 3.5f, 0.14f, 0.25f);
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
