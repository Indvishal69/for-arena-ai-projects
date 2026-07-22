using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// StoreReputation.cs - Manages the store's 1-5 star rating system.
/// 
/// Stars increase when: customers happy, store clean, fast service
/// Stars decrease when: empty shelves, long queues, dirty store, shoplifting
/// 
/// Higher stars = more customers, VIP customers at 5 stars.
/// </summary>
public class StoreReputation : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<int> OnReputationChanged; // Current reputation value
    public event Action<int> OnStarRatingChanged; // Star count (1-5)
    public event Action OnMaxStarsReached;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Reputation Settings")]
    [SerializeField] private int currentReputation = 500; // 0-1000 scale
    [SerializeField] private int maxReputation = 1000;
    [SerializeField] private int startingReputation = 500;

    [Header("Star Thresholds")]
    [SerializeField] private int[] starThresholds = { 0, 100, 300, 500, 750, 1000 };
    // 1 star: 0
    // 2 stars: 100
    // 3 stars: 300
    // 4 stars: 500
    // 5 stars: 750+

    [Header("Reputation Changes")]
    [SerializeField] private int happyCustomerGain = Constants.REPUTATION_GAIN_PER_HAPPY;
    [SerializeField] private int angryCustomerLoss = Constants.REPUTATION_LOSS_PER_ANGRY;
    [SerializeField] private int cleanStoreBonus = 2;
    [SerializeField] private int fullShelfBonus = 3;
    [SerializeField] private int shopliftingPenalty = 15;
    [SerializeField] private int decayAmount = 1;
    [SerializeField] private float decayInterval = Constants.REPUTATION_DECAY_INTERVAL;

    [Header("VIP")]
    [SerializeField] private int starsRequiredForVIP = 5;

    [Header("Visual")]
    [SerializeField] private Transform starDisplayParent;
    [SerializeField] private GameObject starActivePrefab;
    [SerializeField] private GameObject starInactivePrefab;
    [SerializeField] private TextMesh reputationLabel;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private int _currentStarRating;
    private bool _hasVIPUnlocked;
    private Coroutine _decayCoroutine;
    private GameObject[] _starVisuals;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int CurrentReputation => currentReputation;
    public int MaxReputation => maxReputation;
    public int CurrentStarRating => _currentStarRating;
    public bool IsVIPUnlocked => _hasVIPUnlocked;

    /// <summary>
    /// Gets star rating (1-5).
    /// </summary>
    public int GetStarRating() => _currentStarRating;

    /// <summary>
    /// Gets reputation as a 0-1 normalized value.
    /// </summary>
    public float GetNormalizedReputation() => (float)currentReputation / maxReputation;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        InitializeReputation();
    }

    private void OnEnable()
    {
        if (_decayCoroutine != null)
            StopCoroutine(_decayCoroutine);
        _decayCoroutine = StartCoroutine(ReputationDecayRoutine());
    }

    private void OnDisable()
    {
        if (_decayCoroutine != null)
        {
            StopCoroutine(_decayCoroutine);
            _decayCoroutine = null;
        }
    }

    /// <summary>
    /// Sets up reputation system with initial values.
    /// </summary>
    private void InitializeReputation()
    {
        currentReputation = startingReputation;
        CreateStarVisuals();
        UpdateStarRating();
        UpdateVisuals();
    }
    #endregion

    #region ─── REPUTATION CHANGES ──────────────────────────────
    /// <summary>
    /// Adds (or subtracts) reputation points.
    /// Positive values = gain, negative = loss.
    /// </summary>
    public void AddReputation(int amount)
    {
        int previousRep = currentReputation;
        currentReputation = Mathf.Clamp(currentReputation + amount, 0, maxReputation);

        OnReputationChanged?.Invoke(currentReputation);

        // Check if star rating changed
        int newStars = CalculateStarRating();
        if (newStars != _currentStarRating)
        {
            _currentStarRating = newStars;
            OnStarRatingChanged?.Invoke(_currentStarRating);
            UpdateStarVisuals();

            if (_currentStarRating >= maxReputation)
            {
                OnMaxStarsReached?.Invoke();
            }

            Debug.Log($"[StoreReputation] Star rating changed to {_currentStarRating} stars!");
        }

        UpdateVisuals();
    }

    /// <summary>
    /// Called when a customer is served happily.
    /// </summary>
    public void OnCustomerServedHappily()
    {
        AddReputation(happyCustomerGain);
    }

    /// <summary>
    /// Called when a customer leaves angrily.
    /// </summary>
    public void OnCustomerLeftAngry()
    {
        AddReputation(-angryCustomerLoss);
    }

    /// <summary>
    /// Called when store is cleaned.
    /// </summary>
    public void OnStoreCleaned()
    {
        AddReputation(cleanStoreBonus);
    }

    /// <summary>
    /// Called when all shelves are fully stocked.
    /// </summary>
    public void OnAllShelvesFull()
    {
        AddReputation(fullShelfBonus);
    }

    /// <summary>
    /// Called when a shoplifting event is caught.
    /// </summary>
    public void OnShopliftingCaught()
    {
        AddReputation(happyCustomerGain);
    }

    /// <summary>
    /// Called when a shoplifter escapes.
    /// </summary>
    public void OnShopliftingEscaped()
    {
        AddReputation(-shopliftingPenalty);
    }
    #endregion

    #region ─── STAR RATING ─────────────────────────────────────
    /// <summary>
    /// Calculates current star rating (1-5) from reputation value.
    /// </summary>
    private int CalculateStarRating()
    {
        for (int i = starThresholds.Length - 1; i >= 0; i--)
        {
            if (currentReputation >= starThresholds[i])
                return i + 1; // +1 because starThresholds[0] = 1 star
        }
        return 1;
    }

    /// <summary>
    /// Updates the star rating based on current reputation.
    /// </summary>
    private void UpdateStarRating()
    {
        _currentStarRating = CalculateStarRating();

        // Check VIP unlock
        if (_currentStarRating >= starsRequiredForVIP && !_hasVIPUnlocked)
        {
            _hasVIPUnlocked = true;
            Debug.Log("[StoreReputation] VIP customers unlocked!");
        }
    }

    /// <summary>
    /// Creates star visual game objects.
    /// </summary>
    private void CreateStarVisuals()
    {
        if (starDisplayParent == null) return;

        // Clear existing
        foreach (Transform child in starDisplayParent)
        {
            Destroy(child.gameObject);
        }

        _starVisuals = new GameObject[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject star = Instantiate(
                starInactivePrefab != null ? starInactivePrefab : new GameObject(),
                starDisplayParent
            );
            star.transform.localPosition = Vector3.right * i * 0.8f;
            _starVisuals[i] = star;
        }

        UpdateStarVisuals();
    }

    /// <summary>
    /// Updates star visuals to match current rating.
    /// </summary>
    private void UpdateStarVisuals()
    {
        if (_starVisuals == null) return;

        for (int i = 0; i < _starVisuals.Length; i++)
        {
            if (_starVisuals[i] != null)
            {
                // Toggle active/inactive based on star count
                bool isActive = i < _currentStarRating;
                SpriteRenderer sr = _starVisuals[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                    sr.color = isActive ? Color.yellow : Color.gray;
            }
        }
    }

    /// <summary>
    /// Updates all UI visuals.
    /// </summary>
    private void UpdateVisuals()
    {
        if (reputationLabel != null)
        {
            reputationLabel.text = $"★ {_currentStarRating}/5";
        }
    }
    #endregion

    #region ─── REPUTATION DECAY ────────────────────────────────
    /// <summary>
    /// Slowly decays reputation over time if store is neglected.
    /// </summary>
    private IEnumerator ReputationDecayRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(decayInterval);

            // Only decay if > 1 star (base protection)
            if (_currentStarRating > 1 && currentReputation > starThresholds[1])
            {
                AddReputation(-decayAmount);
            }
        }
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    /// <summary>
    /// Gets reputation data for saving.
    /// </summary>
    public ReputationSaveData GetSaveData()
    {
        return new ReputationSaveData
        {
            currentReputation = currentReputation,
            hasVIPUnlocked = _hasVIPUnlocked
        };
    }

    /// <summary>
    /// Loads reputation data from save.
    /// </summary>
    public void LoadFromSave(ReputationSaveData data)
    {
        if (data.currentReputation > 0)
        {
            currentReputation = data.currentReputation;
            _hasVIPUnlocked = data.hasVIPUnlocked;
            UpdateStarRating();
            UpdateVisuals();
            UpdateStarVisuals();
        }
    }

    [System.Serializable]
    public struct ReputationSaveData
    {
        public int currentReputation;
        public bool hasVIPUnlocked;
    }
    #endregion
}
