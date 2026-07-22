using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// SaveData.cs - Data structure for all game save data.
/// Serialized to/from JSON by SaveManager.
/// 
/// Contains ALL state needed to restore the game exactly.
/// </summary>
[System.Serializable]
public class SaveData
{
    // ─── FILE INFO ────────────────────────────────────────
    public int saveVersion = 1;
    public string lastSaveTimestamp = "";
    public float totalPlayTimeSeconds = 0f;

    // ─── PLAYER ───────────────────────────────────────────
    public int playerLevel = 1;
    public int playerXP = 0;
    public float playerMoveSpeed = 4f;
    public int playerCarryCapacity = 3;

    // ─── ECONOMY ──────────────────────────────────────────
    public int coins = 500;
    public int gems = 10;

    // ─── STORE ────────────────────────────────────────────
    public int currentDay = 1;
    public int reputation = 500;
    public int[] shelfStockLevels;
    public int storageStock = 10;
    public int storageUpgradeLevel = 1;

    // ─── EXPANSIONS ───────────────────────────────────────
    public bool[] expansionPurchased;
    public int currentExpansionLevel = 0;

    // ─── STAFF ────────────────────────────────────────────
    public List<StaffSaveEntry> hiredStaff = new List<StaffSaveEntry>();

    // ─── PROGRESSION ──────────────────────────────────────
    public Dictionary<string, int> achievementProgress = new Dictionary<string, int>();
    public int totalCustomersServed = 0;
    public int totalItemsStocked = 0;
    public int totalMoneyEarned = 0;
    public int totalStaffHired = 0;

    // ─── UNLOCKS ──────────────────────────────────────────
    public List<string> unlockedFeatures = new List<string>();
    public List<ProductData.ProductCategory> unlockedCategories = new List<ProductData.ProductCategory>();

    // ─── FLAGS ────────────────────────────────────────────
    public bool isFirstLaunch = true;
    public bool tutorialCompleted = false;

    // ─── SETTINGS ─────────────────────────────────────────
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.8f;
    public bool vibrationEnabled = true;
    public string language = "en";

    // ─── DAILY CHALLENGES ─────────────────────────────────
    public string lastDailyChallengeDate = "";
    public int[] dailyChallengeProgress;

    // ─── STAFF SAVE ENTRY ─────────────────────────────────
    [System.Serializable]
    public class StaffSaveEntry
    {
        public StaffBase.StaffType type;
        public StaffBase.StaffTier tier;
        public float mood = 100f;
        public string staffName = "";
    }
}
