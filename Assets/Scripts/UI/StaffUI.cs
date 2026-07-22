using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// StaffUI.cs - Staff management UI panel.
/// Shows hired staff, hiring options, upgrade buttons.
/// Player accesses this by walking to the HR Desk.
/// </summary>
public class StaffUI : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("UI Panel")]
    [SerializeField] private GameObject staffPanel;

    [Header("Staff List")]
    [SerializeField] private Transform hiredStaffContainer;
    [SerializeField] private GameObject staffCardPrefab;

    [Header("Hiring")]
    [SerializeField] private Transform hiringContainer;
    [SerializeField] private GameObject hireButtonPrefab;

    [Header("Details")]
    [SerializeField] private TextMeshProUGUI staffNameText;
    [SerializeField] private TextMeshProUGUI staffTypeText;
    [SerializeField] private TextMeshProUGUI staffTierText;
    [SerializeField] private TextMeshProUGUI staffMoodText;
    [SerializeField] private TextMeshProUGUI staffSpeedText;
    [SerializeField] private TextMeshProUGUI upgradeCostText;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button fireButton;
    [SerializeField] private Button closeButton;

    [Header("Staff Count")]
    [SerializeField] private TextMeshProUGUI staffCountText;

    [Header("Settings")]
    [SerializeField] private Color commonColor = Color.white;
    [SerializeField] private Color rareColor = Color.blue;
    [SerializeField] private Color epicColor = Color.magenta;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private StaffManager _staffManager;
    private List<GameObject> _cardInstances = new List<GameObject>();
    private List<GameObject> _hireButtonInstances = new List<GameObject>();
    private StaffBase _selectedStaff;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        _staffManager = GameManager.Instance?.StaffManager;

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(OnUpgradeClicked);

        if (fireButton != null)
            fireButton.onClick.AddListener(OnFireClicked);
    }
    #endregion

    #region ─── OPEN/CLOSE ──────────────────────────────────────
    /// <summary>
    /// Opens the staff management UI.
    /// </summary>
    public void Open()
    {
        if (staffPanel != null)
            staffPanel.SetActive(true);

        RefreshUI();
    }

    /// <summary>
    /// Closes the staff management UI.
    /// </summary>
    public void Close()
    {
        if (staffPanel != null)
            staffPanel.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameManager.GameState.Playing);
    }

    /// <summary>
    /// Refreshes all UI elements.
    /// </summary>
    private void RefreshUI()
    {
        if (_staffManager == null) return;

        UpdateStaffList();
        UpdateHiringOptions();
        UpdateStaffCount();
        ClearDetails();
    }
    #endregion

    #region ─── STAFF LIST ──────────────────────────────────────
    /// <summary>
    /// Updates the list of hired staff cards.
    /// </summary>
    private void UpdateStaffList()
    {
        // Clear old cards
        foreach (var card in _cardInstances)
            Destroy(card);
        _cardInstances.Clear();

        if (hiredStaffContainer == null || staffCardPrefab == null) return;

        foreach (var staff in _staffManager.HiredStaff)
        {
            if (staff == null) continue;

            GameObject card = Instantiate(staffCardPrefab, hiredStaffContainer);
            var component = card.GetComponent<StaffCardUI>();
            if (component != null)
            {
                component.Setup(staff, () => OnStaffSelected(staff));
            }
            _cardInstances.Add(card);
        }
    }

    /// <summary>
    /// Handles staff selection from card click.
    /// </summary>
    private void OnStaffSelected(StaffBase staff)
    {
        _selectedStaff = staff;
        ShowStaffDetails(staff);
    }

    /// <summary>
    /// Shows details for a selected staff member.
    /// </summary>
    private void ShowStaffDetails(StaffBase staff)
    {
        if (staff == null) return;

        if (staffNameText != null)
            staffNameText.text = staff.StaffName;

        if (staffTypeText != null)
            staffTypeText.text = $"Type: {staff.Type}";

        if (staffTierText != null)
        {
            staffTierText.text = $"Tier: {staff.Tier}";
            staffTierText.color = staff.Tier switch
            {
                StaffBase.StaffTier.Trainee => commonColor,
                StaffBase.StaffTier.Regular => rareColor,
                StaffBase.StaffTier.Expert => epicColor,
                _ => commonColor
            };
        }

        if (staffMoodText != null)
        {
            float moodPercent = staff.Mood;
            staffMoodText.text = $"Mood: {moodPercent:F0}%";
            staffMoodText.color = moodPercent > 70f ? Color.green : 
                                  moodPercent > 40f ? Color.yellow : Color.red;
        }

        if (staffSpeedText != null)
            staffSpeedText.text = $"Speed: {staff.WorkSpeed:F1}x";

        if (upgradeCostText != null)
            upgradeCostText.text = $"Upgrade: {Constants.CURRENCY_SYMBOL}{staff.UpgradeCost:N0}";

        if (upgradeButton != null)
        {
            upgradeButton.gameObject.SetActive(!staff.IsMaxTier);
            upgradeButton.interactable = !staff.IsMaxTier && 
                (GameManager.Instance?.MoneyManager?.HasEnoughCoins(staff.UpgradeCost) ?? false);
        }

        if (fireButton != null)
            fireButton.gameObject.SetActive(true);
    }

    /// <summary>
    /// Clears the staff details panel.
    /// </summary>
    private void ClearDetails()
    {
        _selectedStaff = null;

        if (staffNameText != null) staffNameText.text = "Select a staff member";
        if (staffTypeText != null) staffTypeText.text = "";
        if (staffTierText != null) staffTierText.text = "";
        if (staffMoodText != null) staffMoodText.text = "";
        if (staffSpeedText != null) staffSpeedText.text = "";
        if (upgradeCostText != null) upgradeCostText.text = "";
        if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
        if (fireButton != null) fireButton.gameObject.SetActive(false);
    }
    #endregion

    #region ─── HIRING ──────────────────────────────────────────
    /// <summary>
    /// Updates the list of available staff to hire.
    /// </summary>
    private void UpdateHiringOptions()
    {
        // Clear old buttons
        foreach (var btn in _hireButtonInstances)
            Destroy(btn);
        _hireButtonInstances.Clear();

        if (hiringContainer == null || hireButtonPrefab == null) return;

        foreach (StaffBase.StaffType type in Enum.GetValues(typeof(StaffBase.StaffType)))
        {
            if (!_staffManager.CanHireMoreStaff) break;

            int cost = _staffManager.GetHireCost(type);

            // Create hire button
            GameObject btnObj = Instantiate(hireButtonPrefab, hiringContainer);
            var component = btnObj.GetComponent<HireButtonUI>();
            if (component != null)
            {
                StaffBase.StaffType capturedType = type; // Capture for closure
                component.Setup(type, cost, () => OnHireClicked(capturedType));
            }
            _hireButtonInstances.Add(btnObj);
        }
    }

    /// <summary>
    /// Handles hire button click.
    /// </summary>
    private void OnHireClicked(StaffBase.StaffType type)
    {
        if (_staffManager == null) return;

        StaffBase hired = _staffManager.HireStaff(type);
        if (hired != null)
        {
            RefreshUI();
            Debug.Log($"[StaffUI] Hired {type}!");
        }
    }

    /// <summary>
    /// Updates staff count display.
    /// </summary>
    private void UpdateStaffCount()
    {
        if (staffCountText != null && _staffManager != null)
        {
            staffCountText.text = $"Staff: {_staffManager.StaffCount}/{_staffManager.StaffLimit}";
        }
    }
    #endregion

    #region ─── BUTTON HANDLERS ─────────────────────────────────
    private void OnUpgradeClicked()
    {
        if (_selectedStaff == null || _staffManager == null) return;

        _staffManager.UpgradeStaff(_selectedStaff);
        RefreshUI();
    }

    private void OnFireClicked()
    {
        if (_selectedStaff == null || _staffManager == null) return;

        _staffManager.FireStaff(_selectedStaff);
        _selectedStaff = null;
        RefreshUI();
    }
    #endregion
}

