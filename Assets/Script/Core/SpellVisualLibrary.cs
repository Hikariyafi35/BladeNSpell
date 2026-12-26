using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Central sprite library for all new spell VFX, Magic Arrow tier evolutions,
/// medieval Level-Up card frame, and hand-picked 64x64 upgrade icons.
/// Auto-populates from AssetDatabase in the Unity Editor if scene fields haven't been saved yet,
/// and persists all references cleanly when BladeNSpell -> Apply Polish Scene & Prefab Wiring is run.
/// </summary>
public class SpellVisualLibrary : MonoBehaviour
{
    public static SpellVisualLibrary Instance { get; private set; }

    public static readonly int[] CuratedIconIndices =
    {
        727,  // 0: BladeMastery (Golden glowing sword)
        1017, // 1: MagicArrowVolley (Blue energy arrow)
        1024, // 2: ThunderCall (Lightning bolt)
        1023, // 3: OrbitingObelisks (Arcane rune crystal)
        997,  // 4: InfernoNova (Blazing fire pillar)
        1107, // 5: RockEruption (Cracked earth stone)
        769,  // 6: AstralMeteor (Purple diagonal comet)
        825,  // 7: VoidCrescent (Purple crescent slash)
        1013, // 8: IceShatter (Blue ice crystals)
        985,  // 9: HolySmite (Golden holy starburst)
        780,  // 10: VenomSplash (Green acid burst)
        729,  // 11: MightTome (Fiery crimson sword)
        1028, // 12: HasteTome (Speed lightning)
        657,  // 13: SwiftBoots (Adventurer boots)
        658,  // 14: VitalityHeart (Red heart)
        926,  // 15: ArcaneMagnet (Glowing blue gem)
        664   // 16: AegisWard (Shining steel shield)
    };

    [Header("Magic Arrow Evolution Frames")]
    public Sprite[] arrowTier2FireFrames;
    public Sprite[] arrowTier3VoidFrames;

    [Header("Spell Effect Sprite Sheets (Assets/Sprite/Effect/Projectile)")]
    public Sprite[] astralMeteorFrames;
    public Sprite[] voidCrescentFrames;
    public Sprite[] iceShatterFrames;
    public Sprite[] fireballFrames;
    public Sprite[] holySmiteFrames;
    public Sprite[] healAuraFrames;
    public Sprite[] acidSplashFrames;
    public Sprite[] acidStreamFrames;
    public Sprite[] acidEndingFrames;
    public Sprite[] bodVoidHandFrames;

    [Header("Boss Skill Sprite Sheets")]
    public Sprite[] goblinCoinBagFlyFrames;
    public Sprite[] goblinCoinBagBurstFrames;

    [Header("Chest & Special Pickup Items")]
    public Sprite[] chestSheetFrames;     // Assets/Sprite/Chests.png (4 variants x 10 frames = 40)
    public GameObject droppedLootPrefab;  // Prefab used by LootBag / TreasureChest to spawn pickups
    public Loot healthPotionLoot;         // HP potion.asset
    public Loot bombPickupLoot;           // BombPickup.asset (Ulti Bomb item!)
    public Loot magnetPotionLoot;         // MagnetPotion.asset (Half-Black Gem Magnet Potion!)

    [Header("Level-Up Card UI Assets")]
    public Sprite medievalCardFrame;
    public Sprite[] skillIcons;

