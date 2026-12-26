using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vampire Survivors-style Pooled Wave Director:
/// - Uses PoolManager (UnityEngine.Pool) for zero-GC enemy spawning
/// - Snappy escalating spawn rates & multi-enemy packs
/// - Progressive enemy unlock across waves
/// - Periodic encirclement horde surges
/// - Off-screen spawn ring & straggler repositioning ahead of the player
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField] private float baseSpawnRate = 1.05f;
    [SerializeField] private float minSpawnRate = 0.24f;
    [SerializeField] private float spawnRadius = 11.5f;
    [SerializeField] private Transform player;

    [Header("Wave Director Settings")]
    [SerializeField] private int maxActiveEnemies = 85;
    [SerializeField] private float hordeSurgeInterval = 32f;
    [SerializeField] private float stragglerRecycleDistance = 24f;
    [SerializeField] private int prewarmPerPrefab = 12;

    private int currentWave = 1;
    private float currentSpawnRate;
    private float hordeTimer;
    private float recycleTimer;
    private bool isSpawningPaused;
    private Coroutine spawnRoutine;

    public bool IsSpawningPaused => isSpawningPaused;

    public void SetSpawningPaused(bool paused)
    {
        isSpawningPaused = paused;
        if (!paused)
        {
            // Small fresh pack shortly after boss dies so action resumes smoothly
            hordeTimer = 0f;
        }
    }

    public static int GetAliveRegularEnemyCount()
    {
        int count = 0;
        for (int i = 0; i < EnemyMelee.ActiveInstances.Count; i++)
        {
            if (EnemyMelee.ActiveInstances[i] != null && EnemyMelee.ActiveInstances[i].IsAlive) count++;
        }
        for (int i = 0; i < EnemyRange.ActiveInstances.Count; i++)
        {
            if (EnemyRange.ActiveInstances[i] != null && EnemyRange.ActiveInstances[i].IsAlive) count++;
        }
        return count;
    }
    private readonly List<GameObject> validPrefabs = new List<GameObject>();
    private Vector3 lastPlayerPos;
    private Vector2 playerTravelDir = Vector2.right;
    private Camera cachedMainCam;

    private void Start()
    {
        cachedMainCam = Camera.main;
        if (player == null)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        validPrefabs.Clear();
        if (enemyPrefabs != null)
        {
            for (int i = 0; i < enemyPrefabs.Length; i++)
            {
                // Ignore empty entries or invalid nested scene references
                if (enemyPrefabs[i] != null && enemyPrefabs[i].scene.rootCount == 0)
                {
                    validPrefabs.Add(enemyPrefabs[i]);
                }
            }
        }

        // Disable stray duplicate spawner instances with empty prefab lists
        if (validPrefabs.Count == 0 || player == null)
        {
            enabled = false;
            return;
        }

        // Clamp legacy slow serialized values (e.g. old 2.0s / radius 6) into snappy Survivors tuning
        baseSpawnRate = Mathf.Min(baseSpawnRate, 1.1f);
        minSpawnRate = Mathf.Min(minSpawnRate, 0.24f);
        spawnRadius = Mathf.Max(spawnRadius, 10.5f);

        lastPlayerPos = player.position;

        // Prewarm object pools for smooth frame pacing
        var pool = PoolManager.EnsureInstance();
        for (int i = 0; i < validPrefabs.Count; i++)
        {
            pool.Prewarm(validPrefabs[i], prewarmPerPrefab);
        }

        RecalculateSpawnRate();

        // Immediate opening pack so gameplay feels lively within 0.5 seconds!
        SpawnPack(4);
        spawnRoutine = StartCoroutine(SpawnerLoop());
    }

    private void Update()
    {
        if (player == null) return;
        transform.position = player.position;

        Vector3 delta = player.position - lastPlayerPos;
        if (delta.sqrMagnitude > 0.0004f)
        {
            playerTravelDir = ((Vector2)delta).normalized;
            lastPlayerPos = player.position;
        }

        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return;

        // Periodic Horde Encirclement Surge (paused while preparing/fighting boss)
        if (!isSpawningPaused)
        {
            hordeTimer += Time.deltaTime;
            if (hordeTimer >= hordeSurgeInterval)
            {
                hordeTimer = 0f;
                SpawnEncirclementHorde(Mathf.Min(16, 8 + currentWave * 2));
            }
        }

        // Recycle far-behind stragglers ahead of the player (tighter pull during boss clear phase so none hide off-screen!)
        recycleTimer += Time.deltaTime;
        if (recycleTimer >= (isSpawningPaused ? 0.6f : 1.25f))
        {
            recycleTimer = 0f;
            RecycleDistantStragglers(isSpawningPaused ? 13f : stragglerRecycleDistance);
        }
    }

    public void SetWave(int wave)
    {
        currentWave = Mathf.Max(1, wave);
        RecalculateSpawnRate();
    }

    private void RecalculateSpawnRate()
    {
        float timeMinutes = GamaManager.Instance != null ? GamaManager.Instance.ElapsedRunTime / 60f : 0f;
        float rate = baseSpawnRate - (currentWave - 1) * 0.11f - timeMinutes * 0.12f;
        currentSpawnRate = Mathf.Max(minSpawnRate, rate);
    }

    private int GetTotalActiveEnemies()
    {
        return EnemyMelee.ActiveInstances.Count + EnemyRange.ActiveInstances.Count;
    }

    private float GetDynamicSpawnRadius()
    {
        if (cachedMainCam == null) cachedMainCam = Camera.main;
        if (cachedMainCam != null && cachedMainCam.orthographic)
        {
            float halfH = cachedMainCam.orthographicSize;
            float halfW = halfH * cachedMainCam.aspect;
            float diag = Mathf.Sqrt(halfW * halfW + halfH * halfH);
            return Mathf.Max(spawnRadius, diag + 2.2f);
        }
        return spawnRadius;
    }

    private IEnumerator SpawnerLoop()
    {
        while (true)
        {
            RecalculateSpawnRate();
            yield return new WaitForSeconds(currentSpawnRate);

            if (isSpawningPaused) continue;
            if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) continue;

            int packSize = Mathf.Clamp(1 + (currentWave / 2) + (Random.value < 0.35f ? 1 : 0), 2, 6);
            SpawnPack(packSize);
        }
    }

    private void SpawnPack(int count)
    {
        if (validPrefabs.Count == 0 || player == null) return;

        int active = GetTotalActiveEnemies();
        int budget = maxActiveEnemies - active;
        if (budget <= 0) return;

        int toSpawn = Mathf.Min(count, budget);
        float radius = GetDynamicSpawnRadius();

        // Pick a cluster direction slightly biased toward player travel direction
        Vector2 clusterDir = Random.value < 0.55f
            ? (playerTravelDir + Random.insideUnitCircle * 0.85f).normalized
            : Random.insideUnitCircle.normalized;
        if (clusterDir.sqrMagnitude < 0.01f) clusterDir = Vector2.right;

        Vector3 clusterCenter = player.position + (Vector3)(clusterDir * radius);
        GameObject prefab = PickEnemyPrefabForWave();

        for (int i = 0; i < toSpawn; i++)
        {
            Vector3 jitter = (Vector3)(Random.insideUnitCircle * 1.4f);
            SpawnSingleEnemy(prefab, clusterCenter + jitter);
        }
    }

    private void SpawnEncirclementHorde(int count)
    {
        if (validPrefabs.Count == 0 || player == null) return;

        int budget = maxActiveEnemies - GetTotalActiveEnemies();
        int toSpawn = Mathf.Min(count, budget);
        if (toSpawn <= 0) return;

        float radius = GetDynamicSpawnRadius() + 1.5f;
        GameObject prefab = PickEnemyPrefabForWave();

        for (int i = 0; i < toSpawn; i++)
        {
            float angle = (360f / toSpawn) * i * Mathf.Deg2Rad;
            Vector3 pos = player.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            SpawnSingleEnemy(prefab, pos);
        }
    }

    private GameObject PickEnemyPrefabForWave()
    {
        // Progressive unlock: starts with first 2-3 enemy types, unlocks full roster by wave 5
        int unlockedCount = Mathf.Clamp(2 + currentWave, 1, validPrefabs.Count);
        int idx = Random.Range(0, unlockedCount);
        return validPrefabs[idx];
    }

    private void SpawnSingleEnemy(GameObject prefab, Vector3 pos)
    {
        if (prefab == null) return;
        GameObject enemy = PoolManager.EnsureInstance().Spawn(prefab, pos, Quaternion.identity);
        if (enemy == null) return;

        if (!enemy.CompareTag("Enemy")) enemy.tag = "Enemy";

        if (enemy.TryGetComponent<EnemyMelee>(out var melee))
        {
            melee.ApplyWaveScaling(currentWave);
        }
        else if (enemy.TryGetComponent<EnemyRange>(out var range))
        {
            range.ApplyWaveScaling(currentWave);
        }
    }

    private void RecycleDistantStragglers(float maxDistance)
    {
        if (player == null) return;
        float sqrThreshold = maxDistance * maxDistance;
        float radius = isSpawningPaused ? 8.5f : GetDynamicSpawnRadius();

        void RelocateIfFar(Transform enemyTransform)
        {
            if (enemyTransform == null) return;
            if ((enemyTransform.position - player.position).sqrMagnitude <= sqrThreshold) return;

            Vector2 forwardDir = (playerTravelDir + Random.insideUnitCircle * 0.65f).normalized;
            if (forwardDir.sqrMagnitude < 0.01f) forwardDir = Random.insideUnitCircle.normalized;
            enemyTransform.position = player.position + (Vector3)(forwardDir * radius);
        }

        for (int i = 0; i < EnemyMelee.ActiveInstances.Count; i++)
        {
            var e = EnemyMelee.ActiveInstances[i];
            if (e != null && e.IsAlive) RelocateIfFar(e.transform);
        }
        for (int i = 0; i < EnemyRange.ActiveInstances.Count; i++)
        {
            var e = EnemyRange.ActiveInstances[i];
            if (e != null && e.IsAlive) RelocateIfFar(e.transform);
        }
    }
}
