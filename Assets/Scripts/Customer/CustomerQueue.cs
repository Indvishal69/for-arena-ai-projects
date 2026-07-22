using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// CustomerQueue.cs - Manages the queue at the cash counter.
/// Customers line up and advance when the front customer is served.
/// 
/// Supports multiple cash counters with separate queues.
/// </summary>
public class CustomerQueue : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Queue Settings")]
    [SerializeField] private Transform queueStartPosition;
    [SerializeField] private float spacingBetweenCustomers = 1f;
    [SerializeField] private int maxQueueLength = Constants.CUSTOMER_MAX_QUEUE_SIZE;
    [SerializeField] private Vector3 queueDirection = Vector3.right; // Direction queue extends

    [Header("Visual")]
    [SerializeField] private LineRenderer queueLineRenderer; // Shows queue boundary
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private List<CustomerAI> _queue = new List<CustomerAI>();
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int QueueLength => _queue.Count;
    public bool IsFull => _queue.Count >= maxQueueLength;
    public bool IsEmpty => _queue.Count == 0;
    public int MaxQueueLength => maxQueueLength;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        if (queueStartPosition == null)
            queueStartPosition = transform;

        // Draw queue line
        if (queueLineRenderer != null)
        {
            Vector3[] positions = new Vector3[maxQueueLength];
            for (int i = 0; i < maxQueueLength; i++)
            {
                positions[i] = GetPositionInQueue(i);
            }
            queueLineRenderer.positionCount = maxQueueLength;
            queueLineRenderer.SetPositions(positions);
        }
    }
    #endregion

    #region ─── QUEUE MANAGEMENT ────────────────────────────────
    /// <summary>
    /// Customer joins the queue. Returns their position (0 = front).
    /// Returns -1 if queue is full.
    /// </summary>
    public int JoinQueue(CustomerAI customer)
    {
        if (IsFull)
        {
            Debug.Log("[CustomerQueue] Queue is full!");
            return -1;
        }

        _queue.Add(customer);
        int position = _queue.Count - 1;
        UpdateCustomerPositions();

        Debug.Log($"[CustomerQueue] Customer joined queue. Position: {position}, Queue: {_queue.Count}");
        return position;
    }

    /// <summary>
    /// Customer leaves the queue (either served or gave up).
    /// </summary>
    public void LeaveQueue(CustomerAI customer)
    {
        if (_queue.Contains(customer))
        {
            _queue.Remove(customer);
            UpdateCustomerPositions();
            Debug.Log($"[CustomerQueue] Customer left queue. Queue: {_queue.Count}");
        }
    }

    /// <summary>
    /// Gets the front customer in queue without removing them.
    /// </summary>
    public CustomerAI PeekFront()
    {
        return _queue.Count > 0 ? _queue[0] : null;
    }

    /// <summary>
    /// Removes and returns the front customer (being served).
    /// </summary>
    public CustomerAI Dequeue()
    {
        if (_queue.Count == 0) return null;

        CustomerAI front = _queue[0];
        _queue.RemoveAt(0);
        UpdateCustomerPositions();
        return front;
    }

    /// <summary>
    /// Gets the position of a specific customer in the queue.
    /// </summary>
    public int GetPosition(CustomerAI customer)
    {
        return _queue.IndexOf(customer);
    }

    /// <summary>
    /// Gets the world position for a specific customer in the queue.
    /// </summary>
    public Vector3 GetQueuePosition(CustomerAI customer)
    {
        int index = _queue.IndexOf(customer);
        if (index < 0) return queueStartPosition.position;
        return GetPositionInQueue(index);
    }

    /// <summary>
    /// Calculates the world position for a given queue index.
    /// </summary>
    private Vector3 GetPositionInQueue(int index)
    {
        return queueStartPosition.position + (queueDirection * index * spacingBetweenCustomers);
    }

    /// <summary>
    /// Updates all customer positions in the queue.
    /// </summary>
    private void UpdateCustomerPositions()
    {
        for (int i = 0; i < _queue.Count; i++)
        {
            if (_queue[i] != null)
            {
                // The CustomerAI will handle its own smooth movement
                // via UpdateMovement in its state machine
            }
        }
    }
    #endregion

    #region ─── UTILITY ─────────────────────────────────────────
    /// <summary>
    /// Clears the entire queue (e.g., store closing).
    /// </summary>
    public void ClearQueue()
    {
        foreach (var customer in _queue.ToArray())
        {
            customer?.ForceRemove();
        }
        _queue.Clear();
    }

    /// <summary>
    /// Gets the end-of-queue position for customers walking to it.
    /// </summary>
    public Vector3 GetEndPosition()
    {
        if (_queue.Count >= maxQueueLength)
            return GetPositionInQueue(maxQueueLength - 1);
        return GetPositionInQueue(_queue.Count);
    }

    private void OnDrawGizmos()
    {
        if (queueStartPosition == null) return;

        Gizmos.color = Color.yellow;
        for (int i = 0; i < maxQueueLength; i++)
        {
            Vector3 pos = GetPositionInQueue(i);
            Gizmos.DrawWireCube(pos, Vector3.one * 0.5f);

            if (i < _queue.Count && _queue[i] != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawCube(pos, Vector3.one * 0.4f);
                Gizmos.color = Color.yellow;
            }
        }
    }
    #endregion
}
