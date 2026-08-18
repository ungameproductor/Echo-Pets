using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Pet;
using EchoPets.Audio;
using EchoPets.Events;
using EchoPets.Inventory;
using EchoPets.Minigames;
using EchoPets.Settings;
using EchoPets.Shop;
using EchoPets.Tutorial;
using EchoPets.UI;

namespace EchoPets.Core
{
    /// <summary>
    /// Represents global high-level game states.
    /// </summary>
    public enum GameState
    {
        Initializing,
        MainMenu,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Central manager overseeing game lifecycle, session initialization,
    /// state transitions, save/load execution, offline progression calculation,
    /// and core session event callbacks.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Configuration")]
        [Tooltip("Automatically load existing save game on Start if present, otherwise start new game.")]
        [SerializeField] private bool _autoLoadOnStart = false;

        [Tooltip("Max offline hours allowed for stat decay calculation.")]
        [SerializeField] private float _maxOfflineHoursCap = 8.0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapIfMissing()
        {
            if (FindObjectOfType<GameManager>() != null) return;
            GameObject go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        #region Session Lifecycle Events

        /// <summary> Fired whenever game state transitions (oldState, newState). </summary>
        public static event Action<GameState, GameState> OnGameStateChanged;

        /// <summary> Fired when core managers and session systems finish initialization. </summary>
        public static event Action OnGameInitialized;

        /// <summary> Fired when entering active gameplay session (from main menu or loading). </summary>
        public static event Action OnGameStarted;

        /// <summary> Fired when game session is paused. </summary>
        public static event Action OnGamePaused;

        /// <summary> Fired when game session is resumed from pause. </summary>
        public static event Action OnGameResumed;

        /// <summary> Fired when a new game session is created from scratch. </summary>
        public static event Action OnNewGameStarted;

        /// <summary> Fired when existing save data is successfully loaded from disk. </summary>
        public static event Action OnSaveDataLoaded;

        /// <summary> Fired after offline elapsed time is calculated and applied (offlineTimeSeconds). </summary>
        public static event Action<float> OnOfflineProgressionCalculated;

        #endregion

        #region Properties

        /// <summary> Current game state. </summary>
        public GameState CurrentState { get; private set; } = GameState.Initializing;

        /// <summary> True if gameplay is actively running. </summary>
        public bool IsPlaying => CurrentState == GameState.Playing;

        #endregion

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
        }

        private void Start()
        {
            InitializeSession();
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                AccumulatePlayTime(Time.deltaTime);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && IsPlaying)
            {
                SaveCurrentSession();
            }
        }

        private void OnApplicationQuit()
        {
            SaveCurrentSession();
        }

        #endregion

        #region Session Initialization & Control

        /// <summary>
        /// Initializes foundational core managers and determines session startup path.
        /// </summary>
        public void InitializeSession()
        {
            ChangeState(GameState.Initializing);

            EnsureCoreManagersExist();

            Debug.Log("[GameManager] Core session initialized successfully.");
            OnGameInitialized?.Invoke();

            if (_autoLoadOnStart)
            {
                if (SaveManager.Instance != null && SaveManager.Instance.HasSaveFile())
                {
                    LoadExistingGame();
                }
                else
                {
                    StartNewGame("Echo", SpeciesType.EchoPet);
                }
            }
            else
            {
                ChangeState(GameState.MainMenu);
            }
        }

        /// <summary>
        /// Transitions game state to new state and notifies listeners.
        /// </summary>
        public void ChangeState(GameState newState)
        {
            if (CurrentState == newState) return;

            GameState previousState = CurrentState;
            CurrentState = newState;

            Debug.Log($"[GameManager] GameState changed: {previousState} -> {newState}");
            OnGameStateChanged?.Invoke(previousState, newState);
        }

        /// <summary>
        /// Creates a new game session with a default or custom pet name and species.
        /// </summary>
        public void StartNewGame(string petName = "Echo", SpeciesType species = SpeciesType.EchoPet)
        {
            PetDNA dna = new PetDNA { Species = species };
            StartNewGame(petName, dna);
        }

        /// <summary>
        /// Creates a new save from a hatched egg, replacing any previous session.
        /// </summary>
        public void StartNewGame(string petName, PetDNA dna)
        {
            SaveData newData = new SaveData();
            newData.petStats.PetName = string.IsNullOrWhiteSpace(petName) ? "Echo" : petName.Trim();
            newData.petDNA = dna != null ? dna : new PetDNA();

            BeginPetSession(newData, provideStarterItems: true, logMessage: $"New game started for pet '{newData.petStats.PetName}' ({newData.petDNA.Species}).");
        }

