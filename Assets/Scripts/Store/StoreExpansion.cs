using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// StoreExpansion.cs - Manages store layout expansions.
/// Each expansion unlocks new areas, shelves, and features.
/// 
/// Features:
/// - 8 expansion levels with increasing costs
/// - Construction animation (dust, hammers, cranes)
/// - Progress tracking and requirements
/// - New zone unlocks per expansion
/// </summary>
public class StoreExpansion : MonoBehaviour
{
    #region ─── EXPANSION DATA ──────────────────────────────────
    [System.Serializable]
    public class ExpansionLevel
    {
        public string expansionName = "New Expansion";
        public string description = "Expand your store!";
        public int cost = 5000;
        public int requiredLevel = 1;
        public GameObject lockedVisual; // Greyed out area
        public GameObject unlockedVisual; // Active area
        public GameObject constructionEffect; // Dust/hammer particles
        public float constructionTime = 10f; // Seconds to build
        public Transform[] areasToActivate; // GameObjects to enable
        public Transform[] shelvesToUnlock; // Shelf points to activate
        public Transform[] decorationObjects; // Cosmetic only
        public Sprite storeSnapshot; // Before/after screenshot
    }
    #endregion

    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<int> OnExpansionStarted;
    public event Action<int> OnExpansionCompleted;
    public event Action<int, int> OnExpansionProgress; // level, progress 0-100
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Expansion Config")]
    [SerializeField] private ExpansionLevel[] expansionLevels = new ExpansionLevel[8];
    [SerializeField] private int currentExpansionLevel = 0; // 0 = starting store
    [SerializeField] private int maxExpansionLevel = 8;

    [Header("Camera")]
    [SerializeField] private CameraController cameraController;
    [SerializeField] private float cameraZoomDuration = 1f;

    [Header("Construction Effects")]
    [SerializeField] private ParticleSystem dustParticlePrefab;
    [SerializeField] private AudioClip constructionSound;
    [SerializeField] private AudioClip completionSound;
    [SerializeField] private GameObject constructionOverlay;
    [SerializeField] private Transform constructionCameraPoint;

    [Header("UI")]
    [SerializeField] private Transform expansionUIParent;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private bool[] _expansionPurchased;
    private bool _isConstructing;
    private Coroutine _constructionCoroutine;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public int CurrentExpansionLevel => currentExpansionLevel;
    public int MaxExpansionLevel => maxExpansionLevel;
    public bool IsConstructing => _isConstructing;
    public ExpansionLevel[] Expansions => expansionLevels;

    /// <summary>
    /// Returns the next expansion cost, or -1 if max level reached.
    /// </summary>
    public int NextExpansionCost
    {
        get
        {
            if (currentExpansionLevel >= maxExpansionLevel) return -1;
            return expansionLevels[currentExpansionLevel].cost;
        }
    }

