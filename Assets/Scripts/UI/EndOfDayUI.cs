using UnityEngine;
using TMPro;
using System;

/// <summary>
/// EndOfDayUI.cs - Shows end-of-day summary when player leaves the store.
/// Displays earnings, customers served, reputation changes, etc.
/// </summary>
public class EndOfDayUI : MonoBehaviour
{
    [Header("UI Panel")]
    [SerializeField] private GameObject summaryPanel;

    [Header("Stats")]
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private TextMeshProUGUI customersServedText;
    [SerializeField] private TextMeshProUGUI moneyEarnedText;
    [SerializeField] private TextMeshProUGUI itemsStockedText;
    [SerializeField] private TextMeshProUGUI reputationText;
    [SerializeField] private TextMeshProUGUI totalEarningsText;

    [Header("Buttons")]
    [SerializeField] private GameObject nextDayButton;
    [SerializeField] private GameObject watchAdButton;

    // Tracking stats for the current day
    private int _customersServed;
    private int _moneyEarned;
    private int _itemsStocked;
    private int _reputationChange;

    private void Start()
    {
        // Subscribe to events for tracking
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.OnCoinsAdded += (amount) => _moneyEarned += amount;
        }
    }

    /// <summary>
    /// Shows the end-of-day summary panel.
    /// </summary>
    public void ShowSummary()
    {
        if (summaryPanel != null)
        {
            summaryPanel.SetActive(true);
            UpdateSummary();
        }

        // Pause game
        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameManager.GameState.Paused);
    }

    /// <summary>
    /// Updates all summary text elements.
    /// </summary>
    private void UpdateSummary()
    {
        int day = GameManager.Instance?.CurrentDay ?? 1;

        if (dayText != null)
            dayText.text = $"Day {day} Complete!";

        if (customersServedText != null)
            customersServedText.text = $"Customers Served: {_customersServed}";

        if (moneyEarnedText != null)
            moneyEarnedText.text = $"Money Earned: {Constants.CURRENCY_SYMBOL}{_moneyEarned}";

        if (itemsStockedText != null)
            itemsStockedText.text = $"Items Stocked: {_itemsStocked}";

        if (reputationText != null)
        {
            string repChange = _reputationChange >= 0 ? $"+{_reputationChange}" : $"{_reputationChange}";
            reputationText.text = $"Reputation: {repChange}";
            reputationText.color = _reputationChange >= 0 ? Color.green : Color.red;
        }

        if (totalEarningsText != null)
            totalEarningsText.text = $"Total: {Constants.CURRENCY_SYMBOL}{_moneyEarned:N0}";

        // Show watch ad button for bonus
        if (watchAdButton != null)
            watchAdButton.SetActive(GameManager.Instance?.AdManager?.IsRewardedAdAvailable ?? false);
    }

    /// <summary>
    /// Proceeds to the next day.
    /// </summary>
    public void OnNextDayClicked()
    {
        // Reset daily tracking
        _customersServed = 0;
        _moneyEarned = 0;
        _itemsStocked = 0;
        _reputationChange = 0;

        if (summaryPanel != null)
            summaryPanel.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.ResumeGame();
    }

    /// <summary>
    /// Watches an ad to double the day's earnings.
    /// </summary>
    public void OnWatchAdClicked()
    {
        if (GameManager.Instance?.AdManager != null)
        {
            GameManager.Instance.AdManager.ShowDoubleEarningsAd(() =>
            {
                _moneyEarned *= 2;
                UpdateSummary();
            });
        }
    }

    /// <summary>
    /// Records a customer served (called by CustomerAI/CashCounter).
    /// </summary>
    public void RecordCustomerServed()
    {
        _customersServed++;
    }

    /// <summary>
    /// Records items stocked.
    /// </summary>
    public void RecordItemsStocked(int count)
    {
        _itemsStocked += count;
    }

    /// <summary>
    /// Records reputation change.
    /// </summary>
    public void RecordReputationChange(int change)
    {
        _reputationChange += change;
    }
}
