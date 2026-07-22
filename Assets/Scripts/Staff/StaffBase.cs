using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// StaffBase.cs - Base class for all staff types.
/// Provides common properties, upgrade system, and AI framework.
/// 
/// Staff Types: Stocker, Cashier, Cleaner, Security, Manager, Delivery
/// Each inherits from this base and implements their specific AI.
/// </summary>
public abstract class StaffBase : MonoBehaviour
{
    #region ─── STAFF TIER ──────────────────────────────────────
    public enum StaffTier
    {
        Trainee = 1,
        Regular = 2,
        Expert = 3
    }
    #endregion

    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<StaffBase> OnLevelUp;
    public event Action<StaffBase> OnHired;
    public event Action<StaffBase> OnFired;
    public event Action<StaffBase> OnMoodChanged;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Staff Info")]
    [SerializeField] protected string staffName = "Employee";
    [SerializeField] protected Sprite staffPortrait;
    [SerializeField] protected StaffType staffType;
    [SerializeField] protected int hireCost = 1000;
    [SerializeField] protected StaffTier currentTier = StaffTier.Trainee;

    [Header("Stats")]
    [SerializeField] protected float workSpeed = 1f;
    [SerializeField] protected float moveSpeed = Constants.CUSTOMER_WALK_SPEED;
    [SerializeField] protected int carryCapacity = 5;

    [Header("Upgrade")]
    [SerializeField] protected int upgradeCost = 2000;
    [SerializeField] protected float speedUpgradeMultiplier = 1.3f;
    [SerializeField] protected int maxTier = 3;

    [Header("Mood")]
    [SerializeField] protected float mood = 100f; // 0-100
    [SerializeField] protected float moodDecayRate = 0.5f; // Per minute
    [SerializeField] protected GameObject happyEmoji;
    [SerializeField] protected GameObject sadEmoji;

    [Header("Visual")]
    [SerializeField] protected SpriteRenderer bodyRenderer;
    [SerializeField] protected Animator animator;
    [SerializeField] protected Transform visualRoot;

    [Header("Work Area")]
    [SerializeField] protected Transform idlePosition;
    [SerializeField] protected Transform workAreaCenter;
    [SerializeField] protected float workRadius = 5f;
    #endregion

    #region ─── ENUMS ───────────────────────────────────────────
    public enum StaffType
    {
        Stocker,
        Cashier,
        Cleaner,
        Security,
        Manager,
        Delivery
    }

    public enum StaffState
    {
        Idle,
        Moving,
        Working,
        Returning,
        Break
    }

