using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// DailyRewardUI.cs - Daily reward calendar UI.
/// Players get increasing rewards for consecutive daily logins.
/// </summary>
public class DailyRewardUI : MonoBehaviour
{
    [System.Serializable]
    public class DailyReward
    {
        public int day;
        public int coinReward;
        public int gemReward;
        public string bonusItem; // e.g., "Exclusive Hat"
        public bool isClaimed;
    }

    [Header("Panel")]
    [SerializeField] private GameObject rewardPanel;

    [Header("Reward Grid")]
    [SerializeField] private Transform rewardContainer;
    [SerializeField] private GameObject rewardSlotPrefab;

    [Header("Info")]
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private TextMeshProUGUI rewardText;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button closeButton;

    [Header("Settings")]
    [SerializeField] private int maxDays = 7;
    [SerializeField] private DailyReward[] rewards;

    private int _currentStreak;
    private string _lastClaimDate;

    private void Start()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (claimButton != null)
            claimButton.onClick.AddListener(OnClaimClicked);

        LoadRewardData();

        // Initialize default rewards
        if (rewards == null || rewards.Length == 0)
        {
            rewards = new DailyReward[]
            {
                new DailyReward { day = 1, coinReward = 100, gemReward = 2 },
                new DailyReward { day = 2, coinReward = 200, gemReward = 3 },
                new DailyReward { day = 3, coinReward = 300, gemReward = 5 },
                new DailyReward { day = 4, coinReward = 500, gemReward = 8 },
                new DailyReward { day = 5, coinReward = 800, gemReward = 10 },
                new DailyReward { day = 6, coinReward = 1200, gemReward = 15 },
                new DailyReward { day = 7, coinReward = 2000, gemReward = 25, bonusItem = "Exclusive Hat" },
            };
        }
    }

    /// <summary>
    /// Opens the daily reward panel.
    /// </summary>
    public void Open()
    {
        if (rewardPanel != null)
            rewardPanel.SetActive(true);

        RefreshUI();
    }

    /// <summary>
    /// Closes the panel.
    /// </summary>
    public void Close()
    {
        if (rewardPanel != null)
            rewardPanel.SetActive(false);
    }

    /// <summary>
    /// Refreshes the reward UI.
    /// </summary>
    private void RefreshUI()
    {
        // Clear old slots
        foreach (Transform child in rewardContainer)
            Destroy(child.gameObject);

        for (int i = 0; i < rewards.Length && i < maxDays; i++)
        {
            var reward = rewards[i];
            GameObject slot = Instantiate(rewardSlotPrefab, rewardContainer);
            var component = slot.GetComponent<RewardSlotUI>();
            if (component != null)
            {
                component.Setup(reward, i < _currentStreak, i == _currentStreak);
            }
        }

        if (dayText != null)
            dayText.text = $"Day {_currentStreak + 1} of {maxDays}";

        if (claimButton != null)
        {
            bool canClaim = _currentStreak < maxDays && 
                           !rewards[_currentStreak].isClaimed &&
                           _lastClaimDate != DateTime.Now.ToString("yyyy-MM-dd");
            claimButton.interactable = canClaim;
            claimButton.gameObject.SetActive(canClaim);
        }
    }

    /// <summary>
    /// Claims the current day's reward.
    /// </summary>
    private void OnClaimClicked()
    {
        if (_currentStreak >= maxDays) return;
        if (rewards[_currentStreak].isClaimed) return;

        var reward = rewards[_currentStreak];
        reward.isClaimed = true;

        // Grant rewards
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(reward.coinReward);
            GameManager.Instance.MoneyManager.AddGems(reward.gemReward);
        }

        _currentStreak++;
        _lastClaimDate = DateTime.Now.ToString("yyyy-MM-dd");

        // Save progress
        SaveRewardData();
        RefreshUI();

        Debug.Log($"[DailyReward] Claimed Day {_currentStreak} reward: {reward.coinReward} coins, {reward.gemReward} gems");
    }

    /// <summary>
    /// Checks if rewards are available to claim.
    /// </summary>
    public bool HasAvailableRewards()
    {
        if (_currentStreak >= maxDays) return false;
        if (_lastClaimDate == DateTime.Now.ToString("yyyy-MM-dd")) return false;
        return !rewards[_currentStreak].isClaimed;
    }

    private void LoadRewardData()
    {
        _currentStreak = PlayerPrefs.GetInt("DailyRewardStreak", 0);
        _lastClaimDate = PlayerPrefs.GetString("LastRewardDate", "");

        // Reset streak if a day was missed
        if (!string.IsNullOrEmpty(_lastClaimDate))
        {
            DateTime lastDate;
            if (DateTime.TryParse(_lastClaimDate, out lastDate))
            {
                if ((DateTime.Now - lastDate).TotalDays > 1.5)
                {
                    _currentStreak = 0;
                    Debug.Log("[DailyReward] Streak reset due to missed day.");
                }
            }
        }
    }

    private void SaveRewardData()
    {
        PlayerPrefs.SetInt("DailyRewardStreak", _currentStreak);
        PlayerPrefs.SetString("LastRewardDate", _lastClaimDate);
        PlayerPrefs.Save();
    }
}

/// <summary>
/// Individual reward slot in the daily reward grid.
/// </summary>
public class RewardSlotUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private TextMeshProUGUI rewardText;
    [SerializeField] private Image slotBackground;
    [SerializeField] private GameObject claimedOverlay;
    [SerializeField] private GameObject currentIndicator;

    [SerializeField] private Color claimedColor = Color.gray;
    [SerializeField] private Color currentColor = Color.yellow;
    [SerializeField] private Color lockedColor = new Color(0.3f, 0.3f, 0.3f);

    public void Setup(DailyRewardUI.DailyReward reward, bool isClaimed, bool isCurrent)
    {
        if (dayText != null)
            dayText.text = $"Day {reward.day}";

        if (rewardText != null)
        {
            string text = $"{Constants.CURRENCY_SYMBOL}{reward.coinReward}";
            if (reward.gemReward > 0)
                text += $" 💎{reward.gemReward}";
            if (!string.IsNullOrEmpty(reward.bonusItem))
                text += $"\n🎁 {reward.bonusItem}";
            rewardText.text = text;
        }

        if (slotBackground != null)
        {
            slotBackground.color = reward.isClaimed ? claimedColor :
                                   isCurrent ? currentColor : lockedColor;
        }

        if (claimedOverlay != null)
            claimedOverlay.SetActive(reward.isClaimed);

        if (currentIndicator != null)
            currentIndicator.SetActive(isCurrent && !reward.isClaimed);
    }
}
