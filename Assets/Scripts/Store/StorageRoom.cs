using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// StorageRoom.cs - Manages the backroom storage where products are kept.
/// Player picks up stock items from here to place on shelves.
/// 
/// Features:
/// - Auto-restocks over time
/// - Visual display of available stock
/// - Upgradeable storage capacity and restock speed
/// - Multiple product type slots
/// </summary>
public class StorageRoom : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnStockChanged;
    public event Action OnStorageUpgraded;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Storage Configuration")]
    [SerializeField] private int maxSlots = 20;
    [SerializeField] private int currentStock = 10; // Starting stock
    [SerializeField] private float restockInterval = 30f; // Seconds between auto-restock
    [SerializeField] private int restockAmount = 5; // Items added per restock tick
    [SerializeField] private int initialStock = 10;

    [Header("Product Assignment")]
    [SerializeField] private ProductData.ProductCategory storedCategory = ProductData.ProductCategory.TShirts;

    [Header("Visual")]
    [SerializeField] private Transform stockDisplayParent;
    [SerializeField] private GameObject stockItemPrefab; // Visual box/crate
    [SerializeField] private TextMesh stockCountLabel;
    [SerializeField] private SpriteRenderer storageSprite;
    [SerializeField] private GameObject emptyIndicator;

    [Header("Upgrade")]
    [SerializeField] private int upgradeLevel = 1;
    [SerializeField] private int baseUpgradeCost = 2000;
    [SerializeField] private int maxUpgradeLevel = 10;
    [SerializeField] private int additionalSlotsPerUpgrade = 5;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Coroutine _restockCoroutine;
    private List<GameObject> _stockVisuals = new List<GameObject>();
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int CurrentStock => currentStock;
    public int MaxSlots => maxSlots;
    public bool IsEmpty() => currentStock <= 0;
    public bool IsFull() => currentStock >= maxSlots;
    public ProductData.ProductCategory StoredCategory => storedCategory;
    public int UpgradeLevel => upgradeLevel;
    public int CurrentUpgradeCost => baseUpgradeCost * upgradeLevel;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        InitializeStorage();
    }

    private void OnEnable()
    {
        if (_restockCoroutine != null)
            StopCoroutine(_restockCoroutine);
        _restockCoroutine = StartCoroutine(AutoRestockRoutine());
    }

    private void OnDisable()
    {
        if (_restockCoroutine != null)
        {
            StopCoroutine(_restockCoroutine);
            _restockCoroutine = null;
        }
    }

    /// <summary>
    /// Initializes storage with starting stock.
    /// </summary>
    private void InitializeStorage()
    {
        currentStock = initialStock;
        UpdateVisuals();
    }
    #endregion

    #region ─── STOCK MANAGEMENT ────────────────────────────────
    /// <summary>
    /// Gets a stock item from storage for the player to carry.
    /// Returns a GameObject or null if empty.
    /// </summary>
    public GameObject GetStockItem()
    {
        if (IsEmpty())
        {
            Debug.Log("[StorageRoom] Out of stock!");
            return null;
        }

        currentStock--;
        RemoveStockVisual();
        UpdateVisuals();
        OnStockChanged?.Invoke();

        // Create the actual item prefab for the player to carry
        return CreateCarryItem();
    }

    /// <summary>
    /// Adds items back to storage (e.g., returned from shelf).
    /// </summary>
    public void ReturnStock(int amount)
    {
        currentStock = Mathf.Min(currentStock + amount, maxSlots);
        UpdateVisuals();
        OnStockChanged?.Invoke();
    }

    /// <summary>
    /// Creates a carry-able item for the player.
    /// </summary>
    private GameObject CreateCarryItem()
    {
        // This would be a product box that the player carries
        GameObject item = new GameObject($"StockItem_{storedCategory}");
        item.tag = Constants.TAG_PRODUCT;

        // Add sprite renderer with product box visual
        SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
        // renderer.sprite = productBoxSprite; // Assign from resources
        renderer.sortingOrder = 5;

        // Add collider for interactions
        BoxCollider2D collider = item.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;

        return item;
    }

    /// <summary>
    /// Auto-restocks the storage room over time.
    /// </summary>
    private IEnumerator AutoRestockRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(restockInterval);

            if (!IsFull())
            {
                int amountToAdd = Mathf.Min(restockAmount, maxSlots - currentStock);
                currentStock += amountToAdd;
                AddStockVisuals(amountToAdd);
                UpdateVisuals();
                OnStockChanged?.Invoke();

                Debug.Log($"[StorageRoom] Auto-restocked {amountToAdd} items. Stock: {currentStock}/{maxSlots}");
            }
        }
    }
    #endregion

    #region ─── VISUALS ─────────────────────────────────────────
    /// <summary>
    /// Updates all visual elements to reflect current stock.
    /// </summary>
    private void UpdateVisuals()
    {
        if (stockCountLabel != null)
            stockCountLabel.text = $"{currentStock}/{maxSlots}";

        if (emptyIndicator != null)
            emptyIndicator.SetActive(IsEmpty());

        if (storageSprite != null)
            storageSprite.color = IsEmpty() ? Color.gray : Color.white;
    }

    /// <summary>
    /// Adds a visual stock box to the display.
    /// </summary>
    private void AddStockVisuals(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (stockItemPrefab != null && stockDisplayParent != null)
            {
                GameObject visual = Instantiate(
                    stockItemPrefab,
                    stockDisplayParent
                );
                visual.transform.localPosition = Vector3.right * (_stockVisuals.Count * 0.6f);
                visual.transform.localRotation = Quaternion.identity;
                _stockVisuals.Add(visual);
            }
        }
    }

    /// <summary>
    /// Removes one visual stock box.
    /// </summary>
    private void RemoveStockVisual()
    {
        if (_stockVisuals.Count > 0)
        {
            int last = _stockVisuals.Count - 1;
            Destroy(_stockVisuals[last]);
            _stockVisuals.RemoveAt(last);
        }
    }

    /// <summary>
    /// Clears all stock visuals.
    /// </summary>
    private void ClearVisuals()
    {
        foreach (var visual in _stockVisuals)
        {
            if (visual != null) Destroy(visual);
        }
        _stockVisuals.Clear();
    }
    #endregion

    #region ─── UPGRADES ────────────────────────────────────────
    /// <summary>
    /// Upgrades the storage room capacity.
    /// </summary>
    public bool Upgrade()
    {
        if (upgradeLevel >= maxUpgradeLevel)
        {
            Debug.Log("[StorageRoom] Max upgrade level reached!");
            return false;
        }

        int cost = CurrentUpgradeCost;
        if (GameManager.Instance?.MoneyManager != null &&
            GameManager.Instance.MoneyManager.SpendCoins(cost))
        {
            upgradeLevel++;
            maxSlots += additionalSlotsPerUpgrade;
            restockInterval *= 0.9f; // Faster restocking

            OnStorageUpgraded?.Invoke();
            UpdateVisuals();

            Debug.Log($"[StorageRoom] Upgraded to Level {upgradeLevel}. Max slots: {maxSlots}");
            return true;
        }

        Debug.Log("[StorageRoom] Not enough coins to upgrade!");
        return false;
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    /// <summary>
    /// Gets storage data for saving.
    /// </summary>
    public StorageSaveData GetSaveData()
    {
        return new StorageSaveData
        {
            currentStock = currentStock,
            upgradeLevel = upgradeLevel,
            maxSlots = maxSlots
        };
    }

    /// <summary>
    /// Loads storage data from save.
    /// </summary>
    public void LoadFromSave(StorageSaveData data)
    {
        if (data != null)
        {
            currentStock = data.currentStock;
            upgradeLevel = data.upgradeLevel;
            maxSlots = data.maxSlots;
            UpdateVisuals();
        }
    }

    [System.Serializable]
    public struct StorageSaveData
    {
        public int currentStock;
        public int upgradeLevel;
        public int maxSlots;
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.offset, box.size);
        }
    }
    #endregion
}
