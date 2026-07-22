using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// AchievementManager.cs - Handles 50+ achievements.
/// Tracks progress, detects completion, shows notifications.
/// 
/// Achievements are defined in AchievementData.json (Resources).
/// </summary>
public class AchievementManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<Achievement> OnAchievementUnlocked;
    public event Action<Achievement, int> OnAchievementProgress; // achievement, progress
    #endregion

    #region ─── ACHIEVEMENT DEFINITION ──────────────────────────
    [System.Serializable]
    public class Achievement
    {
        public string id;
        public string title;
        public string description;
        public string iconName;
        public int requiredProgress; // e.g., 100 customers
        public int currentProgress;
        public bool isUnlocked;
        public int gemReward;
        public int coinReward;
        public AchievementCategory category;

        public enum AchievementCategory
        {
            Sales,
            Stocking,
            Staff,
            Expansion,
            Events,
            Reputation,
            Progression,
            Special
        }
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Configuration")]
    [SerializeField] private TextAsset achievementDataFile; // JSON file
    [SerializeField] private Achievement[] achievements;

    [Header("UI")]
    [SerializeField] private GameObject achievementNotificationPrefab;
    [SerializeField] private Transform notificationParent;
    [SerializeField] private float notificationDuration = 3f;

    [Header("Effects")]
    [SerializeField] private ParticleSystem unlockEffect;
    [SerializeField] private AudioClip unlockSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Dictionary<string, Achievement> _achievementDict;
    private Queue<Achievement> _notificationQueue = new Queue<Achievement>();
    // Tracking variables for implicit achievements
    private int _totalCustomersServed;
    private int _totalItemsStocked;
    private int _totalMoneyEarned;
    private int _totalStaffHired;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public Achievement[] Achievements => achievements;
    public int UnlockedCount
    {
        get
        {
            int count = 0;
            foreach (var a in achievements)
                if (a.isUnlocked) count++;
            return count;
        }
    }
    public int TotalAchievements => achievements.Length;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        LoadAchievements();
    }

    private void Start()
    {
        LoadAchievementData();
    }

    /// <summary>
    /// Loads achievement definitions from JSON or defaults.
    /// </summary>
    private void LoadAchievements()
    {
        if (achievementDataFile != null)
        {
            try
            {
                string json = achievementDataFile.text;
                AchievementListWrapper wrapper = JsonUtility.FromJson<AchievementListWrapper>(json);
                if (wrapper?.achievements != null && wrapper.achievements.Length > 0)
                {
                    achievements = wrapper.achievements;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[AchievementManager] Failed to load achievements: {e.Message}");
            }
        }

        // Fallback: create default achievements if none loaded
        if (achievements == null || achievements.Length == 0)
        {
            CreateDefaultAchievements();
        }

        // Build dictionary
        _achievementDict = new Dictionary<string, Achievement>();
        foreach (var achievement in achievements)
        {
            if (!string.IsNullOrEmpty(achievement.id))
                _achievementDict[achievement.id] = achievement;
        }
    }

    /// <summary>
    /// Loads saved progress for each achievement.
    /// </summary>
    private void LoadAchievementData()
    {
        if (GameManager.Instance?.SaveManager?.GetSaveData() != null)
        {
            var data = GameManager.Instance.SaveManager.GetSaveData();
            if (data.achievementProgress != null)
            {
                foreach (var kvp in data.achievementProgress)
                {
                    if (_achievementDict.ContainsKey(kvp.Key))
                    {
                        _achievementDict[kvp.Key].currentProgress = kvp.Value;
                    }
                }
            }
            _totalCustomersServed = data.totalCustomersServed;
            _totalItemsStocked = data.totalItemsStocked;
            _totalMoneyEarned = data.totalMoneyEarned;
            _totalStaffHired = data.totalStaffHired;
        }
    }
    #endregion

    #region ─── PROGRESS TRACKING ───────────────────────────────
    /// <summary>
    /// Updates progress for a specific achievement.
    /// </summary>
    public void UpdateProgress(string achievementId, int progressIncrement = 1)
    {
        if (!_achievementDict.ContainsKey(achievementId)) return;

        Achievement achievement = _achievementDict[achievementId];
        if (achievement.isUnlocked) return;

        achievement.currentProgress = Mathf.Min(
            achievement.currentProgress + progressIncrement,
            achievement.requiredProgress
        );

        OnAchievementProgress?.Invoke(achievement, achievement.currentProgress);

        // Check if completed
        if (achievement.currentProgress >= achievement.requiredProgress)
        {
            UnlockAchievement(achievement);
        }
    }

    /// <summary>
    /// Sets absolute progress value for an achievement.
    /// </summary>
    public void SetProgress(string achievementId, int value)
    {
        if (!_achievementDict.ContainsKey(achievementId)) return;

        Achievement achievement = _achievementDict[achievementId];
        if (achievement.isUnlocked) return;

        int oldProgress = achievement.currentProgress;
        achievement.currentProgress = Mathf.Min(value, achievement.requiredProgress);

        if (achievement.currentProgress != oldProgress)
        {
            OnAchievementProgress?.Invoke(achievement, achievement.currentProgress);
        }

        if (achievement.currentProgress >= achievement.requiredProgress)
        {
            UnlockAchievement(achievement);
        }
    }

    /// <summary>
    /// Unlocks an achievement and gives rewards.
    /// </summary>
    private void UnlockAchievement(Achievement achievement)
    {
        if (achievement.isUnlocked) return;

        achievement.isUnlocked = true;

        // Give rewards
        if (GameManager.Instance?.MoneyManager != null)
        {
            if (achievement.coinReward > 0)
                GameManager.Instance.MoneyManager.AddCoins(achievement.coinReward);
            if (achievement.gemReward > 0)
                GameManager.Instance.MoneyManager.AddGems(achievement.gemReward);
        }

        // Add XP
        if (GameManager.Instance?.LevelSystem != null)
            GameManager.Instance.LevelSystem.AddAchievementXP();

        // Fire event
        OnAchievementUnlocked?.Invoke(achievement);

        // Show notification
        ShowAchievementNotification(achievement);

        // Play effects
        if (unlockEffect != null)
            unlockEffect.Play();
        if (AudioManager.Instance != null && unlockSound != null)
            AudioManager.Instance.PlaySFX(unlockSound.name);

        Debug.Log($"[AchievementManager] Unlocked: {achievement.title}!");
    }

    /// <summary>
    /// Shows the achievement unlocked notification UI.
    /// </summary>
    private void ShowAchievementNotification(Achievement achievement)
    {
        if (achievementNotificationPrefab != null && notificationParent != null)
        {
            GameObject notification = Instantiate(
                achievementNotificationPrefab,
                notificationParent
            );
            // Set notification text via component
            var notifComponent = notification.GetComponent<AchievementNotification>();
            if (notifComponent != null)
                notifComponent.Show(achievement);

            Destroy(notification, notificationDuration);
        }
    }
    #endregion

    #region ─── IMPLICIT TRACKING ───────────────────────────────
    /// <summary>
    /// Called when a customer is served.
    /// </summary>
    public void OnCustomerServed()
    {
        _totalCustomersServed++;
        UpdateProgress("serve_10", _totalCustomersServed >= 10 ? 1 : 0);
        UpdateProgress("serve_100", _totalCustomersServed >= 100 ? 1 : 0);
        UpdateProgress("serve_1000", _totalCustomersServed >= 1000 ? 1 : 0);
    }

    /// <summary>
    /// Called when items are stocked.
    /// </summary>
    public void OnItemsStocked(int count)
    {
        _totalItemsStocked += count;
        UpdateProgress("stock_50", _totalItemsStocked >= 50 ? 1 : 0);
        UpdateProgress("stock_500", _totalItemsStocked >= 500 ? 1 : 0);
        UpdateProgress("stock_5000", _totalItemsStocked >= 5000 ? 1 : 0);
    }

    /// <summary>
    /// Called when money is earned.
    /// </summary>
    public void OnMoneyEarned(int amount)
    {
        _totalMoneyEarned += amount;
        UpdateProgress("earn_1000", _totalMoneyEarned >= 1000 ? 1 : 0);
        UpdateProgress("earn_100000", _totalMoneyEarned >= 100000 ? 1 : 0);
        UpdateProgress("earn_1M", _totalMoneyEarned >= 1000000 ? 1 : 0);
    }

    /// <summary>
    /// Called when staff is hired.
    /// </summary>
    public void OnStaffHired()
    {
        _totalStaffHired++;
        UpdateProgress("hire_1", 1);
        UpdateProgress("hire_5", _totalStaffHired >= 5 ? 1 : 0);
        UpdateProgress("hire_10", _totalStaffHired >= 10 ? 1 : 0);
    }
    #endregion

    #region ─── DEFAULT ACHIEVEMENTS ────────────────────────────
    private void CreateDefaultAchievements()
    {
        achievements = new Achievement[]
        {
            new Achievement { id = "first_sale", title = "First Sale!", description = "Serve your first customer", requiredProgress = 1, coinReward = 100, gemReward = 5, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "serve_10", title = "Getting Popular", description = "Serve 10 customers", requiredProgress = 1, coinReward = 500, gemReward = 10, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "serve_100", title = "Busy Store", description = "Serve 100 customers", requiredProgress = 1, coinReward = 2000, gemReward = 20, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "serve_1000", title = "Retail Star", description = "Serve 1000 customers", requiredProgress = 1, coinReward = 10000, gemReward = 50, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "stock_50", title = "Fully Stocked", description = "Stock 50 items total", requiredProgress = 1, coinReward = 300, gemReward = 5, category = Achievement.AchievementCategory.Stocking },
            new Achievement { id = "stock_500", title = "Inventory Master", description = "Stock 500 items total", requiredProgress = 1, coinReward = 2000, gemReward = 15, category = Achievement.AchievementCategory.Stocking },
            new Achievement { id = "stock_5000", title = "Warehouse Pro", description = "Stock 5000 items total", requiredProgress = 1, coinReward = 15000, gemReward = 50, category = Achievement.AchievementCategory.Stocking },
            new Achievement { id = "hire_1", title = "Employee of the Month", description = "Hire your first staff member", requiredProgress = 1, coinReward = 500, gemReward = 10, category = Achievement.AchievementCategory.Staff },
            new Achievement { id = "hire_5", title = "Team Leader", description = "Hire 5 staff members", requiredProgress = 1, coinReward = 3000, gemReward = 25, category = Achievement.AchievementCategory.Staff },
            new Achievement { id = "hire_10", title = "HR Manager", description = "Hire 10 staff members", requiredProgress = 1, coinReward = 10000, gemReward = 50, category = Achievement.AchievementCategory.Staff },
            new Achievement { id = "earn_1000", title = "First Thousand", description = "Earn ₹1,000 total", requiredProgress = 1, coinReward = 500, gemReward = 5, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "earn_100000", title = "Business is Booming", description = "Earn ₹100,000 total", requiredProgress = 1, coinReward = 5000, gemReward = 25, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "earn_1M", title = "Millionaire", description = "Earn ₹1,000,000 total", requiredProgress = 1, coinReward = 50000, gemReward = 100, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "star_5", title = "5-Star Store", description = "Reach maximum reputation", requiredProgress = 1, coinReward = 10000, gemReward = 50, category = Achievement.AchievementCategory.Reputation },
            new Achievement { id = "expansion_1", title = "Growing Business", description = "Purchase first expansion", requiredProgress = 1, coinReward = 2000, gemReward = 10, category = Achievement.AchievementCategory.Expansion },
            new Achievement { id = "all_categories", title = "Fashion King", description = "Unlock all product categories", requiredProgress = 1, coinReward = 25000, gemReward = 100, category = Achievement.AchievementCategory.Progression },
            new Achievement { id = "outlet_3", title = "Retail Mogul", description = "Own 3 outlets", requiredProgress = 1, coinReward = 50000, gemReward = 200, category = Achievement.AchievementCategory.Expansion },
            new Achievement { id = "speed_demon", title = "Speed Demon", description = "Serve 10 customers in 1 minute", requiredProgress = 10, coinReward = 5000, gemReward = 30, category = Achievement.AchievementCategory.Sales },
            new Achievement { id = "caught_shoplifter", title = "Security!", description = "Catch your first shoplifter", requiredProgress = 1, coinReward = 1000, gemReward = 10, category = Achievement.AchievementCategory.Events },
            new Achievement { id = "online_order", title = "Going Digital", description = "Complete first online order", requiredProgress = 1, coinReward = 2000, gemReward = 15, category = Achievement.AchievementCategory.Events },
        };
    }
    #endregion

    #region ─── JSON WRAPPER ────────────────────────────────────
    [System.Serializable]
    private class AchievementListWrapper
    {
        public Achievement[] achievements;
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    /// <summary>
    /// Gets achievement data for saving.
    /// </summary>
    public AchievementSaveData GetSaveData()
    {
        var progress = new Dictionary<string, int>();
        foreach (var achievement in achievements)
        {
            if (achievement != null && !string.IsNullOrEmpty(achievement.id))
            {
                progress[achievement.id] = achievement.isUnlocked ? achievement.requiredProgress : achievement.currentProgress;
            }
        }
        return new AchievementSaveData
        {
            achievementProgress = progress,
            totalCustomersServed = _totalCustomersServed,
            totalItemsStocked = _totalItemsStocked,
            totalMoneyEarned = _totalMoneyEarned,
            totalStaffHired = _totalStaffHired
        };
    }

    [System.Serializable]
    public struct AchievementSaveData
    {
        public Dictionary<string, int> achievementProgress;
        public int totalCustomersServed;
        public int totalItemsStocked;
        public int totalMoneyEarned;
        public int totalStaffHired;
    }
    #endregion
}
