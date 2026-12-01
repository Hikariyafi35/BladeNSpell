using UnityEngine;

public class EnemyBulletGolem : MonoBehaviour, IPoolable
{
    public float bulletSpeed = 5.5f;
    public int bulletDamage = 2;
    [SerializeField] private float lifetime = 4.5f;

    private Vector2 moveDirection = Vector2.right;
    private float lifeTimer;

    private void OnEnable()
    {
        lifeTimer = lifetime;
    }

    public void OnSpawnFromPool()
    {
        lifeTimer = lifetime;
    }

    public void OnReturnToPool()
    {
        moveDirection = Vector2.zero;
    }

    public void SetMoveDirection(Vector2 direction)
    {
        moveDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        transform.position += (Vector3)(moveDirection * (bulletSpeed * Time.deltaTime));
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            DespawnSelf();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag("Player")) return;

        if (collision.TryGetComponent<Healthbar>(out var healthbar))
        {
            healthbar.TakeDamage(Mathf.Max(1, bulletDamage));
        }

        DespawnSelf();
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
