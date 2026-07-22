using UnityEngine;
using System;

/// <summary>
/// ProductData.cs - ScriptableObject for product definitions.
/// Each product category has cost, sell price, popularity, and visuals.
/// 
/// Create instances from: Assets → Create → Outlets Rush → Product Data
/// </summary>
[CreateAssetMenu(fileName = "NewProductData", menuName = "Outlets Rush/Product Data")]
public class ProductData : ScriptableObject
{
    #region ─── PRODUCT CATEGORIES ──────────────────────────────
    public enum ProductCategory
    {
        TShirts,
        Jeans,
        Shoes,
        Caps,
        Accessories,
        SportsEquipment,
        Premium,
        Electronics,
        VIPLuxury,
        Seasonal,
        Count // Used for array sizing
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Product Info")]
    [SerializeField] private ProductCategoryEntry[] categories = new ProductCategoryEntry[(int)ProductCategory.Count];

    [Header("Default Prefab")]
    [SerializeField] private GameObject productPrefab; // Generic product visual
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public GameObject ProductPrefab => productPrefab;
    #endregion

    #region ─── DATA ACCESS ─────────────────────────────────────
    /// <summary>
    /// Gets the sell price for a product category.
    /// </summary>
    public float GetSellPrice(ProductCategory category)
    {
        int index = (int)category;
        if (index >= 0 && index < categories.Length && categories[index] != null)
            return categories[index].sellPrice;
        return 25f; // Default
    }

    /// <summary>
    /// Gets the cost price for a product category.
    /// </summary>
    public float GetCostPrice(ProductCategory category)
    {
        int index = (int)category;
        if (index >= 0 && index < categories.Length && categories[index] != null)
            return categories[index].costPrice;
        return 10f; // Default
    }

    /// <summary>
    /// Gets the product name for display.
    /// </summary>
    public string GetProductName(ProductCategory category)
    {
        int index = (int)category;
        if (index >= 0 && index < categories.Length && categories[index] != null)
            return categories[index].productName;
        return category.ToString();
    }

    /// <summary>
    /// Gets the popularity rating (affects customer preference).
    /// </summary>
    public float GetPopularity(ProductCategory category)
    {
        int index = (int)category;
        if (index >= 0 && index < categories.Length && categories[index] != null)
            return categories[index].popularity;
        return 0.5f;
    }

    /// <summary>
    /// Gets the required level to unlock this category.
    /// </summary>
    public int GetRequiredLevel(ProductCategory category)
    {
        int index = (int)category;
        if (index >= 0 && index < categories.Length && categories[index] != null)
            return categories[index].requiredLevel;
        return 99;
    }

    /// <summary>
    /// Gets the profit margin percentage for a product.
    /// </summary>
    public float GetProfitMargin(ProductCategory category)
    {
        float sell = GetSellPrice(category);
        float cost = GetCostPrice(category);
        if (cost <= 0) return 100f;
        return ((sell - cost) / cost) * 100f;
    }

    /// <summary>
    /// Gets the restock time in seconds for this category.
    /// </summary>
    public float GetRestockTime(ProductCategory category)
    {
        int index = (int)category;
        if (index >= 0 && index < categories.Length && categories[index] != null)
            return categories[index].restockTime;
        return 30f;
    }
    #endregion

    #region ─── EDITOR HELPERS ──────────────────────────────────
    /// <summary>
    /// Initializes default values if not set.
    /// </summary>
    private void OnEnable()
    {
        if (categories == null || categories.Length != (int)ProductCategory.Count)
        {
            categories = new ProductCategoryEntry[(int)ProductCategory.Count];
        }

        // Set defaults for uninitialized entries
        for (int i = 0; i < categories.Length; i++)
        {
            if (categories[i] == null)
            {
                categories[i] = new ProductCategoryEntry
                {
                    productName = ((ProductCategory)i).ToString(),
                    category = (ProductCategory)i
                };
            }
        }
    }

    /// <summary>
    /// Validates the product data.
    /// </summary>
    public void Validate()
    {
        foreach (var entry in categories)
        {
            if (entry != null)
            {
                entry.sellPrice = Mathf.Max(0, entry.sellPrice);
                entry.costPrice = Mathf.Max(0, entry.costPrice);
                entry.popularity = Mathf.Clamp01(entry.popularity);
                entry.requiredLevel = Mathf.Max(1, entry.requiredLevel);
                entry.restockTime = Mathf.Max(1f, entry.restockTime);
            }
        }
    }
    #endregion

    #region ─── PRODUCT ENTRY ──────────────────────────────────
    [System.Serializable]
    public class ProductCategoryEntry
    {
        [Header("Basic Info")]
        public string productName = "Product";
        public ProductCategory category = ProductCategory.TShirts;
        public Sprite icon;

        [Header("Pricing")]
        public float costPrice = 10f;  // What player pays
        public float sellPrice = 25f;  // What customer pays

        [Header("Behavior")]
        [Range(0f, 1f)]
        public float popularity = 0.5f; // Customer preference weight
        public int requiredLevel = 1;    // Player level to unlock
        public float restockTime = 30f;  // Seconds to auto-restock

        [Header("Visual")]
        public GameObject productPrefab;
        public Color productColor = Color.white;
    }
    #endregion
}
