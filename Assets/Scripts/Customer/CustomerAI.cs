using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// CustomerAI.cs - Full state machine AI for customers.
/// 
/// States:
/// Entering → Walking_To_Shelf → Browsing → Picking_Items →
/// Walking_To_Counter → Waiting_In_Queue → Being_Served →
/// Leaving_Happy or Leaving_Angry
/// 
/// Uses simple point-to-point movement (no NavMesh required).
/// Path walks between waypoints defined in the store.
/// </summary>
public class CustomerAI : MonoBehaviour
{
    #region ─── STATE MACHINE ───────────────────────────────────
    public enum CustomerState
    {
        Spawning,
        Entering,
        WalkingToShelf,
        Browsing,
        PickingItems,
        WalkingToCounter,
        WaitingInQueue,
        BeingServed,
        LeavingHappy,
        LeavingAngry,
        Despawning
    }

    public CustomerState CurrentState { get; private set; } = CustomerState.Spawning;

    public enum CustomerMood
    {
        Happy,
        Neutral,
        Angry
    }

    public CustomerMood Mood { get; private set; } = CustomerMood.Neutral;
    #endregion

    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<CustomerAI> OnCustomerServed;
    public event Action<CustomerAI> OnCustomerLeft;
    public event Action<CustomerAI, CustomerMood> OnCustomerMoodChanged;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Movement")]
    [SerializeField] private float walkSpeed = Constants.CUSTOMER_WALK_SPEED;
    [SerializeField] private Transform visualTransform; // The sprite/visual root

    [Header("Shopping Behavior")]
    [SerializeField] private float browseMinTime = Constants.CUSTOMER_BROWSE_MIN_TIME;
    [SerializeField] private float browseMaxTime = Constants.CUSTOMER_BROWSE_MAX_TIME;
    [SerializeField] private int minItemsToPick = 1;
    [SerializeField] private int maxItemsToPick = 3;

    [Header("Patience")]
    [SerializeField] private float maxWaitTime = Constants.CUSTOMER_ANGER_WAIT_TIME;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private SpriteRenderer itemInHandRenderer; // Shows picked item
    [SerializeField] private GameObject happyEmojiPrefab;
    [SerializeField] private GameObject angryEmojiPrefab;
    [SerializeField] private GameObject neutralEmojiPrefab;
    [SerializeField] private Transform emojiAnchor;

    [Header("Shopping List")]
    [SerializeField] private ProductData.ProductCategory preferredCategory; // If assigned
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    // Movement
    private Vector3 _targetPosition;
    private Queue<Vector3> _pathQueue = new Queue<Vector3>();
    private Vector3 _lastPosition;
    private float _idleTimer;

    // Shopping
    private ShelfManager _targetShelf;
    private CashCounter _targetCounter;
    private int _itemsToPick;
    private List<GameObject> _purchasedItems = new List<GameObject>();

    // Queue
    private CustomerQueue _customerQueue;
    private int _queuePosition;
    private float _waitTimer;

    // Components
    private Collider2D _collider;
    private SpriteRenderer _spriteRenderer;
    private Animator _animator;

    // Coroutines
    private Coroutine _stateCoroutine;

    // Spawn reference
    private CustomerSpawner _spawner;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int QueuePosition => _queuePosition;
    public int PurchasedItemCount => _purchasedItems.Count;
    public float TotalBill { get; private set; }
    public bool IsVIP { get; private set; }
    public float PatienceRemaining => maxWaitTime - _waitTimer;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _animator = GetComponent<Animator>();

        if (visualTransform == null)
            visualTransform = transform.Find("Visual");