        /// <summary>
        /// Hatches a successor after goodbye: keeps wallet, inventory, room, and meta progress.
        /// </summary>
        public void HatchSuccessor(string petName, PetDNA dna)
        {
            if (SaveManager.Instance != null && InventoryManager.Instance != null)
            {
                InventoryManager.Instance.SyncToSaveData();
            }

            if (SaveManager.Instance != null && ShopManager.Instance != null)
            {
                ShopManager.Instance.SyncToSaveData();
            }

            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            if (data == null)
            {
                StartNewGame(petName, dna);
                return;
            }

            int nextGeneration = data.petStats != null ? data.petStats.Generation + 1 : 1;
            data.petDNA = dna != null ? dna : PetDNAGenerator.GenerateDNA(EggTheme.Fire);
            data.petStats = new PetStats();
            data.petStats.PetName = string.IsNullOrWhiteSpace(petName) ? "Echo" : petName.Trim();
            data.petStats.Generation = nextGeneration;
            data.currentState = "Idle";
            if (data.discoveredFavoriteItemIDs == null)
            {
                data.discoveredFavoriteItemIDs = new List<string>();
            }
            else
            {
                data.discoveredFavoriteItemIDs.Clear();
            }

            BeginPetSession(data, provideStarterItems: false, logMessage: $"Successor hatched: '{data.petStats.PetName}' gen {nextGeneration}.");
        }

        /// <summary>
        /// Saves and moves to the goodbye overlay after a pet dies.
        /// </summary>
        public void HandlePetPassed()
        {
            SaveCurrentSession();
            ChangeState(GameState.GameOver);
        }

        /// <summary>
        /// Loads existing SaveData, processes offline time calculations, and starts gameplay session.
        /// </summary>
        public void LoadExistingGame()
        {
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[GameManager] SaveManager Instance not found. Cannot load game.");
                return;
            }

