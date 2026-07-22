using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// CashierAI.cs - Staff that auto-serves customers at the cash counter.
/// 
/// AI Logic:
/// 1. Stand at cash counter
/// 2. When customers are in queue, serve them
/// 3. Collect money on counter
/// 4. Repeat
/// 
/// Upgrades: Faster serving speed, higher service quality
/// </summary>
public class CashierAI : StaffBase
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Cashier Settings")]
    [SerializeField] private CashCounter assignedCounter;
    [SerializeField] private float serviceTime = 1.5f;
    [SerializeField] private float serviceTimeReductionPerTier = 0.3f;
    [SerializeField] private int tipsBonusPerTier = 5;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private float _currentServiceTime;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    protected override void Start()
    {
        base.Start();

        // Find a counter if not assigned
        if (assignedCounter == null)
        {
            CashCounter[] counters = FindObjectsByType<CashCounter>(FindObjectsSortMode.None);
            if (counters.Length > 0)
            {
                assignedCounter = counters[0];
            }
        }

        // Assign to counter
        if (assignedCounter != null)
        {
            assignedCounter.AssignCashier(this);
        }

        _currentServiceTime = serviceTime - ((int)currentTier - 1) * serviceTimeReductionPerTier;
    }

        protected override void OnDisable()
    {
        base.OnDisable();
        if (assignedCounter != null)
        {
            assignedCounter.RemoveCashier();
        }
    }
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    protected override IEnumerator PerformWork()
    {
        // Serve the next customer in queue
        if (assignedCounter != null && !assignedCounter.GetQueue().IsEmpty)
        {
            CustomerAI customer = assignedCounter.GetQueue().PeekFront();
            if (customer != null)
            {
                // Play serve animation
                if (animator != null)
                    animator.SetTrigger("Serve");

                // Wait for service time
                yield return new WaitForSeconds(_currentServiceTime / GetEffectiveSpeed());

                // Serve customer
                assignedCounter.ServeNextCustomer();

                Debug.Log($"[CashierAI] Served customer at {assignedCounter.CounterName}");
            }
        }
        else
        {
            // No customers, idle at counter
            yield return new WaitForSeconds(1f);
        }
    }

    protected override bool FindNextWorkTarget()
    {
        // Cashier stays at their counter
        if (assignedCounter != null)
        {
            _targetPosition = assignedCounter.transform.position;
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
            // Faster service with each tier
            _currentServiceTime = serviceTime - ((int)currentTier - 1) * serviceTimeReductionPerTier;
            _currentServiceTime = Mathf.Max(0.3f, _currentServiceTime);

            Debug.Log($"[CashierAI] Service time reduced to {_currentServiceTime:F1}s");
            return true;
        }
        return false;
    }
    #endregion
}