    public StaffState CurrentState { get; protected set; } = StaffState.Idle;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    protected Coroutine _workCoroutine;
    protected Coroutine _moodCoroutine;
    protected float _workTimer;
    protected Vector3 _targetPosition;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public string StaffName => staffName;
    public Sprite StaffPortrait => staffPortrait;
    public StaffType Type => staffType;
    public StaffTier Tier => currentTier;
    public int HireCost => hireCost;
    public int UpgradeCost => upgradeCost;
    public float WorkSpeed => workSpeed;
    public float Mood => mood;
    public bool IsMaxTier => (int)currentTier >= maxTier;
    public Transform IdlePosition => idlePosition;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    protected virtual void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();
        if (visualRoot == null) visualRoot = transform;
    }

    protected virtual void Start()
    {
        // Start mood tracking
        _moodCoroutine = StartCoroutine(MoodDecayRoutine());

        // Start work AI
        _workCoroutine = StartCoroutine(WorkRoutine());
    }

    protected virtual void OnEnable()
    {
        OnHired?.Invoke(this);
    }

    protected virtual void OnDisable()
    {
        if (_moodCoroutine != null) StopCoroutine(_moodCoroutine);
        if (_workCoroutine != null) StopCoroutine(_workCoroutine);
    }
    #endregion

    #region ─── ABSTRACT METHODS ────────────────────────────────
    /// <summary>
    /// Each staff type implements their specific work logic.
    /// Called by the WorkRoutine coroutine.
    /// </summary>
    protected abstract IEnumerator PerformWork();

    /// <summary>
    /// Finds the next work target for this staff type.
    /// Returns true if a valid target was found.
    /// </summary>
    protected abstract bool FindNextWorkTarget();
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    /// <summary>
    /// Main work AI loop. States: Idle → FindTarget → Move → Work → Repeat
    /// </summary>
    protected virtual IEnumerator WorkRoutine()
    {
        while (true)
        {
            // Idle briefly
            CurrentState = StaffState.Idle;
            UpdateAnimation();
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.5f, 1.5f));

            // Find next work target
            CurrentState = StaffState.Moving;
            UpdateAnimation();

            bool hasTarget = FindNextWorkTarget();
            if (!hasTarget)
            {
                // No work to do, go to idle position
                if (idlePosition != null)
                {
                    yield return StartCoroutine(MoveToPosition(idlePosition.position));
                }
                yield return new WaitForSeconds(2f);
                continue;
            }

            // Move to target
            yield return StartCoroutine(MoveToPosition(_targetPosition));

            // Work
            CurrentState = StaffState.Working;
            UpdateAnimation();
            yield return StartCoroutine(PerformWork());

            // Brief pause between tasks
            yield return new WaitForSeconds(0.3f / workSpeed);
        }
    }

    /// <summary>
    /// Moves staff to a target position.
    /// </summary>
    protected IEnumerator MoveToPosition(Vector3 target)
    {
        _targetPosition = target;
        CurrentState = StaffState.Moving;

        while (Vector3.Distance(transform.position, target) > 0.1f)
        {
            Vector3 direction = (target - transform.position).normalized;
            transform.position += direction * moveSpeed * Time.deltaTime;

            // Flip sprite based on direction
            if (Mathf.Abs(direction.x) > 0.1f && bodyRenderer != null)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * (direction.x > 0 ? 1 : -1);
                transform.localScale = scale;
            }

            UpdateAnimation();
            yield return null;
        }

        transform.position = target;
    }

    /// <summary>
    /// Updates animation parameters based on current state.
    /// </summary>
    protected virtual void UpdateAnimation()
    {
        if (animator == null) return;

        animator.SetBool("IsMoving", CurrentState == StaffState.Moving);
        animator.SetBool("IsWorking", CurrentState == StaffState.Working);
        animator.SetInteger("State", (int)CurrentState);
    }
    #endregion

    #region ─── MOOD SYSTEM ─────────────────────────────────────
    /// <summary>
    /// Decays staff mood over time.
    /// Low mood = slower work speed.
    /// </summary>
    private IEnumerator MoodDecayRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(60f); // Every minute
            mood = Mathf.Max(0, mood - moodDecayRate);

            // Mood affects work speed
            float moodMultiplier = 0.5f + (mood / 100f) * 0.5f; // 0.5 to 1.0
            // Applied in subclasses when performing work

            OnMoodChanged?.Invoke(this);

            // Show emoji at critical mood levels
            if (mood < 20f && sadEmoji != null)
            {
                sadEmoji.SetActive(true);
                happyEmoji?.SetActive(false);
            }
            else if (mood > 80f && happyEmoji != null)
            {
                happyEmoji.SetActive(true);
                sadEmoji?.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Boosts staff mood (e.g., by giving break or bonus).
    /// </summary>
    public void BoostMood(float amount)
    {
        mood = Mathf.Min(100f, mood + amount);
        OnMoodChanged?.Invoke(this);
        Debug.Log($"[StaffBase] {staffName} mood boosted to {mood}");
    }
    #endregion

    #region ─── UPGRADE SYSTEM ──────────────────────────────────
    /// <summary>
    /// Upgrades staff to next tier.
    /// Returns true if successful.
    /// </summary>
    public virtual bool Upgrade()
    {
        if (IsMaxTier)
        {
            Debug.Log($"[StaffBase] {staffName} is already max tier!");
            return false;
        }

        // Try to spend money
        if (GameManager.Instance?.MoneyManager != null &&
            GameManager.Instance.MoneyManager.SpendCoins(upgradeCost))
        {
            currentTier = (StaffTier)((int)currentTier + 1);
            workSpeed *= speedUpgradeMultiplier;
            moveSpeed *= 1.1f;
            upgradeCost = Mathf.RoundToInt(upgradeCost * 1.8f);

            OnLevelUp?.Invoke(this);
            Debug.Log($"[StaffBase] {staffName} upgraded to {currentTier}!");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Fires this staff member.
    /// </summary>
    public void Fire()
    {
        OnFired?.Invoke(this);
        Debug.Log($"[StaffBase] {staffName} has been fired.");
        gameObject.SetActive(false);
        Destroy(gameObject, 0.5f);
    }

    /// <summary>
    /// Gets effective work speed considering mood.
    /// </summary>
    protected float GetEffectiveSpeed()
    {
        float moodMultiplier = 0.5f + (mood / 100f) * 0.5f;
        return workSpeed * moodMultiplier;
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    protected virtual void OnDrawGizmos()
    {
        if (workAreaCenter != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(workAreaCenter.position, workRadius);
        }
    }
    #endregion
}
