using UnityEngine;

/// <summary>
/// Periodically spawns interactive Treasure Chests at fair distances around the player
/// across the infinite arena (respecting max concurrent chests so the map stays lively and uncluttered).
/// </summary>
public class ChestSpawner : MonoBehaviour
{
    [SerializeField] private float firstSpawnDelay = 8f;
    [SerializeField] private float minSpawnInterval = 18f;
    [SerializeField] private float maxSpawnInterval = 24f;
    [SerializeField] private int maxActiveChests = 3;
    [SerializeField] private float minSpawnRadius = 7.5f;
    [SerializeField] private float maxSpawnRadius = 12.5f;

    private Transform playerTransform;
    private float nextSpawnTimer;

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerTransform = p.transform;
        nextSpawnTimer = firstSpawnDelay;
    }

    private void Update()
    {
        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return;
        if (playerTransform == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
            return;
        }

        // Despawn super-far chests (> 28u away) so fresh chests spawn near the player as they roam the infinite map
        for (int i = TreasureChest.ActiveChests.Count - 1; i >= 0; i--)
        {
            var c = TreasureChest.ActiveChests[i];
            if (c == null) continue;
            if (Vector2.Distance(c.transform.position, playerTransform.position) > 28f)
            {
                Destroy(c.gameObject);
            }
        }

        if (TreasureChest.ActiveChests.Count >= maxActiveChests) return;

        nextSpawnTimer -= Time.deltaTime;
        if (nextSpawnTimer <= 0f)
        {
            SpawnChestNearPlayer();
            nextSpawnTimer = Random.Range(minSpawnInterval, maxSpawnInterval);
        }
    }

    public TreasureChest SpawnChestNearPlayer(Vector3? explicitPos = null)
    {
        var lib = SpellVisualLibrary.EnsureInstance();
        Sprite[] frames = lib != null ? lib.chestSheetFrames : null;
        if (frames == null || frames.Length < 10) return null;

        Vector3 spawnPos;
        if (explicitPos.HasValue)
        {
            spawnPos = explicitPos.Value;
        }
        else
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
            float dist = Random.Range(minSpawnRadius, maxSpawnRadius);
            spawnPos = (playerTransform != null ? playerTransform.position : Vector3.zero) + (Vector3)(dir * dist);
        }

        int variant = Random.Range(0, 4);
        var go = new GameObject($"TreasureChest_V{variant}");
        go.transform.position = spawnPos;

        var chest = go.AddComponent<TreasureChest>();
        chest.Initialize(variant, frames);
        return chest;
    }
}
