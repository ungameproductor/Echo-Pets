using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Core
{
    /// <summary>
    /// Handles persistent JSON save/load operations, rotating file backups (.bak),
    /// auto-saving, and offline elapsed time calculation with cap.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        private const string MainSaveFileName = "savegame.json";
        private const string BackupExtension = ".bak";
        private const int MaxBackupCount = 3;
        private const float DefaultMaxOfflineHoursCap = 8.0f; // Cap at 8 hours max offline simulation

        private static SaveManager _instance;

        public static SaveManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<SaveManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Auto Save Settings")]
        [Tooltip("Enable automatic periodic saving.")]
        [SerializeField] private bool _autoSaveEnabled = true;

        [Tooltip("Interval in seconds between auto-saves.")]
        [SerializeField] private float _autoSaveIntervalSeconds = 60f;

        [Header("Offline Cap Settings")]
        [Tooltip("Maximum hours allowed for offline progression calculation.")]
        [SerializeField] private float _maxOfflineHours = DefaultMaxOfflineHoursCap;

        private SaveData _currentSaveData;
        private float _autoSaveTimer = 0f;
        private string _saveFolderPath;
        private string _mainSavePath;

#if UNITY_EDITOR
        /// <summary>
        /// Editor-only folder so verification tests never touch the player's real save.
        /// </summary>
        public static string EditorSaveFolderOverride { get; set; }
#endif

        /// <summary>
        /// Currently loaded SaveData object.
        /// </summary>
        public SaveData CurrentSaveData
        {
            get
            {
                if (_currentSaveData == null)
                {
                    _currentSaveData = LoadGame();
                }
                return _currentSaveData;
            }
            set => _currentSaveData = value;
        }

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _saveFolderPath = ResolveSaveFolder();
            _mainSavePath = Path.Combine(_saveFolderPath, MainSaveFileName);
        }

        private void Update()
        {
            if (!_autoSaveEnabled || _currentSaveData == null) return;

            _autoSaveTimer += Time.deltaTime;
            if (_autoSaveTimer >= _autoSaveIntervalSeconds)
            {
                _autoSaveTimer = 0f;
                SaveGame(_currentSaveData);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _currentSaveData != null)
            {
                SaveGame(_currentSaveData);
            }
        }

        private void OnApplicationQuit()
        {
            if (_currentSaveData != null)
            {
                SaveGame(_currentSaveData);
            }
        }

        #endregion

        #region Save / Load Methods

        /// <summary>
        /// Saves the active CurrentSaveData object to disk.
        /// </summary>
        public bool SaveGame()
        {
            return SaveGame(CurrentSaveData);
        }

        /// <summary>
        /// Saves the given SaveData object to disk in JSON format.
        /// Rotates existing backup files before writing.
        /// </summary>
        /// <param name="data">The SaveData object to persist.</param>
        /// <returns>True if save succeeded, false otherwise.</returns>
        public bool SaveGame(SaveData data)
        {
            if (data == null)
            {
                Debug.LogError("[SaveManager] Cannot save null SaveData.");
                return false;
            }

            try
            {
                EnsureDirectoryExists();

                // 1. Update save timestamp
                data.UpdateTimestamp();

                // 2. Rotate backup files before overwriting main save
                RotateBackupFiles();

                // 3. Serialize to JSON
                string json = JsonUtility.ToJson(data, true);

                // 4. Atomic write via temporary file
                string tempPath = _mainSavePath + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(_mainSavePath))
                {
                    File.Delete(_mainSavePath);
                }

                File.Move(tempPath, _mainSavePath);

                _currentSaveData = data;
                Debug.Log($"[SaveManager] Save successful at: {_mainSavePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Error saving game: {ex.Message}\n{ex.StackTrace}");
                return false;
            }
        }

        /// <summary>
        /// Loads SaveData from disk. Falls back to rotating backup (.bak) files if main save is missing or corrupted.
        /// Returns a new default SaveData if no valid save or backup exists.
        /// </summary>
        public SaveData LoadGame()
        {
            EnsureDirectoryExists();

            // 1. Try loading main save file
            if (File.Exists(_mainSavePath))
            {
                if (TryLoadFromFile(_mainSavePath, out SaveData loadedData))
                {
                    Debug.Log("[SaveManager] Successfully loaded main save file.");
                    _currentSaveData = loadedData;
                    return loadedData;
                }
                Debug.LogWarning("[SaveManager] Main save file corrupted or unreadable. Attempting recovery from backups...");
            }

            // 2. Fallback to backup files
            for (int i = 1; i <= MaxBackupCount; i++)
            {
                string backupPath = GetBackupFilePath(i);
                if (File.Exists(backupPath))
                {
                    if (TryLoadFromFile(backupPath, out SaveData backupData))
                    {
                        Debug.LogWarning($"[SaveManager] Recovered save data from backup #{i}: {backupPath}");
                        _currentSaveData = backupData;
                        if (File.Exists(_mainSavePath))
                        {
                            File.Delete(_mainSavePath);
                        }
                        SaveGame(backupData);
                        return backupData;
                    }
                }
            }

            // 3. No valid save found -> return new default SaveData
            Debug.Log("[SaveManager] No existing valid save file found. Creating new SaveData.");
            _currentSaveData = new SaveData();
            return _currentSaveData;
        }

        /// <summary>
        /// Checks if a save file exists on disk.
        /// </summary>
        public bool HasSaveFile()
        {
            EnsureDirectoryExists();
            if (File.Exists(_mainSavePath)) return true;

            for (int i = 1; i <= MaxBackupCount; i++)
            {
                if (File.Exists(GetBackupFilePath(i))) return true;
            }
            return false;
        }

        /// <summary>
        /// Deletes the main save file and all associated backup files.
        /// </summary>
        public void DeleteSaveData()
        {
            EnsureDirectoryExists();

            if (File.Exists(_mainSavePath))
            {
                File.Delete(_mainSavePath);
            }

            for (int i = 1; i <= MaxBackupCount; i++)
            {
                string backupPath = GetBackupFilePath(i);
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }
            }

            _currentSaveData = null;
            Debug.Log("[SaveManager] All save files and backups deleted.");
        }

        #endregion

        #region Backup Management

        /// <summary>
        /// Rotates existing backup files: backup_2 -> backup_3, backup_1 -> backup_2, main -> backup_1.
        /// </summary>
        private void RotateBackupFiles()
        {
            try
            {
                // Delete oldest backup if it exceeds limit
                string oldestBackup = GetBackupFilePath(MaxBackupCount);
                if (File.Exists(oldestBackup))
                {
                    File.Delete(oldestBackup);
                }

                // Shift existing backups upwards
                for (int i = MaxBackupCount - 1; i >= 1; i--)
                {
                    string current = GetBackupFilePath(i);
                    string next = GetBackupFilePath(i + 1);

                    if (File.Exists(current))
                    {
                        if (File.Exists(next)) File.Delete(next);
                        File.Move(current, next);
                    }
                }

                // Move current main save to backup_1
                if (File.Exists(_mainSavePath))
                {
                    string firstBackup = GetBackupFilePath(1);
                    if (File.Exists(firstBackup)) File.Delete(firstBackup);
                    File.Copy(_mainSavePath, firstBackup);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Exception during backup rotation: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets full file path for backup file by index (1 to MaxBackupCount).
        /// Example: savegame_backup_1.bak
        /// </summary>
        public string GetBackupFilePath(int index)
        {
            if (string.IsNullOrEmpty(_saveFolderPath))
            {
                _saveFolderPath = ResolveSaveFolder();
            }
            return Path.Combine(_saveFolderPath, $"savegame_backup_{index}{BackupExtension}");
        }

        /// <summary>
        /// Restores a specific backup file as the active save game.
        /// </summary>
        public bool RestoreFromBackup(int backupIndex)
        {
            string backupPath = GetBackupFilePath(backupIndex);
            if (!File.Exists(backupPath))
            {
                Debug.LogError($"[SaveManager] Backup #{backupIndex} does not exist.");
                return false;
            }

            if (TryLoadFromFile(backupPath, out SaveData backupData))
            {
                _currentSaveData = backupData;
                SaveGame(backupData);
                Debug.Log($"[SaveManager] Successfully restored save state from backup #{backupIndex}.");
                return true;
            }

            Debug.LogError($"[SaveManager] Failed to read backup #{backupIndex}.");
            return false;
        }

        /// <summary>
        /// Returns a list of all existing backup file paths.
        /// </summary>
        public List<string> GetExistingBackupPaths()
        {
            List<string> paths = new List<string>();
            for (int i = 1; i <= MaxBackupCount; i++)
            {
                string path = GetBackupFilePath(i);
                if (File.Exists(path))
                {
                    paths.Add(path);
                }
            }
            return paths;
        }

        #endregion

        #region Offline Time Calculation

        /// <summary>
        /// Calculates the total elapsed seconds since last save, clamped by maxHoursCap.
        /// </summary>
        /// <param name="saveData">SaveData containing last saved timestamp.</param>
        /// <param name="maxHoursCap">Maximum offline cap in hours (default 8.0 hrs).</param>
        /// <returns>Elapsed seconds capped at maxHoursCap.</returns>
        public float GetOfflineElapsedTimeSeconds(SaveData saveData, float maxHoursCap = DefaultMaxOfflineHoursCap)
        {
            if (saveData == null) return 0f;
            return CalculateOfflineElapsedSeconds(saveData.GetLastSavedDateTime(), DateTime.UtcNow, maxHoursCap);
        }

        /// <summary>
        /// Pure elapsed-time clamp used by load and by verification (clock rollback -> 0, over-cap -> max).
        /// </summary>
        public static float CalculateOfflineElapsedSeconds(DateTime lastSavedUtc, DateTime nowUtc, float maxHoursCap = DefaultMaxOfflineHoursCap)
        {
            TimeSpan elapsed = nowUtc - lastSavedUtc;
            if (elapsed.TotalSeconds < 0)
            {
                return 0f;
            }

            double maxCapSeconds = Mathf.Max(0f, maxHoursCap) * 3600.0;
            double actualSeconds = elapsed.TotalSeconds;
            if (actualSeconds > maxCapSeconds)
            {
                actualSeconds = maxCapSeconds;
            }

            return (float)actualSeconds;
        }

        /// <summary>
        /// Calculates the clamped TimeSpan representing offline time elapsed.
        /// </summary>
        public TimeSpan GetOfflineTimeSpan(SaveData saveData, float maxHoursCap = DefaultMaxOfflineHoursCap)
        {
            float seconds = GetOfflineElapsedTimeSeconds(saveData, maxHoursCap);
            return TimeSpan.FromSeconds(seconds);
        }

        #endregion

        #region Private Helpers

        private bool TryLoadFromFile(string filePath, out SaveData data)
        {
            data = null;
            try
            {
                string json = File.ReadAllText(filePath);
                if (string.IsNullOrWhiteSpace(json)) return false;

                data = JsonUtility.FromJson<SaveData>(json);
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to read JSON file '{filePath}': {ex.Message}");
                return false;
            }
        }

        private static string ResolveSaveFolder()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(EditorSaveFolderOverride))
            {
                return EditorSaveFolderOverride;
            }
#endif
            return Application.persistentDataPath;
        }

        private void EnsureDirectoryExists()
        {
            if (string.IsNullOrEmpty(_saveFolderPath))
            {
                _saveFolderPath = ResolveSaveFolder();
                _mainSavePath = Path.Combine(_saveFolderPath, MainSaveFileName);
            }

            if (!Directory.Exists(_saveFolderPath))
            {
                Directory.CreateDirectory(_saveFolderPath);
            }
        }

        #endregion
    }
}
