using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// ObjectPool.cs - Generic object pooling system for performance.
/// Used for customers, products, money icons, effects, etc.
/// 
/// Features:
/// - Generic Spawn/Despawn with type safety
/// - Automatic pool growth
/// - Pool categories by tag
/// - Pre-warming for commonly used objects
/// </summary>
public class ObjectPool : MonoBehaviour
{
    #region ─── POOL DEFINITION ─────────────────────────────────
    [System.Serializable]
    public class PoolDefinition
    {
        public string poolTag = "Default";
        public GameObject prefab;
        public int prewarmCount = 5;
        public bool autoExpand = true;
        public int maxSize = 50;
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Pool Definitions")]
    [SerializeField] private PoolDefinition[] poolDefinitions;

    [Header("Default Settings")]
    [SerializeField] private int defaultPoolSize = 10;
    [SerializeField] private Transform poolParent; // Container for pooled objects
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();
    private Dictionary<string, PoolDefinition> _definitions = new Dictionary<string, PoolDefinition>();
    private Dictionary<string, int> _activeCounts = new Dictionary<string, int>();
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        InitializePools();
    }

    /// <summary>
    /// Creates and prewarms all defined pools.
    /// </summary>
    private void InitializePools()
    {
        if (poolParent == null)
        {
            GameObject parent = new GameObject("ObjectPool");
            parent.transform.SetParent(transform);
            poolParent = parent.transform;
        }

        if (poolDefinitions == null) return;

        foreach (var def in poolDefinitions)
        {
            if (def == null || string.IsNullOrEmpty(def.poolTag) || def.prefab == null)
                continue;

            Queue<GameObject> queue = new Queue<GameObject>();
            _pools[def.poolTag] = queue;
            _definitions[def.poolTag] = def;
            _activeCounts[def.poolTag] = 0;

            // Prewarm
            for (int i = 0; i < def.prewarmCount; i++)
            {
                GameObject obj = CreateNewObject(def, false);
                queue.Enqueue(obj);
            }
        }

        Debug.Log($"[ObjectPool] Initialized {_pools.Count} pools.");
    }
    #endregion

    #region ─── SPAWN ───────────────────────────────────────────
    /// <summary>
    /// Spawns an object from the named pool.
    /// </summary>
    public GameObject Spawn(string tag, Vector3 position, Quaternion rotation)
    {
        return Spawn(tag, position, rotation, null);
    }

    /// <summary>
    /// Spawns an object from the named pool with parent.
    /// </summary>
    public GameObject Spawn(string tag, Vector3 position, Quaternion rotation, Transform parent)
    {
        if (!_pools.ContainsKey(tag))
        {
            Debug.LogWarning($"[ObjectPool] Pool '{tag}' doesn't exist. Creating new pool.");
            CreatePoolFromPrefab(tag, null);
        }

        Queue<GameObject> pool = _pools[tag];
        GameObject obj = null;

        // Get from pool or create new
        if (pool.Count > 0)
        {
            obj = pool.Dequeue();
        }
        else if (_definitions.ContainsKey(tag) && _definitions[tag].autoExpand)
        {
            obj = CreateNewObject(_definitions[tag], false);
        }
        else
        {
            Debug.LogWarning($"[ObjectPool] Pool '{tag}' is empty and can't expand.");
            return null;
        }

        // Configure
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        if (parent != null)
            obj.transform.SetParent(parent);

        obj.SetActive(true);

        // Reset components
        IPoolable poolable = obj.GetComponent<IPoolable>();
        poolable?.OnSpawn();

        _activeCounts[tag] = _activeCounts.ContainsKey(tag) ? _activeCounts[tag] + 1 : 1;

        return obj;
    }

