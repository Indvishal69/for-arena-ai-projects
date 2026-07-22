using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// MoneyManager.cs - Tracks player's coins (soft currency) and gems (hard currency).
/// Handles add/subtract operations with event notifications for UI updates.
/// 
/// Features:
/// - Coin and gem tracking
/// - Spend/add with validation
/// - Animated UI counter updates
/// - Save integration
/// - Inflation system (prices increase as player progresses)
/// </summary>
public class MoneyManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<int> OnCoinsChanged;
    public event Action<int> OnGemsChanged;
    public event Action<int> OnCoinsAdded;
    public event Action<int> OnCoinsSpent;
    public event Action<int> OnGemsAdded;
    public event Action<int> OnGemsSpent;
    public event Action OnNotEnoughCoins;
    public event Action OnNotEnoughGems;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Currency")]
    [SerializeField] private int coins = Constants.STARTING_COINS;
    [SerializeField] private int gems = Constants.STARTING_GEMS;

    [Header("Max Values")]
    [SerializeField] private int maxCoins = 999999999;
    [SerializeField] private int maxGems = 99999;

    [Header("Inflation")]
    [SerializeField] private bool inflationEnabled = true;
    [SerializeField] private AnimationCurve inflationCurve = AnimationCurve.Linear(0, 1f, 50, 5f);
    // At level 50, prices are 5x default
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int Coins => coins;
    public int Gems => gems;
    public bool InflationEnabled => inflationEnabled;

    /// <summary>
    /// Gets the current inflation multiplier based on player level.
    /// </summary>
    public float InflationMultiplier
    {
        get
        {
            if (!inflationEnabled) return 1f;
            int level = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1;
            return inflationCurve.Evaluate(level);
        }
    }
    #endregion

    #region ─── COIN MANAGEMENT ─────────────────────────────────
    /// <summary>
    /// Adds coins to the player's balance.
    /// </summary>
    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        coins = Mathf.Min(coins + amount, maxCoins);
        OnCoinsChanged?.Invoke(coins);
        OnCoinsAdded?.Invoke(amount);

        Debug.Log($"[MoneyManager] +{Constants.CURRENCY_SYMBOL}{amount}. Balance: {Constants.CURRENCY_SYMBOL}{coins}");
    }

    /// <summary>
    /// Attempts to spend coins. Returns true if successful.
    /// </summary>
    public bool SpendCoins(int amount)
    {
        if (amount <= 0) return true;

        if (coins < amount)
        {
            OnNotEnoughCoins?.Invoke();
            Debug.Log($"[MoneyManager] Not enough coins! Need {Constants.CURRENCY_SYMBOL}{amount}, have {Constants.CURRENCY_SYMBOL}{coins}");
            return false;
        }

        coins -= amount;
        OnCoinsChanged?.Invoke(coins);
        OnCoinsSpent?.Invoke(amount);

        Debug.Log($"[MoneyManager] -{Constants.CURRENCY_SYMBOL}{amount}. Balance: {Constants.CURRENCY_SYMBOL}{coins}");
        return true;
    }

    /// <summary>
    /// Checks if player has enough coins without spending.
    /// </summary>
    public bool HasEnoughCoins(int amount)
    {
        return coins >= amount;
    }

    /// <summary>
    /// Gets the inflated price of an item.
    /// </summary>
    public int GetInflatedPrice(int basePrice)
    {
        return Mathf.RoundToInt(basePrice * InflationMultiplier);
    }
    #endregion

    #region ─── GEM MANAGEMENT ──────────────────────────────────
    /// <summary>
    /// Adds gems to the player's balance.
    /// </summary>
    public void AddGems(int amount)
    {
        if (amount <= 0) return;

        gems = Mathf.Min(gems + amount, maxGems);
        OnGemsChanged?.Invoke(gems);
        OnGemsAdded?.Invoke(amount);

        Debug.Log($"[MoneyManager] +{amount} gems. Balance: {gems}");
    }

    /// <summary>
    /// Attempts to spend gems. Returns true if successful.
    /// </summary>
    public bool SpendGems(int amount)
    {
        if (amount <= 0) return true;

        if (gems < amount)
        {
            OnNotEnoughGems?.Invoke();
            Debug.Log($"[MoneyManager] Not enough gems! Need {amount}, have {gems}");
            return false;
        }

        gems -= amount;
        OnGemsChanged?.Invoke(gems);
        OnGemsSpent?.Invoke(amount);

        Debug.Log($"[MoneyManager] -{amount} gems. Balance: {gems}");
        return true;
    }

    /// <summary>
    /// Checks if player has enough gems without spending.
    /// </summary>
    public bool HasEnoughGems(int amount)
    {
        return gems >= amount;
    }
    #endregion

    #region ─── EARNINGS ────────────────────────────────────────
    /// <summary>
    /// Calculates and adds offline earnings when player returns.
    /// </summary>
    public int CalculateOfflineEarnings(float secondsAway)
    {
        // Base earnings per hour
        float hoursAway = Mathf.Min(secondsAway / 3600f, Constants.OFFLINE_MAX_HOURS);
        
        // Calculate based on store level and staff
        int level = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1;
        int staffCount = GameManager.Instance?.StaffManager?.StaffCount ?? 0;
        
        float baseEarningsPerHour = 100f + (level * 50f) + (staffCount * 25f);
        float totalEarnings = baseEarningsPerHour * hoursAway * Constants.OFFLINE_EARNINGS_MULTIPLIER;

        return Mathf.RoundToInt(totalEarnings);
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    /// <summary>
    /// Gets money data for saving.
    /// </summary>
    public MoneySaveData GetSaveData()
    {
        return new MoneySaveData
        {
            coins = coins,
            gems = gems
        };
    }

    /// <summary>
    /// Loads money data from save.
    /// </summary>
    public void LoadFromSave(MoneySaveData data)
    {
        coins = data.coins;
        gems = data.gems;

        OnCoinsChanged?.Invoke(coins);
        OnGemsChanged?.Invoke(gems);
    }

    [System.Serializable]
    public struct MoneySaveData
    {
        public int coins;
        public int gems;
    }
    #endregion
}
