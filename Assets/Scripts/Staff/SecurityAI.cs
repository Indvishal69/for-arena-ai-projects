using UnityEngine;
using System.Collections;

/// <summary>
/// SecurityAI.cs - Staff that prevents shoplifting and increases customer trust.
/// 
/// AI Logic:
/// 1. Patrol store entrance/exit
/// 2. Watch for shoplifting events (alert icon)
/// 3. Auto-catch shoplifters
/// 4. Deters shoplifting attempts
/// 
/// Upgrades: Faster reaction time, wider detection range
/// </summary>
public class SecurityAI : StaffBase
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Security Settings")]
    [SerializeField] private float detectionRange = 5f;
    [SerializeField] private float reactionTime = 1.5f;
    [SerializeField] private float catchSuccessRate = 0.8f;
    [SerializeField] private Vector2 patrolAreaMin;
    [SerializeField] private Vector2 patrolAreaMax;
    [SerializeField] private float patrolWaitTime = 3f;

    [Header("Detection")]
    [SerializeField] private LayerMask customerLayerMask;
    [SerializeField] private GameObject detectionRingPrefab;
    [SerializeField] private Color detectionColor = Color.red;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private bool _isChasingShoplifter;
    private Vector3 _nextPatrolPoint;
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    protected override IEnumerator PerformWork()
    {
        // Check for shoplifters in range
        ShoplifterEvent shoplifter = FindNearbyShoplifter();

        if (shoplifter != null && shoplifter.IsActive && !_isChasingShoplifter)
        {
            _isChasingShoplifter = true;
            yield return StartCoroutine(CatchShoplifter(shoplifter));
            _isChasingShoplifter = false;
        }
        else
        {
            // Patrol between points
            yield return StartCoroutine(Patrol());
        }
    }

    protected override bool FindNextWorkTarget()
    {
        ShoplifterEvent shoplifter = FindNearbyShoplifter();
        if (shoplifter != null && shoplifter.IsActive)
        {
            _targetPosition = shoplifter.transform.position;
            return true;
        }

        // Patrol to next point
        if (_nextPatrolPoint == Vector3.zero || 
            Vector3.Distance(transform.position, _nextPatrolPoint) < 1f)
        {
            _nextPatrolPoint = GetRandomPatrolPoint();
        }

        _targetPosition = _nextPatrolPoint;
        return true;
    }

    /// <summary>
    /// Patrols the store in a specified area.
    /// </summary>
    private IEnumerator Patrol()
    {
        CurrentState = StaffState.Idle;
        yield return new WaitForSeconds(patrolWaitTime);
    }

    /// <summary>
    /// Chases and catches a shoplifter.
    /// </summary>
    private IEnumerator CatchShoplifter(ShoplifterEvent shoplifter)
    {
        Debug.Log("[SecurityAI] Detected shoplifter! Moving to intercept!");

        // Alert visual
        if (detectionRingPrefab != null)
        {
            GameObject ring = Instantiate(detectionRingPrefab, transform.position, Quaternion.identity);
            ring.transform.localScale = Vector3.one * detectionRange;
            Destroy(ring, 1f);
        }

        // Move toward shoplifter
        Vector3 shoplifterPos = shoplifter.transform.position;
        yield return StartCoroutine(MoveToPosition(shoplifterPos));

        // Attempt to catch
        yield return new WaitForSeconds(reactionTime / GetEffectiveSpeed());

        float roll = UnityEngine.Random.value;
        bool caught = roll < catchSuccessRate;

        if (caught)
        {
            shoplifter.CatchShoplifter();
            Debug.Log("[SecurityAI] Shoplifter caught!");
            if (GameManager.Instance?.StoreReputation != null)
                GameManager.Instance.StoreReputation.OnShopliftingCaught();
        }
        else
        {
            shoplifter.Escaped();
            Debug.Log("[SecurityAI] Shoplifter escaped!");
            if (GameManager.Instance?.StoreReputation != null)
                GameManager.Instance.StoreReputation.OnShopliftingEscaped();
        }
    }

    /// <summary>
    /// Finds a nearby shoplifter event.
    /// </summary>
    private ShoplifterEvent FindNearbyShoplifter()
    {
        ShoplifterEvent[] shoplifters = FindObjectsByType<ShoplifterEvent>(FindObjectsSortMode.None);
        foreach (var s in shoplifters)
        {
            if (s.IsActive && Vector3.Distance(transform.position, s.transform.position) <= detectionRange)
            {
                return s;
            }
        }
        return null;
    }

    /// <summary>
    /// Gets a random patrol point within the patrol area.
    /// </summary>
    private Vector3 GetRandomPatrolPoint()
    {
        float x = UnityEngine.Random.Range(patrolAreaMin.x, patrolAreaMax.x);
        float y = UnityEngine.Random.Range(patrolAreaMin.y, patrolAreaMax.y);
        return new Vector3(x, y, 0f);
    }
    #endregion

    #region ─── UPGRADE ─────────────────────────────────────────
    public override bool Upgrade()
    {
        if (base.Upgrade())
        {
            detectionRange += 1f;
            reactionTime *= 0.8f;
            catchSuccessRate = Mathf.Min(0.99f, catchSuccessRate + 0.05f);
            return true;
        }
        return false;
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Vector3 center = (patrolAreaMin + patrolAreaMax) / 2f;
        Vector3 size = patrolAreaMax - patrolAreaMin;
        Gizmos.DrawWireCube(center, size);
    }
    #endregion
}
