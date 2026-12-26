using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    private readonly Dictionary<int, ObjectPool<GameObject>> pools = new Dictionary<int, ObjectPool<GameObject>>();
    private readonly Dictionary<int, int> instanceToPrefabId = new Dictionary<int, int>();
    private readonly Dictionary<int, Transform> poolParents = new Dictionary<int, Transform>();
    private readonly Dictionary<int, IPoolable[]> cachedPoolables = new Dictionary<int, IPoolable[]>();
    private readonly HashSet<int> activeInstances = new HashSet<int>();

    [SerializeField] private int defaultCapacity = 16;
    [SerializeField] private int maxPoolSize = 250;

    public static PoolManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        var existing = FindFirstObjectByType<PoolManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        var go = new GameObject("PoolManager");
        Instance = go.AddComponent<PoolManager>();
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
    }

    private void OnEnable()
    {
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        pools.Clear();
        instanceToPrefabId.Clear();
        poolParents.Clear();
        cachedPoolables.Clear();
        activeInstances.Clear();
    }

    private void OnSceneUnloaded(Scene scene)
    {
        pools.Clear();
        instanceToPrefabId.Clear();
        poolParents.Clear();
        cachedPoolables.Clear();
        activeInstances.Clear();
    }

    private ObjectPool<GameObject> GetOrCreatePool(GameObject prefab)
    {
        int prefabId = prefab.GetInstanceID();
        if (pools.TryGetValue(prefabId, out var existingPool))
        {
            return existingPool;
        }

        var parentGo = new GameObject($"Pool_{prefab.name}");
        parentGo.transform.SetParent(transform, false);
        poolParents[prefabId] = parentGo.transform;

        ObjectPool<GameObject> pool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                var obj = Instantiate(prefab, parentGo.transform);
                obj.name = prefab.name;
                int id = obj.GetInstanceID();
                instanceToPrefabId[id] = prefabId;
                cachedPoolables[id] = obj.GetComponents<IPoolable>();
                obj.SetActive(false);
                return obj;
            },
            actionOnGet: obj =>
            {
                if (obj == null) return;
                activeInstances.Add(obj.GetInstanceID());
                // Do NOT activate or notify here; Spawn() positions the object FIRST,
                // then activates and invokes IPoolable.OnSpawnFromPool().
            },
            actionOnRelease: obj =>
            {
                if (obj == null) return;
                activeInstances.Remove(obj.GetInstanceID());
                NotifyReturn(obj);
                obj.SetActive(false);
                if (poolParents.TryGetValue(prefabId, out var p) && p != null)
                {
                    obj.transform.SetParent(p, false);
                }
            },
            actionOnDestroy: obj =>
            {
                if (obj == null) return;
                int id = obj.GetInstanceID();
                activeInstances.Remove(id);
                instanceToPrefabId.Remove(id);
                cachedPoolables.Remove(id);
                Destroy(obj);
            },
            collectionCheck: false,
            defaultCapacity: defaultCapacity,
            maxSize: maxPoolSize
        );

        pools[prefabId] = pool;
        return pool;
    }

    public void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0) return;

        var pool = GetOrCreatePool(prefab);
        var temp = new List<GameObject>(count);
        for (int i = 0; i < count; i++)
        {
            temp.Add(pool.Get());
        }
        for (int i = 0; i < temp.Count; i++)
        {
            pool.Release(temp[i]);
        }
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null) return null;

        var pool = GetOrCreatePool(prefab);
        GameObject obj = pool.Get();

        int guard = 0;
        while (obj == null && guard++ < 8)
        {
            obj = pool.Get();
        }
        if (obj == null) return null;

        if (parent != null)
        {
            obj.transform.SetParent(parent, false);
        }
        else if (poolParents.TryGetValue(prefab.GetInstanceID(), out var p) && p != null)
        {
            obj.transform.SetParent(p, false);
        }

        // Set position & rotation BEFORE activating and calling OnSpawnFromPool!
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        NotifySpawn(obj);
        return obj;
    }

    public void Despawn(GameObject instance)
    {
        if (instance == null) return;

        int id = instance.GetInstanceID();
        if (instanceToPrefabId.TryGetValue(id, out int prefabId) && pools.TryGetValue(prefabId, out var pool))
        {
            if (!activeInstances.Contains(id))
            {
                return;
            }
            pool.Release(instance);
            return;
        }

        Destroy(instance);
    }

    public bool IsPooled(GameObject instance)
    {
        return instance != null && instanceToPrefabId.ContainsKey(instance.GetInstanceID());
    }

    private void NotifySpawn(GameObject obj)
    {
        if (obj == null) return;
        int id = obj.GetInstanceID();
        if (!cachedPoolables.TryGetValue(id, out var poolables))
        {
            poolables = obj.GetComponents<IPoolable>();
            cachedPoolables[id] = poolables;
        }
        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnSpawnFromPool();
        }
    }

    private void NotifyReturn(GameObject obj)
    {
        if (obj == null) return;
        int id = obj.GetInstanceID();
        if (!cachedPoolables.TryGetValue(id, out var poolables))
        {
            poolables = obj.GetComponents<IPoolable>();
            cachedPoolables[id] = poolables;
        }
        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnReturnToPool();
        }
    }
}
