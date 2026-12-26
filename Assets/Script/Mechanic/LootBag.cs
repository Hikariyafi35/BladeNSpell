using System.Collections.Generic;
using UnityEngine;

public class LootBag : MonoBehaviour
{
    public float dropForce;
    public GameObject droppedItemPrefab;
    public List<Loot> lootList = new List<Loot>();

    private Loot PickExpLoot()
    {
        if (lootList == null || lootList.Count == 0) return null;

        // Collect all EXP-bearing gems and roll weighted by dropChance
        List<Loot> expGems = new List<Loot>();
        List<Loot> rolled = new List<Loot>();
        int roll = Random.Range(1, 101);

        for (int i = 0; i < lootList.Count; i++)
        {
            Loot item = lootList[i];
            if (item == null || item.expAmount <= 0) continue;
            expGems.Add(item);
            if (roll <= item.dropChance)
            {
                rolled.Add(item);
            }
        }

        if (rolled.Count > 0)
        {
            // Prefer rarer high-value gem if rolled
            rolled.Sort((a, b) => b.expAmount.CompareTo(a.expAmount));
            return Random.value < 0.65f ? rolled[0] : rolled[Random.Range(0, rolled.Count)];
        }

        return expGems.Count > 0 ? expGems[Random.Range(0, expGems.Count)] : null;
    }

    private Loot PickHealthLoot()
    {
        if (lootList == null) return null;
        for (int i = 0; i < lootList.Count; i++)
        {
            if (lootList[i] != null && lootList[i].healthAmount > 0)
            {
                return lootList[i];
            }
        }
        return null;
    }

    public void InstantiateLoot(Vector3 spawnPosition, int dropCount = 1)
    {
        if (droppedItemPrefab == null) return;

        // 1. Always drop guaranteed EXP gem(s) so EXP flow never stalls behind HP potions!
        for (int i = 0; i < dropCount; i++)
        {
            Loot expItem = PickExpLoot();
            if (expItem != null)
            {
                Vector3 offset = dropCount > 1 ? (Vector3)(Random.insideUnitCircle * 0.7f) : Vector3.zero;
                SpawnLootObject(expItem, spawnPosition + offset);
            }
        }

        // 2. Bonus chance (12%, or guaranteed on boss burst) to drop a Health Potion
        if (dropCount > 1 || Random.value < 0.12f)
        {
            Loot healItem = PickHealthLoot();
            if (healItem != null)
            {
                Vector3 offset = (Vector3)(Random.insideUnitCircle * 0.55f);
                SpawnLootObject(healItem, spawnPosition + offset);
            }
        }

        // 3. Fair drop chance for Ulti Bomb Pickup & Half-Black Gem Magnet Potion from Enemies & Bosses!
        var lib = SpellVisualLibrary.EnsureInstance();
        if (lib != null)
        {
            float bombChance = dropCount > 1 ? 0.28f : 0.024f;
            if (lib.bombPickupLoot != null && Random.value < bombChance)
            {
                SpawnLootObject(lib.bombPickupLoot, spawnPosition + (Vector3)(Random.insideUnitCircle * 0.65f));
            }

            float magnetChance = dropCount > 1 ? 0.22f : 0.014f;
            if (lib.magnetPotionLoot != null && Random.value < magnetChance)
            {
                SpawnLootObject(lib.magnetPotionLoot, spawnPosition + (Vector3)(Random.insideUnitCircle * 0.65f));
            }
        }
    }

    public static GameObject SpawnSpecialPickup(Loot item, Vector3 pos)
    {
        var lib = SpellVisualLibrary.EnsureInstance();
        GameObject prefab = lib != null ? lib.droppedLootPrefab : null;
        if (prefab == null || item == null) return null;

        GameObject lootGameObject = PoolManager.EnsureInstance().Spawn(prefab, pos, Quaternion.identity);
        if (lootGameObject == null) return null;

        if (lootGameObject.TryGetComponent<SpriteRenderer>(out var sr))
        {
            sr.sprite = item.lootSprite;
        }

        if (lootGameObject.TryGetComponent<CollectGems>(out var collectGems))
        {
            collectGems.gemLoot = item;
        }
        return lootGameObject;
    }

    private void SpawnLootObject(Loot item, Vector3 pos)
    {
        GameObject lootGameObject = PoolManager.EnsureInstance().Spawn(droppedItemPrefab, pos, Quaternion.identity);
        if (lootGameObject == null) return;

        if (lootGameObject.TryGetComponent<SpriteRenderer>(out var sr))
        {
            sr.sprite = item.lootSprite;
        }

        if (lootGameObject.TryGetComponent<CollectGems>(out var collectGems))
        {
            collectGems.gemLoot = item;
        }
    }
}
