using System.Collections.Generic;
using UnityEngine;

public class CollectGems : MonoBehaviour, IPoolable
{
    public static readonly List<CollectGems> ActivePotions = new List<CollectGems>();
    public static readonly List<CollectGems> ActiveExpGems = new List<CollectGems>();

    public Loot gemLoot;

    [Header("Vampire Survivors Magnet Feel")]
    [SerializeField] private float magnetStartSpeed = 5f;
    [SerializeField] private float magnetAcceleration = 26f;
    [SerializeField] private float maxLifetime = 45f;

    private Transform playerTransform;
    private Character playerCharacter;
    private Healthbar playerHealthbar;
    private bool isMagnetized;
    private bool isGlobalVacuumed;
    private bool registeredAsPotion;
    private bool registeredAsExpGem;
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
            playerHealthbar = playerObj.GetComponent<Healthbar>();
        }
    }

    private void OnDisable()
    {
        UnregisterLists();
    }

    private void UnregisterLists()
    {
        if (registeredAsPotion)
        {
            ActivePotions.Remove(this);
            registeredAsPotion = false;
        }
        if (registeredAsExpGem)
        {
            ActiveExpGems.Remove(this);
            registeredAsExpGem = false;
        }
    }

    /// <summary>
    /// Triggered by picking up the Half-Black Magnet Potion:
    /// Vacuums EVERY dropped EXP gem across the entire arena straight into the player!
    /// </summary>
    public static int TriggerGlobalGemMagnet()
    {
        int pulled = 0;
        for (int i = ActiveExpGems.Count - 1; i >= 0; i--)
        {
            var gem = ActiveExpGems[i];
            if (gem == null || !gem.gameObject.activeInHierarchy) continue;
            gem.isMagnetized = true;
            gem.isGlobalVacuumed = true;
            gem.bounceTimer = 0f;
            gem.lifeTimer = Mathf.Max(gem.lifeTimer, 15f);
            gem.currentPullSpeed = Mathf.Max(gem.currentPullSpeed, 15f);
            pulled++;
        }
        return pulled;
    }

    public void OnSpawnFromPool()
    {
        isMagnetized = false;
        isGlobalVacuumed = false;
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
        isGlobalVacuumed = false;
        UnregisterLists();
        gemLoot = null;
    }

    private void Update()
    {
        if (gemLoot != null)
        {
            bool isSpecial = gemLoot.healthAmount > 0 || gemLoot.specialEffect != LootEffectType.None;
            if (!registeredAsPotion && isSpecial)
            {
                registeredAsPotion = true;
                if (!ActivePotions.Contains(this)) ActivePotions.Add(this);
            }
            if (!registeredAsExpGem && gemLoot.expAmount > 0)
            {
                registeredAsExpGem = true;
                if (!ActiveExpGems.Contains(this)) ActiveExpGems.Add(this);
            }
        }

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
            float accel = isGlobalVacuumed ? magnetAcceleration * 2.4f : magnetAcceleration;
            currentPullSpeed += accel * dt;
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

        Character character = playerCharacter != null ? playerCharacter : other.GetComponent<Character>();
        Healthbar healthbar = playerHealthbar != null ? playerHealthbar : other.GetComponent<Healthbar>();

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

            if (gemLoot.specialEffect == LootEffectType.ArcaneBomb)
            {
                Bomb.TriggerGlobalBombBlast(transform.position);
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.ShowBanner("ARCANE BOMB!", GameFeelManager.PaletteEmberGold, 1.1f);
                }
            }
            else if (gemLoot.specialEffect == LootEffectType.GemMagnet)
            {
                int count = TriggerGlobalGemMagnet();
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("drink potion", 1.12f, 1.24f, 0.9f);
                }
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.SpawnShockwaveRing(transform.position, GameFeelManager.PaletteVoidViolet, 0.4f, 12f, 0.45f);
                    GameFeelManager.Instance.SpawnShockwaveRing(transform.position, GameFeelManager.PaletteArcaneCyan, 0.3f, 8f, 0.38f);
                    GameFeelManager.Instance.SpawnBurst(transform.position, GameFeelManager.PaletteArcaneCyan, 22, 2.2f, 6.0f, 0.24f, 0.48f);
                    GameFeelManager.Instance.ShowBanner(count > 0 ? $"GEM MAGNET! ({count} GEMS)" : "GEM MAGNET!", GameFeelManager.PaletteArcaneCyan, 1.15f);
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
