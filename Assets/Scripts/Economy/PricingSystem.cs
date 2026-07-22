using UnityEngine;
using System;

/// <summary>
/// PricingSystem.cs - Handles product pricing with inflation scaling.
/// Prices auto-adjust with the player's progression level.
/// 
/// Formula:
/// Sale Price = Base Sell Price × Inflation Multiplier
/// Cost Price = Base Cost Price × Inflation Multiplier
/// </summary>
public class PricingSystem : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Inflation Settings")]
    [SerializeField] private bool inflationEnabled = true;
    [SerializeField] private AnimationCurve inflationCurve = AnimationCurve.Linear(0, 1f, 50, 5f);
    [SerializeField] private float inflationScale = 0.1f; // 10% per level

    [Header("Product Base Prices")]
    [SerializeField] private ProductPriceEntry[] basePrices;
    #endregion

    #region ─── PRICE ENTRY ─────────────────────────────────────
    [System.Serializable]
    public class ProductPriceEntry
    {
        public ProductData.ProductCategory category;
        public float baseCostPrice;
        public float baseSellPrice;
        public float popularityWeight = 1f;
    }
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    /// <summary>
    /// Current inflation multiplier based on player level.
    /// </summary>
    public float CurrentInflationMultiplier
    {
        get
        {
            if (!inflationEnabled) return 1f;
            int level = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1;
            return 1f + (level - 1) * inflationScale;
        }
    }
    #endregion

    #region ─── PRICE CALCULATION ──────────────────────────────
    /// <summary>
    /// Gets the sell price for a product category with inflation.
    /// </summary>
    public int GetSellPrice(ProductData.ProductCategory category)
    {
        float basePrice = GetBaseSellPrice(category);
        return Mathf.RoundToInt(basePrice * CurrentInflationMultiplier);
    }

    /// <summary>
    /// Gets the cost price for a product category with inflation.
    /// </summary>
    public int GetCostPrice(ProductData.ProductCategory category)
    {
        float basePrice = GetBaseCostPrice(category);
        return Mathf.RoundToInt(basePrice * CurrentInflationMultiplier);
    }

    /// <summary>
    /// Gets the profit margin for a product.
    /// </summary>
    public float GetProfitMargin(ProductData.ProductCategory category)
    {
        float sell = GetSellPrice(category);
        float cost = GetCostPrice(category);
        if (cost <= 0) return 100f;
        return ((sell - cost) / cost) * 100f;
    }

    /// <summary>
    /// Gets the popularity weight for a category (affects customer preference).
    /// </summary>
    public float GetPopularity(ProductData.ProductCategory category)
    {
        foreach (var entry in basePrices)
        {
            if (entry.category == category)
                return entry.popularityWeight;
        }
        return 1f;
    }

    /// <summary>
    /// Gets the base sell price from the price table.
    /// </summary>
    private float GetBaseSellPrice(ProductData.ProductCategory category)
    {
        foreach (var entry in basePrices)
        {
            if (entry.category == category)
                return entry.baseSellPrice;
        }

        // Default fallback values
        return category switch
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
            ProductData.ProductCategory.Seasonal => 80f,
            _ => 25f
        };
    }

    /// <summary>
    /// Gets the base cost price from the price table.
    /// </summary>
    private float GetBaseCostPrice(ProductData.ProductCategory category)
    {
        foreach (var entry in basePrices)
        {
            if (entry.category == category)
                return entry.baseCostPrice;
        }

        return category switch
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
            ProductData.ProductCategory.Seasonal => 35f,
            _ => 10f
        };
    }
    #endregion

    #region ─── DEFAULT PRICES ──────────────────────────────────
    private void OnEnable()
    {
        if (basePrices == null || basePrices.Length == 0)
        {
            basePrices = new ProductPriceEntry[]
            {
                new ProductPriceEntry { category = ProductData.ProductCategory.TShirts, baseCostPrice = 10f, baseSellPrice = 25f, popularityWeight = 1.0f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Jeans, baseCostPrice = 30f, baseSellPrice = 70f, popularityWeight = 0.8f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Shoes, baseCostPrice = 50f, baseSellPrice = 120f, popularityWeight = 0.9f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Caps, baseCostPrice = 15f, baseSellPrice = 35f, popularityWeight = 0.6f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Accessories, baseCostPrice = 20f, baseSellPrice = 50f, popularityWeight = 0.7f },
                new ProductPriceEntry { category = ProductData.ProductCategory.SportsEquipment, baseCostPrice = 70f, baseSellPrice = 150f, popularityWeight = 0.5f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Premium, baseCostPrice = 150f, baseSellPrice = 300f, popularityWeight = 0.4f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Electronics, baseCostPrice = 250f, baseSellPrice = 500f, popularityWeight = 0.3f },
                new ProductPriceEntry { category = ProductData.ProductCategory.VIPLuxury, baseCostPrice = 500f, baseSellPrice = 1000f, popularityWeight = 0.2f },
                new ProductPriceEntry { category = ProductData.ProductCategory.Seasonal, baseCostPrice = 35f, baseSellPrice = 80f, popularityWeight = 1.2f },
            };
        }
    }
    #endregion
}