    public static SpellVisualLibrary EnsureInstance()
    {
        if (Instance != null) return Instance;

        var existing = FindFirstObjectByType<SpellVisualLibrary>();
        if (existing != null)
        {
            Instance = existing;
            Instance.EnsurePopulatedInEditor();
            return Instance;
        }

        var go = new GameObject("SpellVisualLibrary");
        Instance = go.AddComponent<SpellVisualLibrary>();
        Instance.EnsurePopulatedInEditor();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsurePopulatedInEditor();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void EnsurePopulatedInEditor()
    {
        PopulateInEditor(forceRefresh: false);
    }

    public void ForceRepopulateInEditor()
    {
        PopulateInEditor(forceRefresh: true);
    }

    private void PopulateInEditor(bool forceRefresh)
    {
#if UNITY_EDITOR
        if (forceRefresh || arrowTier2FireFrames == null || arrowTier2FireFrames.Length == 0)
            arrowTier2FireFrames = LoadSpritesFromFolder("Assets/Sprite/Effect/Projectile/Magic Arrow/1");
        if (forceRefresh || arrowTier3VoidFrames == null || arrowTier3VoidFrames.Length == 0)
            arrowTier3VoidFrames = LoadSpritesFromFolder("Assets/Sprite/Effect/Projectile/Magic Arrow/3");

        if (forceRefresh || astralMeteorFrames == null || astralMeteorFrames.Length == 0)
            astralMeteorFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/sprite-sheet.png");
        if (forceRefresh || voidCrescentFrames == null || voidCrescentFrames.Length == 0)
            voidCrescentFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/sprite-sheet 1.png");
        if (forceRefresh || iceShatterFrames == null || iceShatterFrames.Length == 0)
            iceShatterFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Wizard-Attack01_Effect.png");
        if (forceRefresh || fireballFrames == null || fireballFrames.Length == 0)
            fireballFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Wizard-Attack02_Effect.png");
        if (forceRefresh || holySmiteFrames == null || holySmiteFrames.Length == 0)
            holySmiteFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Priest-Attack_effect.png");
        if (forceRefresh || healAuraFrames == null || healAuraFrames.Length == 0)
            healAuraFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Priest-Heal_Effect.png");
        if (forceRefresh || acidSplashFrames == null || acidSplashFrames.Length == 0)
            acidSplashFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Acid VFX 01.png");
        if (forceRefresh || acidStreamFrames == null || acidStreamFrames.Length == 0)
            acidStreamFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Acid VFX 02Repeatable.png");
        if (forceRefresh || acidEndingFrames == null || acidEndingFrames.Length == 0)
            acidEndingFrames = LoadSpritesFromSheet("Assets/Sprite/Effect/Projectile/Acid VFX 02Ending.png");

        if (forceRefresh || goblinCoinBagFlyFrames == null || goblinCoinBagFlyFrames.Length == 0 || goblinCoinBagBurstFrames == null || goblinCoinBagBurstFrames.Length == 0)
        {
            Sprite[] bags = LoadSpritesFromSheet("Assets/Sprite/Enemy/Boss/Goblin King/Coin Bag Sprite Sheet.png");
            if (bags.Length >= 6)
            {
                goblinCoinBagFlyFrames = new Sprite[3];
                goblinCoinBagBurstFrames = new Sprite[3];
                Array.Copy(bags, 0, goblinCoinBagFlyFrames, 0, 3);
                Array.Copy(bags, 3, goblinCoinBagBurstFrames, 0, 3);
            }
        }

        if (forceRefresh || bodVoidHandFrames == null || bodVoidHandFrames.Length == 0)
        {
            Sprite[] bod = LoadSpritesFromSheet("Assets/Sprite/Enemy/Boss/Bringer Of Death/Bringer-of-Death-SpritSheet.png");
            if (bod.Length >= 64)
            {
                bodVoidHandFrames = new Sprite[16];
                Array.Copy(bod, 48, bodVoidHandFrames, 0, 16);
            }
        }

        if (forceRefresh || medievalCardFrame == null)
        {
            var theme = MedievalUITheme.Load();
            if (theme != null && theme.hangingCardFrame != null)
            {
                medievalCardFrame = theme.hangingCardFrame;
            }
            else
            {
                Sprite[] uiSprites = LoadSpritesFromSheet("Assets/Sprite/UI/Mediavel.png");
                medievalCardFrame = uiSprites.FirstOrDefault(s => s.name == "Mediavel_248");
            }
        }

        if (forceRefresh || chestSheetFrames == null || chestSheetFrames.Length < 40)
        {
            chestSheetFrames = LoadSpritesFromSheet("Assets/Sprite/Chests.png");
        }
        if (forceRefresh || healthPotionLoot == null)
        {
            healthPotionLoot = AssetDatabase.LoadAssetAtPath<Loot>("Assets/Prefabs/loot/HP potion.asset");
        }
        if (forceRefresh || bombPickupLoot == null)
        {
            bombPickupLoot = AssetDatabase.LoadAssetAtPath<Loot>("Assets/Prefabs/loot/BombPickup.asset");
        }
        if (forceRefresh || magnetPotionLoot == null)
        {
            magnetPotionLoot = AssetDatabase.LoadAssetAtPath<Loot>("Assets/Prefabs/loot/MagnetPotion.asset");
        }
        if (forceRefresh || droppedLootPrefab == null)
        {
            var lootGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            foreach (var lg in lootGuids)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(lg));
                if (p != null && p.GetComponent<CollectGems>() != null)
                {
                    droppedLootPrefab = p;
                    break;
                }
            }
        }

