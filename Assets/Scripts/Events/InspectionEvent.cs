using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// InspectionEvent.cs - Government inspector visits the store randomly.
/// Store must be clean, organized, and fully stocked.
/// Pass = Bonus + reputation boost. Fail = Fine (lose money).
/// 
/// Unlocked at Level 5.
/// </summary>
public class InspectionEvent : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnInspectionStarted;
    public event Action<bool> OnInspectionCompleted; // true = passed
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Inspection Settings")]
    [SerializeField] private GameObject inspectorPrefab;
    [SerializeField] private Transform inspectorSpawnPoint;
    [SerializeField] private Transform inspectorStandPoint;
    [SerializeField] private float inspectionDuration = 5f;

    [Header("Criteria")]
    [SerializeField] private float scorePerFullShelf = 10f;
    [SerializeField] private float scorePerCleanZone = 10f;
    [SerializeField] private float scorePerStar = 15f;
    [SerializeField] private float passThreshold = 50f;

    [Header("Rewards/Penalties")]
    [SerializeField] private int passCoinReward = 2000;
    [SerializeField] private int passReputationGain = 30;
    [SerializeField] private int failCoinPenalty = 500;
    [SerializeField] private int failReputationLoss = 15;

    [Header("Visual")]
    [SerializeField] private GameObject passEffect;
    [SerializeField] private GameObject failEffect;
    [SerializeField] private AudioClip passSound;
    [SerializeField] private AudioClip failSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private GameObject _inspectorInstance;
    private bool _isInspecting;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool IsInspecting => _isInspecting;
    #endregion

    #region ─── INSPECTION TRIGGER ──────────────────────────────
    /// <summary>
    /// Starts a store inspection.
    /// </summary>
    public void StartInspection()
    {
        if (_isInspecting) return;
        StartCoroutine(InspectionRoutine());
    }

    private IEnumerator InspectionRoutine()
    {
        _isInspecting = true;
        OnInspectionStarted?.Invoke();

        SpawnInspector();

        // Move inspector to stand point
        Vector3 startPos = inspectorSpawnPoint?.position ?? transform.position;
        Vector3 standPos = inspectorStandPoint?.position ?? transform.position;

        // Walk to position
        yield return StartCoroutine(MoveToPosition(standPos, 2f));

        // Inspection period
        Debug.Log("[InspectionEvent] Inspector is checking the store...");
        yield return new WaitForSeconds(inspectionDuration);

        // Calculate score
        float score = CalculateInspectionScore();
        bool passed = score >= passThreshold;

        // Remove inspector
        if (_inspectorInstance != null)
            Destroy(_inspectorInstance);

        // Apply results
        if (passed)
        {
            GameManager.Instance?.MoneyManager?.AddCoins(passCoinReward);
            GameManager.Instance?.StoreReputation?.AddReputation(passReputationGain);

            if (passEffect != null)
                Instantiate(passEffect, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null && passSound != null)
                AudioManager.Instance.PlaySFX(passSound.name);

            Debug.Log($"[InspectionEvent] PASSED! Score: {score}/{passThreshold}. +{passCoinReward} coins!");
        }
        else
        {
            GameManager.Instance?.MoneyManager?.SpendCoins(failCoinPenalty);
            GameManager.Instance?.StoreReputation?.AddReputation(-failReputationLoss);

            if (failEffect != null)
                Instantiate(failEffect, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null && failSound != null)
                AudioManager.Instance.PlaySFX(failSound.name);

            Debug.Log($"[InspectionEvent] FAILED! Score: {score}/{passThreshold}. -{failCoinPenalty} coins!");
        }

        OnInspectionCompleted?.Invoke(passed);
        _isInspecting = false;
    }

    /// <summary>
    /// Calculates inspection score based on store state.
    /// </summary>
    private float CalculateInspectionScore()
    {
        float score = 0f;

        // Check shelves
        ShelfManager[] shelves = FindObjectsByType<ShelfManager>(FindObjectsSortMode.None);
        foreach (var shelf in shelves)
        {
            if (!shelf.IsLocked() && !shelf.IsEmpty())
                score += scorePerFullShelf;
        }

        // Check trash zones
        TrashZone[] trashZones = FindObjectsByType<TrashZone>(FindObjectsSortMode.None);
        foreach (var zone in trashZones)
        {
            if (!zone.HasTrash())
                score += scorePerCleanZone;
        }

        // Check reputation
        int stars = GameManager.Instance?.StoreReputation?.GetStarRating() ?? 1;
        score += stars * scorePerStar;

        return score;
    }

    /// <summary>
    /// Spawns the inspector NPC.
    /// </summary>
    private void SpawnInspector()
    {
        Vector3 spawnPos = inspectorSpawnPoint?.position ?? transform.position + Vector3.left * 5f;

        if (inspectorPrefab != null)
        {
            _inspectorInstance = Instantiate(inspectorPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            _inspectorInstance = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _inspectorInstance.transform.position = spawnPos;
            _inspectorInstance.transform.localScale = Vector3.one * 0.5f;
            _inspectorInstance.GetComponent<Renderer>().material.color = Color.black;
        }
    }

    /// <summary>
    /// Moves inspector to a position.
    /// </summary>
    private IEnumerator MoveToPosition(Vector3 target, float speed)
    {
        if (_inspectorInstance == null) yield break;

        while (Vector3.Distance(_inspectorInstance.transform.position, target) > 0.1f)
        {
            Vector3 dir = (target - _inspectorInstance.transform.position).normalized;
            _inspectorInstance.transform.position += dir * speed * Time.deltaTime;
            yield return null;
        }
        _inspectorInstance.transform.position = target;
    }
    #endregion
}
