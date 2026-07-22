using UnityEngine;
using System;
using System.Collections;
using TMPro;

/// <summary>
/// HUDManager.cs - Main heads-up display manager.
/// Shows coins, gems, level, and quick action buttons.
/// 
/// Layout:
/// ┌─────────────────────────────┐
/// │ [₹ 15,240]  [💎 23] [⭐ Lv7]│
/// │                             │
/// │      (GAME AREA)            │
/// │                             │
/// │ [🕹️]              [📦][👔]  │
/// └─────────────────────────────┘
/// </summary>
public class HUDManager : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Top Bar")]
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI gemsText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI reputationText;
    [SerializeField] private Transform starDisplayParent;

    [Header("Quick Buttons")]
    [SerializeField] private GameObject inventoryButton;
    [SerializeField] private GameObject staffButton;
    [SerializeField] private GameObject upgradeButton;
    [SerializeField] private GameObject saleButton;

    [Header("Progress")]
    [SerializeField] private UnityEngine.UI.Slider xpSlider;
    [SerializeField] private TextMeshProUGUI xpText;

    [Header("Notifications")]
    [SerializeField] private GameObject notificationArea;
    [SerializeField] private TextMeshProUGUI notificationText;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        // Subscribe to events
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.OnCoinsChanged += UpdateCoins;
            GameManager.Instance.MoneyManager.OnGemsChanged += UpdateGems;
        }

        if (GameManager.Instance?.LevelSystem != null)
        {
            GameManager.Instance.LevelSystem.OnLevelUp += UpdateLevel;
            GameManager.Instance.LevelSystem.OnXPProgress += UpdateXP;
        }

        if (GameManager.Instance?.StoreReputation != null)
        {
            GameManager.Instance.StoreReputation.OnReputationChanged += UpdateReputation;
            GameManager.Instance.StoreReputation.OnStarRatingChanged += UpdateStars;
        }

        // Initial update
        RefreshAll();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.OnCoinsChanged -= UpdateCoins;
            GameManager.Instance.MoneyManager.OnGemsChanged -= UpdateGems;
        }

        if (GameManager.Instance?.LevelSystem != null)
        {
            GameManager.Instance.LevelSystem.OnLevelUp -= UpdateLevel;
            GameManager.Instance.LevelSystem.OnXPProgress -= UpdateXP;
        }
    }

    /// <summary>
    /// Refreshes all HUD elements.
    /// </summary>
    private void RefreshAll()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            UpdateCoins(GameManager.Instance.MoneyManager.Coins);
            UpdateGems(GameManager.Instance.MoneyManager.Gems);
        }

        if (GameManager.Instance?.LevelSystem != null)
        {
            UpdateLevel(GameManager.Instance.LevelSystem.CurrentLevel);
            UpdateXP(
                GameManager.Instance.LevelSystem.CurrentXP,
                GameManager.Instance.LevelSystem.XPForNextLevel
            );
        }

        if (GameManager.Instance?.StoreReputation != null)
        {
            UpdateReputation(GameManager.Instance.StoreReputation.CurrentReputation);
            UpdateStars(GameManager.Instance.StoreReputation.GetStarRating());
        }
    }
    #endregion

    #region ─── UI UPDATES ──────────────────────────────────────
    /// <summary>
    /// Updates coins display with animation.
    /// </summary>
    public void UpdateCoins(int coins)
    {
        if (coinsText != null)
            coinsText.text = $"{Constants.CURRENCY_SYMBOL}{coins:N0}";
    }

    /// <summary>
    /// Updates gems display.
    /// </summary>
    public void UpdateGems(int gems)
    {
        if (gemsText != null)
            gemsText.text = $"💎 {gems}";
    }

    /// <summary>
    /// Updates level display.
    /// </summary>
    public void UpdateLevel(int level)
    {
        if (levelText != null)
            levelText.text = $"Lv{level}";
    }

    /// <summary>
    /// Updates XP progress bar.
    /// </summary>
    public void UpdateXP(int currentXP, int xpForNext)
    {
        if (xpSlider != null)
        {
            float progress = xpForNext > 0 ? (float)currentXP / xpForNext : 1f;
            xpSlider.value = Mathf.Clamp01(progress);
        }

        if (xpText != null)
            xpText.text = $"{currentXP}/{xpForNext}";
    }

    /// <summary>
    /// Updates reputation text.
    /// </summary>
    public void UpdateReputation(int reputation)
    {
        if (reputationText != null)
            reputationText.text = $"⭐ {GameManager.Instance?.StoreReputation?.GetStarRating() ?? 1}/5";
    }

    /// <summary>
    /// Updates star icons.
    /// </summary>
    public void UpdateStars(int stars)
    {
        if (starDisplayParent == null) return;

        for (int i = 0; i < starDisplayParent.childCount; i++)
        {
            var child = starDisplayParent.GetChild(i);
            if (child != null)
            {
                child.gameObject.SetActive(i < stars);
            }
        }
    }

    /// <summary>
    /// Shows a temporary notification message.
    /// </summary>
    public void ShowNotification(string message, float duration = 3f)
    {
        if (notificationArea != null && notificationText != null)
        {
            notificationText.text = message;
            notificationArea.SetActive(true);
            StartCoroutine(HideNotificationAfterDelay(duration));
        }
    }

    private IEnumerator HideNotificationAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (notificationArea != null)
            notificationArea.SetActive(false);
    }
    #endregion

    #region ─── BUTTON HANDLERS ─────────────────────────────────
    /// <summary>
    /// Opens the staff management UI.
    /// </summary>
    public void OnStaffButtonClicked()
    {
        StaffUI staffUI = FindObjectOfType<StaffUI>();
        if (staffUI != null)
            staffUI.Open();
        else
            ShowNotification("Staff office not built yet!");
    }

    /// <summary>
    /// Opens the upgrade/expansion UI.
    /// </summary>
    public void OnUpgradeButtonClicked()
    {
        ShopUpgradeUI upgradeUI = FindObjectOfType<ShopUpgradeUI>();
        if (upgradeUI != null)
            upgradeUI.Open();
    }

    /// <summary>
    /// Opens the inventory/stock overview.
    /// </summary>
    public void OnInventoryButtonClicked()
    {
        ShowNotification("Opening inventory...");
        // TODO: Open inventory panel
    }

    /// <summary>
    /// Activates a sale event.
    /// </summary>
    public void OnSaleButtonClicked()
    {
        EventManager eventManager = FindObjectOfType<EventManager>();
        if (eventManager?.SaleEvent != null && eventManager.SaleEvent.CanActivateSale)
        {
            eventManager.SaleEvent.ActivateSale();
        }
        else
        {
            ShowNotification("Sale on cooldown! Wait a moment.");
        }
    }
    #endregion
}
