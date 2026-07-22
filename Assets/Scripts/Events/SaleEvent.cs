using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// SaleEvent.cs - Player can activate "SALE" mode.
/// Products sell at 50% off BUT 3x more customers come.
/// Duration: 2 minutes, Cooldown: 10 minutes.
/// Strategic decision: More volume vs. less profit per item.
/// </summary>
public class SaleEvent : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnSaleStarted;
    public event Action OnSaleEnded;
    public event Action<float> OnSaleTimerUpdate; // Remaining time (0-1)
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Sale Settings")]
    [SerializeField] private float saleDuration = Constants.SALE_EVENT_DURATION;
    [SerializeField] private float cooldownDuration = Constants.SALE_EVENT_COOLDOWN;
    [SerializeField] private float discountMultiplier = 0.5f; // 50% off
    [SerializeField] private float customerRushMultiplier = 3f; // 3x customers

    [Header("Visual")]
    [SerializeField] private GameObject saleBannerPrefab;
    [SerializeField] private Color saleColor = Color.red;
    [SerializeField] private ParticleSystem saleConfettiEffect;

    [Header("Audio")]
    [SerializeField] private AudioClip saleStartSound;
    [SerializeField] private AudioClip saleEndSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private bool _isSaleActive;
    private bool _isOnCooldown;
    private float _saleTimer;
    private float _cooldownTimer;
    private Coroutine _saleCoroutine;
    private GameObject _saleBannerInstance;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsSaleActive => _isSaleActive;
    public bool IsOnCooldown => _isOnCooldown;
    public float DiscountMultiplier => _isSaleActive ? discountMultiplier : 1f;
    public float RemainingSaleTime => _saleTimer;
    public float CooldownRemaining => _cooldownTimer;
    public bool CanActivateSale => !_isSaleActive && !_isOnCooldown;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Update()
    {
        // Update cooldown timer
        if (_isOnCooldown)
        {
            _cooldownTimer -= Time.deltaTime;
            if (_cooldownTimer <= 0f)
            {
                _isOnCooldown = false;
                Debug.Log("[SaleEvent] Cooldown complete! Sale is ready.");
            }
        }
    }
    #endregion

    #region ─── SALE ACTIVATION ─────────────────────────────────
    /// <summary>
    /// Activates the sale event.
    /// </summary>
    public void ActivateSale()
    {
        if (!CanActivateSale) return;

        _saleCoroutine = StartCoroutine(SaleRoutine());
    }

    /// <summary>
    /// Main sale event coroutine.
    /// </summary>
    private IEnumerator SaleRoutine()
    {
        _isSaleActive = true;
        _saleTimer = saleDuration;

        // Show sale banner
        if (saleBannerPrefab != null)
        {
            _saleBannerInstance = Instantiate(saleBannerPrefab);
        }

        // Play confetti
        if (saleConfettiEffect != null)
            saleConfettiEffect.Play();

        // Play sound
        if (AudioManager.Instance != null && saleStartSound != null)
            AudioManager.Instance.PlaySFX(saleStartSound.name);

        // Trigger customer rush
        if (GameManager.Instance?.CustomerSpawner != null)
        {
            GameManager.Instance.CustomerSpawner.TriggerCustomerRush(saleDuration, 1f / customerRushMultiplier);
        }

        OnSaleStarted?.Invoke();
        Debug.Log("[SaleEvent] SALE STARTED! 50% OFF! 3x Customers!");

        // Sale timer
        while (_saleTimer > 0f)
        {
            _saleTimer -= Time.deltaTime;
            OnSaleTimerUpdate?.Invoke(_saleTimer / saleDuration);
            yield return null;
        }

        // End sale
        EndSale();
    }

    /// <summary>
    /// Ends the sale event.
    /// </summary>
    public void EndSale()
    {
        if (!_isSaleActive) return;

        _isSaleActive = false;

        // Remove banner
        if (_saleBannerInstance != null)
            Destroy(_saleBannerInstance);

        // Play end sound
        if (AudioManager.Instance != null && saleEndSound != null)
            AudioManager.Instance.PlaySFX(saleEndSound.name);

        // Start cooldown
        _isOnCooldown = true;
        _cooldownTimer = cooldownDuration;

        OnSaleEnded?.Invoke();
        Debug.Log("[SaleEvent] Sale ended. Cooldown started.");
    }

    /// <summary>
    /// Gets the sale price for a given base price.
    /// </summary>
    public int GetSalePrice(int basePrice)
    {
        return Mathf.RoundToInt(basePrice * discountMultiplier);
    }
    #endregion
}
