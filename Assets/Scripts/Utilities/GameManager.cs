using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// GameManager.cs - Central singleton that manages game state,
/// holds references to all subsystem managers, and coordinates
/// game-wide events and transitions.
/// 
/// Use: GameManager.Instance.SomeMethod() from any script.
/// </summary>
public class GameManager : MonoBehaviour
{
    #region ─── SINGLETON ───────────────────────────────────────
    private static GameManager _instance;
    public static GameManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<GameManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("GameManager");
                    _instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeManagers();
    }
    #endregion

    #region ─── MANAGER REFERENCES ──────────────────────────────
    [Header("Manager References (auto-assigned)")]
    public MoneyManager MoneyManager { get; private set; }
    public AudioManager AudioManager { get; private set; }
    public SaveManager SaveManager { get; private set; }
    public LevelSystem LevelSystem { get; private set; }
    public AdManager AdManager { get; private set; }
    public ObjectPool ObjectPool { get; private set; }
    public CustomerSpawner CustomerSpawner { get; private set; }
    public StaffManager StaffManager { get; private set; }
    public StoreReputation StoreReputation { get; private set; }
    public AchievementManager AchievementManager { get; private set; }
    public DailyChallenges DailyChallenges { get; private set; }
    public UnlockManager UnlockManager { get; private set; }
    public IAPManager IAPManager { get; private set; }
    #endregion

    #region ─── GAME STATE ──────────────────────────────────────
    public enum GameState
    {
        Loading,
        MainMenu,
        Playing,
        Paused,
        StoreUpgrade,
        StaffManagement,
        EventActive
    }

    public GameState CurrentState { get; private set; } = GameState.Loading;

    [Header("Game Settings")]
    public bool IsTutorialActive = false;
    public bool IsFirstLaunch = true;

    // Events to notify other systems of state changes
    public event Action<GameState> OnGameStateChanged;
    public event Action OnGameInitialized;
    public event Action OnNewDayStarted;

    // Day/Night cycle tracking (in-game days)
    public int CurrentDay { get; private set; } = 1;
    public float DayDurationSeconds = 300f; // Each day is 5 minutes real time
    private float _dayTimer;
    #endregion

    #region ─── INITIALIZATION ──────────────────────────────────
    private void InitializeManagers()
    {
        StartCoroutine(InitializeRoutine());
    }

    private IEnumerator InitializeRoutine()
    {
        CurrentState = GameState.Loading;
        Debug.Log("[GameManager] Initializing managers...");

        // Step 1: Create ObjectPool first (others may depend on it)
        ObjectPool = GetComponentInChildren<ObjectPool>() ?? gameObject.AddComponent<ObjectPool>();
        yield return null;

        // Step 2: Core systems
        MoneyManager = GetComponentInChildren<MoneyManager>() ?? gameObject.AddComponent<MoneyManager>();
        AudioManager = GetComponentInChildren<AudioManager>() ?? gameObject.AddComponent<AudioManager>();
        yield return null;

        // Step 3: Save/Load system
        SaveManager = GetComponentInChildren<SaveManager>() ?? gameObject.AddComponent<SaveManager>();
        yield return null;

        // Step 4: Progression systems
        LevelSystem = GetComponentInChildren<LevelSystem>() ?? gameObject.AddComponent<LevelSystem>();
        AchievementManager = GetComponentInChildren<AchievementManager>() ?? gameObject.AddComponent<AchievementManager>();
        DailyChallenges = GetComponentInChildren<DailyChallenges>() ?? gameObject.AddComponent<DailyChallenges>();
        UnlockManager = GetComponentInChildren<UnlockManager>() ?? gameObject.AddComponent<UnlockManager>();
        yield return null;

        // Step 5: Store & Staff systems
        CustomerSpawner = GetComponentInChildren<CustomerSpawner>() ?? gameObject.AddComponent<CustomerSpawner>();
        StaffManager = GetComponentInChildren<StaffManager>() ?? gameObject.AddComponent<StaffManager>();
        StoreReputation = GetComponentInChildren<StoreReputation>() ?? gameObject.AddComponent<StoreReputation>();
        yield return null;

        // Step 6: Monetization
        AdManager = GetComponentInChildren<AdManager>() ?? gameObject.AddComponent<AdManager>();
        IAPManager = GetComponentInChildren<IAPManager>() ?? gameObject.AddComponent<IAPManager>();
        yield return null;

        // Load saved data
        SaveManager.LoadGame();

        IsFirstLaunch = SaveManager.IsFirstLaunch();

        Debug.Log("[GameManager] All managers initialized successfully!");
        CurrentState = GameState.MainMenu;
        OnGameInitialized?.Invoke();
    }

    private void Start()
    {
        if (SaveManager != null && !SaveManager.IsFirstLaunch())
        {
            StartGame();
        }
    }
    #endregion

    #region ─── GAME LOOP ───────────────────────────────────────
    private void Update()
    {
        if (CurrentState != GameState.Playing && CurrentState != GameState.EventActive)
            return;

        // Day/Night cycle
        _dayTimer += Time.deltaTime;
        if (_dayTimer >= DayDurationSeconds)
        {
            _dayTimer = 0f;
            AdvanceDay();
        }
    }

    private void AdvanceDay()
    {
        CurrentDay++;
        OnNewDayStarted?.Invoke();
        Debug.Log($"[GameManager] Day {CurrentDay} started!");
    }
    #endregion

    #region ─── STATE MANAGEMENT ────────────────────────────────
    public void SetState(GameState newState)
    {
        GameState previousState = CurrentState;
        CurrentState = newState;
        OnGameStateChanged?.Invoke(newState);
        Debug.Log($"[GameManager] State changed: {previousState} → {newState}");
    }

    public void StartGame()
    {
        SetState(GameState.Playing);
        if (IsFirstLaunch)
        {
            IsTutorialActive = true;
        }
    }

    public void PauseGame()
    {
        if (CurrentState == GameState.Playing)
        {
            SetState(GameState.Paused);
            Time.timeScale = 0f;
        }
    }

    public void ResumeGame()
    {
        if (CurrentState == GameState.Paused)
        {
            SetState(GameState.Playing);
            Time.timeScale = 1f;
        }
    }

    public void QuitGame()
    {
        SaveManager.SaveGame();
        Application.Quit();
    }
    #endregion

    #region ─── UTILITY ─────────────────────────────────────────
    private void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            SaveManager.SaveGame();
        }
    }

    private void OnApplicationQuit()
    {
        SaveManager.SaveGame();
    }
    #endregion
}
