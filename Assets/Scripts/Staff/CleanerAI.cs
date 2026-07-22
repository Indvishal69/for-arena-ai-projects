using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// CleanerAI.cs - Staff that auto-cleans trash and mess in the store.
/// 
/// AI Logic:
/// 1. Find trash/mess zone
/// 2. Move to trash location
/// 3. Clean (animation + delay)
/// 4. Repeat
/// 
/// Upgrades: Faster cleaning, larger cleaning range
/// </summary>
public class CleanerAI : StaffBase
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Cleaner Settings")]
    [SerializeField] private float cleanTime = 2f;
    [SerializeField] private float cleanTimeReductionPerTier = 0.4f;
    [SerializeField] private float cleanRange = 3f;
    [SerializeField] private LayerMask trashLayerMask;
    [SerializeField] private ParticleSystem cleanEffect;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Transform _targetTrash;
    private float _currentCleanTime;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    protected override void Start()
    {
        base.Start();
        _currentCleanTime = cleanTime - ((int)currentTier - 1) * cleanTimeReductionPerTier;
        _currentCleanTime = Mathf.Max(0.5f, _currentCleanTime);
    }
    #endregion

    #region ─── WORK ROUTINE ────────────────────────────────────
    protected override IEnumerator PerformWork()
    {
        if (_targetTrash == null) yield break;

        // Play clean animation
        if (animator != null)
            animator.SetTrigger("Clean");

        // Play clean particles
        if (cleanEffect != null)
        {
            ParticleSystem effect = Instantiate(cleanEffect, _targetTrash.position, Quaternion.identity);
            effect.Play();
            Destroy(effect.gameObject, 2f);
        }

        // Wait for cleaning
        yield return new WaitForSeconds(_currentCleanTime / GetEffectiveSpeed());

        // Remove trash
        TrashZone trashZone = _targetTrash.GetComponent<TrashZone>();
        if (trashZone != null)
        {
            trashZone.CleanTrash();
        }
        else
        {
            Destroy(_targetTrash.gameObject);
        }

        // Reputation bonus for clean store
        if (GameManager.Instance?.StoreReputation != null)
        {
            GameManager.Instance.StoreReputation.OnStoreCleaned();
        }

        _targetTrash = null;
        Debug.Log("[CleanerAI] Cleaned up trash");
    }

    protected override bool FindNextWorkTarget()
    {
        // Find nearest trash zone
        TrashZone[] trashZones = FindObjectsByType<TrashZone>(FindObjectsSortMode.None);
        Transform nearestTrash = null;
        float nearestDist = float.MaxValue;

        foreach (var zone in trashZones)
        {
            if (zone.HasTrash())
            {
                float dist = Vector3.Distance(transform.position, zone.transform.position);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestTrash = zone.transform;
                }
            }
        }

        if (nearestTrash != null)
        {
            _targetTrash = nearestTrash;
            _targetPosition = nearestTrash.position;
            return true;
        }

        return false;
    }
    #endregion

    #region ─── UPGRADE ─────────────────────────────────────────
    public override bool Upgrade()
    {
        if (base.Upgrade())
        {
            _currentCleanTime = cleanTime - ((int)currentTier - 1) * cleanTimeReductionPerTier;
            _currentCleanTime = Mathf.Max(0.5f, _currentCleanTime);
            cleanRange += 0.5f;
            return true;
        }
        return false;
    }
    #endregion
}
