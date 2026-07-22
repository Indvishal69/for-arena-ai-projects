using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// DeliveryEvent.cs - Random delivery truck event.
/// Player must unload boxes quickly (tap rapidly).
/// Faster unloading = Bonus items.
/// </summary>
public class DeliveryEvent : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnDeliveryArrived;
    public event Action<int> OnDeliveryUnloaded; // boxes unloaded count
    public event Action OnDeliveryCompleted;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Delivery Settings")]
    [SerializeField] private GameObject truckPrefab;
    [SerializeField] private Transform truckStopPosition;
    [SerializeField] private Transform truckExitPosition;
    [SerializeField] private int boxCount = 10;
    [SerializeField] private float unloadTimeLimit = 15f;

    [Header("Rewards")]
    [SerializeField] private int baseRestockAmount = 10;
    [SerializeField] private int bonusPerBoxUnloaded = 2;

    [Header("Visual")]
    [SerializeField] private GameObject boxPrefab;
    [SerializeField] private Transform boxSpawnPoint;
    [SerializeField] private ParticleSystem unloadEffect;
    [SerializeField] private GameObject deliveryNotificationPrefab;

    [Header("Audio")]
    [SerializeField] private AudioClip truckArriveSound;
    [SerializeField] private AudioClip boxDropSound;
    [SerializeField] private AudioClip truckLeaveSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private GameObject _truckInstance;
    private int _boxesUnloaded;
    private float _unloadTimer;
    private bool _isDelivering;
    private bool _isUnloading;
    private Coroutine _deliveryCoroutine;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsDelivering => _isDelivering;
    public int BoxesUnloaded => _boxesUnloaded;
    public int TotalBoxes => boxCount;
    public float RemainingTime => unloadTimeLimit - _unloadTimer;
    #endregion

    #region ─── DELIVERY TRIGGER ────────────────────────────────
    /// <summary>
    /// Triggers a delivery event.
    /// </summary>
    public void TriggerDelivery()
    {
        if (_isDelivering) return;
        _deliveryCoroutine = StartCoroutine(DeliveryRoutine());
    }

    /// <summary>
    /// Main delivery event coroutine.
    /// </summary>
    private IEnumerator DeliveryRoutine()
    {
        _isDelivering = true;

        // Show notification
        if (deliveryNotificationPrefab != null)
        {
            GameObject notif = Instantiate(deliveryNotificationPrefab);
            Destroy(notif, 3f);
        }

        // Spawn truck
        if (truckPrefab != null)
        {
            Vector3 startPos = truckStopPosition != null 
                ? truckStopPosition.position + Vector3.left * 5f 
                : transform.position + Vector3.left * 10f;

            _truckInstance = Instantiate(truckPrefab, startPos, Quaternion.identity);

            // Truck drives in
            Vector3 stopPos = truckStopPosition != null ? truckStopPosition.position : transform.position;
            yield return StartCoroutine(MoveTruck(_truckInstance, startPos, stopPos, 3f));
        }

        // Play arrival sound
        if (AudioManager.Instance != null && truckArriveSound != null)
            AudioManager.Instance.PlaySFX(truckArriveSound.name);

        OnDeliveryArrived?.Invoke();
        Debug.Log("[DeliveryEvent] Delivery truck arrived!");

        // Unloading phase
        _isUnloading = true;
        _boxesUnloaded = 0;
        _unloadTimer = 0f;

        while (_isUnloading && _unloadTimer < unloadTimeLimit && _boxesUnloaded < boxCount)
        {
            _unloadTimer += Time.deltaTime;
            yield return null;
        }

        _isUnloading = false;

        // Calculate rewards
        int totalRestock = baseRestockAmount + (_boxesUnloaded * bonusPerBoxUnloaded);

        // Restock storage room
        StorageRoom storage = FindObjectOfType<StorageRoom>();
        if (storage != null)
        {
            storage.ReturnStock(totalRestock);
        }

        OnDeliveryUnloaded?.Invoke(_boxesUnloaded);

        // Truck leaves
        if (_truckInstance != null)
        {
            Vector3 exitPos = truckExitPosition != null 
                ? truckExitPosition.position 
                : transform.position + Vector3.right * 10f;

            yield return StartCoroutine(MoveTruck(_truckInstance, _truckInstance.transform.position, exitPos, 2f));
            Destroy(_truckInstance);
        }

        // Play leave sound
        if (AudioManager.Instance != null && truckLeaveSound != null)
            AudioManager.Instance.PlaySFX(truckLeaveSound.name);

        _isDelivering = false;
        OnDeliveryCompleted?.Invoke();

        Debug.Log($"[DeliveryEvent] Completed! Unloaded {_boxesUnloaded}/{boxCount} boxes. +{totalRestock} items restocked.");
    }

    /// <summary>
    /// Player interacts to unload a box (tap repeatedly).
    /// </summary>
    public void UnloadDelivery(PlayerController player)
    {
        if (!_isUnloading || _boxesUnloaded >= boxCount) return;

        _boxesUnloaded++;

        // Visual feedback
        if (unloadEffect != null)
            unloadEffect.Play();

        // Sound
        if (AudioManager.Instance != null && boxDropSound != null)
            AudioManager.Instance.PlaySFX(boxDropSound.name);

        Debug.Log($"[DeliveryEvent] Box {_boxesUnloaded}/{boxCount} unloaded!");

        // Check if all boxes unloaded
        if (_boxesUnloaded >= boxCount)
        {
            _isUnloading = false;
            Debug.Log("[DeliveryEvent] All boxes unloaded!");
        }
    }

    /// <summary>
    /// Moves the truck GameObject from one position to another.
    /// </summary>
    private IEnumerator MoveTruck(GameObject truck, Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && truck != null)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            truck.transform.position = Vector3.Lerp(from, to, t);
            yield return null;
        }
        if (truck != null)
            truck.transform.position = to;
    }
    #endregion
}
