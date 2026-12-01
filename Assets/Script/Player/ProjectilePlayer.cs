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
    private SpriteFrameVFX frameAnimator;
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
        EnsureIgnorePlayer();
    }

    public void OnReturnToPool()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (frameAnimator != null) frameAnimator.Stop();
        if (nativeAnimator != null) nativeAnimator.enabled = true;
        transform.localScale = baseLocalScale;
        hitIds.Clear();
    }

    public void Launch(Vector2 direction, float speed, float baseDamage, int pierce, Character owner, int arrowLevel = 1)
    {
        moveDir = direction.normalized;
        bulletSpeed = speed;
        damage = baseDamage;
        remainingPierce = Mathf.Max(1, pierce);
        ownerCharacter = owner;
        lifeTimer = maxLifetime;
        hitIds.Clear();

        ApplyArrowLevelVisual(arrowLevel);

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = moveDir * bulletSpeed;
        }
        EnsureIgnorePlayer();
    }

    private void ApplyArrowLevelVisual(int arrowLevel)
    {
        // Tier 1 (Lv 1): Original Blue Magic Arrow
        // Tier 2 (Lv 2-3): Blazing Flame Arrow (Magic Arrow/1)
        // Tier 3 (Lv 4-5): Void Phantom Arrow (Magic Arrow/3)
        currentArrowTier = arrowLevel >= 4 ? 3 : (arrowLevel >= 2 ? 2 : 1);

        Sprite[] evolvedFrames = null;
        if (SpellVisualLibrary.Instance != null)
        {
            if (currentArrowTier == 3 && SpellVisualLibrary.Instance.arrowTier3VoidFrames != null && SpellVisualLibrary.Instance.arrowTier3VoidFrames.Length > 0)
            {
                evolvedFrames = SpellVisualLibrary.Instance.arrowTier3VoidFrames;
            }
            else if (currentArrowTier == 2 && SpellVisualLibrary.Instance.arrowTier2FireFrames != null && SpellVisualLibrary.Instance.arrowTier2FireFrames.Length > 0)
            {
                evolvedFrames = SpellVisualLibrary.Instance.arrowTier2FireFrames;
            }
        }

        if (evolvedFrames != null)
        {
            if (nativeAnimator != null) nativeAnimator.enabled = false;
            if (frameAnimator == null) frameAnimator = gameObject.AddComponent<SpriteFrameVFX>();

            string layer = sr != null ? sr.sortingLayerName : "Player";
            int order = sr != null ? sr.sortingOrder : 25;
            frameAnimator.Play(evolvedFrames, 28f, loopAnimation: true, destroyWhenDone: false, sortingLayer: layer, sortingOrder: order);
            transform.localScale = baseLocalScale * (currentArrowTier == 3 ? 1.55f : 1.35f);
        }
        else
        {
            if (frameAnimator != null) frameAnimator.Stop();
            if (nativeAnimator != null)
            {
                nativeAnimator.enabled = true;
                nativeAnimator.Rebind();
                nativeAnimator.Update(0f);
            }
            if (sr != null)
            {
                // Subtle tint fallback if SpriteVisualLibrary wasn't wired yet
                sr.color = currentArrowTier == 3
                    ? new Color(0.9f, 0.35f, 1f, 1f)
                    : (currentArrowTier == 2 ? new Color(1f, 0.65f, 0.25f, 1f) : Color.white);
            }
            transform.localScale = baseLocalScale * (1f + (currentArrowTier - 1) * 0.18f);
        }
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
                : (currentArrowTier == 2 ? new Color(1f, 0.52f, 0.14f, 1f) : GameFeelManager.PaletteArcaneCyan);
            GameFeelManager.Instance.SpawnBurst(transform.position, burstCol, 7, 1.5f, 3.8f, 0.15f, 0.26f);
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
