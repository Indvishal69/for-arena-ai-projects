using UnityEngine;
using System;

/// <summary>
/// InteractionZone.cs - Placed on zone trigger areas in the store.
/// Defines what happens when the player interacts with this zone.
/// 
/// Zone Types:
/// - StorageRoom: Player picks up stock boxes
/// - Shelf: Player places items on display
/// - CashCounter: Player collects money from served customers
/// - TrashZone: Player cleans mess left by customers
/// - DeliveryZone: Player receives new shipments
/// - HRDesk: Opens staff management UI
/// </summary>
public class InteractionZone : MonoBehaviour
{
    #region ─── ZONE TYPES ──────────────────────────────────────
    public enum ZoneType
    {
        StorageRoom,
        Shelf,
        CashCounter,
        TrashZone,
        DeliveryZone,
        HRDesk,
        ExitZone
    }
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Zone Configuration")]
    [SerializeField] private ZoneType zoneType = ZoneType.StorageRoom;
    [SerializeField] private string zoneName = "Storage Room";
    [SerializeField] private SpriteRenderer highlightRenderer;
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 0f, 0.3f);
    [SerializeField] private GameObject interactionPromptPrefab;

    [Header("Shelf Specific")]
    [SerializeField] private ShelfManager shelfManager; // Assigned if zone type is Shelf

    [Header("Storage Specific")]
    [SerializeField] private StorageRoom storageRoom; // Assigned if zone type is StorageRoom

    [Header("Cash Counter Specific")]
    [SerializeField] private CashCounter cashCounter; // Assigned if zone type is CashCounter
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Color _originalColor;
    private GameObject _promptInstance;
    private bool _isHighlighted;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public ZoneType Type => zoneType;
    public string ZoneName => zoneName;
    public ShelfManager ShelfManager => shelfManager;
    public StorageRoom StorageRoom => storageRoom;
    public CashCounter CashCounter => cashCounter;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        // Store original color
        if (highlightRenderer != null)
            _originalColor = highlightRenderer.color;

        // Find references if not assigned
        AutoAssignReferences();
    }

    /// <summary>
    /// Automatically finds references if they weren't assigned in the Inspector.
    /// </summary>
    private void AutoAssignReferences()
    {
        switch (zoneType)
        {
            case ZoneType.Shelf:
                if (shelfManager == null)
                    shelfManager = GetComponentInParent<ShelfManager>() ?? GetComponent<ShelfManager>();
                break;
            case ZoneType.StorageRoom:
                if (storageRoom == null)
                    storageRoom = GetComponentInParent<StorageRoom>() ?? GetComponent<StorageRoom>();
                break;
            case ZoneType.CashCounter:
                if (cashCounter == null)
                    cashCounter = GetComponentInParent<CashCounter>() ?? GetComponent<CashCounter>();
                break;
        }

        if (highlightRenderer == null)
            highlightRenderer = GetComponent<SpriteRenderer>();
    }
    #endregion

    #region ─── INTERACTION ─────────────────────────────────────
    /// <summary>
    /// Called by PlayerController when player interacts with this zone.
    /// Routes to the correct handler based on zone type.
    /// </summary>
    public void Interact(PlayerController player)
    {
        Debug.Log($"[InteractionZone] Interacting with {zoneName} ({zoneType})");

        switch (zoneType)
        {
            case ZoneType.StorageRoom:
                HandleStorageInteraction(player);
                break;
            case ZoneType.Shelf:
                HandleShelfInteraction(player);
                break;
            case ZoneType.CashCounter:
                HandleCashCounterInteraction(player);
                break;
            case ZoneType.TrashZone:
                HandleTrashInteraction(player);
                break;
            case ZoneType.DeliveryZone:
                HandleDeliveryInteraction(player);
                break;
            case ZoneType.HRDesk:
                HandleHRDeskInteraction(player);
                break;
            case ZoneType.ExitZone:
                HandleExitInteraction(player);
                break;
        }
    }

    /// <summary>
    /// Storage room: Player picks up a stock box of the assigned product type.
    /// </summary>
    private void HandleStorageInteraction(PlayerController player)
    {
        if (storageRoom != null)
        {
            GameObject item = storageRoom.GetStockItem();
            if (item != null)
            {
                bool pickedUp = player.PickUpItem(item);
                if (pickedUp)
                {
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlaySFX("item_pickup");
                }
            }
            else
            {
                Debug.Log("[InteractionZone] Storage room is empty! Wait for restock.");
                ShowMessage("Storage Empty! Wait for restock.");
            }
        }
    }

    /// <summary>
    /// Shelf: Player places a carried item onto the shelf.
    /// </summary>
    private void HandleShelfInteraction(PlayerController player)
    {
        if (shelfManager != null && player.IsCarrying)
        {
            GameObject item = player.DropItem();
            if (item != null)
            {
                shelfManager.StockItem(item);
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX("item_placed");
            }
        }
        else if (shelfManager != null && !player.IsCarrying)
        {
            // Player wants to pick items FROM shelf (return to storage)
            GameObject item = shelfManager.TakeItem();
            if (item != null)
            {
                player.PickUpItem(item);
            }
            else
            {
                ShowMessage("This shelf is empty!");
            }
        }
    }

    /// <summary>
    /// Cash counter: Player collects money that customers have paid.
    /// </summary>
    private void HandleCashCounterInteraction(PlayerController player)
    {
        if (cashCounter != null)
        {
            int moneyCollected = cashCounter.CollectAllMoney();
            if (moneyCollected > 0)
            {
                if (GameManager.Instance?.MoneyManager != null)
                {
                    GameManager.Instance.MoneyManager.AddCoins(moneyCollected);
                    player.OnMoneyCollected?.Invoke(moneyCollected);
                }

                // Spawn floating "+₹" text
                ShowFloatingText($"+{Constants.CURRENCY_SYMBOL}{moneyCollected}", Color.green);

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX("cash_register");
            }
            else
            {
                ShowMessage("No money to collect.");
            }
        }
    }

    /// <summary>
    /// Trash zone: Player cleans up mess.
    /// </summary>
    private void HandleTrashInteraction(PlayerController player)
    {
        // Clean up trash particles/objects in this zone
        TrashZone trashZone = GetComponent<TrashZone>();
        if (trashZone != null)
        {
            trashZone.CleanTrash();
            if (GameManager.Instance?.StoreReputation != null)
                GameManager.Instance.StoreReputation.AddReputation(2);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX("clean");
        }
    }

    /// <summary>
    /// Delivery zone: Receive incoming stock shipment.
    /// </summary>
    private void HandleDeliveryInteraction(PlayerController player)
    {
        DeliveryEvent deliveryEvent = FindObjectOfType<DeliveryEvent>();
        if (deliveryEvent != null)
        {
            deliveryEvent.UnloadDelivery(player);
        }
    }

    /// <summary>
    /// HR Desk: Opens the staff management UI.
    /// </summary>
    private void HandleHRDeskInteraction(PlayerController player)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetState(GameManager.GameState.StaffManagement);
            // Open staff UI
            StaffUI staffUI = FindObjectOfType<StaffUI>();
            if (staffUI != null) staffUI.Open();
        }
    }

    /// <summary>
    /// Exit zone: Player leaves the store (ends the shift/day).
    /// </summary>
    private void HandleExitInteraction(PlayerController player)
    {
        // End of day summary
        Debug.Log("[InteractionZone] Player exiting store...");
        if (GameManager.Instance != null)
        {
            // Trigger end-of-day calculations
            EndOfDayUI endDayUI = FindObjectOfType<EndOfDayUI>();
            if (endDayUI != null) endDayUI.ShowSummary();
        }
    }
    #endregion

    #region ─── HIGHLIGHT SYSTEM ────────────────────────────────
    /// <summary>
    /// Highlights the zone when player steps on it.
    /// </summary>
    public void SetHighlight(bool highlighted)
    {
        _isHighlighted = highlighted;

        if (highlightRenderer != null)
        {
            highlightRenderer.color = highlighted ? highlightColor : _originalColor;
        }

        // Show/hide interaction prompt
        if (interactionPromptPrefab != null)
        {
            if (highlighted && _promptInstance == null)
            {
                _promptInstance = Instantiate(
                    interactionPromptPrefab,
                    transform.position + Vector3.up * 1.5f,
                    Quaternion.identity,
                    transform
                );
            }
            else if (!highlighted && _promptInstance != null)
            {
                Destroy(_promptInstance);
                _promptInstance = null;
            }
        }
    }
    #endregion

    #region ─── UI FEEDBACK ─────────────────────────────────────
    /// <summary>
    /// Shows a floating message above the zone.
    /// </summary>
    private void ShowMessage(string message)
    {
        Debug.Log($"[InteractionZone] {message}");
        // TODO: Hook into floating text system
    }

    /// <summary>
    /// Shows floating money text animation.
    /// </summary>
    private void ShowFloatingText(string text, Color color)
    {
        // TODO: Spawn floating text prefab from ObjectPool
        FloatingText floatingText = GameManager.Instance?.ObjectPool?.Spawn<FloatingText>(
            "FloatingText",
            transform.position + Vector3.up * 2f,
            Quaternion.identity
        );
        if (floatingText != null)
        {
            floatingText.Show(text, color);
        }
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        Gizmos.color = zoneType switch
        {
            ZoneType.StorageRoom => Color.blue,
            ZoneType.Shelf => Color.green,
            ZoneType.CashCounter => Color.yellow,
            ZoneType.TrashZone => Color.red,
            ZoneType.DeliveryZone => Color.cyan,
            ZoneType.HRDesk => Color.magenta,
            ZoneType.ExitZone => Color.white,
            _ => Color.gray
        };

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.offset, box.size);
        }
    }
    #endregion
}