    /// <summary>
    /// Gets the total number of purchased expansions.
    /// </summary>
    public int PurchasedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _expansionPurchased.Length; i++)
                if (_expansionPurchased[i]) count++;
            return count;
        }
    }
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        _expansionPurchased = new bool[maxExpansionLevel];

        // Initialize all expansions as locked
        for (int i = 0; i < maxExpansionLevel; i++)
        {
            if (expansionLevels[i] != null)
            {
                SetExpansionVisuals(i, false);
            }
        }

        // Activate starting state (level 0)
        ApplyExpansionState();
    }

    private void Start()
    {
        LoadExpansionData();
    }
    #endregion

    #region ─── EXPANSION PURCHASE ──────────────────────────────
    /// <summary>
    /// Purchases the next available expansion.
    /// Returns true if purchase was successful.
    /// </summary>
    public bool PurchaseNextExpansion()
    {
        if (currentExpansionLevel >= maxExpansionLevel)
        {
            Debug.Log("[StoreExpansion] All expansions already purchased!");
            return false;
        }

        if (_isConstructing)
        {
            Debug.Log("[StoreExpansion] Already constructing! Wait for completion.");
            return false;
        }

        ExpansionLevel next = expansionLevels[currentExpansionLevel];

        // Check requirements
        if (GameManager.Instance?.LevelSystem != null &&
            GameManager.Instance.LevelSystem.CurrentLevel < next.requiredLevel)
        {
            Debug.Log($"[StoreExpansion] Level {next.requiredLevel} required!");
            return false;
        }

        // Spend money
        if (GameManager.Instance?.MoneyManager == null ||
            !GameManager.Instance.MoneyManager.SpendCoins(next.cost))
        {
            Debug.Log("[StoreExpansion] Not enough coins!");
            return false;
        }

        // Start construction
        _constructionCoroutine = StartCoroutine(ConstructionRoutine(currentExpansionLevel));
        return true;
    }

    /// <summary>
    /// Construction animation coroutine.
    /// Shows dust, hammers, and progress effects.
    /// </summary>
    private IEnumerator ConstructionRoutine(int expansionIndex)
    {
        _isConstructing = true;
        ExpansionLevel expansion = expansionLevels[expansionIndex];
        
        OnExpansionStarted?.Invoke(expansionIndex);
        Debug.Log($"[StoreExpansion] Building: {expansion.expansionName}...");

        // Show construction overlay
        if (constructionOverlay != null)
            constructionOverlay.SetActive(true);

        // Activate construction particle effects
        if (expansion.constructionEffect != null)
        {
            expansion.constructionEffect.SetActive(true);
            ParticleSystem particles = expansion.constructionEffect.GetComponent<ParticleSystem>();
            if (particles != null) particles.Play();
        }

        // Play construction sound
        if (AudioManager.Instance != null && constructionSound != null)
            AudioManager.Instance.PlaySFX(constructionSound.name);

        // Zoom camera to construction site
        if (cameraController != null && constructionCameraPoint != null)
        {
            yield return cameraController.MoveToPosition(
                constructionCameraPoint.position,
                cameraZoomDuration
            );
        }

        // Construction progress
        float elapsed = 0f;
        float duration = expansion.constructionTime;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = (elapsed / duration) * 100f;
            OnExpansionProgress?.Invoke(expansionIndex, Mathf.RoundToInt(progress));
            yield return null;
        }

        // Complete construction
        CompleteExpansion(expansionIndex);

        // Hide construction effects
        if (constructionOverlay != null)
            constructionOverlay.SetActive(false);
        if (expansion.constructionEffect != null)
            expansion.constructionEffect.SetActive(false);

        // Return camera to normal
        if (cameraController != null)
        {
            yield return cameraController.ReturnToDefault(cameraZoomDuration);
        }

        _isConstructing = false;
        _constructionCoroutine = null;
    }

    /// <summary>
    /// Completes the expansion and activates all associated areas.
    /// </summary>
    private void CompleteExpansion(int index)
    {
        if (index < 0 || index >= expansionLevels.Length) return;

        ExpansionLevel expansion = expansionLevels[index];

        // Mark as purchased
        _expansionPurchased[index] = true;

        // Activate new areas
        SetExpansionVisuals(index, true);

        // Activate shelves
        if (expansion.shelvesToUnlock != null)
        {
            foreach (Transform shelfTransform in expansion.shelvesToUnlock)
            {
                ShelfManager shelf = shelfTransform.GetComponent<ShelfManager>();
                if (shelf != null)
                {
                    shelf.Unlock();
                }
                else
                {
                    shelfTransform.gameObject.SetActive(true);
                }
            }
        }

        // Activate decoration objects
        if (expansion.decorationObjects != null)
        {
            foreach (Transform deco in expansion.decorationObjects)
            {
                if (deco != null)
                    deco.gameObject.SetActive(true);
            }
        }

        // Advance expansion level
        currentExpansionLevel = Mathf.Min(currentExpansionLevel + 1, maxExpansionLevel);

        // Apply state changes
        ApplyExpansionState();

        // Play completion effects
        if (AudioManager.Instance != null && completionSound != null)
        {
            AudioManager.Instance.PlaySFX(completionSound.name);
        }

        // Spawn celebration particles
        if (dustParticlePrefab != null)
        {
            ParticleSystem celebration = Instantiate(
                dustParticlePrefab,
                transform.position + Vector3.up * 2f,
                Quaternion.identity
            );
            celebration.Play();
            Destroy(celebration.gameObject, 3f);
        }

        OnExpansionCompleted?.Invoke(index);
        Debug.Log($"[StoreExpansion] Completed: {expansion.expansionName}! (Level {currentExpansionLevel})");
    }

    /// <summary>
    /// Applies the current expansion state to all visual elements.
    /// </summary>
    private void ApplyExpansionState()
    {
        for (int i = 0; i < maxExpansionLevel; i++)
        {
            if (expansionLevels[i] != null)
            {
                bool isPurchased = _expansionPurchased[i];
                SetExpansionVisuals(i, isPurchased);
            }
        }
    }

    /// <summary>
    /// Toggles expansion visual state (locked/unlocked).
    /// </summary>
    private void SetExpansionVisuals(int index, bool isUnlocked)
    {
        ExpansionLevel expansion = expansionLevels[index];

        if (expansion.lockedVisual != null)
            expansion.lockedVisual.SetActive(!isUnlocked);

        if (expansion.unlockedVisual != null)
            expansion.unlockedVisual.SetActive(isUnlocked);

        // Activate areas
        if (expansion.areasToActivate != null)
        {
            foreach (Transform area in expansion.areasToActivate)
            {
                if (area != null)
                    area.gameObject.SetActive(isUnlocked);
            }
        }
    }
    #endregion

    #region ─── REQUIREMENT CHECKS ──────────────────────────────
    /// <summary>
    /// Checks if an expansion level is available for purchase.
    /// </summary>
    public bool IsExpansionAvailable(int index)
    {
        if (index < 0 || index >= maxExpansionLevel) return false;
        if (_expansionPurchased[index]) return false;

        ExpansionLevel expansion = expansionLevels[index];

        // Check player level
        if (GameManager.Instance?.LevelSystem != null &&
            GameManager.Instance.LevelSystem.CurrentLevel < expansion.requiredLevel)
            return false;

        // Check if previous expansions are purchased
        if (index > 0 && !_expansionPurchased[index - 1])
            return false;

        return true;
    }

    /// <summary>
    /// Returns a summary of all expansion states.
    /// </summary>
    public ExpansionStatus[] GetExpansionStatuses()
    {
        ExpansionStatus[] statuses = new ExpansionStatus[maxExpansionLevel];
        for (int i = 0; i < maxExpansionLevel; i++)
        {
            statuses[i] = new ExpansionStatus
            {
                index = i,
                name = expansionLevels[i]?.expansionName ?? $"Expansion {i + 1}",
                cost = expansionLevels[i]?.cost ?? 0,
                isPurchased = _expansionPurchased[i],
                isAvailable = IsExpansionAvailable(i),
                requiredLevel = expansionLevels[i]?.requiredLevel ?? 1
            };
        }
        return statuses;
    }

    [System.Serializable]
    public struct ExpansionStatus
    {
        public int index;
        public string name;
        public int cost;
        public bool isPurchased;
        public bool isAvailable;
        public int requiredLevel;
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    private void LoadExpansionData()
    {
        if (GameManager.Instance?.SaveManager?.GetSaveData() != null)
        {
            var data = GameManager.Instance.SaveManager.GetSaveData();
            if (data.expansionPurchased != null && data.expansionPurchased.Length == maxExpansionLevel)
            {
                _expansionPurchased = data.expansionPurchased;
                currentExpansionLevel = data.currentExpansionLevel;
                ApplyExpansionState();
            }
        }
    }

    /// <summary>
    /// Gets expansion data for saving.
    /// </summary>
    public ExpansionSaveData GetSaveData()
    {
        return new ExpansionSaveData
        {
            expansionPurchased = _expansionPurchased,
            currentExpansionLevel = currentExpansionLevel
        };
    }

    [System.Serializable]
    public struct ExpansionSaveData
    {
        public bool[] expansionPurchased;
        public int currentExpansionLevel;
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        if (expansionLevels == null) return;

        for (int i = 0; i < expansionLevels.Length; i++)
        {
            if (expansionLevels[i] != null && expansionLevels[i].lockedVisual != null)
            {
                Gizmos.color = _expansionPurchased != null && i < _expansionPurchased.Length && _expansionPurchased[i]
                    ? Color.green
                    : Color.red;
                Gizmos.DrawWireCube(
                    expansionLevels[i].lockedVisual.transform.position,
                    Vector3.one * 2f
                );
            }
        }
    }
    #endregion
}
