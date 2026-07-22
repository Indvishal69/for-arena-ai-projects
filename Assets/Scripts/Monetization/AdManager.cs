using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// AdManager.cs - Manages AdMob ad integration.
/// 
/// Ad Types:
/// - Rewarded Ads (user chooses to watch for rewards)
/// - Interstitial Ads (between screens/levels)
/// - Banner Ads (persistent bottom bar)
/// 
/// IMPORTANT: Never show ads during active gameplay.
/// All ads are optional and work only with internet.
/// </summary>
public class AdManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnRewardedAdLoaded;
    public event Action OnRewardedAdCompleted;
    public event Action<string> OnRewardedAdFailed;
    public event Action OnInterstitialAdClosed;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Ad Settings")]
    [SerializeField] private bool testMode = true;
    [SerializeField] private bool adsEnabled = true;

    [Header("AdMob IDs (Test IDs used by default)")]
    [SerializeField] private string rewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917"; // Test ID
    [SerializeField] private string interstitialAdUnitId = "ca-app-pub-3940256099942544/1033173712"; // Test ID
    [SerializeField] private string bannerAdUnitId = "ca-app-pub-3940256099942544/6300978111"; // Test ID

    [Header("Timing")]
    [SerializeField] private float rewardedAdCooldown = Constants.REWARDED_AD_COOLDOWN;
    [SerializeField] private float interstitialCooldown = Constants.INTERSTITIAL_COOLDOWN;
    [SerializeField] private float interstitialFirstDelay = Constants.INTERSTITIAL_FIRST_DELAY;

    [Header("Banner")]
    [SerializeField] private GameObject bannerPrefab;
    [SerializeField] private Vector2 bannerSize = new Vector2(320, 50);
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private DateTime _lastRewardedAdTime = DateTime.MinValue;
    private DateTime _lastInterstitialTime = DateTime.MinValue;
    private DateTime _gameStartTime;
    private bool _isRewardedAdLoading;
    private bool _isInterstitialAdLoading;
    private bool _hasNoAdsPurchase;
    private Coroutine _bannerCoroutine;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsAdsEnabled => adsEnabled && !_hasNoAdsPurchase;
    public bool IsRewardedAdAvailable => 
        IsAdsEnabled && 
        !_isRewardedAdLoading && 
        (DateTime.Now - _lastRewardedAdTime).TotalSeconds >= rewardedAdCooldown;

    public bool IsInterstitialAvailable =>
        IsAdsEnabled &&
        !_isInterstitialAdLoading &&
        (DateTime.Now - _lastInterstitialTime).TotalSeconds >= interstitialCooldown &&
        (DateTime.Now - _gameStartTime).TotalSeconds >= interstitialFirstDelay;

    public bool HasNoAdsPurchase
    {
        get => _hasNoAdsPurchase;
        set
        {
            _hasNoAdsPurchase = value;
            if (value)
            {
                HideBanner();
            }
        }
    }
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        _gameStartTime = DateTime.Now;

        if (adsEnabled && !testMode)
        {
            InitializeAdMob();
        }

        // Show banner ad
        if (!_hasNoAdsPurchase)
        {
            ShowBanner();
        }
    }

    /// <summary>
    /// Initializes Google AdMob SDK.
    /// </summary>
    private void InitializeAdMob()
    {
        Debug.Log("[AdManager] Initializing AdMob...");
        // TODO: Implement actual AdMob SDK initialization:
        // MobileAds.Initialize(initStatus => { ... });
    }
    #endregion

    #region ─── REWARDED ADS ────────────────────────────────────
    /// <summary>
    /// Loads a rewarded ad.
    /// </summary>
    public void LoadRewardedAd()
    {
        if (!IsAdsEnabled) return;

        _isRewardedAdLoading = true;
        Debug.Log("[AdManager] Loading rewarded ad...");

        // TODO: Implement actual rewarded ad loading:
        // RewardedAd.Load(...)
        // ad.OnAdLoaded += ...;
        // ad.OnUserEarnedReward += ...;

        // For testing, simulate loading
        StartCoroutine(SimulateAdLoad(true));
    }

    /// <summary>
    /// Shows a rewarded ad if loaded.
    /// </summary>
    public void ShowRewardedAd(Action onReward)
    {
        if (!IsAdsEnabled)
        {
            onReward?.Invoke();
            return;
        }

        if (!IsRewardedAdAvailable)
        {
            Debug.Log("[AdManager] Rewarded ad not available yet.");
            return;
        }

        Debug.Log("[AdManager] Showing rewarded ad...");
        // TODO: Implement actual ad showing:
        // if (rewardedAd != null) rewardedAd.Show(userEarnedReward => { ... });

        // For testing, simulate reward
        StartCoroutine(SimulateAdView(true, onReward));
    }

    /// <summary>
    /// Simulates an ad loading/viewing for testing.
    /// </summary>
    private IEnumerator SimulateAdLoad(bool success)
    {
        yield return new WaitForSeconds(1f);
        _isRewardedAdLoading = false;

        if (success)
        {
            OnRewardedAdLoaded?.Invoke();
            Debug.Log("[AdManager] Rewarded ad loaded.");
        }
        else
        {
            OnRewardedAdFailed?.Invoke("Simulated failure");
        }
    }

    private IEnumerator SimulateAdView(bool success, Action onReward)
    {
        yield return new WaitForSeconds(2f);
        _lastRewardedAdTime = DateTime.Now;

        if (success)
        {
            OnRewardedAdCompleted?.Invoke();
            onReward?.Invoke();
            Debug.Log("[AdManager] Rewarded ad completed.");
        }
        else
        {
            OnRewardedAdFailed?.Invoke("Ad skipped or failed");
        }
    }
    #endregion

    #region ─── INTERSTITIAL ADS ────────────────────────────────
    /// <summary>
    /// Shows an interstitial ad if available.
    /// </summary>
    public void ShowInterstitial()
    {
        if (!IsInterstitialAvailable) return;

        _isInterstitialAdLoading = true;
        Debug.Log("[AdManager] Showing interstitial ad...");

        // TODO: Implement actual interstitial:
        // if (interstitialAd != null) interstitialAd.Show();

        // Simulate
        StartCoroutine(SimulateInterstitial());
    }

    private IEnumerator SimulateInterstitial()
    {
        yield return new WaitForSeconds(1.5f);
        _lastInterstitialTime = DateTime.Now;
        _isInterstitialAdLoading = false;
        OnInterstitialAdClosed?.Invoke();
        Debug.Log("[AdManager] Interstitial ad closed.");
    }
    #endregion

    #region ─── BANNER ADS ──────────────────────────────────────
    /// <summary>
    /// Shows a banner ad at the bottom of the screen.
    /// </summary>
    public void ShowBanner()
    {
        if (!IsAdsEnabled || _hasNoAdsPurchase) return;

        Debug.Log("[AdManager] Showing banner ad...");
        // TODO: Implement actual banner:
        // BannerView banner = new BannerView(bannerAdUnitId, AdSize.Banner, AdPosition.Bottom);
        // banner.LoadAd(new AdRequest());
    }

    /// <summary>
    /// Hides the banner ad.
    /// </summary>
    public void HideBanner()
    {
        Debug.Log("[AdManager] Hiding banner ad.");
        // TODO: bannerView?.Hide();
    }

    /// <summary>
    /// Destroys the banner ad completely.
    /// </summary>
    public void DestroyBanner()
    {
        Debug.Log("[AdManager] Destroying banner ad.");
        // TODO: bannerView?.Destroy();
    }
    #endregion

    #region ─── REWARD PLACEMENTS ───────────────────────────────
    /// <summary>
    /// Shows a rewarded ad to double earnings.
    /// </summary>
    public void ShowDoubleEarningsAd(Action onReward)
    {
        ShowRewardedAd(onReward);
    }

    /// <summary>
    /// Shows a rewarded ad to get free restock.
    /// </summary>
    public void ShowFreeRestockAd(Action onReward)
    {
        ShowRewardedAd(onReward);
    }

    /// <summary>
    /// Shows a rewarded ad to speed up construction.
    /// </summary>
    public void ShowSpeedUpConstructionAd(Action onReward)
    {
        ShowRewardedAd(onReward);
    }

    /// <summary>
    /// Shows a rewarded ad to revive reputation.
    /// </summary>
    public void ShowReviveReputationAd(Action onReward)
    {
        ShowRewardedAd(onReward);
    }

    /// <summary>
    /// Shows a rewarded ad to double offline earnings.
    /// </summary>
    public void ShowDoubleOfflineEarningsAd(Action onReward)
    {
        ShowRewardedAd(onReward);
    }

    /// <summary>
    /// Shows a rewarded ad to get gems.
    /// </summary>
    public void ShowGemRewardAd(Action onReward)
    {
        ShowRewardedAd(onReward);
    }
    #endregion
}