#region ─── SUB-UI COMPONENTS ──────────────────────────────
/// <summary>
/// Staff card in the list.
/// </summary>
public class StaffCardUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI typeText;
    [SerializeField] private TextMeshProUGUI tierText;
    [SerializeField] private Button selectButton;
    [SerializeField] private Image moodFill;

    public void Setup(StaffBase staff, Action onClick)
    {
        if (nameText != null) nameText.text = staff.StaffName;
        if (typeText != null) typeText.text = $"{staff.Type}";
        if (tierText != null) tierText.text = $"T{((int)staff.Tier)}";
        if (moodFill != null) moodFill.fillAmount = staff.Mood / 100f;

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            if (onClick != null)
                selectButton.onClick.AddListener(() => onClick());
        }
    }
}

/// <summary>
/// Hire button for each staff type.
/// </summary>
public class HireButtonUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private Button hireButton;

    public void Setup(StaffBase.StaffType type, int cost, Action onClick)
    {
        if (nameText != null) nameText.text = type.ToString();
        if (costText != null) costText.text = $"{Constants.CURRENCY_SYMBOL}{cost:N0}";

        if (hireButton != null)
        {
            hireButton.onClick.RemoveAllListeners();
            if (onClick != null)
                hireButton.onClick.AddListener(() => onClick());
            hireButton.interactable = GameManager.Instance?.MoneyManager?.HasEnoughCoins(cost) ?? false;
        }
    }
}
#endregion
