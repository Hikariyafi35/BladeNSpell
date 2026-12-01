#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BladeNSpellPolishSetup
{
    private const string InGameScenePath = "Assets/Scenes/InGame.unity";
    private const string ElderSlimePrefabPath = "Assets/Prefabs/Enemy/Elder Slime.prefab";
    private const string BringerOfDeathPrefabPath = "Assets/Prefabs/Bringer Of Death.prefab";
    private const string SpawnEnemyPrefabPath = "Assets/Prefabs/Spawn Enemy.prefab";
    private const string KingSlimePrefabPath = "Assets/Prefabs/Enemy/King Slime.prefab";

    [MenuItem("BladeNSpell/Apply Polish Scene & Prefab Wiring")]
    public static void ApplyAll()
    {
        Debug.Log("[BladeNSpellPolishSetup] Starting full polish wiring...");

        var scene = EditorSceneManager.OpenScene(InGameScenePath, OpenSceneMode.Single);

        GameObject kingSlimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KingSlimePrefabPath);
        GameObject slimeBulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy/bullet Slime.prefab");
        GameObject slimeWalkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy/Slime Walk.prefab");

        // 1. Create / update Elder Slime boss prefab from inactive scene object (preserving its exact sprite & Animator!)
        GameObject elderSlimePrefab = CreateOrUpdateElderSlimePrefab(kingSlimePrefab, slimeBulletPrefab, slimeWalkPrefab);

        // 2. Polish Bringer Of Death prefab (tag Enemy + LootBag + boss HP)
        GameObject bodPrefab = UpdateBringerOfDeathPrefab(kingSlimePrefab);

        // 3. Polish Spawn Enemy prefab (all 7 regular enemies including Slime Walk + snappy rates)
        UpdateSpawnEnemyPrefab();

        // 4. Wire InGame scene objects cleanly
        WireInGameScene(elderSlimePrefab, bodPrefab);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[BladeNSpellPolishSetup] Completed successfully!");
    }

    private static GameObject CreateOrUpdateElderSlimePrefab(
        GameObject kingSlimeTemplate,
        GameObject slimeBulletPrefab,
        GameObject slimeWalkPrefab)
    {
        GameObject sceneElder = FindInSceneIncludingInactive("Elder Slime");
        GameObject tempGo;

        if (sceneElder != null)
        {
            tempGo = Object.Instantiate(sceneElder);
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

        var rb = tempGo.GetComponent<Rigidbody2D>();
        if (rb == null) rb = tempGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearDamping = 2f;

        var elder = tempGo.GetComponent<ElderSlime>();
        if (elder == null) elder = tempGo.AddComponent<ElderSlime>();
        elder.bossName = "Elder Slime";
        elder.maxHealth = 90f;
        elder.health = 90f;
        elder.moveSpeed = 2.6f;
        elder.contactDamage = 3;
        elder.toxicProjectilePrefab = slimeBulletPrefab;
        elder.slimeMinionPrefab = slimeWalkPrefab;
        elder.minionsPerSplit = 4;

        CopyLootBagIfMissing(tempGo, kingSlimeTemplate);

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempGo, ElderSlimePrefabPath);
        Object.DestroyImmediate(tempGo);

        if (sceneElder != null)
        {
            sceneElder.SetActive(false);
        }

        Debug.Log($"[BladeNSpellPolishSetup] Saved Elder Slime prefab at {ElderSlimePrefabPath}");
        return savedPrefab;
    }

    private static GameObject UpdateBringerOfDeathPrefab(GameObject kingSlimeTemplate)
    {
        GameObject bodRoot = PrefabUtility.LoadPrefabContents(BringerOfDeathPrefabPath);
        if (bodRoot == null) return null;

        bodRoot.tag = "Enemy";

        var rb = bodRoot.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        var bod = bodRoot.GetComponent<BOD>();
        if (bod != null)
        {
            bod.bossName = "Bringer Of Death";
            bod.maxHealth = 95f;
            bod.health = 95f;
            bod.moveSpeed = 2.8f;
            bod.contactDamage = 4;
        }

        CopyLootBagIfMissing(bodRoot, kingSlimeTemplate);

        PrefabUtility.SaveAsPrefabAsset(bodRoot, BringerOfDeathPrefabPath);
        PrefabUtility.UnloadPrefabContents(bodRoot);

        Debug.Log("[BladeNSpellPolishSetup] Updated Bringer Of Death prefab.");
        return AssetDatabase.LoadAssetAtPath<GameObject>(BringerOfDeathPrefabPath);
    }

    private static void UpdateSpawnEnemyPrefab()
    {
        GameObject spawnerRoot = PrefabUtility.LoadPrefabContents(SpawnEnemyPrefabPath);
        if (spawnerRoot == null) return;

        var spawner = spawnerRoot.GetComponent<EnemySpawner>();
        if (spawner != null)
        {
            string[] enemyPaths =
            {
                "Assets/Prefabs/Enemy/Slime.prefab",
                "Assets/Prefabs/Enemy/Slime Walk.prefab",
                "Assets/Prefabs/Enemy/Enemy.prefab",
                "Assets/Prefabs/Enemy/Range Enemy.prefab",
                "Assets/Prefabs/Enemy/Armored Orc.prefab",
                "Assets/Prefabs/Enemy/Elite Orc.prefab",
                "Assets/Prefabs/Enemy/Orc Rider.prefab"
            };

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
        Debug.Log("[BladeNSpellPolishSetup] Updated Spawn Enemy prefab with all 7 enemies.");
    }

    private static void WireInGameScene(GameObject elderSlimePrefab, GameObject bodPrefab)
    {
        // Wire Character (all 6 bosses + LevelupManager)
        var character = Object.FindFirstObjectByType<Character>();
        var levelupMgr = Object.FindFirstObjectByType<LevelupManager>(FindObjectsInactive.Include);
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
            charSo.ApplyModifiedPropertiesWithoutUndo();

            // Attach & wire RoguelikeSkillManager on Player
            var skillMgr = character.GetComponent<RoguelikeSkillManager>();
            if (skillMgr == null) skillMgr = character.gameObject.AddComponent<RoguelikeSkillManager>();
            skillMgr.thunderVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Thunder.prefab");
            skillMgr.fireVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Fire.prefab");
            skillMgr.obeliskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Obelisk.prefab");
            skillMgr.rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effect/Projectile/Rock.prefab");
            EditorUtility.SetDirty(skillMgr);
        }

        // Disable stray duplicate spawners ("Spawner (1)", "Spawner (2)") with empty/broken lists
        foreach (var sp in Object.FindObjectsByType<EnemySpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sp.gameObject.name.StartsWith("Spawner ("))
            {
                sp.gameObject.SetActive(false);
            }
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
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == name) return t.gameObject;
        }
        return null;
    }
}
#endif
