using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// ShelfManager.cs - Manages individual shelf/rack in the store.
/// Tracks stock count, displays items visually, notifies when empty.
/// 
/// Each shelf can hold a specific product type and max quantity.
/// Items are displayed in a visual row on the shelf.
/// </summary>
public class ShelfManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<ShelfManager> OnStockChanged;
    public event Action<ShelfManager> OnShelfEmpty;
    public event Action<ShelfManager> OnShelfFull;
    public event Action<ShelfManager> OnShelfUnlocked;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Shelf Configuration")]
    [SerializeField] private string shelfName = "Shelf";
    [SerializeField] private ProductData.ProductCategory productCategory = ProductData.ProductCategory.TShirts;
    [SerializeField] private int maxStock = 10;
    [SerializeField] private int currentStock = 0;
    [SerializeField] private bool isLocked = false;
    [SerializeField] private int unlockCost = 0;
    [SerializeField] private int requiredLevel = 1;

    [Header("Visual")]
    [SerializeField] private Transform itemDisplayParent; // Where item visuals go
    [SerializeField] private GameObject emptyIndicator; // Shows when shelf is empty
    [SerializeField] private GameObject lockedOverlay; // Shows when shelf is locked
    [SerializeField] private SpriteRenderer shelfSprite;
    [SerializeField] private Color emptyColor = Color.gray;
    [SerializeField] private Color stockedColor = Color.white;
    [SerializeField] private float itemSpacing = 0.5f;

    [Header("Customer Interaction")]
    [SerializeField] private Transform customerWaitPoint; // Where customer stands to browse
    [SerializeField] private Vector2 browseAreaSize = new Vector2(2f, 1f);

    [Header("Product Info")]
    [SerializeField] private ProductData productData; // ScriptableObject with product info
    [SerializeField] private TextMesh stockLabel; // Shows "5/10" above shelf
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private List<GameObject> _displayedItems = new List<GameObject>();
    private float _sellPrice;
    private float _costPrice;
    private string _productName;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public string ShelfName => shelfName;
    public ProductData.ProductCategory ProductCategory => productCategory;
    public int MaxStock => maxStock;
    public int CurrentStock => currentStock;
    public bool IsEmpty() => currentStock <= 0;
    public bool HasItems() => currentStock > 0;
    public bool IsFull() => currentStock >= maxStock;
    public bool IsLocked() => isLocked;
    public int UnlockCost => unlockCost;
    public int RequiredLevel => requiredLevel;
    public float GetSellPrice() => _sellPrice;
    public float GetCostPrice() => _costPrice;
    public Vector3 GetCustomerWaitPosition() => 
        customerWaitPoint != null ? customerWaitPoint.position : transform.position + Vector3.up;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        InitializeShelf();
    }

    /// <summary>
    /// Sets up shelf with product data and initial state.
    /// </summary>
    private void InitializeShelf()
    {
        // Load product data
        if (productData != null)
        {
            _sellPrice = productData.GetSellPrice(productCategory);
            _costPrice = productData.GetCostPrice(productCategory);
            _productName = productData.GetProductName(productCategory);
        }
        else
        {
            // Default pricing
            _sellPrice = GetDefaultSellPrice();
            _costPrice = GetDefaultCostPrice();
            _productName = productCategory.ToString();
        }

        UpdateVisuals();

        // Update locked state UI
        if (lockedOverlay != null)
            lockedOverlay.SetActive(isLocked);
    }
    #endregion

    #region ─── STOCK MANAGEMENT ────────────────────────────────
    /// <summary>
    /// Stocks an item on this shelf.
    /// Returns true if stock was added successfully.
    /// </summary>
    public bool StockItem(GameObject item)
    {
        if (isLocked)
        {
            Debug.Log($"[ShelfManager] {shelfName} is locked!");
            return false;
        }

        if (IsFull())
        {
            Debug.Log($"[ShelfManager] {shelfName} is full!");
            return false;
        }

        currentStock++;
        AddItemVisual(item);
        UpdateVisuals();

        OnStockChanged?.Invoke(this);

        if (IsFull())
        {
            OnShelfFull?.Invoke(this);
            Debug.Log($"[ShelfManager] {shelfName} is now full!");
        }

        return true;
    }

    /// <summary>
    /// Takes one item from the shelf (customer picks it up).
    /// Returns the item GameObject or null if empty.
    /// </summary>
    public GameObject TakeItem()
    {
        if (isLocked || IsEmpty())
            return null;

        currentStock--;
        GameObject item = RemoveItemVisual();
        UpdateVisuals();

        OnStockChanged?.Invoke(this);

        if (IsEmpty())
        {
            OnShelfEmpty?.Invoke(this);
        }

        return item;
    }

    /// <summary>
    /// Restocks the shelf to full (for testing or events).
    /// </summary>
    public void RestockFull()
    {
        int toAdd = maxStock - currentStock;
        for (int i = 0; i < toAdd; i++)
        {
            GameObject item = CreateItemVisual();
            if (item != null)
            {
                _displayedItems.Add(item);
                currentStock++;
            }
        }
        UpdateVisuals();
        OnStockChanged?.Invoke(this);
    }

    /// <summary>
    /// Sets current stock directly (for loading saves).
    /// </summary>
    public void SetStock(int stock)
    {
        currentStock = Mathf.Clamp(stock, 0, maxStock);
        
        // Clear and recreate visuals
        ClearVisuals();
        for (int i = 0; i < currentStock; i++)
        {
            CreateItemVisual();
        }
        UpdateVisuals();
    }
    #endregion

    #region ─── VISUAL MANAGEMENT ───────────────────────────────
    /// <summary>
    /// Updates the visual state of the shelf.
    /// </summary>
    private void UpdateVisuals()
    {
        // Update shelf color based on stock
        if (shelfSprite != null)
        {
            shelfSprite.color = IsEmpty() ? emptyColor : stockedColor;
        }

        // Update empty indicator
        if (emptyIndicator != null)
            emptyIndicator.SetActive(IsEmpty() && !isLocked);

        // Update stock label
        if (stockLabel != null)
            stockLabel.text = $"{currentStock}/{maxStock}";
    }

    /// <summary>
    /// Adds an item visual to the display area.
    /// </summary>
    private void AddItemVisual(GameObject item)
    {
        if (item != null && itemDisplayParent != null)
        {
            item.transform.SetParent(itemDisplayParent);
            Vector3 localPos = Vector3.right * (_displayedItems.Count * itemSpacing);
            item.transform.localPosition = localPos;
            item.transform.localRotation = Quaternion.identity;
            _displayedItems.Add(item);
        }
    }

    /// <summary>
    /// Removes the last item visual and returns it.
    /// </summary>
    private GameObject RemoveItemVisual()
    {
        if (_displayedItems.Count == 0)
            return null;

        int lastIndex = _displayedItems.Count - 1;
        GameObject item = _displayedItems[lastIndex];
        _displayedItems.RemoveAt(lastIndex);

        if (item != null)
        {
            item.transform.SetParent(null);
            item.SetActive(false);
        }

        return item;
    }

    /// <summary>
    /// Creates a new item visual from prefab.
    /// </summary>
    private GameObject CreateItemVisual()
    {
        if (productData?.ProductPrefab != null && itemDisplayParent != null)
        {
            GameObject visual = Instantiate(
                productData.ProductPrefab,
                itemDisplayParent
            );
            visual.transform.localPosition = Vector3.right * (_displayedItems.Count * itemSpacing);
            _displayedItems.Add(visual);
            return visual;
        }
        return null;
    }

    /// <summary>
    /// Clears all item visuals.
    /// </summary>
    private void ClearVisuals()
    {
        foreach (var item in _displayedItems)
        {
            if (item != null) Destroy(item);
        }
        _displayedItems.Clear();
    }
    #endregion

    #region ─── UNLOCKING ───────────────────────────────────────
    /// <summary>
    /// Unlocks this shelf for use.
    /// </summary>
    public void Unlock()
    {
        if (!isLocked) return;

        isLocked = false;
        if (lockedOverlay != null)
            lockedOverlay.SetActive(false);

        UpdateVisuals();
        OnShelfUnlocked?.Invoke(this);
        Debug.Log($"[ShelfManager] {shelfName} unlocked!");
    }

    /// <summary>
    /// Upgrades the shelf to hold more items.
    /// </summary>
    public void UpgradeMaxStock(int additional)
    {
        maxStock += additional;
        Debug.Log($"[ShelfManager] {shelfName} max stock increased to {maxStock}");
    }
    #endregion

    #region ─── PRICING ─────────────────────────────────────────
    private float GetDefaultSellPrice()
    {
        return productCategory switch
        {
            ProductData.ProductCategory.TShirts => 25f,
            ProductData.ProductCategory.Jeans => 70f,
            ProductData.ProductCategory.Shoes => 120f,
            ProductData.ProductCategory.Caps => 35f,
            ProductData.ProductCategory.Accessories => 50f,
            ProductData.ProductCategory.SportsEquipment => 150f,
            ProductData.ProductCategory.Premium => 300f,
            ProductData.ProductCategory.Electronics => 500f,
            ProductData.ProductCategory.VIPLuxury => 1000f,
            _ => 25f
        };
    }

    private float GetDefaultCostPrice()
    {
        return productCategory switch
        {
            ProductData.ProductCategory.TShirts => 10f,
            ProductData.ProductCategory.Jeans => 30f,
            ProductData.ProductCategory.Shoes => 50f,
            ProductData.ProductCategory.Caps => 15f,
            ProductData.ProductCategory.Accessories => 20f,
            ProductData.ProductCategory.SportsEquipment => 70f,
            ProductData.ProductCategory.Premium => 150f,
            ProductData.ProductCategory.Electronics => 250f,
            ProductData.ProductCategory.VIPLuxury => 500f,
            _ => 10f
        };
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        if (customerWaitPoint != null)
        {
            Gizmos.color = isLocked ? Color.gray : Color.green;
            Gizmos.DrawWireCube(customerWaitPoint.position, browseAreaSize);
        }
    }
    #endregion
}
