using UnityEngine;

public class CollectGems : MonoBehaviour, IPoolable
{
    public Loot gemLoot;

    [Header("Vampire Survivors Magnet Feel")]
    [SerializeField] private float magnetStartSpeed = 5f;
    [SerializeField] private float magnetAcceleration = 26f;
    [SerializeField] private float maxLifetime = 45f;

    private Transform playerTransform;
    private Character playerCharacter;
    private bool isMagnetized;
    private float currentPullSpeed;
    private float lifeTimer;
    private float bobPhase;
    private Vector3 baseScale;
    private Vector2 spawnBounceVelocity;
    private float bounceTimer;

    private void Awake()
    {
        baseScale = transform.localScale;
        if (baseScale == Vector3.zero) baseScale = Vector3.one;
    }

    private void Start()
    {
        FindPlayer();
    }

    private void FindPlayer()
    {
        if (playerTransform != null) return;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerCharacter = playerObj.GetComponent<Character>();
        }
    }

    public void OnSpawnFromPool()
    {
        isMagnetized = false;
        currentPullSpeed = magnetStartSpeed;
        lifeTimer = maxLifetime;
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        transform.localScale = baseScale;

        // Juicy scatter pop when enemy drops loot
        spawnBounceVelocity = Random.insideUnitCircle.normalized * Random.Range(1.4f, 3.0f);
        bounceTimer = 0.2f;

        FindPlayer();
    }

    public void OnReturnToPool()
    {
        isMagnetized = false;
        gemLoot = null;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        lifeTimer -= dt;
        if (lifeTimer <= 0f)
        {
            DespawnSelf();
            return;
        }

        if (bounceTimer > 0f)
        {
            bounceTimer -= dt;
            transform.position += (Vector3)(spawnBounceVelocity * dt);
            spawnBounceVelocity = Vector2.Lerp(spawnBounceVelocity, Vector2.zero, dt * 8f);
            return;
        }

        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }

        float magnetRadius = playerCharacter != null ? playerCharacter.pickupRadius : 2.6f;
        Vector3 toPlayer = playerTransform.position - transform.position;
        float distSqr = toPlayer.sqrMagnitude;

        if (!isMagnetized && distSqr <= magnetRadius * magnetRadius)
        {
            isMagnetized = true;
            currentPullSpeed = magnetStartSpeed;
        }

        if (isMagnetized)
        {
            currentPullSpeed += magnetAcceleration * dt;
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, currentPullSpeed * dt);
        }
        else
        {
            // Subtle breathing scale pulse so gems feel alive on the grass
            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 4.5f + bobPhase);
            transform.localScale = baseScale * pulse;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Player")) return;

        Character character = other.GetComponent<Character>();
        Healthbar healthbar = other.GetComponent<Healthbar>();

        if (character != null && gemLoot != null)
        {
            if (gemLoot.expAmount > 0)
            {
                int xpGain = Mathf.Max(12, gemLoot.expAmount * 2);
                character.AddExperience(xpGain);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("coin collect", 0.95f, 1.18f, 0.7f);
                }
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.SpawnPickupBurst(transform.position, GameFeelManager.PaletteEmberGold);
                    GameFeelManager.Instance.SpawnXpText(transform.position, xpGain);
                }
            }

            if (gemLoot.healthAmount > 0 && healthbar != null)
            {
                healthbar.AddHealth(gemLoot.healthAmount);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("drink potion", 0.96f, 1.06f, 0.85f);
                }
            }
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
