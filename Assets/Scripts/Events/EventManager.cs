using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// EventManager.cs - Coordinates all random events in the game.
/// Manages event triggers, cooldowns, and probabilities.
/// 
/// Events: Shoplifter, VIP Customer, Delivery Truck, Inspection, Seasonal
/// </summary>
public class EventManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<string> OnEventTriggered; // Event name
    public event Action<string> OnEventCompleted;
    #endregion

    #region ─── EVENT TYPES ─────────────────────────────────────
    public enum GameEventType
    {
        Shoplifter,
        VIPCustomer,
        DeliveryTruck,
        Inspection,
        Seasonal
    }

    [System.Serializable]
    public class GameEventConfig
    {
        public GameEventType eventType;
        public string eventName;
        public float baseProbability = 0.01f; // Per minute
        public float cooldownMinutes = 5f;
        public int minPlayerLevel = 1;
        public bool isEnabled = true;
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Event Configuration")]
    [SerializeField] private GameEventConfig[] eventConfigs;

    [Header("Check Interval")]
    [SerializeField] private float eventCheckInterval = 30f; // Check every 30 seconds

    [Header("References")]
    [SerializeField] private ShoplifterEvent shoplifterEvent;
    [SerializeField] private SaleEvent saleEvent;
    [SerializeField] private DeliveryEvent deliveryEvent;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Dictionary<GameEventType, DateTime> _lastTriggered = new Dictionary<GameEventType, DateTime>();
    private Coroutine _eventCheckRoutine;
    private bool _isEventActive;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsEventActive => _isEventActive;
    public SaleEvent SaleEvent => saleEvent;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        InitializeEvents();
        _eventCheckRoutine = StartCoroutine(EventCheckRoutine());
    }

    private void OnDestroy()
    {
        if (_eventCheckRoutine != null)
            StopCoroutine(_eventCheckRoutine);
    }

    /// <summary>
    /// Initializes event configurations.
    /// </summary>
    private void InitializeEvents()
    {
        if (eventConfigs == null || eventConfigs.Length == 0)
        {
            eventConfigs = new GameEventConfig[]
            {
                new GameEventConfig { eventType = GameEventType.Shoplifter, eventName = "Shoplifter!", baseProbability = 0.05f, cooldownMinutes = 3f, minPlayerLevel = 10 },
                new GameEventConfig { eventType = GameEventType.VIPCustomer, eventName = "VIP Customer!", baseProbability = 0.02f, cooldownMinutes = 2f, minPlayerLevel = 1 },
                new GameEventConfig { eventType = GameEventType.DeliveryTruck, eventName = "Delivery Arrived!", baseProbability = 0.03f, cooldownMinutes = 4f, minPlayerLevel = 1 },
                new GameEventConfig { eventType = GameEventType.Inspection, eventName = "Store Inspection!", baseProbability = 0.01f, cooldownMinutes = 10f, minPlayerLevel = 5 },
            };
        }

        // Find references if not assigned
        if (shoplifterEvent == null)
            shoplifterEvent = FindObjectOfType<ShoplifterEvent>();
        if (saleEvent == null)
            saleEvent = FindObjectOfType<SaleEvent>();
        if (deliveryEvent == null)
            deliveryEvent = FindObjectOfType<DeliveryEvent>();
    }
    #endregion

    #region ─── EVENT CHECKING ─────────────────────────────────
    /// <summary>
    /// Periodically checks if random events should trigger.
    /// </summary>
    private IEnumerator EventCheckRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(eventCheckInterval);

            if (_isEventActive) continue;
            if (GameManager.Instance?.CurrentState != GameManager.GameState.Playing) continue;

            CheckAndTriggerEvents();
        }
    }

    /// <summary>
    /// Checks each event type and triggers if conditions are met.
    /// </summary>
    private void CheckAndTriggerEvents()
    {
        if (eventConfigs == null) return;

        foreach (var config in eventConfigs)
        {
            if (!config.isEnabled) continue;

            // Check player level requirement
            int playerLevel = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1;
            if (playerLevel < config.minPlayerLevel) continue;

            // Check cooldown
            if (_lastTriggered.ContainsKey(config.eventType))
            {
                double minutesSinceLast = (DateTime.Now - _lastTriggered[config.eventType]).TotalMinutes;
                if (minutesSinceLast < config.cooldownMinutes) continue;
            }

            // Probability roll
            float roll = UnityEngine.Random.value;
            float probabilityPerCheck = config.baseProbability * (eventCheckInterval / 60f);

            if (roll < probabilityPerCheck)
            {
                TriggerEvent(config.eventType);
                _lastTriggered[config.eventType] = DateTime.Now;
                break; // Only one event at a time
            }
        }
    }

    /// <summary>
    /// Triggers a specific event type.
    /// </summary>
    public void TriggerEvent(GameEventType eventType)
    {
        _isEventActive = true;

        switch (eventType)
        {
            case GameEventType.Shoplifter:
                shoplifterEvent?.TriggerEvent();
                shoplifterEvent.OnShoplifterCaught += OnEventEnd;
                shoplifterEvent.OnShoplifterEscaped += OnEventEnd;
                break;

            case GameEventType.DeliveryTruck:
                deliveryEvent?.TriggerDelivery();
                deliveryEvent.OnDeliveryCompleted += OnEventEnd;
                break;

            case GameEventType.Inspection:
                StartCoroutine(InspectionRoutine());
                break;
        }

        string eventName = GetEventConfig(eventType)?.eventName ?? eventType.ToString();
        OnEventTriggered?.Invoke(eventName);
        Debug.Log($"[EventManager] Event triggered: {eventName}");
    }

    private void OnEventEnd()
    {
        _isEventActive = false;
        OnEventCompleted?.Invoke("Event completed");

        // Unsubscribe
        if (shoplifterEvent != null)
        {
            shoplifterEvent.OnShoplifterCaught -= OnEventEnd;
            shoplifterEvent.OnShoplifterEscaped -= OnEventEnd;
        }
        if (deliveryEvent != null)
            deliveryEvent.OnDeliveryCompleted -= OnEventEnd;
    }

    /// <summary>
    /// Inspection event: government inspector checks the store.
    /// </summary>
    private IEnumerator InspectionRoutine()
    {
        Debug.Log("[EventManager] Store inspection started!");

        // Wait for inspection to complete
        yield return new WaitForSeconds(5f);

        // Check if store is clean and stocked
        bool isClean = true;
        bool isStocked = true;

        // Check shelves
        ShelfManager[] shelves = FindObjectsByType<ShelfManager>(FindObjectsSortMode.None);
        foreach (var shelf in shelves)
        {
            if (!shelf.IsLocked() && shelf.IsEmpty())
            {
                isStocked = false;
                break;
            }
        }

        // Check reputation
        int stars = GameManager.Instance?.StoreReputation?.GetStarRating() ?? 1;

        if (isClean && isStocked && stars >= 3)
        {
            // Pass inspection
            if (GameManager.Instance?.MoneyManager != null)
                GameManager.Instance.MoneyManager.AddCoins(1000);
            if (GameManager.Instance?.StoreReputation != null)
                GameManager.Instance.StoreReputation.AddReputation(20);

            Debug.Log("[EventManager] Inspection passed! +₹1000 bonus!");
        }
        else
        {
            // Fail inspection
            if (GameManager.Instance?.MoneyManager != null)
                GameManager.Instance.MoneyManager.SpendCoins(500);
            if (GameManager.Instance?.StoreReputation != null)
                GameManager.Instance.StoreReputation.AddReputation(-20);

            Debug.Log("[EventManager] Inspection failed! -₹500 fine!");
        }

        _isEventActive = false;
    }
    #endregion

    #region ─── HELPERS ─────────────────────────────────────────
    /// <summary>
    /// Gets the config for an event type.
    /// </summary>
    public GameEventConfig GetEventConfig(GameEventType type)
    {
        foreach (var config in eventConfigs)
        {
            if (config.eventType == type)
                return config;
        }
        return null;
    }

    /// <summary>
    /// Manually triggers a shoplifter event (for testing).
    /// </summary>
    public void DebugTriggerShoplifter()
    {
        TriggerEvent(GameEventType.Shoplifter);
    }

    /// <summary>
    /// Manually triggers a delivery event (for testing).
    /// </summary>
    public void DebugTriggerDelivery()
    {
        TriggerEvent(GameEventType.DeliveryTruck);
    }
    #endregion
}
