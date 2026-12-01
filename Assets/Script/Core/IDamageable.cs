using UnityEngine;

public interface IDamageable
{
    bool IsAlive { get; }
    Transform DamageTransform { get; }
    void TakeDamage(float damage, Vector2 knockback = default, bool isCrit = false);
}
