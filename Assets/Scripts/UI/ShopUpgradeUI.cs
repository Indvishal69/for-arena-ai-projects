using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// ShopUpgradeUI.cs - UI for store upgrades and expansions.
/// Shows current store layout, locked areas, and purchase options.
/// </summary>
public class ShopUpgradeUI : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("UI Panels")]
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private Transform expansionListParent;
    [SerializeField] private GameObject expansionEntryPrefab;

    [Header("Details")]
    [SerializeField] private TextMeshProUGUI storeLevelText;
    [SerializeField] private TextMeshProUGUI expansionNameText;
    [SerializeField] private TextMeshProUGUI expansionDescriptionText;
    [SerializeField] private TextMeshProUGUI expansionCostText;
    [SerializeField] private Button purchaseButton;
    [SerializeField] private Button closeButton;

    [Header("Preview")]
    [SerializeField] private RawImage storePreviewImage;
    [SerializeField] private Camera previewCamera;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private StoreExpansion _storeExpansion;
    private List<GameObject> _expansionEntries = new List<GameObject>();
    private int _selectedExpansionIndex = -1;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        _storeExpansion = FindObjectOfType<StoreExpansion>();

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (purchaseButton != null)
            purchaseButton.onClick.AddListener(OnPurchaseClicked);
    }
    #endregion

    #region ─── OPEN/CLOSE ──────────────────────────────────────
    /// <summary>
    /// Opens the upgrade UI.
    /// </summary>
    public void Open()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(true);

        // Pause game
        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameManager.GameState.StoreUpgrade);

        RefreshUI();
    }

    /// <summary>
    /// Closes the upgrade UI.
    /// </summary>
    public void Close()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(false);

        // Resume game
        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameManager.GameState.Playing);
    }

    /// <summary>
    /// Refreshes all UI elements.
    /// </summary>
    private void RefreshUI()
    {
        if (_storeExpansion == null)
        {
            Debug.LogWarning("[ShopUpgradeUI] No StoreExpansion found!");
            return;
        }

        // Display store level
        if (storeLevelText != null)
            storeLevelText.text = $"Store Level: {_storeExpansion.CurrentExpansionLevel}/{_storeExpansion.MaxExpansionLevel}";

        // Create expansion entries
        RefreshExpansionList();
    }

    /// <summary>
    /// Creates/updates the list of available expansions.
    /// </summary>
    private void RefreshExpansionList()
    {
        if (expansionListParent == null || expansionEntryPrefab == null) return;

        // Clear old entries
        foreach (var entry in _expansionEntries)
            Destroy(entry);
        _expansionEntries.Clear();

        // Create entries
        var statuses = _storeExpansion.GetExpansionStatuses();
        foreach (var status in statuses)
        {
            GameObject entry = Instantiate(expansionEntryPrefab, expansionListParent);
            var component = entry.GetComponent<ExpansionEntryUI>();
            if (component != null)
            {
                int index = status.index; // Capture for closure
                component.Setup(status, () => OnExpansionSelected(index));
            }
            _expansionEntries.Add(entry);
        }
    }

    /// <summary>
    /// Handles expansion selection.
    /// </summary>
    private void OnExpansionSelected(int index)
    {
        _selectedExpansionIndex = index;
        var statuses = _storeExpansion.GetExpansionStatuses();

        if (index < 0 || index >= statuses.Length) return;

        var status = statuses[index];

        if (expansionNameText != null)
            expansionNameText.text = status.name;

        if (expansionDescriptionText != null)
            expansionDescriptionText.text = $"Required Level: {status.requiredLevel}";

        if (expansionCostText != null)
        {
            if (status.isPurchased)
                expansionCostText.text = "COMPLETED";
            else
                expansionCostText.text = $"{Constants.CURRENCY_SYMBOL}{status.cost:N0}";
        }

        if (purchaseButton != null)
        {
            purchaseButton.gameObject.SetActive(!status.isPurchased && status.isAvailable);
            purchaseButton.interactable = status.isAvailable;
        }
    }

    /// <summary>
    /// Handles purchase button click.
    /// </summary>
    private void OnPurchaseClicked()
    {
        if (_selectedExpansionIndex < 0) return;

        if (_storeExpansion != null)
        {
            bool success = _storeExpansion.PurchaseNextExpansion();
            if (success)
            {
                RefreshUI();
            }
        }
    }
    #endregion

    #region ─── EXPANSION ENTRY UI ──────────────────────────────
    /// <summary>
    /// Individual expansion entry in the list.
    /// </summary>
    [System.Serializable]
    public class ExpansionEntryUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private Button selectButton;
        [SerializeField] private Image statusIcon; // Locked/Unlocked/Completed

        public void Setup(StoreExpansion.ExpansionStatus status, Action onClick)
        {
            if (nameText != null)
                nameText.text = status.name;

            if (costText != null)
            {
                if (status.isPurchased)
                    costText.text = "✓ Done";
                else if (status.isAvailable)
                    costText.text = $"{Constants.CURRENCY_SYMBOL}{status.cost:N0}";
                else
                    costText.text = $"Lv {status.requiredLevel}";
            }

            if (selectButton != null)
            {
                selectButton.onClick.RemoveAllListeners();
                if (onClick != null)
                    selectButton.onClick.AddListener(() => onClick());
                selectButton.interactable = !status.isPurchased;
            }

            if (statusIcon != null)
            {
                statusIcon.color = status.isPurchased ? Color.green : 
                                   status.isAvailable ? Color.yellow : Color.gray;
            }
        }
    }
    #endregion
}
