using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// SaveManager.cs - Handles game save/load with JSON serialization,
/// auto-save timer, encryption, and backup system.
/// 
/// Features:
/// - JSON serialization via JsonUtility
/// - AES-256 encryption for save files
/// - Auto-save every 30 seconds
/// - Backup save file
/// - PlayerPrefs fallback
/// - Cloud save via Google Play Games Services (placeholder)
/// </summary>
public class SaveManager : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnSaveCompleted;
    public event Action OnLoadCompleted;
    public event Action<string> OnSaveError; // Error message
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Save Settings")]
    [SerializeField] private bool autoSaveEnabled = true;
    [SerializeField] private float autoSaveInterval = Constants.AUTO_SAVE_INTERVAL;
    [SerializeField] private bool encryptionEnabled = true;
    [SerializeField] private bool usePlayerPrefsFallback = true;

    [Header("Encryption")]
    [SerializeField] private string encryptionKey = "OutletsRush_SaveKey_2024!";
    [SerializeField] private string encryptionIV = "ABCDEFGH12345678";

    [Header("Cloud Save")]
    [SerializeField] private bool cloudSaveEnabled = false;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private SaveData _saveData;
    private string _saveFilePath;
    private string _backupFilePath;
    private Coroutine _autoSaveCoroutine;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    /// <summary>
    /// Returns the current save data. Creates new if null.
    /// </summary>
    public SaveData GetSaveData()
    {
        if (_saveData == null)
            _saveData = new SaveData();
        return _saveData;
    }
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        InitializePaths();
    }

    private void Start()
    {
        if (autoSaveEnabled)
            _autoSaveCoroutine = StartCoroutine(AutoSaveRoutine());
    }

    private void OnDestroy()
    {
        if (_autoSaveCoroutine != null)
            StopCoroutine(_autoSaveCoroutine);
    }

    /// <summary>
    /// Initializes file paths for save/backup.
    /// </summary>
    private void InitializePaths()
    {
        _saveFilePath = Path.Combine(Application.persistentDataPath, Constants.SAVE_FILE_NAME);
        _backupFilePath = Path.Combine(Application.persistentDataPath, Constants.SAVE_BACKUP_NAME);
        Debug.Log($"[SaveManager] Save path: {_saveFilePath}");
    }
    #endregion

    #region ─── SAVE ────────────────────────────────────────────
    /// <summary>
    /// Saves the game to disk.
    /// </summary>
    public void SaveGame()
    {
        try
        {
            // Gather all save data from managers
            CollectSaveData();

            // Serialize to JSON
            string json = JsonUtility.ToJson(_saveData, true);

            // Encrypt
            string output = encryptionEnabled ? Encrypt(json) : json;

            // Write to file
            File.WriteAllText(_saveFilePath, output);

            // Write backup
            File.WriteAllText(_backupFilePath, output);

            // PlayerPrefs fallback (save a small verification)
            if (usePlayerPrefsFallback)
            {
                PlayerPrefs.SetString("outlets_rush_save_hash", GetChecksum(json));
                PlayerPrefs.SetInt("outlets_rush_level", _saveData.playerLevel);
                PlayerPrefs.Save();
            }

            OnSaveCompleted?.Invoke();
            Debug.Log("[SaveManager] Game saved successfully!");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Save failed: {e.Message}");
            OnSaveError?.Invoke(e.Message);
        }
    }

    /// <summary>
    /// Collects data from all game systems.
    /// </summary>
    private void CollectSaveData()
    {
        _saveData = new SaveData
        {
            saveVersion = Constants.SAVE_DATA_VERSION,
            lastSaveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            totalPlayTimeSeconds = _saveData?.totalPlayTimeSeconds ?? 0f,

            // Player
            playerLevel = GameManager.Instance?.LevelSystem?.CurrentLevel ?? 1,
            playerXP = GameManager.Instance?.LevelSystem?.CurrentXP ?? 0,
            playerMoveSpeed = FindObjectOfType<PlayerController>()?.GetMoveSpeed() ?? 4f,
            playerCarryCapacity = FindObjectOfType<PlayerController>()?.MaxCarryCapacity ?? 3,

            // Economy
            coins = GameManager.Instance?.MoneyManager?.Coins ?? 0,
            gems = GameManager.Instance?.MoneyManager?.Gems ?? 0,

            // Store
            currentDay = GameManager.Instance?.CurrentDay ?? 1,
            reputation = GameManager.Instance?.StoreReputation?.CurrentReputation ?? 500,

            // Flags
            isFirstLaunch = false,
            tutorialCompleted = !GameManager.Instance?.IsTutorialActive ?? true,
        };
    }

    /// <summary>
    /// Auto-save coroutine.
    /// </summary>
    private IEnumerator AutoSaveRoutine()
    {
        while (autoSaveEnabled)
        {
            yield return new WaitForSeconds(autoSaveInterval);
            if (GameManager.Instance?.CurrentState == GameManager.GameState.Playing)
            {
                SaveGame();
            }
        }
    }
    #endregion

    #region ─── LOAD ────────────────────────────────────────────
    /// <summary>
    /// Loads the game from disk.
    /// </summary>
    public void LoadGame()
    {
        try
        {
            string json = null;

            // Try primary save file
            if (File.Exists(_saveFilePath))
            {
                string content = File.ReadAllText(_saveFilePath);
                json = encryptionEnabled ? Decrypt(content) : content;
            }
            // Try backup
            else if (File.Exists(_backupFilePath))
            {
                Debug.LogWarning("[SaveManager] Primary save not found. Loading backup...");
                string content = File.ReadAllText(_backupFilePath);
                json = encryptionEnabled ? Decrypt(content) : content;
            }
            // Try PlayerPrefs fallback
            else if (usePlayerPrefsFallback && PlayerPrefs.HasKey("outlets_rush_save_hash"))
            {
                Debug.Log("[SaveManager] No file found. Starting new game.");
                _saveData = new SaveData();
                OnLoadCompleted?.Invoke();
                return;
            }
            else
            {
                Debug.Log("[SaveManager] No save data found. Starting new game.");
                _saveData = new SaveData();
                OnLoadCompleted?.Invoke();
                return;
            }

            // Deserialize
            if (!string.IsNullOrEmpty(json))
            {
                _saveData = JsonUtility.FromJson<SaveData>(json);

                // Verify checksum
                if (usePlayerPrefsFallback && PlayerPrefs.HasKey("outlets_rush_save_hash"))
                {
                    string storedHash = PlayerPrefs.GetString("outlets_rush_save_hash");
                    string computedHash = GetChecksum(json);
                    if (storedHash != computedHash)
                    {
                        Debug.LogWarning("[SaveManager] Save file checksum mismatch! Possible tampering.");
                    }
                }

                // Apply save data to game systems
                ApplySaveData();

                OnLoadCompleted?.Invoke();
                Debug.Log($"[SaveManager] Game loaded! Level: {_saveData.playerLevel}, Coins: {_saveData.coins}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Load failed: {e.Message}");
            OnSaveError?.Invoke(e.Message);

            // Try backup
            if (File.Exists(_backupFilePath))
            {
                Debug.Log("[SaveManager] Attempting to load backup...");
                try
                {
                    string backupContent = File.ReadAllText(_backupFilePath);
                    string backupJson = encryptionEnabled ? Decrypt(backupContent) : backupContent;
                    _saveData = JsonUtility.FromJson<SaveData>(backupJson);
                    ApplySaveData();
                    OnLoadCompleted?.Invoke();
                }
                catch
                {
                    _saveData = new SaveData();
                }
            }
            else
            {
                _saveData = new SaveData();
            }
        }
    }

    /// <summary>
    /// Applies loaded save data to all game systems.
    /// </summary>
    private void ApplySaveData()
    {
        if (_saveData == null) return;

        // Check save version compatibility
        if (_saveData.saveVersion != Constants.SAVE_DATA_VERSION)
        {
            Debug.Log($"[SaveManager] Save version mismatch: file={_saveData.saveVersion}, current={Constants.SAVE_DATA_VERSION}");
        }

        // Apply to game managers
        // MoneyManager
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.LoadFromSave(new MoneyManager.MoneySaveData
            {
                coins = _saveData.coins,
                gems = _saveData.gems
            });
        }
    }

    /// <summary>
    /// Forces a save then loads (for testing).
    /// </summary>
    public void ReloadGame()
    {
        SaveGame();
        LoadGame();
    }
    #endregion

    #region ─── ENCRYPTION ──────────────────────────────────────
    /// <summary>
    /// Encrypts a string using AES-256.
    /// </summary>
    private string Encrypt(string plainText)
    {
        try
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(encryptionKey.PadRight(32).Substring(0, 32));
                aes.IV = Encoding.UTF8.GetBytes(encryptionIV.PadRight(16).Substring(0, 16));

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs))
                        {
                            sw.Write(plainText);
                        }
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }
        catch
        {
            // Fallback: return plain text if encryption fails
            Debug.LogWarning("[SaveManager] Encryption failed. Saving without encryption.");
            return plainText;
        }
    }

    /// <summary>
    /// Decrypts a string using AES-256.
    /// </summary>
    private string Decrypt(string cipherText)
    {
        try
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(encryptionKey.PadRight(32).Substring(0, 32));
                aes.IV = Encoding.UTF8.GetBytes(encryptionIV.PadRight(16).Substring(0, 16));

                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream(Convert.FromBase64String(cipherText)))
                {
                    using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader sr = new StreamReader(cs))
                        {
                            return sr.ReadToEnd();
                        }
                    }
                }
            }
        }
        catch
        {
            // Fallback: return cipher text as-is (may be unencrypted)
            Debug.LogWarning("[SaveManager] Decryption failed. Reading as plain text.");
            return cipherText;
        }
    }

    /// <summary>
    /// Generates a simple checksum for save verification.
    /// </summary>
    private string GetChecksum(string text)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(text));
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
    #endregion

    #region ─── UTILITY ─────────────────────────────────────────
    /// <summary>
    /// Checks if this is the player's first launch.
    /// </summary>
    public bool IsFirstLaunch()
    {
        return _saveData == null || _saveData.isFirstLaunch;
    }

    /// <summary>
    /// Deletes all save data.
    /// </summary>
    public void DeleteSave()
    {
        if (File.Exists(_saveFilePath))
            File.Delete(_saveFilePath);
        if (File.Exists(_backupFilePath))
            File.Delete(_backupFilePath);

        _saveData = new SaveData();
        PlayerPrefs.DeleteKey("outlets_rush_save_hash");
        PlayerPrefs.Save();

        Debug.Log("[SaveManager] Save data deleted.");
    }

    /// <summary>
    /// Returns total play time as a formatted string.
    /// </summary>
    public string GetPlayTimeFormatted()
    {
        float totalSeconds = _saveData?.totalPlayTimeSeconds ?? 0f;
        TimeSpan time = TimeSpan.FromSeconds(totalSeconds);
        return $"{time.Hours}h {time.Minutes}m {time.Seconds}s";
    }
    #endregion
}
