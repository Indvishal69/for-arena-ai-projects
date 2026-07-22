using UnityEngine;
using System.Collections;

/// <summary>
/// DeliveryBoyAI.cs - Staff that handles online order deliveries
/// and brings stock from warehouse faster.
/// 
/// Unlocked at Level 18 (when online orders feature is available).
/// 
/// AI Logic:
/// 1. Wait at delivery zone
/// 2. When order is ready, pick up package
/// 3. Walk to exit/delivery point
/// 4. Return to delivery zone
/// </summary>
public class DeliveryBoyAI : StaffBase
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Delivery Settings")]
    [SerializeField] private Transform deliveryPoint; // Where to take packages
    [SerializeField] private Transform waitingPoint; // Where to wait for orders
    [SerializeField] private float deliveryTime = 5f; // Time to complete delivery
    [SerializeField] private float deliveryTimeReductionPerTier = 0.8f;
    [SerializeField] private GameObject packageVisual;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private bool _hasPackage;
    private float _currentDeliveryTime;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    protected override void Start()
    {
        base.Start();
        _currentDeliveryTime = deliveryTime - ((int)currentTier - 1) * deliveryTimeReductionPerTier;
        _currentDeliveryTime = Mathf.Max(1f, _currentDeliveryTime);
    }
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    protected override IEnumerator PerformWork()
    {
        // If no package, wait for one
        if (!_hasPackage)
        {
            // Check for pending online orders
            OnlineOrderManager orderManager = FindObjectOfType<OnlineOrderManager>();
            if (orderManager != null && orderManager.HasPendingOrder())
            {
                // Pick up package
                _hasPackage = true;
                if (packageVisual != null)
                    packageVisual.SetActive(true);

                Debug.Log("[DeliveryBoyAI] Picked up delivery package");
            }
            else
            {
                yield return new WaitForSeconds(2f);
            }
        }

        // If has package, deliver it
        if (_hasPackage)
        {
            // Move to delivery point
            if (deliveryPoint != null)
            {
                yield return StartCoroutine(MoveToPosition(deliveryPoint.position));

                // Deliver
                if (animator != null)
                    animator.SetTrigger("Deliver");

                yield return new WaitForSeconds(_currentDeliveryTime / GetEffectiveSpeed());

                // Complete delivery
                _hasPackage = false;
                if (packageVisual != null)
                    packageVisual.SetActive(false);

                // Process payment
                OnlineOrderManager oManager = FindObjectOfType<OnlineOrderManager>();
                if (oManager != null)
                    oManager.CompleteDelivery();

                Debug.Log("[DeliveryBoyAI] Delivery completed!");
            }

            // Return to waiting point
            if (waitingPoint != null)
            {
                yield return StartCoroutine(MoveToPosition(waitingPoint.position));
            }
        }
    }

    protected override bool FindNextWorkTarget()
    {
        if (_hasPackage && deliveryPoint != null)
        {
            _targetPosition = deliveryPoint.position;
            return true;
        }

        if (!_hasPackage && waitingPoint != null)
        {
            _targetPosition = waitingPoint.position;
            return true;
        }

        return false;
    }
    #endregion

    #region ─── UPGRADE ─────────────────────────────────────────
    public override bool Upgrade()
    {
        if (base.Upgrade())
        {
            _currentDeliveryTime = deliveryTime - ((int)currentTier - 1) * deliveryTimeReductionPerTier;
            _currentDeliveryTime = Mathf.Max(1f, _currentDeliveryTime);
            return true;
        }
        return false;
    }
    #endregion
}
