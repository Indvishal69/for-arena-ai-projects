using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// OfflineEarnings.cs - Calculates and displays earnings 
/// when the player returns after being away.
/// 
/// Features:
/// - Calculates earnings based on time away
/// - Staff and store level multipliers
/// - Option to watch ad to double offline earnings
/// - Beautiful "Welcome Back" screen
/// </summary>
public class OfflineEarnings : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<int> OnOfflineEarningsCalculated; // Amount earned
    public event Action<int> OnOfflineEarningsClaimed; // Amount claimed
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Offline Settings")]
    [SerializeField] private float maxAwayHours = Constants.OFFLINE_MAX_HOURS;
    [SerializeField] private float baseEarningsPerHour = 50f;
    [SerializeField] private float staffBonusPerEmployee = 10f;
    [SerializeField] private float levelMultiplier = 1.5f;

    [Header("UI")]
    [SerializeField] private GameObject offlineEarningsPanel;
    [SerializeField] private TMPro.TextMeshProUGUI earningsText;
    [SerializeField] private TMPro.TextMeshProUGUI timeAwayText;
    [SerializeField] private TMPro.TextMeshProUGUI doubledEarningsText;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private int _earnedAmount;
    private bool _hasShownPanel;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        // Check for offline earnings when game starts
        if (!GameManager.Instance?.IsFirstLaunch ?? false)
        {
            CalculateAndShowOfflineEarnings();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && !_hasShownPanel)
        {
            CalculateAndShowOfflineEarnings();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus && !_hasShownPanel)
        {
            // Return from background - delay slightly to let everything initialize
            StartCoroutine(DelayedOfflineCheck());
        }
    }

    private IEnumerator DelayedOfflineCheck()
    {
        yield return new WaitForSeconds(1f);
        CalculateAndShowOfflineEarnings();
    }
    #endregion

    #region ─── EARNINGS CALCULATION ────────────────────────────
    /// <summary>
    /// Calculates offline earnings based on time away.
    /// </summary>
    public void CalculateAndShowOfflineEarnings()
    {
        // Get last save timestamp
        string lastSaveStr = GameManager.Instance?.SaveManager?.GetSaveData()?.lastSaveTimestamp;
        if (string.IsNullOrEmpty(lastSaveStr))
        {
            _hasShownPanel = true;
            return;
        }

        // Parse last save time
        if (!DateTime.TryParse(lastSaveStr, out DateTime lastSaveTime))
        {
            _hasShownPanel = true;
            return;
        }

        // Calculate time away
        TimeSpan timeAway = DateTime.Now - lastSaveTime;
        float hoursAway = Mathf.Min((float)timeAway.TotalHours, maxAwayHours);

        // Only show if away for more than 5 minutes
        if (timeAway.TotalMinutes < 5)
        {
            _hasShownPanel = true;
            return;
        }

        // Calculate earnings
        int level = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1;
        int staffCount = GameManager.Instance?.StaffManager?.StaffCount ?? 0;
        int reputationStars = GameManager.Instance?.StoreReputation?.GetStarRating() ?? 1;

        float earnings = baseEarningsPerHour * hoursAway;
        earnings += staffCount * staffBonusPerEmployee * hoursAway;
        earnings *= (1f + (level - 1) * 0.1f); // 10% more per level
        earnings *= reputationStars * 0.2f; // 20% per star

        _earnedAmount = Mathf.RoundToInt(earnings);
        _earnedAmount = Mathf.Max(0, _earnedAmount);

        OnOfflineEarningsCalculated?.Invoke(_earnedAmount);

        ShowOfflineEarningsPanel(timeAway);
    }

    /// <summary>
    /// Shows the offline earnings welcome back panel.
    /// </summary>
    private void ShowOfflineEarningsPanel(TimeSpan timeAway)
    {
        if (offlineEarningsPanel == null) return;

        _hasShownPanel = true;
        offlineEarningsPanel.SetActive(true);

        string timeStr = "";
        if (timeAway.TotalHours >= 1)
            timeStr = $"{(int)timeAway.TotalHours}h {timeAway.Minutes}m";
        else
            timeStr = $"{timeAway.Minutes}m {timeAway.Seconds}s";

        if (timeAwayText != null)
            timeAwayText.text = $"You were away for {timeStr}";

        if (earningsText != null)
            earningsText.text = $"{Constants.CURRENCY_SYMBOL}{_earnedAmount:N0}";

        if (doubledEarningsText != null)
            doubledEarningsText.text = $"{Constants.CURRENCY_SYMBOL}{_earnedAmount * 2:N0}";
    }

    /// <summary>
    /// Claims the offline earnings.
    /// </summary>
    public void ClaimEarnings()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(_earnedAmount);
            OnOfflineEarningsClaimed?.Invoke(_earnedAmount);
        }

        offlineEarningsPanel?.SetActive(false);
    }

    /// <summary>
    /// Watches an ad to double the offline earnings.
    /// </summary>
    public void WatchAdToDouble()
    {
        if (GameManager.Instance?.AdManager != null)
        {
            GameManager.Instance.AdManager.ShowDoubleOfflineEarningsAd(() =>
            {
                _earnedAmount *= 2;

                if (earningsText != null)
                    earningsText.text = $"{Constants.CURRENCY_SYMBOL}{_earnedAmount:N0} (Doubled!)";

                ClaimEarnings();
            });
        }
        else
        {
            // No ads, just claim
            ClaimEarnings();
        }
    }

    /// <summary>
    /// Dismisses the panel without claiming (can't lose earnings, auto-claim).
    /// </summary>
    public void Dismiss()
    {
        // Auto-claim on dismiss
        ClaimEarnings();
    }
    #endregion
}