    /// <summary>
    /// Spawns an object by passing the prefab directly (auto-registers).
    /// </summary>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        return Spawn(prefab, position, rotation, null);
    }

    /// <summary>
    /// Spawns with a specific parent.
    /// </summary>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent)
    {
        string tag = prefab.name;
        if (!_pools.ContainsKey(tag))
        {
            CreatePoolFromPrefab(tag, prefab);
        }
        return Spawn(tag, position, rotation, parent);
    }

    /// <summary>
    /// Generic spawn that returns the component directly.
    /// </summary>
    public T Spawn<T>(string tag, Vector3 position, Quaternion rotation) where T : Component
    {
        GameObject obj = Spawn(tag, position, rotation);
        return obj != null ? obj.GetComponent<T>() : null;
    }

    /// <summary>
    /// Generic spawn from prefab.
    /// </summary>
    public T Spawn<T>(GameObject prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        GameObject obj = Spawn(prefab, position, rotation);
        return obj != null ? obj.GetComponent<T>() : null;
    }
    #endregion

    #region ─── DESPAWN ─────────────────────────────────────────
    /// <summary>
    /// Returns an object to its pool.
    /// </summary>
    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        // Find the pool this object belongs to
        PooledObject pooled = obj.GetComponent<PooledObject>();
        if (pooled == null || string.IsNullOrEmpty(pooled.PoolTag))
        {
            // Not pooled, just destroy
            Destroy(obj);
            return;
        }

        string tag = pooled.PoolTag;
        if (!_pools.ContainsKey(tag))
        {
            Destroy(obj);
            return;
        }

        // Reset and deactivate
        obj.SetActive(false);
        obj.transform.SetParent(poolParent);

        IPoolable poolable = obj.GetComponent<IPoolable>();
        poolable?.OnDespawn();

        _pools[tag].Enqueue(obj);

        if (_activeCounts.ContainsKey(tag))
            _activeCounts[tag] = Mathf.Max(0, _activeCounts[tag] - 1);
    }

    /// <summary>
    /// Despawns after a delay.
    /// </summary>
    public void DespawnAfterDelay(GameObject obj, float delay)
    {
        StartCoroutine(DespawnDelayedRoutine(obj, delay));
    }

    private IEnumerator DespawnDelayedRoutine(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        Despawn(obj);
    }
    #endregion

    #region ─── POOL MANAGEMENT ─────────────────────────────────
    /// <summary>
    /// Creates a pool from a prefab automatically.
    /// </summary>
    private void CreatePoolFromPrefab(string tag, GameObject prefab)
    {
        PoolDefinition def = new PoolDefinition
        {
            poolTag = tag,
            prefab = prefab,
            prewarmCount = defaultPoolSize,
            autoExpand = true,
            maxSize = 100
        };

        _pools[tag] = new Queue<GameObject>();
        _definitions[tag] = def;
        _activeCounts[tag] = 0;
    }

    /// <summary>
    /// Creates a new pooled object instance.
    /// </summary>
    private GameObject CreateNewObject(PoolDefinition def, bool active)
    {
        if (def?.prefab == null) return null;

        GameObject obj = Instantiate(def.prefab, poolParent);
        obj.name = def.prefab.name;

        // Add PooledObject component
        PooledObject pooled = obj.GetComponent<PooledObject>();
        if (pooled == null)
            pooled = obj.AddComponent<PooledObject>();
        pooled.PoolTag = def.poolTag;

        obj.SetActive(active);
        return obj;
    }

    /// <summary>
    /// Prewarms additional objects for a pool.
    /// </summary>
    public void PrewarmPool(string tag, int count)
    {
        if (!_pools.ContainsKey(tag) || !_definitions.ContainsKey(tag)) return;

        PoolDefinition def = _definitions[tag];
        for (int i = 0; i < count; i++)
        {
            GameObject obj = CreateNewObject(def, false);
            _pools[tag].Enqueue(obj);
        }
    }

    /// <summary>
    /// Gets the number of active (spawned) objects for a pool.
    /// </summary>
    public int GetActiveCount(string tag)
    {
        return _activeCounts.ContainsKey(tag) ? _activeCounts[tag] : 0;
    }

    /// <summary>
    /// Gets the number of available (pooled) objects for a pool.
    /// </summary>
    public int GetAvailableCount(string tag)
    {
        return _pools.ContainsKey(tag) ? _pools[tag].Count : 0;
    }

    /// <summary>
    /// Clears all objects in a pool.
    /// </summary>
    public void ClearPool(string tag)
    {
        if (!_pools.ContainsKey(tag)) return;

        while (_pools[tag].Count > 0)
        {
            GameObject obj = _pools[tag].Dequeue();
            if (obj != null) Destroy(obj);
        }
        _activeCounts[tag] = 0;
    }

    /// <summary>
    /// Clears all pools.
    /// </summary>
    public void ClearAllPools()
    {
        foreach (var tag in _pools.Keys)
        {
            ClearPool(tag);
        }
    }
    #endregion
}

#region ─── POOL INTERFACES ─────────────────────────────────
/// <summary>
/// Interface for poolable objects that need spawn/despawn callbacks.
/// </summary>
public interface IPoolable
{
    void OnSpawn();
    void OnDespawn();
}

/// <summary>
/// Component added to pooled objects to track their pool.
/// </summary>
public class PooledObject : MonoBehaviour
{
    public string PoolTag { get; set; }
}
#endregion