        if (forceRefresh || skillIcons == null || skillIcons.Length < CuratedIconIndices.Length)
        {
            skillIcons = LoadCuratedIconsFromSheet("Assets/Sprite/icon/64x64.png");
        }
#endif
    }

#if UNITY_EDITOR
    public static Sprite[] LoadCuratedIconsFromSheet(string sheetPath)
    {
        UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        if (objs == null || objs.Length == 0) return Array.Empty<Sprite>();

        var byName = new Dictionary<string, Sprite>();
        foreach (var s in objs.OfType<Sprite>())
        {
            byName[s.name] = s;
        }

        Sprite[] result = new Sprite[CuratedIconIndices.Length];
        for (int i = 0; i < CuratedIconIndices.Length; i++)
        {
            string key = $"64x64_{CuratedIconIndices[i]}";
            if (byName.TryGetValue(key, out var found))
            {
                result[i] = found;
            }
        }
        return result;
    }

    private static Sprite[] LoadSpritesFromSheet(string assetPath)
    {
        UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (objs == null) return Array.Empty<Sprite>();
        return objs.OfType<Sprite>().OrderBy(s => ExtractTrailingNumber(s.name)).ToArray();
    }

    private static Sprite[] LoadSpritesFromFolder(string folderPath)
    {
        if (!AssetDatabase.IsValidFolder(folderPath)) return Array.Empty<Sprite>();
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
        var list = new List<Sprite>();
        foreach (string g in guids)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g));
            if (s != null) list.Add(s);
        }
        return list.OrderBy(s => ExtractTrailingNumber(s.name)).ToArray();
    }

    private static int ExtractTrailingNumber(string name)
    {
        var m = Regex.Match(name, @"(\d+)$");
        return m.Success && int.TryParse(m.Groups[1].Value, out int n) ? n : 0;
    }
#endif

    public Sprite GetIconForUpgrade(RoguelikeUpgradeId id)
    {
        EnsurePopulatedInEditor();
        if (skillIcons == null || skillIcons.Length == 0) return null;
        int idx = (int)id;
        if (idx >= 0 && idx < skillIcons.Length && skillIcons[idx] != null)
        {
            return skillIcons[idx];
        }
        return skillIcons[idx % skillIcons.Length];
    }

    public void PlayHealEffectOn(Transform target, float scale = 2.0f)
    {
        EnsurePopulatedInEditor();
        if (target == null || healAuraFrames == null || healAuraFrames.Length == 0) return;
        var vfx = SpriteFrameVFX.SpawnOneShot(healAuraFrames, target.position, scale, 16f, 0f, Color.white, "Player", 42);
        if (vfx != null)
        {
            vfx.transform.SetParent(target, true);
        }
    }
}
