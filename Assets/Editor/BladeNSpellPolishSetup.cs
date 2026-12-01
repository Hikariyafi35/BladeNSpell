#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BladeNSpellPolishSetup
{
    private const string InGameScenePath = "Assets/Scenes/InGame.unity";
    private const string ElderSlimePrefabPath = "Assets/Prefabs/Enemy/Elder Slime.prefab";
    private const string BringerOfDeathPrefabPath = "Assets/Prefabs/Bringer Of Death.prefab";
    private const string EvilBluePrefabPath = "Assets/Prefabs/Enemy/Evil Creature Blue.prefab";
    private const string EvilRedPrefabPath = "Assets/Prefabs/Enemy/Evil Creature Red.prefab";
    private const string SpawnEnemyPrefabPath = "Assets/Prefabs/Spawn Enemy.prefab";
    private const string KingSlimePrefabPath = "Assets/Prefabs/Enemy/King Slime.prefab";
    private const string BaseOrcPrefabPath = "Assets/Prefabs/Enemy/Enemy.prefab";
    private const string SkeletonArrowPrefabPath = "Assets/Prefabs/Enemy/SkeletonArrow.prefab";
    private const string GeneratedAnimRoot = "Assets/Animation/Generated";

    [MenuItem("BladeNSpell/Apply Polish Scene & Prefab Wiring")]
    public static void ApplyAll()
    {
        Debug.Log("[BladeNSpellPolishSetup] Starting full polish & new assets wiring...");
        EnsureFolder(GeneratedAnimRoot);

        var scene = EditorSceneManager.OpenScene(InGameScenePath, OpenSceneMode.Single);

        GameObject kingSlimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KingSlimePrefabPath);
        GameObject baseOrcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BaseOrcPrefabPath);
        GameObject slimeBulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy/bullet Slime.prefab");
        GameObject slimeWalkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy/Slime Walk.prefab");

        // 1. Elder Slime Boss Prefab
        CreateOrUpdateElderSlimePrefab(kingSlimePrefab, slimeBulletPrefab, slimeWalkPrefab);

        // 2. Fix Bringer Of Death Prefab (animations from 65-frame sheet + centered collider + Dynamic RB + LootBag)
        FixBringerOfDeathPrefab(kingSlimePrefab);

        // 3. Build Evil Creature Red & Blue Duo Boss Prefabs (with full animations from spritesheets!)
        BuildEvilCreatureDuoPrefabs(kingSlimePrefab, slimeBulletPrefab);

        // 4. Build 5 New Regular Enemy Prefabs + Skeleton Arrow Projectile
        GameObject skeletonArrow = BuildSkeletonArrowPrefab();
        GameObject skeletonPrefab = BuildNewMeleeEnemyPrefab(
            "Skeleton",
            "Assets/Sprite/Enemy/Skeleton/Skeleton/Skeleton-Walk.png",
            "Assets/Sprite/Enemy/Skeleton/Skeleton/Skeleton-Hurt.png",
            "Assets/Sprite/Enemy/Skeleton/Skeleton/Skeleton-Death.png",
            baseOrcPrefab, maxHp: 7f, speed: 2.35f, dmg: 2, score: 25, scale: 4.6f);

        GameObject skeletonArcherPrefab = BuildNewRangeEnemyPrefab(
            "Skeleton Archer",
            "Assets/Sprite/Enemy/Skeleton Archer/Skeleton Archer/Skeleton Archer-Walk.png",
            "Assets/Sprite/Enemy/Skeleton Archer/Skeleton Archer/Skeleton Archer-Hurt.png",
            "Assets/Sprite/Enemy/Skeleton Archer/Skeleton Archer/Skeleton Archer-Death.png",
            baseOrcPrefab, skeletonArrow, maxHp: 5f, speed: 2.0f, dmg: 2, score: 35, range: 6.8f, fireRate: 1.75f, scale: 4.6f);

        GameObject werewolfPrefab = BuildNewMeleeEnemyPrefab(
            "Werewolf",
            "Assets/Sprite/Enemy/Werewolf/Werewolf/Werewolf-Walk.png",
            "Assets/Sprite/Enemy/Werewolf/Werewolf/Werewolf-Hurt.png",
            "Assets/Sprite/Enemy/Werewolf/Werewolf/Werewolf-Death.png",
            baseOrcPrefab, maxHp: 9f, speed: 3.4f, dmg: 3, score: 45, scale: 4.8f);

        GameObject greatswordPrefab = BuildNewMeleeEnemyPrefab(
            "Greatsword Skeleton",
            "Assets/Sprite/Enemy/Greatsword Skeleton/Greatsword Skeleton/Greatsword Skeleton-Walk.png",
            "Assets/Sprite/Enemy/Greatsword Skeleton/Greatsword Skeleton/Greatsword Skeleton-Hurt.png",
            "Assets/Sprite/Enemy/Greatsword Skeleton/Greatsword Skeleton/Greatsword Skeleton-Death.png",
            baseOrcPrefab, maxHp: 15f, speed: 2.15f, dmg: 4, score: 65, scale: 5.4f);

        GameObject werebearPrefab = BuildNewMeleeEnemyPrefab(
            "Werebear",
            "Assets/Sprite/Enemy/Werebear/Werebear/Werebear-Walk.png",
            "Assets/Sprite/Enemy/Werebear/Werebear/Werebear-Hurt.png",
            "Assets/Sprite/Enemy/Werebear/Werebear/Werebear-Death.png",
            baseOrcPrefab, maxHp: 20f, speed: 2.45f, dmg: 5, score: 85, scale: 5.6f);

        // 5. Update Spawn Enemy Prefab with ALL 12 Enemies (ordered light -> heavy for progressive waves!)
        UpdateSpawnEnemyPrefab(new[]
        {
            "Assets/Prefabs/Enemy/Slime.prefab",
            "Assets/Prefabs/Enemy/Slime Walk.prefab",
            "Assets/Prefabs/Enemy/Enemy.prefab",
            "Assets/Prefabs/Enemy/Skeleton.prefab",
            "Assets/Prefabs/Enemy/Range Enemy.prefab",
            "Assets/Prefabs/Enemy/Skeleton Archer.prefab",
            "Assets/Prefabs/Enemy/Armored Orc.prefab",
            "Assets/Prefabs/Enemy/Werewolf.prefab",
            "Assets/Prefabs/Enemy/Elite Orc.prefab",
            "Assets/Prefabs/Enemy/Greatsword Skeleton.prefab",
            "Assets/Prefabs/Enemy/Orc Rider.prefab",
            "Assets/Prefabs/Enemy/Werebear.prefab"
        });

        // 6. Wire InGame Scene (all 7 Boss Encounters, SpellVisualLibrary, LevelUpManager, RoguelikeSkillManager)
        WireInGameScene();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[BladeNSpellPolishSetup] ALL new enemies, Evil Creature Duo, fixed Bringer Of Death, SpellVisualLibrary, and big Level-Up Cards wired successfully!");
    }

    #region Boss Generators (Elder Slime, Bringer Of Death, Evil Creature Red & Blue)

    private static void CreateOrUpdateElderSlimePrefab(
        GameObject kingSlimeTemplate,
        GameObject slimeBulletPrefab,
        GameObject slimeWalkPrefab)
    {
        GameObject sceneElder = FindInSceneIncludingInactive("Elder Slime");
        GameObject tempGo;

        if (sceneElder != null)
        {
            tempGo = UnityEngine.Object.Instantiate(sceneElder);
            tempGo.name = "Elder Slime";
            tempGo.SetActive(true);
            tempGo.transform.position = Vector3.zero;
        }
        else
        {
            tempGo = new GameObject("Elder Slime");
            var sr = tempGo.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Npc ";
            var col = tempGo.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(2f, 2f);
        }

        tempGo.tag = "Enemy";

        var rb = tempGo.GetComponent<Rigidbody2D>() ?? tempGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearDamping = 2f;

        var elder = tempGo.GetComponent<ElderSlime>() ?? tempGo.AddComponent<ElderSlime>();
        elder.bossName = "Elder Slime";
        elder.maxHealth = 95f;
        elder.health = 95f;
        elder.moveSpeed = 2.6f;
        elder.contactDamage = 3;
        elder.toxicProjectilePrefab = slimeBulletPrefab;
        elder.slimeMinionPrefab = slimeWalkPrefab;
        elder.minionsPerSplit = 4;

        CopyLootBagIfMissing(tempGo, kingSlimeTemplate);

        PrefabUtility.SaveAsPrefabAsset(tempGo, ElderSlimePrefabPath);
        UnityEngine.Object.DestroyImmediate(tempGo);

        if (sceneElder != null) sceneElder.SetActive(false);
    }

    private static void FixBringerOfDeathPrefab(GameObject kingSlimeTemplate)
    {
        const string sheetPath = "Assets/Sprite/Enemy/Boss/Bringer Of Death/Bringer-of-Death-SpritSheet.png";
        Sprite[] allFrames = LoadSortedSpritesFromSheet(sheetPath);

        string animFolder = $"{GeneratedAnimRoot}/BringerOfDeath";
        EnsureFolder(animFolder);

        AnimatorController controller = null;
        if (allFrames.Length >= 48)
        {
            AnimationClip walkClip = CreateSpriteClip($"{animFolder}/BOD_Walk.anim", SliceRange(allFrames, 8, 8), 10f, true);
            AnimationClip attackClip = CreateSpriteClip($"{animFolder}/BOD_Attack.anim", SliceRange(allFrames, 16, 10), 14f, false);
            AnimationClip hurtClip = CreateSpriteClip($"{animFolder}/BOD_Hurt.anim", SliceRange(allFrames, 26, 3), 12f, false);
            AnimationClip dieClip = CreateSpriteClip($"{animFolder}/BOD_Die.anim", SliceRange(allFrames, 29, 10), 10f, false);
            AnimationClip castClip = CreateSpriteClip($"{animFolder}/BOD_Cast.anim", SliceRange(allFrames, 39, 9), 12f, false);

            controller = CreateBossController(
                $"{animFolder}/BOD_Polished.controller",
                walkClip,
                new Dictionary<string, AnimationClip>
                {
                    ["Attack"] = attackClip,
                    ["Cast"] = castClip,
                    ["Hurt"] = hurtClip,
                    ["Die"] = dieClip
                });
        }

        GameObject bodRoot = PrefabUtility.LoadPrefabContents(BringerOfDeathPrefabPath);
        if (bodRoot == null) return;

        bodRoot.tag = "Enemy";
        bodRoot.transform.localScale = new Vector3(1.65f, 1.65f, 1f);

        if (bodRoot.TryGetComponent<SpriteRenderer>(out var sr))
        {
            sr.sortingLayerName = "Npc ";
            if (allFrames.Length > 0) sr.sprite = allFrames[0];
        }

        if (controller != null && bodRoot.TryGetComponent<Animator>(out var anim))
        {
            anim.runtimeAnimatorController = controller;
        }

        // Fix the old broken off-center collider & kinematic body!
        var col = bodRoot.GetComponent<CapsuleCollider2D>() ?? bodRoot.AddComponent<CapsuleCollider2D>();
        col.offset = new Vector2(-0.15f, -0.35f);
        col.size = new Vector2(1.4f, 2.2f);
        col.isTrigger = false;

        var rb = bodRoot.GetComponent<Rigidbody2D>() ?? bodRoot.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearDamping = 2.5f;

        var bod = bodRoot.GetComponent<BOD>() ?? bodRoot.AddComponent<BOD>();
        bod.bossName = "Bringer Of Death";
        bod.maxHealth = 110f;
        bod.health = 110f;
        bod.moveSpeed = 2.8f;
        bod.contactDamage = 4;

        CopyLootBagIfMissing(bodRoot, kingSlimeTemplate);

        PrefabUtility.SaveAsPrefabAsset(bodRoot, BringerOfDeathPrefabPath);
        PrefabUtility.UnloadPrefabContents(bodRoot);
        Debug.Log("[BladeNSpellPolishSetup] Fixed Bringer Of Death prefab (animations, centered collider, Dynamic RB).");
    }

    private static void BuildEvilCreatureDuoPrefabs(GameObject kingSlimeTemplate, GameObject fallbackProjectile)
    {
        GameObject redPrefab = BuildSingleEvilCreaturePrefab(
            EvilCreatureVariant.Red,
            "Evil Creature Red",
            EvilRedPrefabPath,
            "Assets/Sprite/Enemy/Evil Creature Red/Evil Creature with VFX/Evil Creature Portal",
            kingSlimeTemplate,
            fallbackProjectile,
            null);

        BuildSingleEvilCreaturePrefab(
            EvilCreatureVariant.Blue,
            "Evil Creature Blue",
            EvilBluePrefabPath,
            "Assets/Sprite/Enemy/Evil Creature Blue/Evil Creature with VFX/Evil Creature Portal",
            kingSlimeTemplate,
            fallbackProjectile,
            redPrefab);

        Debug.Log("[BladeNSpellPolishSetup] Built Evil Creature Red & Blue Duo Boss prefabs!");
    }

    private static GameObject BuildSingleEvilCreaturePrefab(
        EvilCreatureVariant variant,
        string displayName,
        string prefabPath,
        string spriteDir,
        GameObject lootTemplate,
        GameObject fallbackProjectile,
        GameObject partnerPrefab)
    {
        string animFolder = $"{GeneratedAnimRoot}/{displayName.Replace(" ", "")}";
        EnsureFolder(animFolder);

        Sprite[] walkSprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Walk.png");
        Sprite[] atk1Sprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Attack1.png");
        Sprite[] atk2Sprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Attack2.png");
        Sprite[] escSprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Escape-Teleport.png");
        Sprite[] spawnSprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Spawn-Teleport.png");
        Sprite[] hurtSprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Hurt.png");
        Sprite[] dieSprites = LoadSortedSpritesFromSheet($"{spriteDir}/EvilCreature-Die.png");

        AnimationClip walkClip = CreateSpriteClip($"{animFolder}/Walk.anim", walkSprites, 10f, true);
        AnimationClip atk1Clip = CreateSpriteClip($"{animFolder}/Attack1.anim", atk1Sprites, 15f, false);
        AnimationClip atk2Clip = CreateSpriteClip($"{animFolder}/Attack2.anim", atk2Sprites, 16f, false);
        AnimationClip escClip = CreateSpriteClip($"{animFolder}/Escape.anim", escSprites, 16f, false);
        AnimationClip spawnClip = CreateSpriteClip($"{animFolder}/Spawn.anim", spawnSprites, 16f, false);
        AnimationClip hurtClip = CreateSpriteClip($"{animFolder}/Hurt.anim", hurtSprites, 12f, false);
        AnimationClip dieClip = CreateSpriteClip($"{animFolder}/Die.anim", dieSprites, 12f, false);

        AnimatorController controller = CreateBossController(
            $"{animFolder}/{displayName.Replace(" ", "")}.controller",
            walkClip,
            new Dictionary<string, AnimationClip>
            {
                ["Attack1"] = atk1Clip,
                ["Attack2"] = atk2Clip,
                ["Escape"] = escClip,
                ["Spawn"] = spawnClip,
                ["Hurt"] = hurtClip,
                ["Die"] = dieClip
            });

        var go = new GameObject(displayName);
        go.tag = "Enemy";
        go.transform.localScale = new Vector3(3.4f, 3.4f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Npc ";
        sr.sortingOrder = 2;
        if (walkSprites.Length > 0) sr.sprite = walkSprites[0];

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        var col = go.AddComponent<CapsuleCollider2D>();
        col.offset = new Vector2(0f, -0.05f);
        col.size = new Vector2(0.42f, 0.65f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearDamping = 2f;

        var boss = go.AddComponent<EvilCreatureBoss>();
        boss.variant = variant;
        boss.bossName = displayName;
        boss.maxHealth = 82f;
        boss.health = 82f;
        boss.moveSpeed = variant == EvilCreatureVariant.Blue ? 3.1f : 2.85f;
        boss.contactDamage = variant == EvilCreatureVariant.Red ? 4 : 3;
        boss.duoPartnerPrefab = partnerPrefab;
        boss.projectilePrefab = fallbackProjectile;

        CopyLootBagIfMissing(go, lootTemplate);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    #endregion

    #region 5 New Regular Enemies + Skeleton Arrow

    private static GameObject BuildSkeletonArrowPrefab()
    {
        const string arrowSpritePath = "Assets/Sprite/Enemy/Skeleton Archer/Arrow(projectile)/Arrow03(32x32).png";
        Sprite arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(arrowSpritePath);
        if (arrowSprite == null)
        {
            Sprite[] arr = LoadSortedSpritesFromSheet(arrowSpritePath);
            if (arr.Length > 0) arrowSprite = arr[0];
        }

        var go = new GameObject("SkeletonArrow");
        go.transform.localScale = new Vector3(2.4f, 2.4f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = arrowSprite;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 15;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.14f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var bullet = go.AddComponent<EnemyBullet>();
        bullet.speed = 7.5f;
        bullet.bulletDamage = 2;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, SkeletonArrowPrefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject BuildNewMeleeEnemyPrefab(
        string enemyName,
        string walkSheetPath,
        string hurtSheetPath,
        string deathSheetPath,
        GameObject lootTemplate,
        float maxHp,
        float speed,
        int dmg,
        int score,
        float scale)
    {
        string safeName = enemyName.Replace(" ", "");
        string animFolder = $"{GeneratedAnimRoot}/{safeName}";
        EnsureFolder(animFolder);

        Sprite[] walkSprites = LoadSortedSpritesFromSheet(walkSheetPath);
        Sprite[] hurtSprites = LoadSortedSpritesFromSheet(hurtSheetPath);
        Sprite[] deathSprites = LoadSortedSpritesFromSheet(deathSheetPath);

        AnimationClip walkClip = CreateSpriteClip($"{animFolder}/Walk.anim", walkSprites, 10f, true);
        AnimationClip hurtClip = CreateSpriteClip($"{animFolder}/Hurt.anim", hurtSprites, 12f, false);
        AnimationClip deathClip = CreateSpriteClip($"{animFolder}/Death.anim", deathSprites, 12f, false);

        AnimatorController controller = CreateEnemyController($"{animFolder}/{safeName}.controller", walkClip, hurtClip, deathClip);

        var go = new GameObject(enemyName);
        go.tag = "Enemy";
        go.layer = 6; // Enemy layer
        // Negative X matches existing Orc/Armored Orc prefabs (right-facing sprites flipped left by default)
        go.transform.localScale = new Vector3(-scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Npc ";
        if (walkSprites.Length > 0) sr.sprite = walkSprites[0];

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        var col = go.AddComponent<CapsuleCollider2D>();
        col.offset = new Vector2(0f, -0.02f);
        col.size = new Vector2(0.16f, 0.22f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        var melee = go.AddComponent<EnemyMelee>();
        melee.maxHealth = maxHp;
        melee.health = maxHp;
        melee.moveSpeed = speed;
        melee.damageCaused = dmg;
        melee.score = score;

        CopyLootBagIfMissing(go, lootTemplate);

        string prefabPath = $"Assets/Prefabs/Enemy/{enemyName}.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject BuildNewRangeEnemyPrefab(
        string enemyName,
        string walkSheetPath,
        string hurtSheetPath,
        string deathSheetPath,
        GameObject lootTemplate,
        GameObject bulletPrefab,
        float maxHp,
        float speed,
        int dmg,
        int score,
        float range,
        float fireRate,
        float scale)
    {
        string safeName = enemyName.Replace(" ", "");
        string animFolder = $"{GeneratedAnimRoot}/{safeName}";
        EnsureFolder(animFolder);

        Sprite[] walkSprites = LoadSortedSpritesFromSheet(walkSheetPath);
        Sprite[] hurtSprites = LoadSortedSpritesFromSheet(hurtSheetPath);
        Sprite[] deathSprites = LoadSortedSpritesFromSheet(deathSheetPath);

        AnimationClip walkClip = CreateSpriteClip($"{animFolder}/Walk.anim", walkSprites, 10f, true);
        AnimationClip hurtClip = CreateSpriteClip($"{animFolder}/Hurt.anim", hurtSprites, 12f, false);
        AnimationClip deathClip = CreateSpriteClip($"{animFolder}/Death.anim", deathSprites, 12f, false);

        AnimatorController controller = CreateEnemyController($"{animFolder}/{safeName}.controller", walkClip, hurtClip, deathClip);

        var go = new GameObject(enemyName);
        go.tag = "Enemy";
        go.layer = 6;
        go.transform.localScale = new Vector3(-scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Npc ";
        if (walkSprites.Length > 0) sr.sprite = walkSprites[0];

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        var col = go.AddComponent<CapsuleCollider2D>();
        col.offset = new Vector2(0f, -0.02f);
        col.size = new Vector2(0.16f, 0.22f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        var firePoint = new GameObject("aim");
        firePoint.transform.SetParent(go.transform, false);
        firePoint.transform.localPosition = new Vector3(0.08f, 0f, 0f);

        var ranged = go.AddComponent<EnemyRange>();
        ranged.maxHealth = maxHp;
        ranged.health = maxHp;
        ranged.moveSpeed = speed;
        ranged.damageCaused = dmg;
        ranged.score = score;
        ranged.shootingRange = range;
        ranged.fireRate = fireRate;
        ranged.bullet = bulletPrefab;
        ranged.bulletParent = firePoint;

        CopyLootBagIfMissing(go, lootTemplate);

        string prefabPath = $"Assets/Prefabs/Enemy/{enemyName}.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    #endregion

    #region Spawner & InGame Scene Wiring + SpellVisualLibrary Population

    private static void UpdateSpawnEnemyPrefab(string[] enemyPaths)
    {
        GameObject spawnerRoot = PrefabUtility.LoadPrefabContents(SpawnEnemyPrefabPath);
        if (spawnerRoot == null) return;

        var spawner = spawnerRoot.GetComponent<EnemySpawner>();
        if (spawner != null)
        {
            List<GameObject> loaded = new List<GameObject>();
            foreach (string path in enemyPaths)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (p != null) loaded.Add(p);
            }

            SerializedObject so = new SerializedObject(spawner);
            SerializedProperty arrProp = so.FindProperty("enemyPrefabs");
            arrProp.arraySize = loaded.Count;
            for (int i = 0; i < loaded.Count; i++)
            {
                arrProp.GetArrayElementAtIndex(i).objectReferenceValue = loaded[i];
            }

            so.FindProperty("baseSpawnRate").floatValue = 1.0f;
            so.FindProperty("minSpawnRate").floatValue = 0.24f;
            so.FindProperty("spawnRadius").floatValue = 11.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        PrefabUtility.SaveAsPrefabAsset(spawnerRoot, SpawnEnemyPrefabPath);
        PrefabUtility.UnloadPrefabContents(spawnerRoot);
        Debug.Log($"[BladeNSpellPolishSetup] Updated Spawn Enemy prefab with {enemyPaths.Length} enemies.");
    }

    private static void WireInGameScene()
    {
        // 1. Wire Character (All 7 Boss Encounters incl. Evil Creature Duo & Bringer Of Death + LevelUpManager)
        var character = UnityEngine.Object.FindFirstObjectByType<Character>();
        var levelupMgr = UnityEngine.Object.FindFirstObjectByType<LevelupManager>(FindObjectsInactive.Include);
        if (levelupMgr != null)
        {
            levelupMgr.gameObject.SetActive(true);
            EditorUtility.SetDirty(levelupMgr.gameObject);
        }

        if (character != null)
        {
            string[] bossPaths =
            {
                "Assets/Prefabs/Enemy/King Slime.prefab",
                ElderSlimePrefabPath,
                EvilBluePrefabPath, // Automatically spawns Evil Creature Red + Blue Duo!
                "Assets/Prefabs/Enemy/Goblin King2.0.prefab",
                "Assets/Prefabs/Enemy/Golem.prefab",
                "Assets/Prefabs/Enemy/Fire Worm.prefab",
                BringerOfDeathPrefabPath
            };

            List<GameObject> bosses = new List<GameObject>();
            foreach (string path in bossPaths)
            {
                var b = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (b != null) bosses.Add(b);
            }

            SerializedObject charSo = new SerializedObject(character);
            SerializedProperty bossProp = charSo.FindProperty("bossPrefabs");
            bossProp.arraySize = bosses.Count;
            for (int i = 0; i < bosses.Count; i++)
            {
                bossProp.GetArrayElementAtIndex(i).objectReferenceValue = bosses[i];
            }

            if (levelupMgr != null)
            {
                charSo.FindProperty("levelupManager").objectReferenceValue = levelupMgr;
            }
            charSo.FindProperty("levelsPerSkillChoice").intValue = 1;
            charSo.FindProperty("levelsPerBoss").intValue = 10;
            charSo.ApplyModifiedPropertiesWithoutUndo();

            var skillMgr = character.GetComponent<RoguelikeSkillManager>() ?? character.gameObject.AddComponent<RoguelikeSkillManager>();
            skillMgr.thunderVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Thunder.prefab");
            skillMgr.fireVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Fire.prefab");
            skillMgr.obeliskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Obelisk.prefab");
            skillMgr.rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Rock.prefab");
            EditorUtility.SetDirty(skillMgr);
        }

        // 2. Populate SpellVisualLibrary on Game Manager with ALL new effect sheets, arrow tiers, card frame, and icons!
        var gm = UnityEngine.Object.FindFirstObjectByType<GamaManager>();
        if (gm != null)
        {
            var lib = gm.GetComponent<SpellVisualLibrary>() ?? gm.gameObject.AddComponent<SpellVisualLibrary>();

            lib.arrowTier2FireFrames = LoadSortedSpritesFromFolder("Assets/Sprite/Effect/Projectile/Magic Arrow/1");
            lib.arrowTier3VoidFrames = LoadSortedSpritesFromFolder("Assets/Sprite/Effect/Projectile/Magic Arrow/3");

            lib.astralMeteorFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/sprite-sheet.png");
            lib.voidCrescentFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/sprite-sheet 1.png");
            lib.iceShatterFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/Wizard-Attack01_Effect.png");
            lib.fireballFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/Wizard-Attack02_Effect.png");
            lib.holySmiteFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/Priest-Attack_effect.png");
            lib.healAuraFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/Priest-Heal_Effect.png");
            lib.acidSplashFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/Acid VFX 01.png");
            lib.acidStreamFrames = LoadSortedSpritesFromSheet("Assets/Sprite/Effect/Projectile/Acid VFX 02Repeatable.png");

            Sprite[] bodSheet = LoadSortedSpritesFromSheet("Assets/Sprite/Enemy/Boss/Bringer Of Death/Bringer-of-Death-SpritSheet.png");
            lib.bodVoidHandFrames = SliceRange(bodSheet, 48, 16);

            Sprite[] medievalSprites = LoadSortedSpritesFromSheet("Assets/Sprite/UI/MediavelFree.png");
            lib.medievalCardFrame = medievalSprites.FirstOrDefault(s => s.name == "MediavelFree_0")
                ?? (medievalSprites.Length > 0 ? medievalSprites[0] : null);

            lib.skillIcons = SpellVisualLibrary.LoadCuratedIconsFromSheet("Assets/Sprite/icon/64x64.png");

            EditorUtility.SetDirty(lib);
        }

        // Disable stray duplicate spawners ("Spawner (1)", "Spawner (2)")
        foreach (var sp in UnityEngine.Object.FindObjectsByType<EnemySpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sp.gameObject.name.StartsWith("Spawner ("))
            {
                sp.gameObject.SetActive(false);
            }
        }
    }

    #endregion

    #region Animation & Sprite Sheet Utilities

    private static AnimationClip CreateSpriteClip(string clipPath, Sprite[] frames, float fps, bool loop)
    {
        AnimationClip clip = new AnimationClip { frameRate = fps };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (frames != null && frames.Length > 0)
        {
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = frames[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        }

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
        {
            AssetDatabase.DeleteAsset(clipPath);
        }
        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    private static AnimatorController CreateEnemyController(string path, AnimationClip walkClip, AnimationClip hurtClip, AnimationClip deathClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        var sm = controller.layers[0].stateMachine;
        var walkState = sm.AddState("Walk");
        walkState.motion = walkClip;
        sm.defaultState = walkState;

        var hurtState = sm.AddState("Hurt");
        hurtState.motion = hurtClip;

        var deathState = sm.AddState("Death");
        deathState.motion = deathClip;

        var toHurt = sm.AddAnyStateTransition(hurtState);
        toHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        toHurt.hasExitTime = false;
        toHurt.duration = 0f;

        var hurtBack = hurtState.AddTransition(walkState);
        hurtBack.hasExitTime = true;
        hurtBack.exitTime = 0.95f;
        hurtBack.duration = 0f;

        var toDeath = sm.AddAnyStateTransition(deathState);
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "Death");
        toDeath.hasExitTime = false;
        toDeath.duration = 0f;

        return controller;
    }

    private static AnimatorController CreateBossController(string path, AnimationClip defaultClip, Dictionary<string, AnimationClip> triggerClips)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = controller.layers[0].stateMachine;

        var walkState = sm.AddState("Walk");
        walkState.motion = defaultClip;
        sm.defaultState = walkState;

        foreach (var kv in triggerClips)
        {
            if (kv.Value == null) continue;
            controller.AddParameter(kv.Key, AnimatorControllerParameterType.Trigger);

            var state = sm.AddState(kv.Key);
            state.motion = kv.Value;

            var anyToState = sm.AddAnyStateTransition(state);
            anyToState.AddCondition(AnimatorConditionMode.If, 0, kv.Key);
            anyToState.hasExitTime = false;
            anyToState.duration = 0f;

            if (kv.Key != "Die" && kv.Key != "Death")
            {
                var back = state.AddTransition(walkState);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.02f;
            }
        }

        return controller;
    }

    private static Sprite[] LoadSortedSpritesFromSheet(string assetPath)
    {
        UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (objs == null) return Array.Empty<Sprite>();
        return objs.OfType<Sprite>().OrderBy(s => ExtractTrailingNumber(s.name)).ToArray();
    }

    private static Sprite[] LoadSortedSpritesFromFolder(string folderAssetPath)
    {
        if (!AssetDatabase.IsValidFolder(folderAssetPath)) return Array.Empty<Sprite>();
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderAssetPath });
        List<Sprite> sprites = new List<Sprite>();
        foreach (string guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (s != null) sprites.Add(s);
        }
        return sprites.OrderBy(s => ExtractTrailingNumber(s.name)).ToArray();
    }

    private static Sprite[] SliceRange(Sprite[] source, int start, int count)
    {
        if (source == null || start >= source.Length) return Array.Empty<Sprite>();
        int actual = Mathf.Min(count, source.Length - start);
        Sprite[] slice = new Sprite[actual];
        Array.Copy(source, start, slice, 0, actual);
        return slice;
    }

    private static int ExtractTrailingNumber(string name)
    {
        var m = Regex.Match(name, @"(\d+)$");
        return m.Success && int.TryParse(m.Groups[1].Value, out int n) ? n : 0;
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static void CopyLootBagIfMissing(GameObject target, GameObject template)
    {
        if (target.GetComponent<LootBag>() != null || template == null) return;
        var srcBag = template.GetComponent<LootBag>();
        if (srcBag == null) return;

        var dstBag = target.AddComponent<LootBag>();
        dstBag.dropForce = srcBag.dropForce;
        dstBag.droppedItemPrefab = srcBag.droppedItemPrefab;
        dstBag.lootList = new List<Loot>(srcBag.lootList);
    }

    private static GameObject FindInSceneIncludingInactive(string name)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == name) return t.gameObject;
        }
        return null;
    }

    #endregion
}
#endif
