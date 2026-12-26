using System.Collections.Generic;
using UnityEngine;

public class WeaponMelee : MonoBehaviour
{
    public float damage = 3f;
    public float knockbackForce = 4.5f;

    private readonly HashSet<int> hitIdsThisSwing = new HashSet<int>();
    private Character ownerCharacter;
    private Collider2D meleeCollider;
    private int currentSkillLevel = 1;

    private void Awake()
    {
        ownerCharacter = GetComponentInParent<Character>();
        meleeCollider = GetComponent<Collider2D>();
    }

    public void BeginSwing(int bladeLevel)
    {
        currentSkillLevel = Mathf.Max(1, bladeLevel);
        hitIdsThisSwing.Clear();
        CheckOverlappingChests();
    }

    private void OnEnable()
    {
        hitIdsThisSwing.Clear();
        CheckOverlappingChests();
    }

    private void Update()
    {
        CheckOverlappingChests();
    }

    private void CheckOverlappingChests()
    {
        if (!gameObject.activeInHierarchy) return;
        var activeChests = TreasureChest.ActiveChests;
        if (activeChests == null || activeChests.Count == 0) return;
        if (meleeCollider == null) meleeCollider = GetComponent<Collider2D>();
        if (meleeCollider == null || !meleeCollider.enabled) return;

        Bounds swingBounds = meleeCollider.bounds;
        if (swingBounds.size.sqrMagnitude <= 0.0001f) return;

        // Iterate backward in case opening removes the chest from ActiveChests
        for (int i = activeChests.Count - 1; i >= 0; i--)
        {
            TreasureChest chest = activeChests[i];
            if (chest == null || !chest.IsAlive) continue;

            Collider2D chestCol = chest.GetComponent<Collider2D>();
            bool hit = chestCol != null && chestCol.enabled
                ? swingBounds.Intersects(chestCol.bounds)
                : ((Vector2)chest.transform.position - (Vector2)swingBounds.center).sqrMagnitude <= (swingBounds.extents.x + 0.65f) * (swingBounds.extents.x + 0.65f);

            if (hit)
            {
                TryHitChest(chest);
            }
        }
    }

    private void TryHitChest(TreasureChest chest)
    {
        if (chest == null || !chest.IsAlive) return;
        if (hitIdsThisSwing.Add(chest.gameObject.GetInstanceID()))
        {
            float slashDmg = damage + (currentSkillLevel - 1) * 1.6f;
            chest.HitByPlayerSlash(slashDmg);
            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.Shake(0.10f, 0.09f);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandleTrigger(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandleTrigger(collision);
    }

    private void HandleTrigger(Collider2D collision)
    {
        if (collision == null) return;

        // Treasure Chests ONLY crack open when hit by the player's Blade Slash!
        TreasureChest chest = collision.GetComponent<TreasureChest>();
        if (chest == null) chest = collision.GetComponentInParent<TreasureChest>();
        if (chest != null && chest.IsAlive)
        {
            TryHitChest(chest);
            return;
        }

        IDamageable target = collision.GetComponent<IDamageable>() ?? collision.GetComponentInParent<IDamageable>();
        if (target == null || !target.IsAlive) return;

        int id = target.DamageTransform.gameObject.GetInstanceID();
        if (!hitIdsThisSwing.Add(id)) return;

        float baseDmg = damage + (currentSkillLevel - 1) * 1.6f;
        bool isCrit = false;
        float finalDmg = ownerCharacter != null ? ownerCharacter.RollDamage(baseDmg, out isCrit) : baseDmg;

        Vector3 origin = ownerCharacter != null ? ownerCharacter.transform.position : transform.position;
        Vector2 knockDir = ((Vector2)target.DamageTransform.position - (Vector2)origin).normalized;

        target.TakeDamage(finalDmg, knockDir * knockbackForce, isCrit);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.Shake(isCrit ? 0.22f : 0.1f, 0.12f);
            if (isCrit)
            {
                GameFeelManager.Instance.TriggerHitStop(0.032f, 0.08f);
            }
        }
    }
}
