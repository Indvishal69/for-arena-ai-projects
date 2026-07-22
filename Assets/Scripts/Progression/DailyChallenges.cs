using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// DailyChallenges.cs - Daily challenge system with rotating tasks.
/// Players complete challenges for coin and gem rewards.
/// 
/// Challenges reset daily.
/// </summary>
public class DailyChallenges : MonoBehaviour
{
    #region ─── CHALLENGE DEFINITION ────────────────────────────
    [System.Serializable]
    public class DailyChallenge
    {
        public string id;
        public string title;
        public string description;
        public ChallengeType type;
        public int targetValue; // e.g., 50 customers
        public int currentProgress;
        public bool isCompleted;
        public bool isRewardClaimed;
        public int coinReward;
        public int gemReward;
        public int xpReward;

        public enum ChallengeType
        {
            ServeCustomers,
            StockItems,
            EarnMoney,
            KeepShelvesFull,
            NoAngryCustomers,
            CompleteSales,
            ServeVIPS,
            CatchShoplifters
        }

        public float GetProgressNormalized() => 
            targetValue > 0 ? Mathf.Clamp01((float)currentProgress / targetValue) : 0f;
    }
    #endregion

    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<DailyChallenge> OnChallengeProgress;
    public event Action<DailyChallenge> OnChallengeCompleted;
    public event Action<DailyChallenge> OnRewardClaimed;
    public event Action OnAllChallengesCompleted;
    public event Action OnNewDayChallenges;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Challenge Settings")]
    [SerializeField] private DailyChallenge[] todayChallenges;
    [SerializeField] private int challengesPerDay = 4;

    [Header("Rewards")]
    [SerializeField] private int baseCoinReward = 500;
    [SerializeField] private int baseGemReward = 5;
    [SerializeField] private int baseXPReward = 50;

