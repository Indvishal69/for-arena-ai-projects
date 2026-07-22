using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// CustomerSpawner.cs - Manages customer spawning with configurable
/// intervals, max capacity, and difficulty scaling.
/// 
/// Features:
/// - Spawns customers at configurable intervals
/// - Scales spawn rate with store level and reputation
/// - VIP customer spawns with low probability
/// - Ensures max customer limit isn't exceeded
/// - Entrance and exit position management
/// </summary>
public class CustomerSpawner : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<CustomerAI> OnCustomerSpawned;
    public event Action<int> OnActiveCustomerCountChanged;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Spawn Settings")]
    [SerializeField] private GameObject customerPrefab;
    [SerializeField] private GameObject vipCustomerPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform entrancePoint;
    [SerializeField] private Transform exitPoint;

    [Header("Timing")]
    [SerializeField] private float baseSpawnInterval = Constants.CUSTOMER_BASE_SPAWN_INTERVAL;
    [SerializeField] private float minSpawnInterval = Constants.CUSTOMER_MIN_SPAWN_INTERVAL;
    [SerializeField] private int maxCustomersInStore = Constants.CUSTOMER_MAX_IN_STORE;

    [Header("VIP")]
    [SerializeField] private float vipChance = Constants.VIP_CUSTOMER_CHANCE;

    [Header("Difficulty Scaling")]
    [SerializeField] private AnimationCurve spawnRateCurve = AnimationCurve.Linear(0, 1, 50, 0.2f);
    // At level 0: normal rate. At level 50: 20% of original interval

    [Header("Visual")]
    [SerializeField] private Transform customerParent; // Where spawned customers go
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private List<CustomerAI> _activeCustomers = new List<CustomerAI>();
    private Coroutine _spawnCoroutine;
    private float _currentSpawnInterval;
    private bool _isSpawning;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int ActiveCustomerCount => _activeCustomers.Count;
    public bool IsAtMaxCapacity => _activeCustomers.Count >= maxCustomersInStore;
    public List<CustomerAI> ActiveCustomers => _activeCustomers;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        InitializeSpawner();
    }

    private void OnEnable()
    {
        if (_spawnCoroutine != null)
            _spawnCoroutine = StartCoroutine(SpawnRoutine());
    }

    private void OnDisable()
    {
        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = null;
        }
    }

    /// <summary>
    /// Initializes spawner settings and starts spawning.
    /// </summary>
    private void InitializeSpawner()
    {
        // Create parent for customers if none assigned
        if (customerParent == null)
        {
            GameObject parent = new GameObject("ActiveCustomers");
            parent.transform.SetParent(transform);
            customerParent = parent.transform;
        }

        // Auto-assign spawn/entrance/exit points if not set
        if (spawnPoint == null)
        {
            GameObject sp = new GameObject("SpawnPoint");
            sp.transform.SetParent(transform);
            sp.transform.localPosition = new Vector3(-8f, 0f, 0f);
            spawnPoint = sp.transform;
        }

        if (entrancePoint == null)
        {
            GameObject ep = new GameObject("EntrancePoint");
            ep.transform.SetParent(transform);
            ep.transform.localPosition = new Vector3(-4f, 0f, 0f);
            entrancePoint = ep.transform;
        }

        if (exitPoint == null)
        {
            GameObject xp = new GameObject("ExitPoint");
            xp.transform.SetParent(transform);
            xp.transform.localPosition = new Vector3(4f, -3f, 0f);
            exitPoint = xp.transform;
        }

        // Calculate initial spawn interval
        UpdateSpawnInterval(1);

        // Start spawning
        if (GameManager.Instance != null && 
            GameManager.Instance.CurrentState == GameManager.GameState.Playing)
        {
            _spawnCoroutine = StartCoroutine(SpawnRoutine());
        }
    }
    #endregion

    #region ─── SPAWNING ────────────────────────────────────────
    /// <summary>
    /// Coroutine that spawns customers at calculated intervals.
    /// </summary>
    private IEnumerator SpawnRoutine()
    {
        _isSpawning = true;

        // Initial delay before first customer
        yield return new WaitForSeconds(2f);

        while (_isSpawning)
        {
            // Don't spawn if game is paused or at capacity
            if (GameManager.Instance != null &&
                GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }

            if (!IsAtMaxCapacity)
            {
                SpawnCustomer();
            }

            yield return new WaitForSeconds(_currentSpawnInterval);
        }
    }

    /// <summary>
    /// Spawns a single customer. VIP chance is rolled.
    /// </summary>
    private void SpawnCustomer()
    {
        bool isVIP = UnityEngine.Random.value < vipChance;
        GameObject prefabToUse = isVIP && vipCustomerPrefab != null 
            ? vipCustomerPrefab 
            : customerPrefab;

        if (prefabToUse == null)
        {
            Debug.LogError("[CustomerSpawner] No customer prefab assigned!");
            return;
        }

        // Spawn from pool or instantiate
        GameObject customerObj = GameManager.Instance?.ObjectPool?.Spawn(
            prefabToUse,
            spawnPoint.position,
            Quaternion.identity,
            customerParent
        );

        if (customerObj == null)
        {
            customerObj = Instantiate(prefabToUse, spawnPoint.position, Quaternion.identity, customerParent);
        }

        CustomerAI customer = customerObj.GetComponent<CustomerAI>();
        if (customer != null)
        {
            // Initialize with random product preference
            ProductData.ProductCategory[] categories = (ProductData.ProductCategory[])
                System.Enum.GetValues(typeof(ProductData.ProductCategory));
            ProductData.ProductCategory randomCategory = categories[
                UnityEngine.Random.Range(0, (int)ProductData.ProductCategory.Count)
            ];

            customer.Initialize(this, isVIP, randomCategory);

            _activeCustomers.Add(customer);
            OnCustomerSpawned?.Invoke(customer);
            OnActiveCustomerCountChanged?.Invoke(_activeCustomers.Count);

            // Subscribe to leave event
            customer.OnCustomerLeft += OnCustomerLeftStore;

            Debug.Log($"[CustomerSpawner] Spawned customer. Active: {_activeCustomers.Count}" +
                      $"{(isVIP ? " (VIP!)" : "")}");
        }
    }

    /// <summary>
    /// Called when a customer leaves the store.
    /// </summary>
    private void OnCustomerLeftStore(CustomerAI customer)
    {
        if (_activeCustomers.Contains(customer))
        {
            _activeCustomers.Remove(customer);
            OnActiveCustomerCountChanged?.Invoke(_activeCustomers.Count);
        }
    }
    #endregion

    #region ─── DIFFICULTY SCALING ──────────────────────────────
    /// <summary>
    /// Updates spawn interval based on player level and reputation.
    /// Higher levels = more customers, faster spawning.
    /// </summary>
    public void UpdateSpawnInterval(int playerLevel)
    {
        float curveValue = spawnRateCurve.Evaluate(playerLevel);
        _currentSpawnInterval = Mathf.Max(
            minSpawnInterval,
            baseSpawnInterval * curveValue
        );

        // Reputation bonus: 5-star stores get even more customers
        if (GameManager.Instance?.StoreReputation != null)
        {
            float repBonus = GameManager.Instance.StoreReputation.GetStarRating() * 0.1f;
            _currentSpawnInterval *= (1f - repBonus);
        }

        // Cap max customers based on store expansion level
        maxCustomersInStore = Constants.CUSTOMER_MAX_IN_STORE + 
                              (GameManager.Instance?.UnlockManager?.GetExpansionLevel() ?? 0) * 5;

        Debug.Log($"[CustomerSpawner] Spawn interval: {_currentSpawnInterval:F1}s, " +
                  $"Max: {maxCustomersInStore}");
    }

    /// <summary>
    /// Triggers a rush of customers (e.g., during SALE event).
    /// </summary>
    public void TriggerCustomerRush(float duration, float rushMultiplier = 0.3f)
    {
        StartCoroutine(CustomerRushRoutine(duration, rushMultiplier));
    }

    private IEnumerator CustomerRushRoutine(float duration, float multiplier)
    {
        float originalInterval = _currentSpawnInterval;
        _currentSpawnInterval *= multiplier;

        // Spawn extra customers immediately
        int extra = UnityEngine.Random.Range(3, 6);
        for (int i = 0; i < extra && !IsAtMaxCapacity; i++)
        {
            SpawnCustomer();
            yield return new WaitForSeconds(0.5f);
        }

        yield return new WaitForSeconds(duration);

        _currentSpawnInterval = originalInterval;
    }

    /// <summary>
    /// Pauses or resumes customer spawning.
    /// </summary>
    public void SetSpawningEnabled(bool enabled)
    {
        _isSpawning = enabled;
        if (enabled && _spawnCoroutine == null)
        {
            _spawnCoroutine = StartCoroutine(SpawnRoutine());
        }
        else if (!enabled && _spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = null;
        }
    }
    #endregion

    #region ─── POSITION HELPERS ────────────────────────────────
    /// <summary>
    /// Returns the entrance position where customers walk in.
    /// </summary>
    public Vector3 GetEntrancePosition()
    {
        return entrancePoint != null ? entrancePoint.position : transform.position;
    }

    /// <summary>
    /// Returns the exit position where customers leave.
    /// </summary>
    public Vector3 GetExitPosition()
    {
        return exitPoint != null ? exitPoint.position : transform.position;
    }

    /// <summary>
    /// Returns the spawn point where customers are instantiated.
    /// </summary>
    public Vector3 GetSpawnPosition()
    {
        return spawnPoint != null ? spawnPoint.position : transform.position;
    }
    #endregion

    #region ─── CLEANUP ─────────────────────────────────────────
    /// <summary>
    /// Removes all customers from the store (e.g., on game end).
    /// </summary>
    public void RemoveAllCustomers()
    {
        foreach (var customer in _activeCustomers.ToArray())
        {
            if (customer != null)
                customer.ForceRemove();
        }
        _activeCustomers.Clear();
        OnActiveCustomerCountChanged?.Invoke(0);
    }

    private void OnDestroy()
    {
        if (_spawnCoroutine != null)
            StopCoroutine(_spawnCoroutine);
    }
    #endregion
}
