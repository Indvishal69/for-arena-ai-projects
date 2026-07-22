using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// LevelSystem.cs - Tracks player XP and level progression.
/// Each level unlocks new features, products, and expansions.
/// 
/// Features:
/// - XP gain from various actions
/// - Level-up with unlock notifications
/// - XP curve from Constants
/// - UI event hooks
/// </summary>
public class LevelSystem : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<int> OnXPChanged;       // Current total XP
    public event Action<int> OnLevelUp;          // New level
    public event Action<int, int> OnXPProgress;  // Current XP, XP needed for next
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Level Settings")]
    [SerializeField] private int currentLevel = 1;
    [SerializeField] private int currentXP = 0;
    [SerializeField] private int maxLevel = 50;

    [Header("XP Sources")]
    [SerializeField] private int xpPerCustomerServed = 10;
    [SerializeField] private int xpPerItemStocked = 2;
    [SerializeField] private int xpPerOrderCompleted = 25;
    [SerializeField] private int xpPerAchievement = 50;
    [SerializeField] private int xpPerChallenge = 30;

    [Header("UI")]
    [SerializeField] private bool showLevelUpEffect = true;
    [SerializeField] private GameObject levelUpEffectPrefab;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int CurrentLevel => currentLevel;
    public int CurrentXP => currentXP;
    public int MaxLevel => maxLevel;
    public bool IsMaxLevel => currentLevel >= maxLevel;

    /// <summary>
    /// Returns XP needed for the next level.
    /// </summary>
    public int XPForNextLevel
    {
        get
        {
            int index = Mathf.Min(currentLevel, Constants.XP_PER_LEVEL.Length - 1);
            return Constants.XP_PER_LEVEL[index];
        }
    }

    /// <summary>
    /// Returns progress to next level as a 0-1 value.
    /// </summary>
    public float ProgressToNextLevel
    {
        get
        {
            if (IsMaxLevel) return 1f;
            return (float)currentXP / XPForNextLevel;
        }
    }
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        LoadLevelData();
    }
    #endregion

    #region ─── XP MANAGEMENT ───────────────────────────────────
    /// <summary>
    /// Adds XP and checks for level up.
    /// </summary>
    public void AddXP(int amount)
    {
        if (amount <= 0 || IsMaxLevel) return;

        currentXP += amount;
        OnXPChanged?.Invoke(currentXP);
        OnXPProgress?.Invoke(currentXP, XPForNextLevel);

        Debug.Log($"[LevelSystem] +{amount} XP. Total: {currentXP}/{XPForNextLevel}");

        // Check for level up
        while (currentXP >= XPForNextLevel && !IsMaxLevel)
        {
            LevelUp();
        }
    }

    /// <summary>
    /// Handles level up event.
    /// </summary>
    private void LevelUp()
    {
        currentXP -= XPForNextLevel;
        currentLevel++;

        OnLevelUp?.Invoke(currentLevel);
        OnXPProgress?.Invoke(currentXP, XPForNextLevel);

        Debug.Log($"[LevelSystem] LEVEL UP! Now level {currentLevel}!");

        // Show level up effect
        if (showLevelUpEffect && levelUpEffectPrefab != null)
        {
            GameObject effect = Instantiate(levelUpEffectPrefab, Vector3.zero, Quaternion.identity);
            Destroy(effect, 3f);
        }

        // Play level up sound
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("level_up");

        // Unlock new features
        if (GameManager.Instance?.UnlockManager != null)
        {
            GameManager.Instance.UnlockManager.CheckUnlocks(currentLevel);
        }

        // Update customer spawn rate
        if (GameManager.Instance?.CustomerSpawner != null)
        {
            GameManager.Instance.CustomerSpawner.UpdateSpawnInterval(currentLevel);
        }
    }

    /// <summary>
    /// Adds XP from serving a customer.
    /// </summary>
    public void AddCustomerServedXP()
    {
        AddXP(xpPerCustomerServed);
    }

    /// <summary>
    /// Adds XP from stocking items.
    /// </summary>
    public void AddItemStockedXP(int count)
    {
        AddXP(xpPerItemStocked * count);
    }

    /// <summary>
    /// Adds XP from completing an order.
    /// </summary>
    public void AddOrderCompletedXP()
    {
        AddXP(xpPerOrderCompleted);
    }

    /// <summary>
    /// Adds XP from completing an achievement.
    /// </summary>
    public void AddAchievementXP()
    {
        AddXP(xpPerAchievement);
    }
    #endregion

    #region ─── LEVEL UNLOCKS ───────────────────────────────────
    /// <summary>
    /// Returns what features are unlocked at the given level.
    /// </summary>
    public string[] GetUnlocksForLevel(int level)
    {
        return level switch
        {
            1  => new[] { "Basic Store", "T-Shirts", "1 Shelf" },
            2  => new[] { "Storage Upgrade" },
            3  => new[] { "Jeans Section" },
            4  => new[] { "First Staff Slot (Stocker)" },
            5  => new[] { "Shoes Section", "Store Expansion 1" },
            6  => new[] { "Cashier Staff Slot" },
            7  => new[] { "Store Decoration" },
            8  => new[] { "Caps/Hats Section" },
            9  => new[] { "Cleaner Staff Slot" },
            10 => new[] { "Security Guard", "Shoplifter Events" },
            12 => new[] { "Accessories Section" },
            15 => new[] { "Trial/Fitting Room" },
            18 => new[] { "Online Orders" },
            20 => new[] { "Manager Staff", "Store Expansion 2" },
            25 => new[] { "Second Outlet" },
            30 => new[] { "Mall Store", "VIP Section" },
            35 => new[] { "Franchise System" },
            40 => new[] { "International Expansion" },
            50 => new[] { "Billionaire Ending / Prestige Reset" },
            _  => null
        };
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    private void LoadLevelData()
    {
        if (GameManager.Instance?.SaveManager?.GetSaveData() != null)
        {
            var data = GameManager.Instance.SaveManager.GetSaveData();
            currentLevel = data.playerLevel;
            currentXP = data.playerXP;
            OnXPChanged?.Invoke(currentXP);
            OnXPProgress?.Invoke(currentXP, XPForNextLevel);
        }
    }

    public LevelSaveData GetSaveData()
    {
        return new LevelSaveData
        {
            currentLevel = currentLevel,
            currentXP = currentXP
        };
    }

    [System.Serializable]
    public struct LevelSaveData
    {
        public int currentLevel;
        public int currentXP;
    }
    #endregion
}
