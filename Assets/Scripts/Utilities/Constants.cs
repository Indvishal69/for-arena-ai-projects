using UnityEngine;

/// <summary>
/// Constants.cs - Central configuration file for Outlets Rush
/// All tunable game values in one place for easy balancing
/// </summary>
public static class Constants
{
    // ─── VERSION ──────────────────────────────────────────────
    public const string GAME_VERSION = "1.0.0";
    public const int SAVE_DATA_VERSION = 1;

    // ─── PLAYER ───────────────────────────────────────────────
    public const float PLAYER_BASE_SPEED = 4f;
    public const int PLAYER_BASE_CARRY_CAPACITY = 3;
    public const int PLAYER_MAX_CARRY_CAPACITY = 12;
    public const float PLAYER_SPEED_UPGRADE_STEP = 0.5f;
    public const int PLAYER_CARRY_UPGRADE_STEP = 1;

    // ─── CUSTOMER ─────────────────────────────────────────────
    public const float CUSTOMER_BASE_SPAWN_INTERVAL = 8f;
    public const float CUSTOMER_MIN_SPAWN_INTERVAL = 1.5f;
    public const int CUSTOMER_MAX_IN_STORE = 30;
    public const float CUSTOMER_BROWSE_MIN_TIME = 2f;
    public const float CUSTOMER_BROWSE_MAX_TIME = 5f;
    public const int CUSTOMER_MAX_QUEUE_SIZE = 5;
    public const float CUSTOMER_WALK_SPEED = 2.5f;
    public const float CUSTOMER_ANGER_WAIT_TIME = 10f;

    // ─── MONEY ────────────────────────────────────────────────
    public const string CURRENCY_SYMBOL = "₹";
    public const int STARTING_COINS = 500;
    public const int STARTING_GEMS = 10;

    // ─── PRODUCTS ─────────────────────────────────────────────
    public const int PRODUCT_CATEGORIES_COUNT = 12;

    // ─── STAFF ────────────────────────────────────────────────
    public const int MAX_STAFF_PER_TYPE = 3;
    public const float STAFF_UPGRADE_MULTIPLIER = 1.5f;

    // ─── REPUTATION ───────────────────────────────────────────
    public const int MAX_REPUTATION_STARS = 5;
    public const float REPUTATION_DECAY_INTERVAL = 60f; // seconds
    public const int REPUTATION_GAIN_PER_HAPPY = 5;
    public const int REPUTATION_LOSS_PER_ANGRY = 10;

    // ─── EXPANSIONS ───────────────────────────────────────────
    public static readonly int[] EXPANSION_COSTS = {
        0,       // Level 0: starting store
        5000,    // Level 1: Unlock Rack 2
        15000,   // Level 2: Add Rack 3+4
        40000,   // Level 3: Second Floor
        100000,  // Level 4: Shoe Section
        250000,  // Level 5: Trial Room
        500000,  // Level 6: Drive-through
        1000000, // Level 7: Second Outlet
        5000000  // Level 8: Mall Store
    };

    // ─── LEVEL PROGRESSION ────────────────────────────────────
    public static readonly int[] XP_PER_LEVEL = {
        0, 100, 250, 500, 800, 1200, 1700, 2300, 3000, 4000,
        5200, 6500, 8000, 10000, 12500, 15000, 18000, 22000,
        27000, 33000, 40000, 48000, 58000, 70000, 85000,
        100000, 120000, 145000, 175000, 210000, 250000,
        300000, 360000, 430000, 510000, 600000, 700000,
        820000, 960000, 1100000, 1300000, 1500000, 1750000,
        2000000, 2300000, 2600000, 3000000, 3500000, 4000000,
        5000000
    };

    // ─── ADS ──────────────────────────────────────────────────
    public const float REWARDED_AD_COOLDOWN = 180f; // 3 minutes
    public const float INTERSTITIAL_COOLDOWN = 120f; // 2 minutes
    public const float INTERSTITIAL_FIRST_DELAY = 60f;

    // ─── SAVE ─────────────────────────────────────────────────
    public const float AUTO_SAVE_INTERVAL = 30f;
    public const string SAVE_FILE_NAME = "outlets_rush_save.json";
    public const string SAVE_BACKUP_NAME = "outlets_rush_save_backup.json";

    // ─── OFFLINE EARNINGS ─────────────────────────────────────
    public const float OFFLINE_EARNINGS_MULTIPLIER = 0.5f;
    public const int OFFLINE_MAX_HOURS = 8;

    // ─── TAGS & LAYERS ────────────────────────────────────────
    public const string TAG_PLAYER = "Player";
    public const string TAG_CUSTOMER = "Customer";
    public const string TAG_STAFF = "Staff";
    public const string TAG_PRODUCT = "Product";
    public const string TAG_INTERACTION_ZONE = "InteractionZone";
    public const string TAG_MONEY = "MoneyPickup";
    public const string LAYER_INTERACTABLE = "Interactable";

    // ─── EVENTS ───────────────────────────────────────────────
    public const float SHOPLIFTER_CHANCE_BASE = 0.05f; // 5%
    public const float VIP_CUSTOMER_CHANCE = 0.02f; // 2%
    public const float INSPECTION_CHANCE = 0.01f; // 1% per customer
    public const float SALE_EVENT_COOLDOWN = 600f; // 10 minutes
    public const float SALE_EVENT_DURATION = 120f; // 2 minutes
}
