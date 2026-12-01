using System.Collections.Generic;
using UnityEngine;

public class WeaponMelee : MonoBehaviour
{
    public float damage = 3f;
    public float knockbackForce = 4.5f;

    private readonly HashSet<int> hitIdsThisSwing = new HashSet<int>();
    private Character ownerCharacter;
    private int currentSkillLevel = 1;

    private void Awake()
    {
        ownerCharacter = GetComponentInParent<Character>();
    }

    public void BeginSwing(int bladeLevel)
    {
        currentSkillLevel = Mathf.Max(1, bladeLevel);
        hitIdsThisSwing.Clear();
    }

    private void OnEnable()
    {
        hitIdsThisSwing.Clear();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null) return;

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
