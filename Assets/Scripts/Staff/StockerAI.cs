using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// StockerAI.cs - Staff that auto-restocks shelves from storage.
/// 
/// AI Logic:
/// 1. Find empty/partially empty shelf
/// 2. Go to storage room, pick up items
/// 3. Go to shelf, place items
/// 4. Repeat
/// 
/// Upgrades: Faster movement, higher carry capacity, faster stocking
/// </summary>
public class StockerAI : StaffBase
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Stocker Settings")]
    [SerializeField] private int itemsToCarryPerTrip = 3;
    [SerializeField] private LayerMask shelfLayerMask;
    [SerializeField] private float stockPlacementDelay = 0.5f;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private StorageRoom _targetStorage;
    private ShelfManager _targetShelf;
    private int _itemsCarried;
    private bool _isCarrying;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    protected override void Awake()
    {
        base.Awake();
        itemsToCarryPerTrip = carryCapacity;
    }
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    protected override IEnumerator PerformWork()
    {
        if (_targetShelf == null) yield break;

        // If not carrying items, go to storage first
        if (!_isCarrying)
        {
            yield return StartCoroutine(PickUpFromStorage());
        }

        // Place items on shelf
        yield return StartCoroutine(StockShelf());
    }

    protected override bool FindNextWorkTarget()
    {
        if (!_isCarrying)
        {
            // Find a shelf that needs restocking
            ShelfManager[] allShelves = FindObjectsByType<ShelfManager>(FindObjectsSortMode.None);
            ShelfManager bestTarget = null;
            int lowestStock = int.MaxValue;

            foreach (var shelf in allShelves)
            {
                if (!shelf.IsLocked() && !shelf.IsFull() && shelf.CurrentStock < lowestStock)
                {
                    lowestStock = shelf.CurrentStock;
                    bestTarget = shelf;
                }
            }

            if (bestTarget != null)
            {
                _targetShelf = bestTarget;
                _targetPosition = _targetShelf.transform.position;
                return true;
            }

            // If all shelves full, go idle
            return false;
        }
        else
        {
            // Already carrying items, go to target shelf
            if (_targetShelf != null)
            {
                _targetPosition = _targetShelf.transform.position;
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Picks up items from the storage room.
    /// </summary>
    private IEnumerator PickUpFromStorage()
    {
        // Find storage room
        _targetStorage = FindObjectOfType<StorageRoom>();
        if (_targetStorage == null || _targetStorage.IsEmpty())
        {
            yield break;
        }

        // Move to storage
        _targetPosition = _targetStorage.transform.position;
        yield return StartCoroutine(MoveToPosition(_targetPosition));

        // Pick up items
        int toPick = Mathf.Min(itemsToCarryPerTrip, _targetStorage.CurrentStock);
        for (int i = 0; i < toPick; i++)
        {
            GameObject item = _targetStorage.GetStockItem();
            if (item != null)
            {
                _itemsCarried++;
                _isCarrying = true;
                yield return new WaitForSeconds(stockPlacementDelay / GetEffectiveSpeed());
            }
            else break;
        }

        Debug.Log($"[StockerAI] Picked up {_itemsCarried} items from storage");
    }

    /// <summary>
    /// Stocks items on the target shelf.
    /// </summary>
    private IEnumerator StockShelf()
    {
        if (_targetShelf == null) yield break;

        int toStock = Mathf.Min(_itemsCarried, _targetShelf.MaxStock - _targetShelf.CurrentStock);

        for (int i = 0; i < toStock; i++)
        {
            // Simulate placing item
            _targetShelf.StockItem(null); // We pass null since actual visual is handled by shelf
            _itemsCarried--;

            // Play stock animation
            if (animator != null)
                animator.SetTrigger("Stock");

            yield return new WaitForSeconds(stockPlacementDelay / GetEffectiveSpeed());
        }

        _isCarrying = _itemsCarried > 0;
        Debug.Log($"[StockerAI] Stocked shelf. Remaining carried: {_itemsCarried}");
    }
    #endregion

    #region ─── UPGRADE ─────────────────────────────────────────
    public override bool Upgrade()
    {
        if (base.Upgrade())
        {
            // Increase carry capacity with tier
            carryCapacity = (int)currentTier * 2 + 3;
            itemsToCarryPerTrip = carryCapacity;
            return true;
        }
        return false;
    }
    #endregion
}
