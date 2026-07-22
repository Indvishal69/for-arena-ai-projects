using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// StaffManager.cs - Manages all hired staff, hiring, firing, upgrades.
/// 
/// Features:
/// - Staff hiring with cost
/// - Staff list management
/// - Salary system (periodic cost)
/// - Staff count limits based on level
/// </summary>
public class StaffManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action<StaffBase> OnStaffHired;
    public event Action<StaffBase> OnStaffFired;
    public event Action<StaffBase> OnStaffUpgraded;
    public event Action OnStaffListChanged;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Staff Configuration")]
    [SerializeField] private GameObject stockerPrefab;
    [SerializeField] private GameObject cashierPrefab;
    [SerializeField] private GameObject cleanerPrefab;
    [SerializeField] private GameObject securityPrefab;
    [SerializeField] private GameObject managerPrefab;
    [SerializeField] private GameObject deliveryPrefab;

    [Header("Salary")]
    [SerializeField] private float salaryInterval = 120f; // Every 2 minutes
    [SerializeField] private bool salaryEnabled = true;

    [Header("Limits")]
    [SerializeField] private int baseStaffLimit = 2;
    [SerializeField] private int additionalStaffPerLevel = 1;
    [SerializeField] private int staffLimitMax = 20;

    [Header("Spawn")]
    [SerializeField] private Transform staffParent;
    [SerializeField] private Transform[] staffSpawnPoints;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private List<StaffBase> _hiredStaff = new List<StaffBase>();
    private Coroutine _salaryCoroutine;
    private int _nextSpawnIndex;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public List<StaffBase> HiredStaff => _hiredStaff;
    public int StaffCount => _hiredStaff.Count;
    public int StaffLimit => Mathf.Min(
        baseStaffLimit + (GameManager.Instance?.LevelSystem?.CurrentLevel ?? 0) * additionalStaffPerLevel,
        staffLimitMax
    );
    public bool CanHireMoreStaff => StaffCount < StaffLimit;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        // Auto-assign staff parent
        if (staffParent == null)
        {
            GameObject parent = new GameObject("HiredStaff");
            parent.transform.SetParent(transform);
            staffParent = parent.transform;
        }

        // Start salary deduction timer
        if (salaryEnabled)
            _salaryCoroutine = StartCoroutine(SalaryRoutine());
    }

    private void OnEnable()
    {
        if (_salaryCoroutine != null)
            StopCoroutine(_salaryCoroutine);
        if (salaryEnabled)
            _salaryCoroutine = StartCoroutine(SalaryRoutine());
    }

    private void OnDisable()
    {
        if (_salaryCoroutine != null)
            StopCoroutine(_salaryCoroutine);
    }
    #endregion

    #region ─── HIRING ──────────────────────────────────────────
    /// <summary>
    /// Hires a new staff member of the specified type.
    /// Returns the hired StaffBase or null if failed.
    /// </summary>
    public StaffBase HireStaff(StaffBase.StaffType type)
    {
        if (!CanHireMoreStaff)
        {
            Debug.Log("[StaffManager] Staff limit reached!");
            return null;
        }

        // Get cost
        int cost = GetHireCost(type);

        // Try to spend money
        if (GameManager.Instance?.MoneyManager == null ||
            !GameManager.Instance.MoneyManager.SpendCoins(cost))
        {
            Debug.Log($"[StaffManager] Not enough coins to hire {type}! Cost: {Constants.CURRENCY_SYMBOL}{cost}");
            return null;
        }

        // Get prefab
        GameObject prefab = GetStaffPrefab(type);
        if (prefab == null)
        {
            Debug.LogError($"[StaffManager] No prefab for staff type: {type}");
            return null;
        }

        // Determine spawn position
        Vector3 spawnPos = GetNextSpawnPosition();

        // Instantiate
        GameObject staffObj = Instantiate(prefab, spawnPos, Quaternion.identity, staffParent);
        StaffBase staff = staffObj.GetComponent<StaffBase>();

        if (staff != null)
        {
            _hiredStaff.Add(staff);

            staff.OnHired += (s) => OnStaffHired?.Invoke(s);
            staff.OnFired += OnStaffFiredHandler;
            staff.OnLevelUp += OnStaffLevelUpHandler;

            OnStaffHired?.Invoke(staff);
            OnStaffListChanged?.Invoke();

            Debug.Log($"[StaffManager] Hired {type}! Total staff: {StaffCount}/{StaffLimit}");
            return staff;
        }

        Destroy(staffObj);
        return null;
    }

    /// <summary>
    /// Fires a staff member.
    /// </summary>
    public void FireStaff(StaffBase staff)
    {
        if (staff == null || !_hiredStaff.Contains(staff)) return;

        staff.Fire();
        _hiredStaff.Remove(staff);
        OnStaffFired?.Invoke(staff);
        OnStaffListChanged?.Invoke();

        Debug.Log($"[StaffManager] Fired {staff.StaffName}");
    }

    /// <summary>
    /// Upgrades a staff member.
    /// </summary>
    public void UpgradeStaff(StaffBase staff)
    {
        if (staff == null || !_hiredStaff.Contains(staff)) return;

        if (staff.Upgrade())
        {
            OnStaffUpgraded?.Invoke(staff);
            OnStaffListChanged?.Invoke();
        }
    }
    #endregion

    #region ─── HELPERS ─────────────────────────────────────────
    /// <summary>
    /// Gets the hire cost for a staff type.
    /// </summary>
    public int GetHireCost(StaffBase.StaffType type)
    {
        return type switch
        {
            StaffBase.StaffType.Stocker => 1000,
            StaffBase.StaffType.Cashier => 2000,
            StaffBase.StaffType.Cleaner => 1500,
            StaffBase.StaffType.Security => 3000,
            StaffBase.StaffType.Manager => 10000,
            StaffBase.StaffType.Delivery => 2500,
            _ => 1000
        };
    }

    /// <summary>
    /// Gets the appropriate prefab for a staff type.
    /// </summary>
    private GameObject GetStaffPrefab(StaffBase.StaffType type)
    {
        return type switch
        {
            StaffBase.StaffType.Stocker => stockerPrefab,
            StaffBase.StaffType.Cashier => cashierPrefab,
            StaffBase.StaffType.Cleaner => cleanerPrefab,
            StaffBase.StaffType.Security => securityPrefab,
            StaffBase.StaffType.Manager => managerPrefab,
            StaffBase.StaffType.Delivery => deliveryPrefab,
            _ => null
        };
    }

    /// <summary>
    /// Gets next spawn position from available points.
    /// </summary>
    private Vector3 GetNextSpawnPosition()
    {
        if (staffSpawnPoints.Length > 0)
        {
            Vector3 pos = staffSpawnPoints[_nextSpawnIndex % staffSpawnPoints.Length].position;
            _nextSpawnIndex++;
            return pos;
        }
        return transform.position + Vector3.right * (_hiredStaff.Count * 2f);
    }

    /// <summary>
    /// Handles staff fired event.
    /// </summary>
    private void OnStaffFiredHandler(StaffBase staff)
    {
        if (_hiredStaff.Contains(staff))
        {
            _hiredStaff.Remove(staff);
            OnStaffListChanged?.Invoke();
        }
    }

    /// <summary>
    /// Handles staff level up event.
    /// </summary>
    private void OnStaffLevelUpHandler(StaffBase staff)
    {
        OnStaffUpgraded?.Invoke(staff);
    }
    #endregion

    #region ─── SALARY ──────────────────────────────────────────
    /// <summary>
    /// Deducts salary from player's money periodically.
    /// </summary>
    private IEnumerator SalaryRoutine()
    {
        while (salaryEnabled)
        {
            yield return new WaitForSeconds(salaryInterval);

            int totalSalary = CalculateTotalSalary();
            if (totalSalary > 0 && GameManager.Instance?.MoneyManager != null)
            {
                if (GameManager.Instance.MoneyManager.HasEnoughCoins(totalSalary))
                {
                    GameManager.Instance.MoneyManager.SpendCoins(totalSalary);
                    Debug.Log($"[StaffManager] Paid salary: {Constants.CURRENCY_SYMBOL}{totalSalary}");
                }
                else
                {
                    Debug.Log("[StaffManager] Not enough money to pay salary!");
                    // Staff may become unhappy or leave if not paid
                }
            }
        }
    }

    /// <summary>
    /// Calculates total salary cost for all hired staff.
    /// </summary>
    private int CalculateTotalSalary()
    {
        int total = 0;
        foreach (var staff in _hiredStaff)
        {
            if (staff != null && staff.gameObject.activeInHierarchy)
            {
                total += (int)staff.Tier * 50; // Higher tier = higher salary
            }
        }
        return total;
    }
    #endregion

    #region ─── GET STAFF BY TYPE ───────────────────────────────
    /// <summary>
    /// Gets all staff of a specific type.
    /// </summary>
    public List<StaffBase> GetStaffByType(StaffBase.StaffType type)
    {
        return _hiredStaff.Where(s => s != null && s.Type == type).ToList();
    }

    /// <summary>
    /// Gets count of staff of a specific type.
    /// </summary>
    public int GetStaffCountByType(StaffBase.StaffType type)
    {
        return GetStaffByType(type).Count;
    }

    /// <summary>
    /// Gets total staff efficiency boost from managers.
    /// </summary>
    public float GetManagerBoostMultiplier()
    {
        float totalBoost = 1f;
        var managers = GetStaffByType(StaffBase.StaffType.Manager);
        foreach (var manager in managers)
        {
            if (manager is ManagerAI managerAI)
            {
                totalBoost *= managerAI.GetBoostMultiplier();
            }
        }
        return totalBoost;
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    [System.Serializable]
    public struct StaffSaveData
    {
        public StaffBase.StaffType type;
        public string name;
        public StaffBase.StaffTier tier;
        public float mood;
    }

    /// <summary>
    /// Gets staff data for saving.
    /// </summary>
    public StaffSaveData[] GetSaveData()
    {
        return _hiredStaff.Where(s => s != null).Select(s => new StaffSaveData
        {
            type = s.Type,
            name = s.StaffName,
            tier = s.Tier,
            mood = s.Mood
        }).ToArray();
    }

    /// <summary>
    /// Loads staff data from save.
    /// </summary>
    public void LoadFromSave(StaffSaveData[] data)
    {
        // Clear existing staff
        foreach (var staff in _hiredStaff.ToArray())
        {
            if (staff != null) Destroy(staff.gameObject);
        }
        _hiredStaff.Clear();

        if (data == null) return;

        // Re-hire staff from save data
        foreach (var staffData in data)
        {
            StaffBase staff = HireStaff(staffData.type);
            if (staff != null)
            {
                // Restore tier and mood
                while ((int)staff.Tier < (int)staffData.tier)
                {
                    staff.Upgrade();
                }
                staff.BoostMood(staffData.mood);
            }
        }
    }
    #endregion
}
