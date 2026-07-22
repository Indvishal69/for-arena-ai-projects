using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// PlayerController.cs - Handles player movement via virtual joystick,
/// item pickup/drop system, interaction zone detection, and carry stack.
/// 
/// Features:
/// - Virtual joystick movement (left thumb)
/// - Auto-detect interaction zones when standing on them
/// - Carry items visually stacked above player head
/// - Upgradable speed and carry capacity
/// </summary>
public class PlayerController : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    /// <summary>Fired when player picks up an item</summary>
    public event Action<GameObject> OnItemPickedUp;
    /// <summary>Fired when player places an item on shelf</summary>
    public event Action<GameObject> OnItemPlaced;
    /// <summary>Fired when player collects money</summary>
    public event Action<int> OnMoneyCollected;
    /// <summary>Fired when interact state changes</summary>
    public event Action<InteractionZone> OnEnteredInteractionZone;
    public event Action OnExitedInteractionZone;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = Constants.PLAYER_BASE_SPEED;
    [SerializeField] private JoystickController joystickPrefab;
    [SerializeField] private Canvas joystickCanvas;

    [Header("Carry System")]
    [SerializeField] private int maxCarryCapacity = Constants.PLAYER_BASE_CARRY_CAPACITY;
    [SerializeField] private Transform carrySlotParent; // Where items stack visually
    [SerializeField] private float carryStackSpacing = 0.3f; // Vertical spacing between items

    [Header("Interaction")]
    [SerializeField] private float interactionRadius = 0.5f;
    [SerializeField] private LayerMask interactionLayerMask;
    [SerializeField] private Transform groundCheckPoint;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private string idleAnimParam = "Idle";
    [SerializeField] private string walkAnimParam = "Walk";
    [SerializeField] private string carryAnimParam = "Carry";
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private JoystickController _joystickInstance;

    // Carry stack
    private Stack<GameObject> _carriedItems = new Stack<GameObject>();
    public int CurrentCarryCount => _carriedItems.Count;
    public int MaxCarryCapacity => maxCarryCapacity;
    public bool IsAtMaxCapacity => _carriedItems.Count >= maxCarryCapacity;
    public bool IsCarrying => _carriedItems.Count > 0;

    // Interaction
    private InteractionZone _currentInteractionZone;
    private bool _isInteracting;

    // Direction facing
    private Vector2 _lastFacingDirection = Vector2.down;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        CreateJoystick();
        LoadPlayerStats();
    }

    private void Update()
    {
        HandleInteractionInput();
        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        MovePlayer();
        CheckInteractionZones();
    }
    #endregion

    #region ─── JOYSTICK ────────────────────────────────────────
    /// <summary>
    /// Creates a virtual joystick on the left side of the screen.
    /// Falls back to keyboard arrow keys if no joystick prefab.
    /// </summary>
    private void CreateJoystick()
    {
        if (joystickPrefab != null && joystickCanvas != null)
        {
            _joystickInstance = Instantiate(joystickPrefab, joystickCanvas.transform);
            _joystickInstance.OnJoystickInput += OnJoystickInputReceived;
        }
        else
        {
            Debug.LogWarning("[PlayerController] No joystick prefab assigned. Using keyboard input fallback.");
        }
    }

    private void OnJoystickInputReceived(Vector2 input)
    {
        _moveInput = input;
    }
    #endregion

    #region ─── MOVEMENT ────────────────────────────────────────
    /// <summary>
    /// Moves player based on joystick input.
    /// Uses Rigidbody2D for physics-based movement.
    /// </summary>
    private void MovePlayer()
    {
        // Fallback: Keyboard input if no joystick active
        if (_joystickInstance == null || !_joystickInstance.IsActive)
        {
            _moveInput = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")
            );
        }

        // Normalize diagonal movement
        if (_moveInput.magnitude > 1f)
            _moveInput.Normalize();

        // Apply movement
        Vector2 velocity = _moveInput * moveSpeed;
        _rb.linearVelocity = velocity;

        // Track facing direction
        if (_moveInput.magnitude > 0.1f)
        {
            _lastFacingDirection = _moveInput.normalized;
        }

        // Flip sprite based on direction (for side-view sprites)
        if (Mathf.Abs(_moveInput.x) > 0.1f)
        {
            spriteRenderer.flipX = _moveInput.x < 0;
        }
    }

    public void SetMoveSpeed(float newSpeed)
    {
        moveSpeed = newSpeed;
    }

    public float GetMoveSpeed() => moveSpeed;

    public Vector2 GetFacingDirection() => _lastFacingDirection;
    #endregion

    #region ─── INTERACTION ZONES ───────────────────────────────
    /// <summary>
    /// Checks if player is standing on an interaction zone.
    /// Uses overlap check at player's feet position.
    /// </summary>
    private void CheckInteractionZones()
    {
        Vector3 checkPos = groundCheckPoint != null 
            ? groundCheckPoint.position 
            : transform.position;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            checkPos, 
            interactionRadius, 
            interactionLayerMask
        );

        InteractionZone closestZone = null;
        float closestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent<InteractionZone>(out var zone))
            {
                float dist = Vector2.Distance(checkPos, hit.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestZone = zone;
                }
            }
        }

        if (closestZone != _currentInteractionZone)
        {
            // Exited old zone
            if (_currentInteractionZone != null)
            {
                OnExitedInteractionZone?.Invoke();
                _currentInteractionZone.SetHighlight(false);
            }

            _currentInteractionZone = closestZone;

            // Entered new zone
            if (_currentInteractionZone != null)
            {
                OnEnteredInteractionZone?.Invoke(_currentInteractionZone);
                _currentInteractionZone.SetHighlight(true);
            }
        }
    }

    /// <summary>
    /// Handles tap input to trigger interaction with the current zone.
    /// </summary>
    private void HandleInteractionInput()
    {
        if (_isInteracting) return;

        // Tap anywhere on screen OR tap the interaction button
        bool interactionPressed = Input.GetKeyDown(KeyCode.Space) 
                                  || Input.GetMouseButtonDown(0);

        if (interactionPressed && _currentInteractionZone != null)
        {
            StartCoroutine(PerformInteraction());
        }
    }

    /// <summary>
    /// Performs the interaction with a brief delay for visual feedback.
    /// </summary>
    private IEnumerator PerformInteraction()
    {
        _isInteracting = true;

        if (animator != null)
            animator.SetTrigger("Interact");

        yield return new WaitForSeconds(0.2f);

        _currentInteractionZone.Interact(this);
        _isInteracting = false;
    }

    public InteractionZone GetCurrentInteractionZone() => _currentInteractionZone;
    #endregion

    #region ─── CARRY SYSTEM ────────────────────────────────────
    /// <summary>
    /// Player picks up an item. Adds to carry stack if under capacity.
    /// Returns true if pickup succeeded.
    /// </summary>
    public bool PickUpItem(GameObject item)
    {
        if (IsAtMaxCapacity)
        {
            Debug.Log("[PlayerController] Carry capacity full!");
            return false;
        }

        _carriedItems.Push(item);
        item.transform.SetParent(carrySlotParent != null ? carrySlotParent : transform);

        // Stack items vertically with offset
        Vector3 stackOffset = Vector3.up * (_carriedItems.Count * carryStackSpacing);
        item.transform.localPosition = stackOffset;
        item.transform.localRotation = Quaternion.identity;

        // Disable physics on carried item so it doesn't fall
        if (item.TryGetComponent<Rigidbody2D>(out var rb)) rb.simulated = false;
        if (item.TryGetComponent<Collider2D>(out var col)) col.enabled = false;

        OnItemPickedUp?.Invoke(item);
        UpdateCarryAnimation();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("item_pickup");

        return true;
    }

    /// <summary>
    /// Player drops/takes item from carry stack.
    /// Returns the dropped item or null if empty.
    /// </summary>
    public GameObject DropItem()
    {
        if (_carriedItems.Count == 0) return null;

        GameObject item = _carriedItems.Pop();
        item.transform.SetParent(null);

        // Re-enable physics
        if (item.TryGetComponent<Rigidbody2D>(out var rb)) rb.simulated = true;
        if (item.TryGetComponent<Collider2D>(out var col)) col.enabled = true;

        OnItemPlaced?.Invoke(item);
        UpdateCarryAnimation();

        return item;
    }

    /// <summary>
    /// Peek at top item without removing it.
    /// </summary>
    public GameObject PeekCarriedItem()
    {
        return _carriedItems.Count > 0 ? _carriedItems.Peek() : null;
    }

    /// <summary>
    /// Clears all carried items (used when interrupted).
    /// </summary>
    public void ClearCarriedItems()
    {
        while (_carriedItems.Count > 0)
        {
            GameObject item = _carriedItems.Pop();
            Destroy(item);
        }
        UpdateCarryAnimation();
    }

    /// <summary>
    /// Upgrades the carry capacity by a given amount.
    /// </summary>
    public void UpgradeCarryCapacity(int additionalSlots)
    {
        maxCarryCapacity = Mathf.Min(
            maxCarryCapacity + additionalSlots,
            Constants.PLAYER_MAX_CARRY_CAPACITY
        );
        Debug.Log($"[PlayerController] Carry capacity upgraded to {maxCarryCapacity}");
    }

    private void UpdateCarryAnimation()
    {
        if (animator != null)
            animator.SetBool(carryAnimParam, _carriedItems.Count > 0);
    }
    #endregion

    #region ─── ANIMATIONS ──────────────────────────────────────
    private void UpdateAnimations()
    {
        if (animator == null) return;

        bool isMoving = _moveInput.magnitude > 0.1f;
        animator.SetBool(walkAnimParam, isMoving);
        animator.SetBool(idleAnimParam, !isMoving);
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    /// <summary>
    /// Loads player stats from save data.
    /// </summary>
    private void LoadPlayerStats()
    {
        // Stats will be loaded from SaveManager when it's ready
        if (GameManager.Instance != null && GameManager.Instance.SaveManager != null)
        {
            var saveData = GameManager.Instance.SaveManager.GetSaveData();
            if (saveData != null)
            {
                moveSpeed = saveData.playerMoveSpeed;
                maxCarryCapacity = saveData.playerCarryCapacity;
            }
        }
    }

    /// <summary>
    /// Saves current player stats for persistence.
    /// </summary>
    public void SavePlayerStats()
    {
        if (GameManager.Instance?.SaveManager?.GetSaveData() != null)
        {
            var saveData = GameManager.Instance.SaveManager.GetSaveData();
            saveData.playerMoveSpeed = moveSpeed;
            saveData.playerCarryCapacity = maxCarryCapacity;
        }
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        // Show interaction radius
        Gizmos.color = Color.cyan;
        Vector3 checkPos = groundCheckPoint != null 
            ? groundCheckPoint.position 
            : transform.position;
        Gizmos.DrawWireSphere(checkPos, interactionRadius);

        // Show carry count above player
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Vector3 labelPos = transform.position + Vector3.up * 2f;
            // Unity Gizmos don't support text, so we use a sphere
            Gizmos.DrawSphere(labelPos, 0.1f * CurrentCarryCount);
        }
    }
    #endregion
}