        if (bodyRenderer == null)
            bodyRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        // Start the customer AI state machine when spawned
        ResetCustomer();
    }

    private void Update()
    {
        // Only process state logic in playing state
        if (GameManager.Instance != null && 
            GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        UpdateMovement();
        UpdateEmoji();
    }
    #endregion

    #region ─── INITIALIZATION ──────────────────────────────────
    /// <summary>
    /// Initializes the customer with spawner reference and starts the AI.
    /// </summary>
    public void Initialize(CustomerSpawner spawner, bool isVIP = false, 
                           ProductData.ProductCategory forcedCategory = ProductData.ProductCategory.TShirts)
    {
        _spawner = spawner;
        IsVIP = isVIP;

        // VIP customers have higher patience and pick more items
        if (isVIP)
        {
            walkSpeed *= 0.8f; // VIPs walk slower (more leisurely)
            maxWaitTime *= 1.5f;
            maxItemsToPick = 5;
            preferredCategory = ProductData.ProductCategory.Premium; // VIPs want premium
        }
        else if (forcedCategory != ProductData.ProductCategory.TShirts)
        {
            preferredCategory = forcedCategory;
        }
        else
        {
            // Random preference
            preferredCategory = (ProductData.ProductCategory)
                UnityEngine.Random.Range(0, (int)ProductData.ProductCategory.Count);
        }
    }

    /// <summary>
    /// Resets all customer state for reuse from object pool.
    /// </summary>
    private void ResetCustomer()
    {
        CurrentState = CustomerState.Spawning;
        Mood = CustomerMood.Neutral;
        TotalBill = 0f;
        _itemsToPick = 0;
        _purchasedItems.Clear();
        _pathQueue.Clear();
        _waitTimer = 0f;
        _queuePosition = -1;
        _targetShelf = null;
        _targetCounter = null;
        _idleTimer = 0f;

        if (itemInHandRenderer != null)
            itemInHandRenderer.gameObject.SetActive(false);

        if (_animator != null)
            _animator.SetBool("Walking", false);

        // Start the state machine
        if (_stateCoroutine != null)
            StopCoroutine(_stateCoroutine);
        _stateCoroutine = StartCoroutine(StateMachineRoutine());
    }
    #endregion

    #region ─── STATE MACHINE ───────────────────────────────────
    /// <summary>
    /// Main state machine coroutine.
    /// Each state runs until it completes then transitions.
    /// </summary>
    private IEnumerator StateMachineRoutine()
    {
        // STATE: Entering
        CurrentState = CustomerState.Entering;
        Debug.Log($"[CustomerAI] Entering store...");

        // Move from spawn point to entrance, then into store
        yield return StartCoroutine(MoveToEntrance());

        // STATE: Walking to shelf
        CurrentState = CustomerState.WalkingToShelf;
        _targetShelf = FindBestShelf();

        if (_targetShelf == null)
        {
            // No shelves available or all empty → leave angry
            yield return StartCoroutine(LeaveAngry("No shelves available!"));
            yield break;
        }

        Debug.Log($"[CustomerAI] Walking to shelf: {_targetShelf.name}");
        yield return StartCoroutine(MoveToPosition(
            _targetShelf.GetCustomerWaitPosition()
        ));

        // STATE: Browsing
        CurrentState = CustomerState.Browsing;
        float browseTime = UnityEngine.Random.Range(browseMinTime, browseMaxTime);
        Debug.Log($"[CustomerAI] Browsing for {browseTime:F1}s...");

        // Play browsing animation
        if (_animator != null)
            _animator.SetTrigger("Browse");

        yield return new WaitForSeconds(browseTime);

        // Check if shelf has items
        if (_targetShelf.IsEmpty())
        {
            yield return StartCoroutine(LeaveAngry("Shelf empty!"));
            yield break;
        }

        // STATE: Picking items
        CurrentState = CustomerState.PickingItems;
        _itemsToPick = UnityEngine.Random.Range(
            minItemsToPick,
            Mathf.Min(maxItemsToPick, _targetShelf.CurrentStock + 1)
        );

        Debug.Log($"[CustomerAI] Picking {_itemsToPick} items...");
        for (int i = 0; i < _itemsToPick; i++)
        {
            GameObject item = _targetShelf.TakeItem();
            if (item != null)
            {
                _purchasedItems.Add(item);
                TotalBill += _targetShelf.GetSellPrice();

                // Show item in hand
                if (itemInHandRenderer != null && i == 0)
                {
                    itemInHandRenderer.sprite = item.GetComponent<SpriteRenderer>()?.sprite;
                    itemInHandRenderer.gameObject.SetActive(true);
                }

                // Small delay between picking each item
                yield return new WaitForSeconds(0.3f);
            }
            else break;
        }

        // STATE: Walking to counter
        CurrentState = CustomerState.WalkingToCounter;
        _targetCounter = FindCashCounter();

        if (_targetCounter == null)
        {
            yield return StartCoroutine(LeaveAngry("No cash counter!"));
            yield break;
        }

        Debug.Log($"[CustomerAI] Walking to counter...");
        yield return StartCoroutine(MoveToPosition(
            _targetCounter.GetQueueEndPosition()
        ));

        // STATE: Waiting in queue
        CurrentState = CustomerState.WaitingInQueue;
        _customerQueue = _targetCounter.GetQueue();
        _queuePosition = _customerQueue.JoinQueue(this);

        Debug.Log($"[CustomerAI] Joined queue at position {_queuePosition}");

        // Wait until being served
        _waitTimer = 0f;
        while (_queuePosition > 0 && _waitTimer < maxWaitTime)
        {
            _waitTimer += Time.deltaTime;
            _queuePosition = _customerQueue.GetPosition(this);

            // Update position in queue (move forward as queue advances)
            UpdateQueuePosition();

            yield return null;
        }

        // If waited too long, leave angry
        if (_waitTimer >= maxWaitTime)
        {
            _customerQueue.LeaveQueue(this);
            yield return StartCoroutine(LeaveAngry("Tired of waiting!"));
            yield break;
        }

        // STATE: Being served
        CurrentState = CustomerState.BeingServed;
        Debug.Log($"[CustomerAI] Being served...");

        yield return StartCoroutine(BeingServed());

        // STATE: Leaving happy
        yield return StartCoroutine(LeaveHappy());

        _stateCoroutine = null;
    }

    /// <summary>
    /// Being served: wait for cashier to process payment.
    /// Money is added to the cash counter's pending collection.
    /// </summary>
    private IEnumerator BeingServed()
    {
        // Play serve animation
        if (_animator != null)
            _animator.SetTrigger("BeingServed");

        // Wait for cashier to process (timer or real cashier AI)
        float serveTime = _targetCounter != null && _targetCounter.HasCashier() ? 0.5f : 2f;
        
        // VIP service is faster
        if (IsVIP) serveTime *= 0.5f;

        yield return new WaitForSeconds(serveTime);

        // Drop money at counter
        if (_targetCounter != null)
        {
            // VIPs pay more
            float multiplier = IsVIP ? 3f : 1f;
            _targetCounter.DropMoney(Mathf.RoundToInt(TotalBill * multiplier));
        }

        // Add XP for serving
        if (GameManager.Instance?.LevelSystem != null)
        {
            int xpGained = Mathf.RoundToInt(TotalBill * 0.1f); // 10% of bill as XP
            GameManager.Instance.LevelSystem.AddXP(xpGained);
        }

        // Update reputation
        if (GameManager.Instance?.StoreReputation != null)
        {
            GameManager.Instance.StoreReputation.AddReputation(Constants.REPUTATION_GAIN_PER_HAPPY);
        }

        // Fire event
        OnCustomerServed?.Invoke(this);

        // Clean up purchased items
        foreach (var item in _purchasedItems)
        {
            if (item != null)
                GameManager.Instance?.ObjectPool?.Despawn(item);
        }
        _purchasedItems.Clear();

        if (itemInHandRenderer != null)
            itemInHandRenderer.gameObject.SetActive(false);
    }
    #endregion

    #region ─── MOVEMENT ────────────────────────────────────────
    /// <summary>
    /// Moves customer to the entrance position.
    /// </summary>
    private IEnumerator MoveToEntrance()
    {
        // Find entrance position from spawner
        Vector3 entrancePos = _spawner != null 
            ? _spawner.GetEntrancePosition() 
            : transform.position + Vector3.right * 5f;

        yield return StartCoroutine(MoveToPosition(entrancePos));
    }

    /// <summary>
    /// Moves customer to a target position using simple linear movement.
    /// </summary>
    public IEnumerator MoveToPosition(Vector3 target)
    {
        _targetPosition = target;
        _lastPosition = transform.position;

        if (_animator != null)
            _animator.SetBool("Walking", true);

        // Face the target direction
        FaceDirection((target - transform.position).normalized);

        while (Vector3.Distance(transform.position, target) > 0.1f)
        {
            Vector3 direction = (target - transform.position).normalized;
            transform.position += direction * walkSpeed * Time.deltaTime;
            FaceDirection(direction);

            // Update animation speed based on movement
            if (_animator != null)
            {
                _animator.SetFloat("Speed", 1f);
            }

            yield return null;
        }

        // Snap to exact position
        transform.position = target;

        if (_animator != null)
            _animator.SetBool("Walking", false);

        yield return new WaitForSeconds(0.1f);
    }

    /// <summary>
    /// Updates movement each frame for smooth queue advancement.
    /// </summary>
    private void UpdateMovement()
    {
        if (CurrentState == CustomerState.WaitingInQueue)
        {
            // Move forward in queue if space opens
            if (_customerQueue != null)
            {
                Vector3 queuePos = _customerQueue.GetQueuePosition(this);
                transform.position = Vector3.Lerp(transform.position, queuePos, Time.deltaTime * walkSpeed * 2f);
            }
        }
    }

    /// <summary>
    /// Faces the customer visual toward the direction of movement.
    /// </summary>
    private void FaceDirection(Vector3 direction)
    {
        if (visualTransform == null) return;

        if (Mathf.Abs(direction.x) > 0.1f)
        {
            // Flip sprite horizontally
            Vector3 scale = visualTransform.localScale;
            scale.x = Mathf.Abs(scale.x) * (direction.x > 0 ? 1 : -1);
            visualTransform.localScale = scale;
        }
    }

    /// <summary>
    /// Updates queue position and moves toward it.
    /// </summary>
    private void UpdateQueuePosition()
    {
        if (_customerQueue == null) return;

        Vector3 targetPos = _customerQueue.GetQueuePosition(this);
        transform.position = Vector3.MoveTowards(
            transform.position, 
            targetPos, 
            walkSpeed * Time.deltaTime
        );
    }
    #endregion

    #region ─── SHELF & COUNTER FINDING ─────────────────────────
    /// <summary>
    /// Finds the best shelf for this customer based on preferences.
    /// Prefers shelves with items and matching product categories.
    /// </summary>
    private ShelfManager FindBestShelf()
    {
        ShelfManager[] allShelves = FindObjectsByType<ShelfManager>(FindObjectsSortMode.None);
        
        // Shuffle to add variety
        for (int i = allShelves.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (allShelves[i], allShelves[j]) = (allShelves[j], allShelves[i]);
        }

        // First: find shelves matching preferred category with stock
        foreach (var shelf in allShelves)
        {
            if (!shelf.IsLocked() && shelf.HasItems() && 
                shelf.ProductCategory == preferredCategory)
            {
                return shelf;
            }
        }

        // Second: any shelf with stock
        foreach (var shelf in allShelves)
        {
            if (!shelf.IsLocked() && shelf.HasItems())
            {
                return shelf;
            }
        }

        // Third: any unlocked shelf (will be angry later)
        foreach (var shelf in allShelves)
        {
            if (!shelf.IsLocked())
            {
                return shelf;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the nearest cash counter in the store.
    /// </summary>
    private CashCounter FindCashCounter()
    {
        CashCounter[] counters = FindObjectsByType<CashCounter>(FindObjectsSortMode.None);
        
        CashCounter nearest = null;
        float nearestDist = float.MaxValue;

        foreach (var counter in counters)
        {
            if (counter.IsOpen())
            {
                float dist = Vector3.Distance(transform.position, counter.transform.position);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = counter;
                }
            }
        }

        return nearest;
    }
    #endregion

    #region ─── LEAVE STATES ────────────────────────────────────
    /// <summary>
    /// Customer leaves happy after successful purchase.
    /// </summary>
    private IEnumerator LeaveHappy()
    {
        CurrentState = CustomerState.LeavingHappy;
        Mood = CustomerMood.Happy;
        OnCustomerMoodChanged?.Invoke(this, CustomerMood.Happy);

        Debug.Log("[CustomerAI] Leaving happy!");

        // Play happy animation
        if (_animator != null)
            _animator.SetTrigger("Happy");

        // Move to exit
        Vector3 exitPos = _spawner != null 
            ? _spawner.GetExitPosition() 
            : transform.position + Vector3.right * 10f;

        yield return StartCoroutine(MoveToPosition(exitPos));

        // Despawn
        CurrentState = CustomerState.Despawning;
        OnCustomerLeft?.Invoke(this);
        
        // Return to pool
        GameManager.Instance?.ObjectPool?.Despawn(gameObject);
    }

    /// <summary>
    /// Customer leaves angry due to empty shelves, long queue, etc.
    /// </summary>
    private IEnumerator LeaveAngry(string reason)
    {
        CurrentState = CustomerState.LeavingAngry;
        Mood = CustomerMood.Angry;
        OnCustomerMoodChanged?.Invoke(this, CustomerMood.Angry);

        Debug.Log($"[CustomerAI] Leaving angry! Reason: {reason}");

        // Penalty: reputation loss
        if (GameManager.Instance?.StoreReputation != null)
        {
            GameManager.Instance.StoreReputation.AddReputation(-Constants.REPUTATION_LOSS_PER_ANGRY);
        }

        // Play angry animation
        if (_animator != null)
            _animator.SetTrigger("Angry");

        // Show angry emoji
        if (angryEmojiPrefab != null && emojiAnchor != null)
        {
            GameObject emoji = Instantiate(angryEmojiPrefab, emojiAnchor.position, Quaternion.identity, emojiAnchor);
            Destroy(emoji, 2f);
        }

        // Move to exit quickly
        walkSpeed *= 1.5f; // Angry customers walk faster

        Vector3 exitPos = _spawner != null 
            ? _spawner.GetExitPosition() 
            : transform.position + Vector3.right * 10f;

        yield return StartCoroutine(MoveToPosition(exitPos));

        // Despawn
        CurrentState = CustomerState.Despawning;
        OnCustomerLeft?.Invoke(this);
        
        GameManager.Instance?.ObjectPool?.Despawn(gameObject);
    }

    /// <summary>
    /// Force removes the customer (for cleaning up).
    /// </summary>
    public void ForceRemove()
    {
        if (_stateCoroutine != null)
            StopCoroutine(_stateCoroutine);

        OnCustomerLeft?.Invoke(this);
        GameManager.Instance?.ObjectPool?.Despawn(gameObject);
    }
    #endregion

    #region ─── EMOJI DISPLAY ───────────────────────────────────
    private GameObject _currentEmoji;

    /// <summary>
    /// Updates the emoji shown above customer head based on mood.
    /// </summary>
    private void UpdateEmoji()
    {
        // Only show emoji for non-neutral mood
        if (Mood == CustomerMood.Neutral || CurrentState == CustomerState.Despawning)
        {
            if (_currentEmoji != null)
            {
                Destroy(_currentEmoji);
                _currentEmoji = null;
            }
            return;
        }

        // Don't re-instantiate if already showing correct emoji
        if (_currentEmoji != null) return;

        GameObject prefab = Mood switch
        {
            CustomerMood.Happy => happyEmojiPrefab,
            CustomerMood.Angry => angryEmojiPrefab,
            _ => neutralEmojiPrefab
        };

        if (prefab != null && emojiAnchor != null)
        {
            _currentEmoji = Instantiate(prefab, emojiAnchor.position, Quaternion.identity, emojiAnchor);
        }
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        // Show current state
        if (Application.isPlaying)
        {
            Gizmos.color = CurrentState switch
            {
                CustomerState.Entering => Color.white,
                CustomerState.WalkingToShelf => Color.green,
                CustomerState.Browsing => Color.blue,
                CustomerState.PickingItems => Color.cyan,
                CustomerState.WalkingToCounter => Color.yellow,
                CustomerState.WaitingInQueue => Color.magenta,
                CustomerState.BeingServed => Color.green,
                CustomerState.LeavingHappy => Color.green,
                CustomerState.LeavingAngry => Color.red,
                _ => Color.gray
            };

            Gizmos.DrawWireSphere(transform.position + Vector3.up * 1.5f, 0.2f);
            Gizmos.DrawLine(transform.position, _targetPosition);
        }
    }
    #endregion
}