    [Header("UI")]
    [SerializeField] private GameObject challengeNotificationPrefab;
    [SerializeField] private Transform notificationParent;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private string _lastDate;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public DailyChallenge[] TodayChallenges => todayChallenges;
    public int CompletedCount
    {
        get
        {
            int count = 0;
            foreach (var c in todayChallenges)
                if (c.isCompleted) count++;
            return count;
        }
    }
    public int TotalChallenges => todayChallenges?.Length ?? 0;
    public bool IsNewDayAvailable => _lastDate != DateTime.Now.ToString("yyyy-MM-dd");
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        LoadDailyData();
        CheckForNewDay();
    }

    private void Update()
    {
        // Check for day rollover
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        if (_lastDate != today)
        {
            CheckForNewDay();
        }
    }

    /// <summary>
    /// Checks if a new day has started and generates new challenges.
    /// </summary>
    private void CheckForNewDay()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        if (_lastDate != today)
        {
            GenerateDailyChallenges();
            _lastDate = today;
            OnNewDayChallenges?.Invoke();
            Debug.Log("[DailyChallenges] New daily challenges generated!");
        }
    }

    /// <summary>
    /// Generates random challenges for today.
    /// </summary>
    private void GenerateDailyChallenges()
    {
        var types = (DailyChallenge.ChallengeType[])Enum.GetValues(typeof(DailyChallenge.ChallengeType));
        todayChallenges = new DailyChallenge[challengesPerDay];

        for (int i = 0; i < challengesPerDay; i++)
        {
            var type = types[UnityEngine.Random.Range(0, types.Length)];
            int target = GetTargetForType(type);

            todayChallenges[i] = new DailyChallenge
            {
                id = $"daily_{i}_{DateTime.Now.Ticks}",
                title = GetTitleForType(type),
                description = GetDescriptionForType(type, target),
                type = type,
                targetValue = target,
                currentProgress = 0,
                isCompleted = false,
                isRewardClaimed = false,
                coinReward = baseCoinReward + (i * 100),
                gemReward = baseGemReward + (i * 2),
                xpReward = baseXPReward + (i * 10)
            };
        }
    }
    #endregion

    #region ─── PROGRESS TRACKING ───────────────────────────────
    /// <summary>
    /// Updates progress for matching challenge types.
    /// </summary>
    public void UpdateProgress(DailyChallenge.ChallengeType type, int amount = 1)
    {
        foreach (var challenge in todayChallenges)
        {
            if (challenge.type == type && !challenge.isCompleted)
            {
                challenge.currentProgress = Mathf.Min(
                    challenge.currentProgress + amount,
                    challenge.targetValue
                );

                OnChallengeProgress?.Invoke(challenge);

                if (challenge.currentProgress >= challenge.targetValue)
                {
                    CompleteChallenge(challenge);
                }
            }
        }
    }

    /// <summary>
    /// Marks a challenge as completed.
    /// </summary>
    private void CompleteChallenge(DailyChallenge challenge)
    {
        if (challenge.isCompleted) return;

        challenge.isCompleted = true;
        OnChallengeCompleted?.Invoke(challenge);

        Debug.Log($"[DailyChallenges] Completed: {challenge.title}");

        // Show notification
        if (challengeNotificationPrefab != null)
        {
            Transform parent = notificationParent ?? transform;
            GameObject notif = Instantiate(challengeNotificationPrefab, parent);
            Destroy(notif, 3f);
        }

        // Check if all challenges completed
        if (CompletedCount >= TotalChallenges)
        {
            OnAllChallengesCompleted?.Invoke();
            Debug.Log("[DailyChallenges] ALL challenges completed!");
        }
    }

    /// <summary>
    /// Claims the reward for a completed challenge.
    /// </summary>
    public void ClaimReward(DailyChallenge challenge)
    {
        if (!challenge.isCompleted || challenge.isRewardClaimed) return;

        challenge.isRewardClaimed = true;

        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(challenge.coinReward);
            GameManager.Instance.MoneyManager.AddGems(challenge.gemReward);
        }

        if (GameManager.Instance?.LevelSystem != null)
            GameManager.Instance.LevelSystem.AddXP(challenge.xpReward);

        OnRewardClaimed?.Invoke(challenge);
        Debug.Log($"[DailyChallenges] Reward claimed: {challenge.coinReward} coins, {challenge.gemReward} gems");
    }

    /// <summary>
    /// Claims all completed challenge rewards at once.
    /// </summary>
    public void ClaimAllRewards()
    {
        foreach (var challenge in todayChallenges)
        {
            if (challenge.isCompleted && !challenge.isRewardClaimed)
            {
                ClaimReward(challenge);
            }
        }
    }
    #endregion

    #region ─── HELPERS ─────────────────────────────────────────
    private int GetTargetForType(DailyChallenge.ChallengeType type)
    {
        return type switch
        {
            DailyChallenge.ChallengeType.ServeCustomers => 50,
            DailyChallenge.ChallengeType.StockItems => 100,
            DailyChallenge.ChallengeType.EarnMoney => 10000,
            DailyChallenge.ChallengeType.KeepShelvesFull => 5, // minutes
            DailyChallenge.ChallengeType.NoAngryCustomers => 10, // minutes
            DailyChallenge.ChallengeType.CompleteSales => 3,
            DailyChallenge.ChallengeType.ServeVIPS => 5,
            DailyChallenge.ChallengeType.CatchShoplifters => 2,
            _ => 10
        };
    }

    private string GetTitleForType(DailyChallenge.ChallengeType type)
    {
        return type switch
        {
            DailyChallenge.ChallengeType.ServeCustomers => "Customer Service",
            DailyChallenge.ChallengeType.StockItems => "Stock Master",
            DailyChallenge.ChallengeType.EarnMoney => "Big Spender",
            DailyChallenge.ChallengeType.KeepShelvesFull => "Always Stocked",
            DailyChallenge.ChallengeType.NoAngryCustomers => "Happy Faces",
            DailyChallenge.ChallengeType.CompleteSales => "Sale Season",
            DailyChallenge.ChallengeType.ServeVIPS => "VIP Service",
            DailyChallenge.ChallengeType.CatchShoplifters => "Security Patrol",
            _ => "Daily Challenge"
        };
    }

    private string GetDescriptionForType(DailyChallenge.ChallengeType type, int target)
    {
        return type switch
        {
            DailyChallenge.ChallengeType.ServeCustomers => $"Serve {target} customers today",
            DailyChallenge.ChallengeType.StockItems => $"Stock {target} items on shelves",
            DailyChallenge.ChallengeType.EarnMoney => $"Earn {Constants.CURRENCY_SYMBOL}{target:N0} today",
            DailyChallenge.ChallengeType.KeepShelvesFull => $"Keep all shelves full for {target} minutes",
            DailyChallenge.ChallengeType.NoAngryCustomers => $"No angry customers for {target} minutes",
            DailyChallenge.ChallengeType.CompleteSales => $"Complete {target} sale events",
            DailyChallenge.ChallengeType.ServeVIPS => $"Serve {target} VIP customers",
            DailyChallenge.ChallengeType.CatchShoplifters => $"Catch {target} shoplifters",
            _ => "Complete the challenge"
        };
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    private void LoadDailyData()
    {
        if (GameManager.Instance?.SaveManager?.GetSaveData() != null)
        {
            var data = GameManager.Instance.SaveManager.GetSaveData();
            _lastDate = data.lastDailyChallengeDate;
        }
    }

    /// <summary>
    /// Gets daily data for saving.
    /// </summary>
    public DailySaveData GetSaveData()
    {
        var progress = new int[todayChallenges?.Length ?? 0];
        var completed = new bool[todayChallenges?.Length ?? 0];
        var claimed = new bool[todayChallenges?.Length ?? 0];

        for (int i = 0; i < (todayChallenges?.Length ?? 0); i++)
        {
            if (todayChallenges[i] != null)
            {
                progress[i] = todayChallenges[i].currentProgress;
                completed[i] = todayChallenges[i].isCompleted;
                claimed[i] = todayChallenges[i].isRewardClaimed;
            }
        }

        return new DailySaveData
        {
            lastDate = _lastDate,
            challengeProgress = progress,
            challengeCompleted = completed,
            rewardClaimed = claimed
        };
    }

    [System.Serializable]
    public struct DailySaveData
    {
        public string lastDate;
        public int[] challengeProgress;
        public bool[] challengeCompleted;
        public bool[] rewardClaimed;
    }
    #endregion
}
