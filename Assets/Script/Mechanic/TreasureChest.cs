using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Interactive Breakable Treasure Chest (using Assets/Sprite/Chests.png — 4 color tiers x 10 frames!).
/// Does NOT implement IDamageable so Arrows, Spells, and Bomb blasts NEVER open chests —
/// ONLY the player's Blade Slash (WeaponMelee -> HitByPlayerSlash) can crack open a Treasure Chest!
/// Plays the authentic 5-frame lid-opening animation and pops out a fair special pickup:
/// - Health Potion (heals player)
/// - Half-Black Magnet Potion (vacuums ALL dropped EXP gems on the map into the player!)
/// - Bomb Item (triggers screen-wide Arcane Nova Ulti Blast!)
/// </summary>
public class TreasureChest : MonoBehaviour
{
    public static readonly List<TreasureChest> ActiveChests = new List<TreasureChest>();

    [SerializeField] private float maxHealth = 5f;

    private float currentHealth;
    private bool isOpened;
    private int variantIndex; // 0 = Wood, 1 = Obsidian, 2 = Royal Red-Gold, 3 = Ice Arcane
    private Sprite[] idleFrames;
    private Sprite[] openFrames;

    private SpriteRenderer sr;
    private SpriteRenderer auraSr;
    private Collider2D chestCol;
    private HitFlash2D hitFlash;
    private Vector3 baseScale;
    private float animTimer;
    private float lifetimeTimer;
    private Coroutine bounceRoutine;

    public bool IsAlive => !isOpened && gameObject.activeInHierarchy;
    public Transform DamageTransform => transform;

    public void Initialize(int variant, Sprite[] allSheetFrames)
    {
        variantIndex = Mathf.Clamp(variant, 0, 3);
        currentHealth = maxHealth;
        isOpened = false;
        lifetimeTimer = 55f;

        // Each variant occupies 2 consecutive rows of 5 frames = 10 frames (first 5 = idle/wiggle, next 5 = lid opening!)
        if (allSheetFrames != null && allSheetFrames.Length >= (variantIndex + 1) * 10)
        {
            idleFrames = new Sprite[5];
            openFrames = new Sprite[5];
            System.Array.Copy(allSheetFrames, variantIndex * 10, idleFrames, 0, 5);
            System.Array.Copy(allSheetFrames, variantIndex * 10 + 5, openFrames, 0, 5);
        }

        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 5;
        if (idleFrames != null && idleFrames.Length > 0) sr.sprite = idleFrames[0];

        hitFlash = GetComponent<HitFlash2D>();
        if (hitFlash == null) hitFlash = gameObject.AddComponent<HitFlash2D>();

        // Subtle pulsing golden treasure aura beneath chest so players immediately spot it!
        var auraGo = new GameObject("ChestAura");
        auraGo.transform.SetParent(transform, false);
        auraGo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        auraGo.transform.localScale = Vector3.one * 1.45f;
        auraSr = auraGo.AddComponent<SpriteRenderer>();
        auraSr.sprite = GameFeelManager.EnsureInstance().GetSoftCircleSprite();
        auraSr.color = GetVariantAuraColor(variantIndex);
        auraSr.sortingLayerName = "Player";
        auraSr.sortingOrder = 4;

        chestCol = GetComponent<Collider2D>();
        if (chestCol == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.30f, 1.00f);
            box.isTrigger = true;
            chestCol = box;
        }

        // Keep on Default layer with trigger collider: player walks smoothly past it,
        // arrows/spells ignore it, and ONLY WeaponMelee (Blade Slash) opens it!
        gameObject.layer = 0;
        gameObject.tag = "Untagged";

