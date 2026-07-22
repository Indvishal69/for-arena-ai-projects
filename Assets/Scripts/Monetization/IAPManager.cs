using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// IAPManager.cs - Manages In-App Purchases.
/// 
/// Products:
/// - Remove Ads ($2.99 one-time)
/// - Starter Pack ($0.99)
/// - Business Pack ($4.99)
/// - Tycoon Pack ($9.99)
/// - Gem Packs ($0.99 - $14.99)
/// - VIP Pass ($3.99/month subscription)
/// 
/// Uses Unity IAP (requires Unity Purchasing package).
/// </summary>
public class IAPManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<string> OnPurchaseCompleted; // Product ID
    public event Action<string> OnPurchaseFailed; // Product ID with error
    public event Action<bool> OnSubscriptionsRestored;
    #endregion

    #region ─── PRODUCT DEFINITIONS ─────────────────────────────
    [System.Serializable]
    public class IAPProduct
    {
        public string productId;
        public string productName;
        public string description;
        public float price;
        public ProductType productType;

        public enum ProductType
        {
            Consumable,
            NonConsumable,
            Subscription
        }
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("IAP Products")]
    [SerializeField] private IAPProduct[] products;

    [Header("Settings")]
    [SerializeField] private bool enableIAP = true;

    [Header("Remove Ads")]
    [SerializeField] private string removeAdsProductId = "com.outletsrush.removeads";

    [Header("Gem Packs")]
    [SerializeField] private int gemsPerSmallPack = 50;
    [SerializeField] private int gemsPerMediumPack = 150;
    [SerializeField] private int gemsPerLargePack = 500;
    [SerializeField] private int gemsPerMegaPack = 1200;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Dictionary<string, bool> _purchasedNonConsumables = new Dictionary<string, bool>();
    private HashSet<string> _activeSubscriptions = new HashSet<string>();
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsIAPEnabled => enableIAP;
    public bool HasRemovedAds => _purchasedNonConsumables.ContainsKey(removeAdsProductId);
    public IAPProduct[] Products => products;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        InitializeIAP();
    }

    /// <summary>
    /// Initializes Unity IAP.
    /// </summary>
    private void InitializeIAP()
    {
        if (!enableIAP) return;

        Debug.Log("[IAPManager] Initializing IAP...");
        // TODO: Implement actual Unity IAP:
        // ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
        // foreach (var product in products)
        //     builder.AddProduct(product.productId, ProductType.Consumable);
        // UnityPurchasing.Initialize(this, builder);
    }
    #endregion

    #region ─── PURCHASING ──────────────────────────────────────
    /// <summary>
    /// Initiates a purchase for the given product ID.
    /// </summary>
    public void PurchaseProduct(string productId)
    {
        if (!enableIAP)
        {
            Debug.Log("[IAPManager] IAP disabled, simulating purchase...");
            SimulatePurchase(productId);
            return;
        }

        Debug.Log($"[IAPManager] Purchasing: {productId}");
        // TODO: UnityPurchasing.InitiatePurchase(productId);
    }

    /// <summary>
    /// Processes completed purchase.
    /// </summary>
    public void ProcessPurchase(string productId)
    {
        Debug.Log($"[IAPManager] Processing purchase: {productId}");

        switch (productId)
        {
            case "com.outletsrush.removeads":
                _purchasedNonConsumables[productId] = true;
                if (GameManager.Instance?.AdManager != null)
                    GameManager.Instance.AdManager.HasNoAdsPurchase = true;
                break;

            case "com.outletsrush.starterpack":
                GrantStarterPack();
                break;

            case "com.outletsrush.businesspack":
                GrantBusinessPack();
                break;

            case "com.outletsrush.tycoonpack":
                GrantTycoonPack();
                break;

            case "com.outletsrush.gems.small":
                GrantGems(gemsPerSmallPack);
                break;

            case "com.outletsrush.gems.medium":
                GrantGems(gemsPerMediumPack);
                break;

            case "com.outletsrush.gems.large":
                GrantGems(gemsPerLargePack);
                break;

            case "com.outletsrush.gems.mega":
                GrantGems(gemsPerMegaPack);
                break;

            case "com.outletsrush.vip.monthly":
                _activeSubscriptions.Add(productId);
                GrantVIPSubscription();
                break;
        }

        OnPurchaseCompleted?.Invoke(productId);
    }

    /// <summary>
    /// Simulates a purchase for testing.
    /// </summary>
    private void SimulatePurchase(string productId)
    {
        ProcessPurchase(productId);
    }
    #endregion

    #region ─── REWARD GRANTS ───────────────────────────────────
    private void GrantStarterPack()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(5000);
            GameManager.Instance.MoneyManager.AddGems(50);
        }
        Debug.Log("[IAPManager] Starter Pack granted: 5000 coins, 50 gems");
    }

    private void GrantBusinessPack()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(25000);
            GameManager.Instance.MoneyManager.AddGems(200);
        }
        Debug.Log("[IAPManager] Business Pack granted: 25000 coins, 200 gems");
    }

    private void GrantTycoonPack()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(100000);
            GameManager.Instance.MoneyManager.AddGems(500);
        }
        Debug.Log("[IAPManager] Tycoon Pack granted: 100000 coins, 500 gems");
    }

    private void GrantGems(int amount)
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddGems(amount);
        }
        Debug.Log($"[IAPManager] Granted {amount} gems");
    }

    private void GrantVIPSubscription()
    {
        // VIP Pass benefits:
        // - No ads (handled by HasNoAdsPurchase)
        // - 2x earnings
        // - Daily gem bonus
        // - Exclusive VIP customers
        // - Special staff skins

        if (GameManager.Instance?.AdManager != null)
            GameManager.Instance.AdManager.HasNoAdsPurchase = true;

        Debug.Log("[IAPManager] VIP Subscription activated!");
    }
    #endregion

    #region ─── RESTORE ─────────────────────────────────────────
    /// <summary>
    /// Restores previous purchases (required for iOS).
    /// </summary>
    public void RestorePurchases()
    {
        Debug.Log("[IAPManager] Restoring purchases...");
        // TODO: UnityPurchasing.RestoreTransactions(...);
    }
    #endregion

    #region ─── PRODUCT INFO ────────────────────────────────────
    /// <summary>
    /// Gets a product by its ID.
    /// </summary>
    public IAPProduct GetProduct(string productId)
    {
        foreach (var product in products)
        {
            if (product.productId == productId)
                return product;
        }
        return null;
    }

    /// <summary>
    /// Gets the local price for a product.
    /// </summary>
    public string GetLocalizedPrice(string productId)
    {
        // TODO: Return actual store price
        return "$0.99";
    }
    #endregion

    #region ─── PRICE DEFINITIONS ───────────────────────────────
    private void OnEnable()
    {
        if (products == null || products.Length == 0)
        {
            products = new IAPProduct[]
            {
                new IAPProduct { productId = "com.outletsrush.removeads", productName = "Remove Ads", price = 2.99f, productType = IAPProduct.ProductType.NonConsumable },
                new IAPProduct { productId = "com.outletsrush.starterpack", productName = "Starter Pack", price = 0.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.businesspack", productName = "Business Pack", price = 4.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.tycoonpack", productName = "Tycoon Pack", price = 9.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.gems.small", productName = "50 Gems", price = 0.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.gems.medium", productName = "150 Gems", price = 2.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.gems.large", productName = "500 Gems", price = 7.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.gems.mega", productName = "1200 Gems", price = 14.99f, productType = IAPProduct.ProductType.Consumable },
                new IAPProduct { productId = "com.outletsrush.vip.monthly", productName = "VIP Pass (Monthly)", price = 3.99f, productType = IAPProduct.ProductType.Subscription },
            };
        }
    }
    #endregion
}
