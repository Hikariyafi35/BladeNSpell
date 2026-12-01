using UnityEngine;

public class EnemyBullet : MonoBehaviour, IPoolable
{
    public float speed = 6.5f;
    public int bulletDamage = 2;
    [SerializeField] private float lifetime = 3f;

    private Rigidbody2D bulletRB;
    private float lifeTimer;

    private void Awake()
    {
        bulletRB = GetComponent<Rigidbody2D>();
    }

    public void OnSpawnFromPool()
    {
        lifeTimer = lifetime;

        GameObject target = GameObject.FindGameObjectWithTag("Player");
        if (target != null)
        {
            Vector2 moveDir = ((Vector2)(target.transform.position - transform.position)).normalized;
            if (moveDir.sqrMagnitude > 0.001f)
            {
                LaunchInDirection(moveDir);
            }
        }
    }

    public void LaunchInDirection(Vector2 dir, float customSpeed = -1f, int customDamage = -1)
    {
        lifeTimer = lifetime;
        if (customDamage > 0) bulletDamage = customDamage;
        float spd = customSpeed > 0f ? customSpeed : (speed > 0.1f ? speed : 6.5f);
        if (bulletRB == null) bulletRB = GetComponent<Rigidbody2D>();

        Vector2 normDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        float angle = Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (bulletRB != null)
        {
            bulletRB.angularVelocity = 0f;
            bulletRB.linearVelocity = normDir * spd;
        }
    }

    public void OnReturnToPool()
    {
        if (bulletRB != null) bulletRB.linearVelocity = Vector2.zero;
    }

    private void Update()
    {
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
