using System.Collections;
using UnityEngine;

public class BulletBasicFireworm : MonoBehaviour, IPoolable
{
    public float speed = 7f;
    public int bulletDamage = 2;
    [SerializeField] private float lifetime = 3f;

    private Rigidbody2D bulletRB;
    private SpriteRenderer bulletSprite;
    private Animator bulletAnimator;
    private Collider2D bulletCollider;
    private float lifeTimer;
    private bool exploded;
    private Coroutine explodeRoutine;

    private void Awake()
    {
        bulletRB = GetComponent<Rigidbody2D>();
        bulletSprite = GetComponent<SpriteRenderer>();
        bulletAnimator = GetComponent<Animator>();
        bulletCollider = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        OnSpawnFromPool();
    }

    public void OnSpawnFromPool()
    {
        exploded = false;
        lifeTimer = lifetime;
        if (bulletCollider != null) bulletCollider.enabled = true;
        if (bulletAnimator != null && bulletAnimator.runtimeAnimatorController != null)
        {
            bulletAnimator.Rebind();
            bulletAnimator.Update(0f);
        }

        GameObject target = GameObject.FindGameObjectWithTag("Player");
        if (target != null)
        {
            LaunchInDirection((target.transform.position - transform.position).normalized, speed);
        }
    }

    public void LaunchInDirection(Vector2 dir, float customSpeed = -1f)
    {
        float spd = customSpeed > 0f ? customSpeed : (speed > 0.1f ? speed : 7f);
        Vector2 normDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        float angle = Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (bulletRB != null)
        {
            bulletRB.angularVelocity = 0f;
            bulletRB.linearVelocity = normDir * spd;
        }
        if (bulletSprite != null)
        {
            bulletSprite.flipX = false;
            bulletSprite.flipY = normDir.x < 0f;
        }
    }

    public void OnReturnToPool()
    {
        if (explodeRoutine != null)
        {
            StopCoroutine(explodeRoutine);
            explodeRoutine = null;
        }
        if (bulletRB != null) bulletRB.linearVelocity = Vector2.zero;
    }

    private void Update()
    {
        if (exploded) return;
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            DespawnSelf();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (exploded || collision == null || !collision.CompareTag("Player")) return;

        exploded = true;
        if (collision.TryGetComponent<Healthbar>(out var healthbar))
        {
            healthbar.TakeDamage(Mathf.Max(1, bulletDamage));
        }

        if (bulletRB != null) bulletRB.linearVelocity = Vector2.zero;
        if (bulletCollider != null) bulletCollider.enabled = false;
        if (bulletAnimator != null) bulletAnimator.SetTrigger("Explode");

        explodeRoutine = StartCoroutine(DespawnAfterExplode());
    }

    private IEnumerator DespawnAfterExplode()
    {
        yield return new WaitForSeconds(0.35f);
        explodeRoutine = null;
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
