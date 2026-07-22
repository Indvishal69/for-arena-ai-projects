using UnityEngine;
using System.Collections;

/// <summary>
/// TrashZone.cs - Handles trash/mess that customers leave behind.
/// Player or Cleaner staff must clean these zones to maintain reputation.
/// </summary>
public class TrashZone : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Trash Settings")]
    [SerializeField] private GameObject trashVisual; // The visible trash
    [SerializeField] private ParticleSystem cleanupEffect;
    [SerializeField] private float cleanupTime = 1.5f;
    [SerializeField] private int reputationPenaltyIfUnclean = 2;

    [Header("Spawn")]
    [SerializeField] private GameObject[] trashPrefabs; // Random trash variations
    [SerializeField] private Transform trashSpawnPoint;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private bool _hasTrash;
    private GameObject _currentTrash;
    private float _trashTimer;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public bool HasTrash() => _hasTrash;
    public bool IsClean => !_hasTrash;
    #endregion

    #region ─── TRASH MANAGEMENT ────────────────────────────────
    /// <summary>
    /// Spawns trash at this zone (called by customer AI when dropping trash).
    /// </summary>
    public void SpawnTrash()
    {
        if (_hasTrash) return;

        _hasTrash = true;

        // Random trash variation
        if (trashPrefabs.Length > 0)
        {
            GameObject prefab = trashPrefabs[UnityEngine.Random.Range(0, trashPrefabs.Length)];
            Vector3 spawnPos = trashSpawnPoint != null ? trashSpawnPoint.position : transform.position;
            _currentTrash = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
        }
        else if (trashVisual != null)
        {
            trashVisual.SetActive(true);
        }

        Debug.Log("[TrashZone] Trash spawned!");
    }

    /// <summary>
    /// Cleans the trash from this zone.
    /// </summary>
    public void CleanTrash()
    {
        if (!_hasTrash) return;

        _hasTrash = false;

        // Show cleanup effect
        if (cleanupEffect != null)
        {
            ParticleSystem effect = Instantiate(
                cleanupEffect,
                transform.position + Vector3.up * 0.5f,
                Quaternion.identity
            );
            effect.Play();
            Destroy(effect.gameObject, 2f);
        }

        // Remove trash visual
        if (_currentTrash != null)
        {
            Destroy(_currentTrash);
            _currentTrash = null;
        }
        else if (trashVisual != null)
        {
            trashVisual.SetActive(false);
        }

        Debug.Log("[TrashZone] Trash cleaned!");
    }

    /// <summary>
    /// Applies reputation penalty if trash is left too long.
    /// </summary>
    public void ApplyReputationPenalty()
    {
        if (_hasTrash && GameManager.Instance?.StoreReputation != null)
        {
            GameManager.Instance.StoreReputation.AddReputation(-reputationPenaltyIfUnclean);
        }
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        Gizmos.color = _hasTrash ? Color.red : Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
    #endregion
}
