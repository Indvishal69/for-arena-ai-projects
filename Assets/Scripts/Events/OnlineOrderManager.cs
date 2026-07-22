using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// OnlineOrderManager.cs - Handles online order deliveries.
/// Phone rings in-store, player must pack items, delivery boy takes package.
/// 
/// Unlocked at Level 18.
/// </summary>
public class OnlineOrderManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnOrderReceived;
    public event Action OnOrderPacked;
    public event Action<int> OnOrderDelivered; // Payment amount
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Order Settings")]
    [SerializeField] private float orderIntervalMin = 60f; // 1 minute
    [SerializeField] private float orderIntervalMax = 180f; // 3 minutes
    [SerializeField] private int minPayout = 100;
    [SerializeField] private int maxPayout = 5000;
    [SerializeField] private int requiredLevel = 18;

    [Header("Visual")]
    [SerializeField] private GameObject phoneRingIndicator;
    [SerializeField] private GameObject orderUIPrefab;
    [SerializeField] private GameObject packagePrefab;

    [Header("Audio")]
    [SerializeField] private AudioClip phoneRingSound;
    [SerializeField] private AudioClip orderCompleteSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Coroutine _orderGenerationRoutine;
    private bool _hasPendingOrder;
    private bool _isOrderPacked;
    private int _currentPayout;
    private string _currentOrderDescription;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool HasPendingOrder() => _hasPendingOrder;
    public bool IsOrderPacked => _isOrderPacked;
    public int CurrentPayout => _currentPayout;
    public bool IsAvailable => 
        GameManager.Instance?.LevelSystem?.CurrentLevel >= requiredLevel;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        if (IsAvailable)
        {
            _orderGenerationRoutine = StartCoroutine(OrderGenerationRoutine());
        }
    }

    private void OnEnable()
    {
        if (IsAvailable && _orderGenerationRoutine == null)
        {
            _orderGenerationRoutine = StartCoroutine(OrderGenerationRoutine());
        }
    }

    private void OnDisable()
    {
        if (_orderGenerationRoutine != null)
        {
            StopCoroutine(_orderGenerationRoutine);
            _orderGenerationRoutine = null;
        }
    }
    #endregion

    #region ─── ORDER GENERATION ────────────────────────────────
    /// <summary>
    /// Generates random orders at intervals.
    /// </summary>
    private IEnumerator OrderGenerationRoutine()
    {
        while (true)
        {
            float delay = UnityEngine.Random.Range(orderIntervalMin, orderIntervalMax);
            yield return new WaitForSeconds(delay);

            if (!_hasPendingOrder && IsAvailable)
            {
                GenerateOrder();
            }
        }
    }

    /// <summary>
    /// Creates a new online order.
    /// </summary>
    private void GenerateOrder()
    {
        _hasPendingOrder = true;
        _isOrderPacked = false;
        _currentPayout = UnityEngine.Random.Range(minPayout, maxPayout);

        // Generate random order description
        string[] items = { "T-Shirts x3", "Jeans x2", "Shoes x1", "Cap x4", "Sunglasses x2", "Premium Set" };
        _currentOrderDescription = $"Order: {items[UnityEngine.Random.Range(0, items.Length)]}";

        // Show phone ring
        if (phoneRingIndicator != null)
            phoneRingIndicator.SetActive(true);

        // Play phone sound
        if (AudioManager.Instance != null && phoneRingSound != null)
            AudioManager.Instance.PlaySFX(phoneRingSound.name);

        OnOrderReceived?.Invoke();
        Debug.Log($"[OnlineOrderManager] New order! Payout: {Constants.CURRENCY_SYMBOL}{_currentPayout}");
    }

    /// <summary>
    /// Player packs the order (interact with packing station).
    /// </summary>
    public void PackOrder()
    {
        if (!_hasPendingOrder || _isOrderPacked) return;

        _isOrderPacked = true;

        if (phoneRingIndicator != null)
            phoneRingIndicator.SetActive(false);

        OnOrderPacked?.Invoke();
        Debug.Log("[OnlineOrderManager] Order packed! Waiting for delivery...");
    }

    /// <summary>
    /// Completes the delivery (called by DeliveryBoyAI).
    /// </summary>
    public void CompleteDelivery()
    {
        if (!_hasPendingOrder || !_isOrderPacked) return;

        _hasPendingOrder = false;

        // Pay player
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(_currentPayout);
        }

        // XP reward
        if (GameManager.Instance?.LevelSystem != null)
            GameManager.Instance.LevelSystem.AddOrderCompletedXP();

        // Sound
        if (AudioManager.Instance != null && orderCompleteSound != null)
            AudioManager.Instance.PlaySFX(orderCompleteSound.name);

        OnOrderDelivered?.Invoke(_currentPayout);
        Debug.Log($"[OnlineOrderManager] Delivery complete! Earned {Constants.CURRENCY_SYMBOL}{_currentPayout}");
    }

    /// <summary>
    /// Dismisses the order (customer cancelled).
    /// </summary>
    public void CancelOrder()
    {
        _hasPendingOrder = false;
        _isOrderPacked = false;

        if (phoneRingIndicator != null)
            phoneRingIndicator.SetActive(false);

        Debug.Log("[OnlineOrderManager] Order cancelled.");
    }
    #endregion
}
