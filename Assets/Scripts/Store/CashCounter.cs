using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// CashCounter.cs - Manages the cash register/counter.
/// Handles customer serving queue, money collection, and auto-serve
/// when a cashier staff is present.
/// 
/// Features:
/// - Queue management via CustomerQueue reference
/// - Manual collection by player
/// - Auto-collection by cashier staff
/// - Money drop animation
/// - Pending money tracking
/// </summary>
public class CashCounter : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<int> OnMoneyDropped;
    public event Action<int> OnMoneyCollected;
    public event Action<CustomerAI> OnCustomerServed;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Counter Settings")]
    [SerializeField] private string counterName = "Main Counter";
    [SerializeField] private bool isOpen = true;
    [SerializeField] private int requiredLevel = 1;

    [Header("Queue")]
    [SerializeField] private CustomerQueue customerQueue;
    [SerializeField] private Transform servePosition; // Where customer stands to be served

    [Header("Money")]
    [SerializeField] private Transform moneyDropPoint; // Where money visuals appear
    [SerializeField] private GameObject moneyPickupPrefab; // Physical money on counter
    [SerializeField] private float moneyCollectRadius = 1.5f;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer counterSprite;
    [SerializeField] private GameObject openIndicator;
    [SerializeField] private ParticleSystem moneyEffect;

    [Header("Staff")]
    [SerializeField] private Transform cashierStandPosition; // Where cashier stands
    [SerializeField] private float autoServeDelay = 1f;

    [Header("Upgrade")]
    [SerializeField] private int upgradeLevel = 1;
    [SerializeField] private int upgradeCost = 2000;
    [SerializeField] private int maxUpgradeLevel = 5;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private int _pendingMoney = 0;
    private List<GameObject> _moneyPickups = new List<GameObject>();
    private Coroutine _autoServeCoroutine;
    private bool _hasCashier;
    private CashierAI _assignedCashier;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public string CounterName => counterName;
    public int PendingMoney => _pendingMoney;
    public bool IsOpen() => isOpen;
    public bool HasCashier() => _hasCashier && _assignedCashier != null;
    public CustomerQueue GetQueue() => customerQueue;
    public Vector3 GetQueueEndPosition() => 
        customerQueue != null ? customerQueue.GetEndPosition() : transform.position + Vector3.right * 3f;
    public int CurrentUpgradeLevel => upgradeLevel;
    public int UpgradeCost => upgradeCost;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        if (customerQueue == null)
            customerQueue = GetComponentInChildren<CustomerQueue>();

        if (customerQueue == null)
        {
            GameObject qObj = new GameObject($"{counterName}_Queue");
            qObj.transform.SetParent(transform);
            customerQueue = qObj.AddComponent<CustomerQueue>();
        }

        if (servePosition == null)
            servePosition = transform;

        if (moneyDropPoint == null)
            moneyDropPoint = transform;

        // Update visuals
        if (openIndicator != null)
            openIndicator.SetActive(isOpen);
    }
    #endregion

    #region ─── QUEUE & SERVING ─────────────────────────────────
    /// <summary>
    /// Serves the next customer in the queue.
    /// Called by player interaction or cashier AI.
    /// </summary>
    public void ServeNextCustomer()
    {
        if (!isOpen || customerQueue.IsEmpty) return;

        CustomerAI customer = customerQueue.Dequeue();
        if (customer != null)
        {
            StartCoroutine(ServeCustomerRoutine(customer));
        }
    }

    /// <summary>
    /// Customer serving routine with animation timing.
    /// </summary>
    private IEnumerator ServeCustomerRoutine(CustomerAI customer)
    {
        // Move customer to serve position
        if (customer != null)
        {
            yield return customer.MoveToPosition(servePosition.position);
        }

        // Play serve effects
        if (moneyEffect != null)
            moneyEffect.Play();

        // The customer's state machine handles payment logic
        OnCustomerServed?.Invoke(customer);
    }

    /// <summary>
    /// Drops money on the counter for the player to collect.
    /// </summary>
    public void DropMoney(int amount)
    {
        if (amount <= 0) return;

        _pendingMoney += amount;
        OnMoneyDropped?.Invoke(amount);

        // Spawn money pickup visual
        if (moneyPickupPrefab != null && moneyDropPoint != null)
        {
            GameObject moneyObj = Instantiate(
                moneyPickupPrefab,
                moneyDropPoint.position + Vector3.up * 0.5f,
                Quaternion.identity,
                moneyDropPoint
            );
            _moneyPickups.Add(moneyObj);

            // Start floating animation
            StartCoroutine(MoneyFloatAnimation(moneyObj));
        }

        Debug.Log($"[CashCounter] Dropped {Constants.CURRENCY_SYMBOL}{amount}. Total pending: {Constants.CURRENCY_SYMBOL}{_pendingMoney}");
    }

    /// <summary>
    /// Collects all pending money from this counter.
    /// Returns the amount collected.
    /// </summary>
    public int CollectAllMoney()
    {
        int collected = _pendingMoney;
        _pendingMoney = 0;

        // Clean up money visuals
        foreach (var money in _moneyPickups)
        {
            if (money != null) Destroy(money);
        }
        _moneyPickups.Clear();

        if (collected > 0)
            OnMoneyCollected?.Invoke(collected);

        return collected;
    }

    /// <summary>
    /// Float animation for money on counter before collection.
    /// </summary>
    private IEnumerator MoneyFloatAnimation(GameObject moneyObj)
    {
        if (moneyObj == null) yield break;

        Vector3 startPos = moneyObj.transform.position;
        float elapsed = 0f;
        float duration = 0.5f;

        while (elapsed < duration && moneyObj != null)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            moneyObj.transform.position = startPos + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.3f;
            moneyObj.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI * 2) * 0.05f);
            yield return null;
        }
    }
    #endregion

    #region ─── CASHIER STAFF ───────────────────────────────────
    /// <summary>
    /// Assigns a cashier to this counter for auto-serving.
    /// </summary>
    public void AssignCashier(CashierAI cashier)
    {
        _assignedCashier = cashier;
        _hasCashier = true;

        if (cashierStandPosition != null)
        {
            cashier.transform.position = cashierStandPosition.position;
            cashier.transform.SetParent(cashierStandPosition);
        }

        // Start auto-serve coroutine
        if (_autoServeCoroutine != null)
            StopCoroutine(_autoServeCoroutine);
        _autoServeCoroutine = StartCoroutine(AutoServeRoutine());

        Debug.Log($"[CashCounter] Cashier assigned to {counterName}");
    }

    /// <summary>
    /// Removes cashier from this counter.
    /// </summary>
    public void RemoveCashier()
    {
        _assignedCashier = null;
        _hasCashier = false;

        if (_autoServeCoroutine != null)
        {
            StopCoroutine(_autoServeCoroutine);
            _autoServeCoroutine = null;
        }
    }

    /// <summary>
    /// Auto-serves customers in queue at interval.
    /// </summary>
    private IEnumerator AutoServeRoutine()
    {
        while (_hasCashier && isOpen)
        {
            if (!customerQueue.IsEmpty)
            {
                ServeNextCustomer();
            }
            yield return new WaitForSeconds(autoServeDelay / upgradeLevel);
        }
    }
    #endregion

    #region ─── UPGRADES ────────────────────────────────────────
    /// <summary>
    /// Upgrades this counter's efficiency.
    /// </summary>
    public bool Upgrade()
    {
        if (upgradeLevel >= maxUpgradeLevel) return false;

        if (GameManager.Instance?.MoneyManager != null &&
            GameManager.Instance.MoneyManager.SpendCoins(upgradeCost))
        {
            upgradeLevel++;
            autoServeDelay *= 0.8f; // Faster serving
            upgradeCost = Mathf.RoundToInt(upgradeCost * 1.5f);

            Debug.Log($"[CashCounter] Upgraded to level {upgradeLevel}");
            return true;
        }

        return false;
    }
    #endregion

    #region ─── UTILITY ─────────────────────────────────────────
    /// <summary>
    /// Opens or closes the counter.
    /// </summary>
    public void SetOpen(bool open)
    {
        isOpen = open;
        if (openIndicator != null)
            openIndicator.SetActive(open);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(moneyDropPoint != null ? moneyDropPoint.position : transform.position, moneyCollectRadius);

        if (servePosition != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(servePosition.position, Vector3.one * 0.5f);
        }
    }
    #endregion
}