        baseScale = Vector3.one * 1.12f;
        transform.localScale = Vector3.zero;
        StartCoroutine(SpawnPopInCoroutine());
    }

    private Color GetVariantAuraColor(int variant)
    {
        return variant switch
        {
            1 => new Color(0.70f, 0.45f, 1.00f, 0.28f), // Obsidian Violet
            2 => new Color(1.00f, 0.72f, 0.20f, 0.34f), // Royal Gold
            3 => new Color(0.35f, 0.88f, 1.00f, 0.34f), // Arcane Cyan
            _ => new Color(1.00f, 0.84f, 0.38f, 0.28f)  // Classic Gold
        };
    }

    private void OnEnable()
    {
        if (!ActiveChests.Contains(this)) ActiveChests.Add(this);
    }

    private void OnDisable()
    {
        ActiveChests.Remove(this);
    }

    private void OnDestroy()
    {
        ActiveChests.Remove(this);
    }

    private IEnumerator SpawnPopInCoroutine()
    {
        yield return Ease.Tween(0.32f, t =>
        {
            transform.localScale = baseScale * t;
        }, Ease.OutBack, unscaled: false);
        transform.localScale = baseScale;
    }

    private void Update()
    {
        if (isOpened) return;

        float dt = Time.deltaTime;
        lifetimeTimer -= dt;
        if (lifetimeTimer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // Gentle idle wiggle animation & golden aura pulse
        animTimer += dt;
        if (idleFrames != null && idleFrames.Length > 0 && sr != null)
        {
            // Subtle idle glimmer every ~2.5s
            float cycle = animTimer % 2.4f;
            int frame = cycle < 0.5f ? Mathf.Clamp(Mathf.FloorToInt((cycle / 0.5f) * idleFrames.Length), 0, idleFrames.Length - 1) : 0;
            sr.sprite = idleFrames[frame];
        }

        if (auraSr != null)
        {
            float pulse = 1.30f + 0.22f * Mathf.Sin(animTimer * 3.8f);
            auraSr.transform.localScale = Vector3.one * pulse;
        }
    }

    /// <summary>
    /// Called exclusively by WeaponMelee when the player's Blade Slash swings through this Treasure Chest.
    /// </summary>
    public void HitByPlayerSlash(float damage)
    {
        if (isOpened) return;

        // Every blade slash chips the chest cleanly (~2 slashes to crack open, or 1 upgraded slash!)
        float effectiveDmg = Mathf.Max(2.6f, damage);
        currentHealth -= effectiveDmg;

        if (hitFlash != null) hitFlash.FlashWhite(0.08f);
        if (bounceRoutine != null) StopCoroutine(bounceRoutine);
        bounceRoutine = StartCoroutine(HitSquashCoroutine());

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnBurst(transform.position, GameFeelManager.PaletteEmberGold, 8, 1.4f, 3.8f, 0.16f, 0.30f);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 0.82f, 0.98f, 0.65f);
        }

        if (currentHealth <= 0f)
        {
            OpenChest();
        }
    }

    private IEnumerator HitSquashCoroutine()
    {
        Vector3 squash = new Vector3(baseScale.x * 1.24f, baseScale.y * 0.78f, baseScale.z);
        transform.localScale = squash;
        yield return Ease.Tween(0.18f, t =>
        {
            transform.localScale = Vector3.LerpUnclamped(squash, baseScale, t);
        }, Ease.OutBack, unscaled: false);
        transform.localScale = baseScale;
        bounceRoutine = null;
    }

    private void OpenChest()
    {
        if (isOpened) return;
        isOpened = true;
        ActiveChests.Remove(this);

        if (chestCol != null) chestCol.enabled = false;
        if (auraSr != null) auraSr.gameObject.SetActive(false);

        StartCoroutine(OpenAndDropRoutine());
    }

    private IEnumerator OpenAndDropRoutine()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("coin collect", 1.05f, 1.22f, 0.9f);
        }

        // Play authentic 5-frame chest lid-opening animation!
        if (openFrames != null && openFrames.Length > 0 && sr != null)
        {
            for (int i = 0; i < openFrames.Length; i++)
            {
                sr.sprite = openFrames[i];
                if (i == 1)
                {
                    SpawnChestReward();
                }
                yield return new WaitForSeconds(0.075f);
            }
        }
        else
        {
            SpawnChestReward();
        }

        yield return new WaitForSeconds(1.8f);

        // Smooth fade out after reward popped
        if (sr != null)
        {
            Color c = sr.color;
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                sr.color = new Color(c.r, c.g, c.b, 1f - Mathf.Clamp01(t / 0.35f));
                yield return null;
            }
        }

        Destroy(gameObject);
    }

    private void SpawnChestReward()
    {
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(transform.position, GameFeelManager.PaletteEmberGold, 0.25f, 2.8f, 0.32f);
            GameFeelManager.Instance.SpawnBurst(transform.position, GameFeelManager.PaletteEmberGold, 18, 1.8f, 5.0f, 0.22f, 0.44f);
            GameFeelManager.Instance.Shake(0.22f, 0.14f);
        }

        var lib = SpellVisualLibrary.EnsureInstance();
        if (lib == null) return;

        // Fair dynamic drop table:
        // Base weights: 40% Health Potion, 32% Half-Black Magnet Potion, 28% Arcane Bomb (Ulti)
        // Smart fairness tuning: if player HP < 50%, boost Health Potion to 55%; if >= 18 gems on floor, boost Magnet slightly!
        var chr = FindFirstObjectByType<Character>();
        bool lowHp = chr != null && chr.maxHealth > 0 && ((float)chr.currentHealth / chr.maxHealth) < 0.50f;
        bool manyGems = CollectGems.ActiveExpGems.Count >= 18;

        float wHeal = lowHp ? 55f : 40f;
        float wMagnet = manyGems ? 38f : (lowHp ? 23f : 32f);
        float wBomb = lowHp ? 22f : (manyGems ? 24f : 28f);

        float total = wHeal + wMagnet + wBomb;
        float roll = Random.Range(0f, total);

        Loot chosen;
        if (roll < wHeal && lib.healthPotionLoot != null)
        {
            chosen = lib.healthPotionLoot;
        }
        else if (roll < wHeal + wMagnet && lib.magnetPotionLoot != null)
        {
            chosen = lib.magnetPotionLoot;
        }
        else if (lib.bombPickupLoot != null)
        {
            chosen = lib.bombPickupLoot;
        }
        else
        {
            chosen = lib.healthPotionLoot ?? lib.magnetPotionLoot ?? lib.bombPickupLoot;
        }

        if (chosen != null)
        {
            LootBag.SpawnSpecialPickup(chosen, transform.position + new Vector3(0f, 0.25f, 0f));
        }
    }
}
