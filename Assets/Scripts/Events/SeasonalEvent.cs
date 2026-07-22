using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// SeasonalEvent.cs - Manages seasonal/holiday events.
/// 
/// Events: Christmas, Summer Sale, Back to School, Diwali, Black Friday
/// Each event adds themed decorations, special products, and bonuses.
/// </summary>
public class SeasonalEvent : MonoBehaviour
{
    #region ─── SEASONS ─────────────────────────────────────────
    public enum SeasonType
    {
        None,
        Christmas,
        SummerSale,
        BackToSchool,
        Diwali,
        BlackFriday,
        Halloween,
        NewYear
    }

    [System.Serializable]
    public class SeasonConfig
    {
        public SeasonType season;
        public string seasonName;
        public int startMonth;
        public int endMonth;
        public GameObject[] decorations;
        public ProductData.ProductCategory seasonalCategory;
        public Color seasonColor = Color.white;
        public AudioClip seasonMusic;
        public float customerMultiplier = 1.5f;
        public float earningsMultiplier = 1.2f;
        public int requiredLevel = 1;
    }
    #endregion

    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<SeasonType> OnSeasonStarted;
    public event Action<SeasonType> OnSeasonEnded;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Season Configuration")]
    [SerializeField] private SeasonConfig[] seasons;

    [Header("Active Season")]
    [SerializeField] private SeasonType activeSeason = SeasonType.None;

    [Header("Effects")]
    [SerializeField] private ParticleSystem seasonConfetti;
    [SerializeField] private AudioClip seasonStartSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private SeasonConfig _currentSeasonConfig;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public SeasonType ActiveSeason => activeSeason;
    public bool IsSeasonActive => activeSeason != SeasonType.None;
    public SeasonConfig CurrentSeason => _currentSeasonConfig;
    public float CustomerMultiplier => _currentSeasonConfig?.customerMultiplier ?? 1f;
    public float EarningsMultiplier => _currentSeasonConfig?.earningsMultiplier ?? 1f;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        InitializeSeasons();
    }

    private void Start()
    {
        // Check which season should be active based on date
        CheckAndActivateSeason();
    }

    /// <summary>
    /// Initializes season configurations.
    /// </summary>
    private void InitializeSeasons()
    {
        if (seasons == null || seasons.Length == 0)
        {
            seasons = new SeasonConfig[]
            {
                new SeasonConfig { season = SeasonType.Christmas, seasonName = "Christmas Sale", startMonth = 12, endMonth = 12, seasonColor = new Color(1f, 0.2f, 0.2f), customerMultiplier = 2f, earningsMultiplier = 1.5f },
                new SeasonConfig { season = SeasonType.SummerSale, seasonName = "Summer Sale", startMonth = 6, endMonth = 8, seasonColor = new Color(1f, 0.8f, 0f), customerMultiplier = 1.5f, earningsMultiplier = 1.3f },
                new SeasonConfig { season = SeasonType.BackToSchool, seasonName = "Back to School", startMonth = 9, endMonth = 9, seasonColor = new Color(0.2f, 0.5f, 1f), customerMultiplier = 1.8f, earningsMultiplier = 1.4f },
                new SeasonConfig { season = SeasonType.Diwali, seasonName = "Diwali Festival", startMonth = 10, endMonth = 11, seasonColor = new Color(1f, 0.5f, 0f), customerMultiplier = 1.6f, earningsMultiplier = 1.3f },
                new SeasonConfig { season = SeasonType.BlackFriday, seasonName = "Black Friday", startMonth = 11, endMonth = 11, seasonColor = new Color(0.1f, 0.1f, 0.1f), customerMultiplier = 3f, earningsMultiplier = 2f },
            };
        }
    }

    /// <summary>
    /// Checks the current date and activates the appropriate season.
    /// </summary>
    public void CheckAndActivateSeason()
    {
        int currentMonth = DateTime.Now.Month;

        foreach (var season in seasons)
        {
            if (currentMonth >= season.startMonth && currentMonth <= season.endMonth)
            {
                ActivateSeason(season.season);
                return;
            }
        }

        // No season active
        DeactivateSeason();
    }

    /// <summary>
    /// Activates a specific season event.
    /// </summary>
    public void ActivateSeason(SeasonType season)
    {
        if (activeSeason == season) return;

        // Deactivate previous season
        if (activeSeason != SeasonType.None)
            DeactivateSeason();

        activeSeason = season;
        _currentSeasonConfig = GetSeasonConfig(season);

        if (_currentSeasonConfig == null) return;

        // Activate decorations
        foreach (var deco in _currentSeasonConfig.decorations)
        {
            if (deco != null) deco.SetActive(true);
        }

        // Play confetti
        if (seasonConfetti != null)
            seasonConfetti.Play();

        // Play season music
        if (AudioManager.Instance != null)
        {
            if (_currentSeasonConfig.seasonMusic != null)
                AudioManager.Instance.PlayMusic(Array.IndexOf(
                    AudioManager.Instance.GetComponents<AudioSource>(), 
                    null
                )); // Simplified; actual music switching would use track index

            if (seasonStartSound != null)
                AudioManager.Instance.PlaySFX(seasonStartSound.name);
        }

        OnSeasonStarted?.Invoke(season);
        Debug.Log($"[SeasonalEvent] Season started: {_currentSeasonConfig.seasonName}");
    }

    /// <summary>
    /// Deactivates the current season.
    /// </summary>
    public void DeactivateSeason()
    {
        if (_currentSeasonConfig != null)
        {
            foreach (var deco in _currentSeasonConfig.decorations)
            {
                if (deco != null) deco.SetActive(false);
            }
        }

        SeasonType endedSeason = activeSeason;
        activeSeason = SeasonType.None;
        _currentSeasonConfig = null;

        OnSeasonEnded?.Invoke(endedSeason);
        Debug.Log($"[SeasonalEvent] Season ended: {endedSeason}");
    }

    /// <summary>
    /// Gets the config for a season type.
    /// </summary>
    private SeasonConfig GetSeasonConfig(SeasonType season)
    {
        foreach (var config in seasons)
        {
            if (config.season == season)
                return config;
        }
        return null;
    }
    #endregion
}
