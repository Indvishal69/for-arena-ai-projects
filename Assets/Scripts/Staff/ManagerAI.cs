using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// ManagerAI.cs - Senior staff that boosts ALL staff efficiency
/// by 20% and auto-collects money from the floor.
/// 
/// Unlocked at Level 20.
/// 
/// Features:
/// - Aura boost: All nearby staff work 20% faster
/// - Auto-collects money from cash counters
/// - Walks around supervising
/// - Resolves customer complaints
/// </summary>
public class ManagerAI : StaffBase
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Manager Settings")]
    [SerializeField] private float boostRadius = 8f;
    [SerializeField] private float boostMultiplier = 1.2f; // 20% boost
    [SerializeField] private float autoCollectInterval = 5f;
    [SerializeField] private ParticleSystem boostAuraEffect;

    [Header("Supervision")]
    [SerializeField] private Vector2 supervisionAreaMin;
    [SerializeField] private Vector2 supervisionAreaMax;
    [SerializeField] private float waypointPauseTime = 3f;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private List<StaffBase> _affectedStaff = new List<StaffBase>();
    private Coroutine _boostCoroutine;
    private Coroutine _collectCoroutine;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    protected override void Start()
    {
        base.Start();

        // Start boost aura
        _boostCoroutine = StartCoroutine(StaffBoostRoutine());

        // Start auto-collection
        _collectCoroutine = StartCoroutine(AutoCollectMoneyRoutine());
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (_boostCoroutine != null) StopCoroutine(_boostCoroutine);
        if (_collectCoroutine != null) StopCoroutine(_collectCoroutine);
    }
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    protected override IEnumerator PerformWork()
    {
        // Manager supervises - walks to a waypoint
        yield return new WaitForSeconds(waypointPauseTime);

        // Check if any customer is angry nearby
        CustomerAI angryCustomer = FindAngryCustomer();
        if (angryCustomer != null)
        {
            // Manager resolves complaint (bonus reputation)
            if (GameManager.Instance?.StoreReputation != null)
                GameManager.Instance.StoreReputation.AddReputation(5);

            Debug.Log("[ManagerAI] Resolved customer complaint!");
        }
    }

    protected override bool FindNextWorkTarget()
    {
        // Walk to a random supervision point
        _targetPosition = GetRandomSupervisionPoint();
        return true;
    }

    /// <summary>
    /// Gets a random point within the supervision area.
    /// </summary>
    private Vector3 GetRandomSupervisionPoint()
    {
        float x = UnityEngine.Random.Range(supervisionAreaMin.x, supervisionAreaMax.x);
        float y = UnityEngine.Random.Range(supervisionAreaMin.y, supervisionAreaMax.y);
        return new Vector3(x, y, 0f);
    }

    /// <summary>
    /// Finds a nearby angry customer.
    /// </summary>
    private CustomerAI FindAngryCustomer()
    {
        CustomerAI[] customers = FindObjectsByType<CustomerAI>(FindObjectsSortMode.None);
        foreach (var c in customers)
        {
            if (c.Mood == CustomerAI.CustomerMood.Angry &&
                Vector3.Distance(transform.position, c.transform.position) <= boostRadius)
            {
                return c;
            }
        }
        return null;
    }
    #endregion

    #region ─── BOOST AURA ──────────────────────────────────────
    /// <summary>
    /// Boosts all nearby staff members' efficiency.
    /// </summary>
    private IEnumerator StaffBoostRoutine()
    {
        while (true)
        {
            ApplyStaffBoost();
            yield return new WaitForSeconds(3f); // Check every 3 seconds
        }
    }

    /// <summary>
    /// Applies the efficiency boost to nearby staff.
    /// </summary>
    private void ApplyStaffBoost()
    {
        StaffBase[] allStaff = FindObjectsByType<StaffBase>(FindObjectsSortMode.None);

        foreach (var staff in allStaff)
        {
            if (staff != this && staff.gameObject.activeInHierarchy)
            {
                float dist = Vector3.Distance(transform.position, staff.transform.position);
                
                if (dist <= boostRadius)
                {
                    // Staff is within boost range
                    if (!_affectedStaff.Contains(staff))
                    {
                        _affectedStaff.Add(staff);
                        Debug.Log($"[ManagerAI] Boosting {staff.StaffName}");
                    }

                    // Show boost aura
                    if (boostAuraEffect != null && !boostAuraEffect.isPlaying)
                        boostAuraEffect.Play();
                }
                else
                {
                    // Staff left range
                    if (_affectedStaff.Contains(staff))
                    {
                        _affectedStaff.Remove(staff);
                    }
                }
            }
        }

        // Clean up destroyed staff references
        _affectedStaff.RemoveAll(s => s == null || !s.gameObject.activeInHierarchy);
    }

    /// <summary>
    /// Returns the boost multiplier for this manager.
    /// </summary>
    public float GetBoostMultiplier() => boostMultiplier;
    #endregion

    #region ─── AUTO COLLECT ────────────────────────────────────
    /// <summary>
    /// Automatically collects money from all cash counters.
    /// </summary>
    private IEnumerator AutoCollectMoneyRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(autoCollectInterval / GetEffectiveSpeed());

            CashCounter[] counters = FindObjectsByType<CashCounter>(FindObjectsSortMode.None);
            foreach (var counter in counters)
            {
                int money = counter.CollectAllMoney();
                if (money > 0 && GameManager.Instance?.MoneyManager != null)
                {
                    GameManager.Instance.MoneyManager.AddCoins(money);
                    Debug.Log($"[ManagerAI] Auto-collected {Constants.CURRENCY_SYMBOL}{money}");
                }
            }
        }
    }
    #endregion

    #region ─── UPGRADE ─────────────────────────────────────────
    public override bool Upgrade()
    {
        if (base.Upgrade())
        {
            boostMultiplier = 1.2f + ((int)currentTier - 1) * 0.1f; // 20%, 30%, 40%
            boostRadius += 1f;
            autoCollectInterval *= 0.8f;
            return true;
        }
        return false;
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.15f); // Orange semi-transparent
        Gizmos.DrawSphere(transform.position, boostRadius);

        // Supervision area
        Gizmos.color = Color.magenta;
        Vector3 center = (supervisionAreaMin + supervisionAreaMax) / 2f;
        Vector3 size = supervisionAreaMax - supervisionAreaMin;
        Gizmos.DrawWireCube(center, size);
    }
    #endregion
}
