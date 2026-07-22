using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// UnlockManager.cs - Manages feature unlocks as the player progresses.
/// Checks level thresholds and triggers unlock events.
/// </summary>
public class UnlockManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<string> OnFeatureUnlocked; // Feature name
    public event Action<ProductData.ProductCategory> OnProductCategoryUnlocked;
    public event Action<int> OnExpansionUnlocked; // Expansion index
    #endregion

    #region ─── UNLOCK DEFINITIONS ──────────────────────────────
    [System.Serializable]
    public class LevelUnlock
    {
        public int requiredLevel;
        public string featureName;
        public string featureDescription;
        public UnlockType unlockType;
        public string[] unlocks; // What gets unlocked

        public enum UnlockType
        {
            ProductCategory,
            StaffSlot,
            Expansion,
            GameFeature,
            StoreUpgrade
        }
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Unlock Configuration")]
    [SerializeField] private LevelUnlock[] levelUnlocks;

    [Header("UI")]
    [SerializeField] private GameObject unlockNotificationPrefab;
    [SerializeField] private Transform notificationParent;
    [SerializeField] private float notificationDuration = 4f;

    [Header("Effects")]
    [SerializeField] private ParticleSystem unlockEffect;
    [SerializeField] private AudioClip unlockSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private HashSet<string> _unlockedFeatures = new HashSet<string>();
    private HashSet<ProductData.ProductCategory> _unlockedCategories = new HashSet<ProductData.ProductCategory>();
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        // Set up default unlocks
        LoadUnlockData();
    }

    /// <summary>
    /// Loads saved unlock data.
    /// </summary>
    private void LoadUnlockData()
    {
        if (GameManager.Instance?.SaveManager?.GetSaveData() != null)
        {
            var data = GameManager.Instance.SaveManager.GetSaveData();
            if (data.unlockedFeatures != null)
            {
                foreach (var feature in data.unlockedFeatures)
                    _unlockedFeatures.Add(feature);
            }
            if (data.unlockedCategories != null)
            {
                foreach (var cat in data.unlockedCategories)
                    _unlockedCategories.Add(cat);
            }
        }

        // Auto-fill lower level unlocks based on current level
        int currentLevel = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1;
        AutoUnlockUpToLevel(currentLevel);
    }

    /// <summary>
    /// Checks and triggers any new unlocks for the given level.
    /// </summary>
    public void CheckUnlocks(int newLevel)
    {
        if (levelUnlocks == null) return;

        foreach (var unlock in levelUnlocks)
        {
            if (unlock.requiredLevel == newLevel)
            {
                TriggerUnlock(unlock);
            }
        }
    }

    /// <summary>
    /// Auto-unlocks all features up to a given level (for save loading).
    /// </summary>
    private void AutoUnlockUpToLevel(int level)
    {
        if (levelUnlocks == null) return;

        foreach (var unlock in levelUnlocks)
        {
            if (unlock.requiredLevel <= level)
            {
                ApplyUnlock(unlock, false); // No notification
            }
        }
    }

    /// <summary>
    /// Triggers an unlock with notification.
    /// </summary>
    private void TriggerUnlock(LevelUnlock unlock)
    {
        ApplyUnlock(unlock, true);

        // Show notification
        ShowUnlockNotification(unlock);

        // Play effects
        if (unlockEffect != null)
            unlockEffect.Play();
        if (AudioManager.Instance != null && unlockSound != null)
            AudioManager.Instance.PlaySFX(unlockSound.name);
    }

    /// <summary>
    /// Applies the unlock effects.
    /// </summary>
    private void ApplyUnlock(LevelUnlock unlock, bool notify)
    {
        if (unlock.unlocks == null) return;

        foreach (var item in unlock.unlocks)
        {
            switch (unlock.unlockType)
            {
                case LevelUnlock.UnlockType.ProductCategory:
                    if (Enum.TryParse(item, out ProductData.ProductCategory category))
                    {
                        _unlockedCategories.Add(category);
                        if (notify) OnProductCategoryUnlocked?.Invoke(category);
                        Debug.Log($"[UnlockManager] Product category unlocked: {category}");
                    }
                    break;

                case LevelUnlock.UnlockType.GameFeature:
                    _unlockedFeatures.Add(item);
                    if (notify) OnFeatureUnlocked?.Invoke(item);
                    Debug.Log($"[UnlockManager] Feature unlocked: {item}");
                    break;

                case LevelUnlock.UnlockType.Expansion:
                    if (int.TryParse(item, out int expansionIndex))
                    {
                        if (notify) OnExpansionUnlocked?.Invoke(expansionIndex);
                        Debug.Log($"[UnlockManager] Expansion unlocked: {item}");
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Shows unlock notification UI.
    /// </summary>
    private void ShowUnlockNotification(LevelUnlock unlock)
    {
        if (unlockNotificationPrefab == null) return;

        Transform parent = notificationParent ?? transform;
        GameObject notification = Instantiate(unlockNotificationPrefab, parent);
        // Configure notification via a component
        var component = notification.GetComponent<UnlockNotification>();
        if (component != null)
            component.Show(unlock.featureName, unlock.featureDescription);

        Destroy(notification, notificationDuration);
    }
    #endregion

    #region ─── QUERY METHODS ───────────────────────────────────
    /// <summary>
    /// Checks if a feature has been unlocked.
    /// </summary>
    public bool IsFeatureUnlocked(string featureName)
    {
        return _unlockedFeatures.Contains(featureName);
    }

    /// <summary>
    /// Checks if a product category has been unlocked.
    /// </summary>
    public bool IsCategoryUnlocked(ProductData.ProductCategory category)
    {
        return _unlockedCategories.Contains(category);
    }

    /// <summary>
    /// Gets the current store expansion level (0-based).
    /// </summary>
    public int GetExpansionLevel()
    {
        StoreExpansion expansion = FindObjectOfType<StoreExpansion>();
        return expansion != null ? expansion.CurrentExpansionLevel : 0;
    }
    #endregion

    #region ─── DEFAULT UNLOCKS ─────────────────────────────────
    /// <summary>
    /// Creates default unlock table if none defined.
    /// </summary>
    private void OnEnable()
    {
        if (levelUnlocks == null || levelUnlocks.Length == 0)
        {
            levelUnlocks = new LevelUnlock[]
            {
                new LevelUnlock { requiredLevel = 1, featureName = "Basic Store", featureDescription = "Start your retail journey!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "BasicStore" } },
                new LevelUnlock { requiredLevel = 2, featureName = "Storage Upgrade", featureDescription = "More storage space!", unlockType = LevelUnlock.UnlockType.StoreUpgrade, unlocks = new[] { "StorageUpgrade" } },
                new LevelUnlock { requiredLevel = 3, featureName = "Jeans Section", featureDescription = "Unlock Jeans!", unlockType = LevelUnlock.UnlockType.ProductCategory, unlocks = new[] { "Jeans" } },
                new LevelUnlock { requiredLevel = 4, featureName = "First Staff", featureDescription = "Hire your first stocker!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "StockerSlot" } },
                new LevelUnlock { requiredLevel = 5, featureName = "Shoes & Expansion", featureDescription = "Shoes + Store expansion!", unlockType = LevelUnlock.UnlockType.ProductCategory, unlocks = new[] { "Shoes", "Expansion1" } },
                new LevelUnlock { requiredLevel = 8, featureName = "Caps & Hats", featureDescription = "New accessory category!", unlockType = LevelUnlock.UnlockType.ProductCategory, unlocks = new[] { "Caps" } },
                new LevelUnlock { requiredLevel = 10, featureName = "Security System", featureDescription = "Hire security guards!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "SecuritySlot", "ShoplifterEvents" } },
                new LevelUnlock { requiredLevel = 12, featureName = "Accessories", featureDescription = "Sunglasses & more!", unlockType = LevelUnlock.UnlockType.ProductCategory, unlocks = new[] { "Accessories" } },
                new LevelUnlock { requiredLevel = 15, featureName = "Fitting Room", featureDescription = "Try before you buy!", unlockType = LevelUnlock.UnlockType.StoreUpgrade, unlocks = new[] { "FittingRoom" } },
                new LevelUnlock { requiredLevel = 18, featureName = "Online Orders", featureDescription = "Sell online too!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "OnlineOrders" } },
                new LevelUnlock { requiredLevel = 20, featureName = "Store Manager", featureDescription = "Hire a store manager!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "ManagerSlot", "Expansion2" } },
                new LevelUnlock { requiredLevel = 25, featureName = "Second Outlet", featureDescription = "Open a new store!", unlockType = LevelUnlock.UnlockType.Expansion, unlocks = new[] { "25" } },
                new LevelUnlock { requiredLevel = 30, featureName = "Mall Store & VIP", featureDescription = "Premium shopping!", unlockType = LevelUnlock.UnlockType.ProductCategory, unlocks = new[] { "VIPLuxury", "Expansion3" } },
                new LevelUnlock { requiredLevel = 35, featureName = "Franchise System", featureDescription = "Expand through franchises!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "Franchise" } },
                new LevelUnlock { requiredLevel = 40, featureName = "International", featureDescription = "Go global!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "International" } },
                new LevelUnlock { requiredLevel = 50, featureName = "Prestige Reset", featureDescription = "You've conquered retail!", unlockType = LevelUnlock.UnlockType.GameFeature, unlocks = new[] { "Prestige" } },
            };
        }
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    public UnlockSaveData GetSaveData()
    {
        return new UnlockSaveData
        {
            unlockedFeatures = new List<string>(_unlockedFeatures),
            unlockedCategories = new List<ProductData.ProductCategory>(_unlockedCategories)
        };
    }

    [System.Serializable]
    public struct UnlockSaveData
    {
        public List<string> unlockedFeatures;
        public List<ProductData.ProductCategory> unlockedCategories;
    }
    #endregion
}
