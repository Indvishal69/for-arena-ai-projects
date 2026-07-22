using UnityEngine;
using System.Collections;

/// <summary>
/// VIPCustomer.cs - Special premium customer with golden visual,
/// higher spending, and exclusive behavior.
/// 
/// Features:
/// - Golden glow aura
/// - Buys 3x-5x more items than normal customers
/// - Pays premium prices
/// - Provides tips on top of purchase
/// - Has higher patience
/// - Requires VIP section (unlocked later)
/// </summary>
public class VIPCustomer : CustomerAI
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("VIP Settings")]
    [SerializeField] private GameObject goldenAuraEffect;
    [SerializeField] private Color vipBodyColor = new Color(1f, 0.84f, 0f); // Gold
    [SerializeField] private float spendMultiplier = 4f; // Pays 4x normal price
    [SerializeField] private float tipChance = 0.8f; // 80% chance to tip
    [SerializeField] private int minTipAmount = 50;
    [SerializeField] private int maxTipAmount = 200;
    [SerializeField] private ParticleSystem sparkleEffect;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private bool _hasGivenTip;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private new void Awake()
    {
        base.Awake();
        
        // Apply VIP golden color
        if (Application.isPlaying)
        {
            ApplyVIPVisuals();
        }
    }

    private void Start()
    {
        // Activate golden aura
        if (goldenAuraEffect != null)
            goldenAuraEffect.SetActive(true);

        if (sparkleEffect != null)
            sparkleEffect.Play();
    }

    /// <summary>
    /// Applies VIP gold visuals and scaling.
    /// </summary>
    private void ApplyVIPVisuals()
    {
        // Change body color to gold
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (var renderer in renderers)
        {
            renderer.color = vipBodyColor;
        }

        // Scale up slightly (VIPs are more noticeable)
        Vector3 scale = transform.localScale * 1.1f;
        transform.localScale = scale;
    }
    #endregion

    #region ─── VIP BEHAVIOR ────────────────────────────────────
    /// <summary>
    /// VIPs give tips after being served.
    /// Called from CashCounter when serving.
    /// </summary>
    public int GetTipAmount()
    {
        if (!_hasGivenTip && UnityEngine.Random.value < tipChance)
        {
            _hasGivenTip = true;
            int tip = UnityEngine.Random.Range(minTipAmount, maxTipAmount + 1);
            Debug.Log($"[VIPCustomer] Gave a tip of {Constants.CURRENCY_SYMBOL}{tip}!");
            
            // Show tip particle effect
            if (sparkleEffect != null)
                sparkleEffect.Play();

            return tip;
        }
        return 0;
    }

    /// <summary>
    /// VIP spend multiplier on total bill.
    /// </summary>
    public float GetSpendMultiplier() => spendMultiplier;
    #endregion

    #region ─── CLEANUP ─────────────────────────────────────────
    private void OnDisable()
    {
        _hasGivenTip = false;
        if (goldenAuraEffect != null)
            goldenAuraEffect.SetActive(false);
    }
    #endregion
}
