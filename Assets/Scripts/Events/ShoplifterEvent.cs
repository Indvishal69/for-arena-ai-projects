using UnityEngine;
using System.Collections;

/// <summary>
/// ShoplifterEvent.cs - Random event where a customer tries to steal items.
/// 
/// Player must tap the shoplifter to catch them, OR Security Guard auto-catches.
/// If caught: bonus coins + reputation.
/// If escaped: lose products + reputation.
/// 
/// Unlocked at Level 10.
/// </summary>
public class ShoplifterEvent : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnShoplifterCaught;
    public event Action OnShoplifterEscaped;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Shoplifter Settings")]
    [SerializeField] private string shoplifterName = "Shoplifter";
    [SerializeField] private GameObject shoplifterPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform exitPoint;

    [Header("Behavior")]
    [SerializeField] private float stealTime = 5f; // Time to complete stealing
    [SerializeField] private float runSpeed = 4f;
    [SerializeField] private int itemsStolen = 3;
    [SerializeField] private int penaltyCoins = 200;

    [Header("Detection")]
    [SerializeField] private float alertRadius = 3f;
    [SerializeField] private GameObject alertIconPrefab;

    [Header("Rewards")]
    [SerializeField] private int catchReward = 500;
    [SerializeField] private float catchChanceWithoutSecurity = 0.3f;
    [SerializeField] private float catchChanceWithSecurity = 0.8f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer shoplifterRenderer;
    [SerializeField] private Color shoplifterColor = Color.red;
    [SerializeField] private GameObject stealParticleEffect;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private GameObject _shoplifterInstance;
    private Coroutine _stealCoroutine;
    private bool _isActive;
    private bool _isBeingChased;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsActive => _isActive;
    public string ShoplifterName => shoplifterName;
    #endregion

    #region ─── EVENT TRIGGER ──────────────────────────────────
    /// <summary>
    /// Triggers a shoplifting event.
    /// </summary>
    public void TriggerEvent()
    {
        if (_isActive) return;

        StartCoroutine(ShoplifterRoutine());
    }

    /// <summary>
    /// Main shoplifting routine.
    /// </summary>
    private IEnumerator ShoplifterRoutine()
    {
        _isActive = true;

        // Spawn shoplifter at a random position
        Vector3 spawnPos = GetRandomSpawnPosition();
        if (shoplifterPrefab != null)
        {
            _shoplifterInstance = Instantiate(shoplifterPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            // Create simple visual
            _shoplifterInstance = new GameObject("Shoplifter");
            _shoplifterInstance.transform.position = spawnPos;
            SpriteRenderer renderer = _shoplifterInstance.AddComponent<SpriteRenderer>();
            renderer.color = shoplifterColor;
        }

        // Show alert
        ShowAlert();

        Debug.Log("[ShoplifterEvent] Shoplifter detected!");

        // Stealing timer
        float elapsed = 0f;
        while (elapsed < stealTime && _isActive)
        {
            elapsed += Time.deltaTime;

            // Check if security is nearby
            if (!_isBeingChased)
            {
                bool caughtBySecurity = CheckSecurityDetection();
                if (caughtBySecurity)
                {
                    yield break;
                }
            }

            yield return null;
        }

        // If not caught, shoplifter escapes
        if (_isActive)
        {
            StartCoroutine(EscapeRoutine());
        }
    }

    /// <summary>
    /// Shoplifter tries to run away.
    /// </summary>
    private IEnumerator EscapeRoutine()
    {
        Vector3 exit = exitPoint != null ? exitPoint.position : transform.position + Vector3.right * 10f;

        // Run to exit
        while (Vector3.Distance(_shoplifterInstance.transform.position, exit) > 0.5f)
        {
            if (_shoplifterInstance != null)
            {
                Vector3 dir = (exit - _shoplifterInstance.transform.position).normalized;
                _shoplifterInstance.transform.position += dir * runSpeed * Time.deltaTime;
            }
            yield return null;
        }

        Escaped();
    }
    #endregion

    #region ─── PLAYER/SECURITY INTERACTION ─────────────────────
    /// <summary>
    /// Player tapped on the shoplifter to catch them.
    /// </summary>
    public void AttemptCatch()
    {
        if (!_isActive || _isBeingChased) return;

        // Roll for success
        bool hasSecurity = CheckForSecurityGuard();
        float successChance = hasSecurity ? catchChanceWithSecurity : catchChanceWithoutSecurity;

        if (UnityEngine.Random.value < successChance)
        {
            CatchShoplifter();
        }
        else
        {
            // Missed! Shoplifter runs faster
            Debug.Log("[ShoplifterEvent] Missed! Shoplifter escaping!");
            _isBeingChased = true;
            runSpeed *= 1.3f;
        }
    }

    /// <summary>
    /// Security guard catches the shoplifter automatically.
    /// </summary>
    public void CatchShoplifter()
    {
        if (!_isActive) return;

        _isActive = false;

        // Show catch effect
        if (stealParticleEffect != null)
        {
            Instantiate(stealParticleEffect, _shoplifterInstance.transform.position, Quaternion.identity);
        }

        // Give reward
        if (GameManager.Instance?.MoneyManager != null)
            GameManager.Instance.MoneyManager.AddCoins(catchReward);

        // Reputation bonus
        if (GameManager.Instance?.StoreReputation != null)
            GameManager.Instance.StoreReputation.OnShopliftingCaught();

        OnShoplifterCaught?.Invoke();

        Debug.Log($"[ShoplifterEvent] Caught! +{Constants.CURRENCY_SYMBOL}{catchReward}");

        // Clean up
        if (_shoplifterInstance != null)
            Destroy(_shoplifterInstance);

        if (_stealCoroutine != null)
            StopCoroutine(_stealCoroutine);
    }

    /// <summary>
    /// Shoplifter escaped.
    /// </summary>
    public void Escaped()
    {
        if (!_isActive) return;

        _isActive = false;

        // Penalty
        if (GameManager.Instance?.StoreReputation != null)
            GameManager.Instance.StoreReputation.OnShopliftingEscaped();

        OnShoplifterEscaped?.Invoke();

        Debug.Log($"[ShoplifterEvent] Escaped! Lost {itemsStolen} items, -{Constants.CURRENCY_SYMBOL}{penaltyCoins}");

        // Clean up
        if (_shoplifterInstance != null)
            Destroy(_shoplifterInstance);

        if (_stealCoroutine != null)
            StopCoroutine(_stealCoroutine);
    }
    #endregion

    #region ─── HELPERS ─────────────────────────────────────────
    /// <summary>
    /// Shows alert icon above shoplifter.
    /// </summary>
    private void ShowAlert()
    {
        if (alertIconPrefab != null && _shoplifterInstance != null)
        {
            GameObject alert = Instantiate(
                alertIconPrefab,
                _shoplifterInstance.transform.position + Vector3.up * 2f,
                Quaternion.identity,
                _shoplifterInstance.transform
            );
            Destroy(alert, stealTime);
        }
    }

    /// <summary>
    /// Checks if a security guard is within detection range.
    /// </summary>
    private bool CheckSecurityDetection()
    {
        if (_shoplifterInstance == null) return false;

        SecurityAI[] guards = FindObjectsByType<SecurityAI>(FindObjectsSortMode.None);
        foreach (var guard in guards)
        {
            if (guard.gameObject.activeInHierarchy)
            {
                float dist = Vector3.Distance(
                    guard.transform.position,
                    _shoplifterInstance.transform.position
                );
                if (dist <= alertRadius)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Checks if any security guard is hired.
    /// </summary>
    private bool CheckForSecurityGuard()
    {
        if (GameManager.Instance?.StaffManager == null) return false;
        return GameManager.Instance.StaffManager.GetStaffCountByType(StaffBase.StaffType.Security) > 0;
    }

    /// <summary>
    /// Gets a random spawn position for the shoplifter.
    /// </summary>
    private Vector3 GetRandomSpawnPosition()
    {
        if (spawnPoints.Length > 0)
        {
            return spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)].position;
        }
        return transform.position + new Vector3(
            UnityEngine.Random.Range(-5f, 5f),
            UnityEngine.Random.Range(-3f, 3f),
            0f
        );
    }
    #endregion
}