            SaveData loadedData = SaveManager.Instance.LoadGame();
            OnSaveDataLoaded?.Invoke();

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.CheckDailyReset();
            }

            // Calculate offline progression
            float offlineSeconds = SaveManager.Instance.GetOfflineElapsedTimeSeconds(loadedData, _maxOfflineHoursCap);
            ApplyOfflineProgression(loadedData, offlineSeconds);

            OnOfflineProgressionCalculated?.Invoke(offlineSeconds);

            ChangeState(GameState.Playing);
            OnGameStarted?.Invoke();
            UIManager.Instance?.CloseWindow(UIWindowId.MainMenu);

            Debug.Log($"[GameManager] Existing game loaded successfully. Offline time processed: {offlineSeconds / 3600f:F2} hrs.");
        }

        /// <summary>
        /// Pauses active gameplay session.
        /// </summary>
        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;

            ChangeState(GameState.Paused);
            Time.timeScale = 0f;
            OnGamePaused?.Invoke();

            Debug.Log("[GameManager] Game paused.");
        }

        /// <summary>
        /// Resumes gameplay session from paused state.
        /// </summary>
        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;

            Time.timeScale = 1f;
            ChangeState(GameState.Playing);
            OnGameResumed?.Invoke();

            Debug.Log("[GameManager] Game resumed.");
        }

        /// <summary>
        /// Explicitly triggers a save for current active session.
        /// </summary>
        public void SaveCurrentSession()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveManager.Instance.SaveGame(SaveManager.Instance.CurrentSaveData);
            }
        }

        /// <summary>
        /// Saves active session state and quits application.
        /// </summary>
        public void QuitGame()
        {
            Debug.Log("[GameManager] Quitting Echo Pets...");
            SaveCurrentSession();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        #endregion

        #region Offline Progression Logic

        private void ApplyOfflineProgression(SaveData data, float offlineSeconds)
        {
            if (data == null || data.petStats == null || offlineSeconds <= 0f) return;

            float offlineHours = offlineSeconds / 3600f;

            // Stats decay per hour offline (mild rate)
            float hungerDecay = offlineHours * 5.0f;  // 5% hunger per hour
            float energyDecay = offlineHours * 3.0f;  // 5% energy per hour
            float hygieneDecay = offlineHours * 4.0f; // 4% hygiene per hour
            float boredomIncrease = offlineHours * 6.0f; // 6% boredom per hour

            PetStats stats = data.petStats;
            stats.Hunger -= hungerDecay;
            stats.Energy -= energyDecay;
            stats.Hygiene -= hygieneDecay;
            stats.Boredom += boredomIncrease;

            stats.ClampAll();

            Debug.Log($"[GameManager] Offline decay applied ({offlineHours:F2} hrs): Hunger -{hungerDecay:F1}, Energy -{energyDecay:F1}, Hygiene -{hygieneDecay:F1}, Boredom +{boredomIncrease:F1}");
        }

        #endregion

        #region Private Helpers

        private void AccumulatePlayTime(float deltaTime)
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveManager.Instance.CurrentSaveData.totalPlayTimeSeconds += deltaTime;
            }
        }

        private void EnsureCoreManagersExist()
        {
            if (SaveManager.Instance == null)
            {
                GameObject saveObj = new GameObject("SaveManager");
                saveObj.AddComponent<SaveManager>();
            }

            if (SettingsManager.Instance == null)
            {
                GameObject settingsObj = new GameObject("SettingsManager");
                settingsObj.AddComponent<SettingsManager>();
            }

            if (AudioManager.Instance == null)
            {
                GameObject audioObj = new GameObject("AudioManager");
                audioObj.AddComponent<AudioManager>();
            }

            if (TimeManager.Instance == null)
            {
                GameObject timeObj = new GameObject("TimeManager");
                timeObj.AddComponent<TimeManager>();
            }

            if (EconomyManager.Instance == null)
            {
                GameObject ecoObj = new GameObject("EconomyManager");
                ecoObj.AddComponent<EconomyManager>();
            }

            if (DailyRewardManager.Instance == null)
            {
                GameObject dailyObj = new GameObject("DailyRewardManager");
                dailyObj.AddComponent<DailyRewardManager>();
            }

            if (SeasonalEventManager.Instance == null)
            {
                GameObject seasonalObj = new GameObject("SeasonalEventManager");
                seasonalObj.AddComponent<SeasonalEventManager>();
            }

            if (AchievementManager.Instance == null)
            {
                GameObject achievementObj = new GameObject("AchievementManager");
                achievementObj.AddComponent<AchievementManager>();
            }

            if (MinigameManager.Instance == null)
            {
                GameObject minigameObj = new GameObject("MinigameManager");
                minigameObj.AddComponent<MinigameManager>();
            }

            ItemDatabase.EnsureInstance();

            if (InventoryManager.Instance == null)
            {
                GameObject inventoryObj = new GameObject("InventoryManager");
                inventoryObj.AddComponent<InventoryManager>();
            }

            if (ShopManager.Instance == null)
            {
                GameObject shopObj = new GameObject("ShopManager");
                shopObj.AddComponent<ShopManager>();
            }

            if (PetController.Instance == null)
            {
                GameObject petObj = new GameObject("PetController");
                petObj.AddComponent<PetController>();
            }

            if (CareActionHandler.Instance == null)
            {
                GameObject careObj = new GameObject("CareActionHandler");
                careObj.AddComponent<CareActionHandler>();
            }

            if (UIManager.Instance == null)
            {
                GameObject uiObj = new GameObject("UIManager");
                uiObj.AddComponent<UIManager>();
            }

            if (TutorialManager.Instance == null)
            {
                GameObject tutorialObj = new GameObject("TutorialManager");
                tutorialObj.AddComponent<TutorialManager>();
            }
        }

        private void BeginPetSession(SaveData data, bool provideStarterItems, string logMessage)
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.CurrentSaveData = data;
            }

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.LoadFromSaveData(data);
                if (provideStarterItems)
                {
                    InventoryManager.Instance.ProvideStarterItemsIfEmpty();
                    InventoryManager.Instance.SyncToSaveData();
                }
            }

            if (ShopManager.Instance != null)
            {
                ShopManager.Instance.LoadFromSaveData(data);
            }

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.CheckDailyReset();
            }

            if (PetController.Instance != null)
            {
                PetController.Instance.BeginNewLife();
            }

            if (AchievementManager.Instance != null && data != null && data.petStats != null)
            {
                AchievementManager.Instance.RegisterPetNamed(data.petStats.PetName);
                AchievementManager.Instance.EvaluateSnapshot();
            }

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame(data);
            }

            OnNewGameStarted?.Invoke();
            ChangeState(GameState.Playing);
            OnGameStarted?.Invoke();
            UIManager.Instance?.CloseAllWindows();

            Debug.Log($"[GameManager] {logMessage}");
        }

        #endregion
    }
}
