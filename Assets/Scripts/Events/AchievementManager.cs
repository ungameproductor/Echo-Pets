using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Inventory;
using EchoPets.Pet;
using EchoPets.Room;
using EchoPets.Shop;

namespace EchoPets.Events
{
    /// <summary>
    /// Gameplay metric an achievement tracks. IDs are Steam-alignable.
    /// </summary>
    public enum AchievementMetric
    {
        CareActions,
        CleanActions,
        PlayActions,
        PetNamed,
        HealthMax,
        HappinessMax,
        LoginStreak,
        CoinsEarned,
        ShopPurchases,
        MinigamesPlayed,
        MinigameRecords,
        FurniturePlaced,
        DailyRewardsClaimed,
        SeasonalMilestonesClaimed,
        RarePet
    }

    /// <summary>
    /// Static definition for an in-game achievement.
    /// </summary>
    [Serializable]
    public class AchievementDefinition
    {
        public string achievementID;
        public string displayName;
        public string description;
        public bool isHidden;
        public bool isProgressive;
        public AchievementMetric metric;
        public float targetValue;
        public int rewardCoins;
        public int rewardGems;
        public string rewardItemID;
        public int rewardItemCount;

        public AchievementDefinition() { }

        public AchievementDefinition(
            string id,
            string name,
            string desc,
            AchievementMetric metric,
            float target,
            bool progressive,
            bool hidden = false,
            int coins = 0,
            int gems = 0,
            string itemID = "",
            int itemCount = 1)
        {
            achievementID = id;
            displayName = name;
            description = desc;
            this.metric = metric;
            targetValue = target;
            isProgressive = progressive;
            isHidden = hidden;
            rewardCoins = coins;
            rewardGems = gems;
            rewardItemID = itemID;
            rewardItemCount = itemCount;
        }
    }

    /// <summary>
    /// Runtime snapshot used by the Achievements UI.
    /// </summary>
    public struct AchievementStatus
    {
        public AchievementDefinition Definition;
        public float CurrentProgress;
        public bool IsUnlocked;
        public bool IsRewardClaimed;
        public bool CanClaimReward;
        public float NormalizedProgress;
        public string VisibleName;
        public string VisibleDescription;
    }

    /// <summary>
    /// Singleton manager for progressive and hidden achievements, Steam-alignable IDs,
    /// progress tracking, unlock toasts, and one-shot reward claims.
    /// </summary>
    public class AchievementManager : MonoBehaviour
    {
        private static AchievementManager _instance;

        public static AchievementManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<AchievementManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Achievement Catalog")]
        [SerializeField] private List<AchievementDefinition> _catalog = new List<AchievementDefinition>();

        private readonly Dictionary<string, AchievementProgressSaveData> _progressLookup =
            new Dictionary<string, AchievementProgressSaveData>(StringComparer.OrdinalIgnoreCase);

        private float _statCheckTimer;
        private float _lastHealth = -1f;
        private float _lastHappiness = -1f;

        #region Events

        /// <summary> Fired when achievement progress changes (definition, currentProgress). </summary>
        public static event Action<AchievementDefinition, float> OnAchievementProgressUpdated;

        /// <summary> Fired the first time an achievement reaches its target. </summary>
        public static event Action<AchievementDefinition> OnAchievementUnlocked;

        /// <summary> Fired after the player claims an achievement reward. </summary>
        public static event Action<AchievementDefinition> OnAchievementRewardClaimed;

        #endregion

        #region Properties

        /// <summary> All configured achievements. </summary>
        public IReadOnlyList<AchievementDefinition> Catalog => _catalog;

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
            InitializeDefaultCatalogIfEmpty();
        }

        private void OnEnable()
        {
            GameManager.OnSaveDataLoaded += HandleSaveDataLoaded;
            GameManager.OnNewGameStarted += HandleNewGameStarted;
            GameManager.OnGameStarted += HandleGameStarted;
            CareActionHandler.OnCareActionExecuted += HandleCareActionExecuted;
            DailyRewardManager.OnRewardClaimed += HandleDailyRewardClaimed;
            ShopManager.OnPurchaseSuccess += HandleShopPurchase;
            RoomManager.OnFurniturePlaced += HandleFurniturePlaced;
            SeasonalEventManager.OnMilestoneClaimed += HandleSeasonalMilestoneClaimed;
            EconomyManager.OnCoinsEarned += HandleCoinsEarned;
        }

        private void OnDisable()
        {
            GameManager.OnSaveDataLoaded -= HandleSaveDataLoaded;
            GameManager.OnNewGameStarted -= HandleNewGameStarted;
            GameManager.OnGameStarted -= HandleGameStarted;
            CareActionHandler.OnCareActionExecuted -= HandleCareActionExecuted;
            DailyRewardManager.OnRewardClaimed -= HandleDailyRewardClaimed;
            ShopManager.OnPurchaseSuccess -= HandleShopPurchase;
            RoomManager.OnFurniturePlaced -= HandleFurniturePlaced;
            SeasonalEventManager.OnMilestoneClaimed -= HandleSeasonalMilestoneClaimed;
            EconomyManager.OnCoinsEarned -= HandleCoinsEarned;
        }

        private void Start()
        {
            RebuildProgressLookup(GetSaveData());
            EvaluateSnapshot();
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            _statCheckTimer += Time.deltaTime;
            if (_statCheckTimer >= 1f)
            {
                _statCheckTimer = 0f;
                EvaluateStatPeaks();
            }
        }

        #endregion

        #region Catalog

        private void InitializeDefaultCatalogIfEmpty()
        {
            if (_catalog != null && _catalog.Count > 0) return;

            _catalog = new List<AchievementDefinition>
            {
                new AchievementDefinition("ACH_FIRST_CARE", "First Care", "Perform your first care action.", AchievementMetric.CareActions, 1f, false, false, 50, 1),
                new AchievementDefinition("ACH_FIRST_PLAY", "Playtime", "Play with your pet for the first time.", AchievementMetric.PlayActions, 1f, false, false, 50, 0),
                new AchievementDefinition("ACH_FIRST_CLEAN", "Squeaky Clean", "Clean or bathe your pet for the first time.", AchievementMetric.CleanActions, 1f, false, false, 50, 0),
                new AchievementDefinition("ACH_FIRST_NAME", "A Name to Remember", "Give your pet a custom name.", AchievementMetric.PetNamed, 1f, false, false, 25, 1),
                new AchievementDefinition("ACH_CARE_50", "Devoted Companion", "Perform 50 care actions.", AchievementMetric.CareActions, 50f, true, false, 200, 5),
                new AchievementDefinition("ACH_CARE_200", "Heart of Gold", "Perform 200 care actions.", AchievementMetric.CareActions, 200f, true, false, 500, 15),
                new AchievementDefinition("ACH_HEALTH_MAX", "Peak Vitality", "Raise Health to 100.", AchievementMetric.HealthMax, 1f, false, false, 75, 2),
                new AchievementDefinition("ACH_HAPPINESS_MAX", "Pure Joy", "Raise Happiness to 100.", AchievementMetric.HappinessMax, 1f, false, false, 75, 2),
                new AchievementDefinition("ACH_STREAK_3", "Three-Day Bond", "Claim daily rewards 3 days in a row.", AchievementMetric.LoginStreak, 3f, true, false, 100, 5),
                new AchievementDefinition("ACH_STREAK_7", "Full Week", "Claim daily rewards 7 days in a row.", AchievementMetric.LoginStreak, 7f, true, false, 250, 10),
                new AchievementDefinition("ACH_STREAK_30", "A Month Together", "Claim daily rewards 30 days in a row.", AchievementMetric.LoginStreak, 30f, true, false, 1000, 30),
                new AchievementDefinition("ACH_COINS_1000", "Coin Collector", "Earn 1,000 coins in total.", AchievementMetric.CoinsEarned, 1000f, true, false, 0, 5),
                new AchievementDefinition("ACH_FIRST_PURCHASE", "First Souvenir", "Buy your first shop item.", AchievementMetric.ShopPurchases, 1f, false, false, 50, 0),
                new AchievementDefinition("ACH_SHOP_10", "Regular Customer", "Complete 10 shop purchases.", AchievementMetric.ShopPurchases, 10f, true, false, 200, 5),
                new AchievementDefinition("ACH_FIRST_MINIGAME", "Game On", "Finish your first mini-game.", AchievementMetric.MinigamesPlayed, 1f, false, false, 75, 2),
                new AchievementDefinition("ACH_MINIGAMES_10", "Arcade Regular", "Finish 10 mini-games.", AchievementMetric.MinigamesPlayed, 10f, true, false, 250, 8),
                new AchievementDefinition("ACH_MINIGAME_RECORD", "New High Score", "Set a personal mini-game record.", AchievementMetric.MinigameRecords, 1f, false, false, 100, 5),
                new AchievementDefinition("ACH_FIRST_FURNITURE", "Home Sweet Home", "Place your first piece of furniture.", AchievementMetric.FurniturePlaced, 1f, false, false, 50, 0),
                new AchievementDefinition("ACH_FURNITURE_5", "Interior Designer", "Place 5 pieces of furniture.", AchievementMetric.FurniturePlaced, 5f, true, false, 200, 5),
                new AchievementDefinition("ACH_DAILY_7", "Calendar Complete", "Claim 7 daily login rewards.", AchievementMetric.DailyRewardsClaimed, 7f, true, false, 300, 10),
                new AchievementDefinition("ACH_FIRST_SEASONAL", "Festival Goer", "Claim your first seasonal milestone.", AchievementMetric.SeasonalMilestonesClaimed, 1f, false, false, 150, 5),
                new AchievementDefinition("ACH_HIDDEN_RARE_PET", "Rare Find", "Hatch a Rare, Epic, or Legendary pet.", AchievementMetric.RarePet, 1f, false, true, 300, 20)
            };
        }

        /// <summary>
        /// Looks up an achievement definition by Steam-alignable ID.
        /// </summary>
        public AchievementDefinition GetAchievement(string achievementID)
        {
            if (string.IsNullOrEmpty(achievementID) || _catalog == null) return null;

            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i] != null && _catalog[i].achievementID.Equals(achievementID, StringComparison.OrdinalIgnoreCase))
                {
                    return _catalog[i];
                }
            }

            return null;
        }

        #endregion

        #region Public Queries & Claims

        /// <summary>
        /// Returns UI-ready statuses. Hidden locked achievements use placeholder copy.
        /// </summary>
        public List<AchievementStatus> GetAllStatuses()
        {
            InitializeDefaultCatalogIfEmpty();
            List<AchievementStatus> result = new List<AchievementStatus>(_catalog.Count);

            for (int i = 0; i < _catalog.Count; i++)
            {
                AchievementDefinition def = _catalog[i];
                if (def == null) continue;
                result.Add(BuildStatus(def));
            }

            return result;
        }

        /// <summary>
        /// Visible list for the Achievements window: unlocked hidden entries are included, locked hidden ones are omitted.
        /// </summary>
        public List<AchievementStatus> GetVisibleStatuses()
        {
            List<AchievementStatus> all = GetAllStatuses();
            List<AchievementStatus> visible = new List<AchievementStatus>();

            for (int i = 0; i < all.Count; i++)
            {
                AchievementStatus status = all[i];
                if (status.Definition != null && status.Definition.isHidden && !status.IsUnlocked)
                {
                    continue;
                }
                visible.Add(status);
            }

            return visible;
        }

        /// <summary>
        /// True if the achievement is unlocked and its reward has not been claimed.
        /// </summary>
        public bool CanClaimReward(string achievementID)
        {
            AchievementDefinition def = GetAchievement(achievementID);
            if (def == null) return false;

            AchievementProgressSaveData saved = GetOrCreateProgress(achievementID);
            return saved.isUnlocked && !saved.isRewardClaimed;
        }

        /// <summary>
        /// Grants one-shot achievement rewards and marks the claim in SaveData.
        /// </summary>
        public bool ClaimReward(string achievementID)
        {
            AchievementDefinition def = GetAchievement(achievementID);
            if (def == null)
            {
                Debug.LogWarning($"[AchievementManager] Unknown achievement '{achievementID}'.");
                return false;
            }

            AchievementProgressSaveData saved = GetOrCreateProgress(achievementID);
            if (!saved.isUnlocked)
            {
                Debug.LogWarning($"[AchievementManager] Cannot claim '{achievementID}': not unlocked.");
                return false;
            }

            if (saved.isRewardClaimed)
            {
                Debug.LogWarning($"[AchievementManager] Reward for '{achievementID}' was already claimed.");
                return false;
            }

            if (def.rewardCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(def.rewardCoins, $"Achievement_{def.achievementID}", bypassDailyCap: true);
            }

            if (def.rewardGems > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddGems(def.rewardGems, $"Achievement_{def.achievementID}");
            }

            if (!string.IsNullOrEmpty(def.rewardItemID) && InventoryManager.Instance != null)
            {
                ItemData item = ItemDatabase.EnsureInstance().GetItem(def.rewardItemID);
                if (item != null)
                {
                    InventoryManager.Instance.AddItem(item, Mathf.Max(1, def.rewardItemCount));
                }
                else
                {
                    Debug.LogWarning($"[AchievementManager] Reward item '{def.rewardItemID}' not found.");
                }
            }

            saved.isRewardClaimed = true;
            PersistSave();
            OnAchievementRewardClaimed?.Invoke(def);
            Debug.Log($"[AchievementManager] Claimed reward for '{def.displayName}' ({def.achievementID}).");
            return true;
        }

        /// <summary>
        /// Records a completed mini-game (used by Step 11+ hubs).
        /// </summary>
        public void RegisterMinigameCompleted()
        {
            AddProgressForMetric(AchievementMetric.MinigamesPlayed, 1f);
        }

        /// <summary>
        /// Records a new personal mini-game high score.
        /// </summary>
        public void RegisterMinigameRecord()
        {
            AddProgressForMetric(AchievementMetric.MinigameRecords, 1f);
        }

        /// <summary>
        /// Records that the player confirmed a custom pet name.
        /// </summary>
        public void RegisterPetNamed(string petName)
        {
            if (string.IsNullOrWhiteSpace(petName)) return;
            SetProgressFloorForMetric(AchievementMetric.PetNamed, 1f);
        }

        /// <summary>
        /// Re-evaluates snapshot metrics from the current save (DNA, furniture, streak).
        /// Health/Happiness max achievements unlock only after recovering from below 100.
        /// </summary>
        public void EvaluateSnapshot()
        {
            CacheCurrentStats();
            EvaluateRarePet();
            EvaluateLoginStreak();
            EvaluateFurnitureCount();
        }

        #endregion

        #region Gameplay Listeners

        private void HandleCareActionExecuted(CareActionType action, CareActionResult result)
        {
            if (!result.Success) return;

            if (action != CareActionType.Wake)
            {
                AddProgressForMetric(AchievementMetric.CareActions, 1f);
            }

            if (action == CareActionType.Play)
            {
                AddProgressForMetric(AchievementMetric.PlayActions, 1f);
            }

            if (action == CareActionType.Clean || action == CareActionType.Bath)
            {
                AddProgressForMetric(AchievementMetric.CleanActions, 1f);
            }

            EvaluateStatPeaks();
        }

        private void HandleDailyRewardClaimed(DailyRewardData reward, int streakDay)
        {
            AddProgressForMetric(AchievementMetric.DailyRewardsClaimed, 1f);
            EvaluateLoginStreak();
        }

        private void HandleShopPurchase(ShopItem item)
        {
            AddProgressForMetric(AchievementMetric.ShopPurchases, 1f);
        }

        private void HandleFurniturePlaced(FurnitureObject furniture)
        {
            AddProgressForMetric(AchievementMetric.FurniturePlaced, 1f);
        }

        private void HandleSeasonalMilestoneClaimed(SeasonalMilestoneData milestone)
        {
            AddProgressForMetric(AchievementMetric.SeasonalMilestonesClaimed, 1f);
        }

        private void HandleCoinsEarned(int amount, string source)
        {
            if (amount <= 0) return;
            if (!string.IsNullOrEmpty(source) && source.StartsWith("Achievement_", StringComparison.Ordinal))
            {
                return;
            }

            AddProgressForMetric(AchievementMetric.CoinsEarned, amount);
        }

        private void HandleSaveDataLoaded()
        {
            RebuildProgressLookup(GetSaveData());
            EvaluateSnapshot();
        }

        private void HandleNewGameStarted()
        {
            RebuildProgressLookup(GetSaveData());
            EvaluateSnapshot();
        }

        private void HandleGameStarted()
        {
            EvaluateSnapshot();
        }

        #endregion

        #region Progress Helpers

        private void CacheCurrentStats()
        {
            SaveData data = GetSaveData();
            PetStats stats = data != null ? data.petStats : null;
            if (stats == null) return;

            _lastHealth = stats.Health;
            _lastHappiness = stats.Happiness;
        }

        private void EvaluateStatPeaks()
        {
            SaveData data = GetSaveData();
            PetStats stats = data != null ? data.petStats : null;
            if (stats == null) return;

            if (_lastHealth >= 0f && _lastHealth < PetStats.MaxStatValue && stats.Health >= PetStats.MaxStatValue)
            {
                SetProgressFloorForMetric(AchievementMetric.HealthMax, 1f);
            }

            if (_lastHappiness >= 0f && _lastHappiness < PetStats.MaxStatValue && stats.Happiness >= PetStats.MaxStatValue)
            {
                SetProgressFloorForMetric(AchievementMetric.HappinessMax, 1f);
            }

            _lastHealth = stats.Health;
            _lastHappiness = stats.Happiness;
        }

        private void EvaluateRarePet()
        {
            SaveData data = GetSaveData();
            if (data == null || data.petDNA == null) return;

            if (data.petDNA.Rarity >= Rarity.Rare)
            {
                SetProgressFloorForMetric(AchievementMetric.RarePet, 1f);
            }
        }

        private void EvaluateLoginStreak()
        {
            int consecutive = DailyRewardManager.Instance != null
                ? DailyRewardManager.Instance.GetConsecutiveLoginDays()
                : (GetSaveData() != null ? GetSaveData().consecutiveLoginDays : 0);

            if (consecutive > 0)
            {
                SetProgressFloorForMetric(AchievementMetric.LoginStreak, consecutive);
            }
        }

        private void EvaluateFurnitureCount()
        {
            int placed = 0;
            if (RoomManager.Instance != null)
            {
                placed = RoomManager.Instance.PlacedFurniture.Count;
            }
            else
            {
                SaveData data = GetSaveData();
                placed = data != null && data.placedFurniture != null ? data.placedFurniture.Count : 0;
            }

            if (placed > 0)
            {
                SetProgressFloorForMetric(AchievementMetric.FurniturePlaced, placed);
            }
        }

        private void AddProgressForMetric(AchievementMetric metric, float amount)
        {
            if (_catalog == null || amount <= 0f) return;

            for (int i = 0; i < _catalog.Count; i++)
            {
                AchievementDefinition def = _catalog[i];
                if (def == null || def.metric != metric) continue;

                AchievementProgressSaveData saved = GetOrCreateProgress(def.achievementID);
                if (saved.isUnlocked) continue;

                float previous = saved.currentProgress;
                saved.currentProgress = Mathf.Min(def.targetValue, saved.currentProgress + amount);
                NotifyProgress(def, saved, previous);
            }
        }

        private void SetProgressFloorForMetric(AchievementMetric metric, float value)
        {
            if (_catalog == null) return;

            for (int i = 0; i < _catalog.Count; i++)
            {
                AchievementDefinition def = _catalog[i];
                if (def == null || def.metric != metric) continue;

                AchievementProgressSaveData saved = GetOrCreateProgress(def.achievementID);
                if (saved.isUnlocked && saved.currentProgress >= def.targetValue) continue;

                float previous = saved.currentProgress;
                saved.currentProgress = Mathf.Min(def.targetValue, Mathf.Max(saved.currentProgress, value));
                NotifyProgress(def, saved, previous);
            }
        }

        private void NotifyProgress(AchievementDefinition def, AchievementProgressSaveData saved, float previous)
        {
            if (Mathf.Approximately(previous, saved.currentProgress)) return;

            OnAchievementProgressUpdated?.Invoke(def, saved.currentProgress);

            if (!saved.isUnlocked && saved.currentProgress >= def.targetValue)
            {
                Unlock(def, saved);
            }
        }

        private void Unlock(AchievementDefinition def, AchievementProgressSaveData saved)
        {
            saved.isUnlocked = true;
            saved.currentProgress = Mathf.Max(saved.currentProgress, def.targetValue);
            saved.unlockedTimestampUtc = DateTime.UtcNow.ToString("o");
            PersistSave();
            OnAchievementUnlocked?.Invoke(def);
            Debug.Log($"[AchievementManager] Unlocked '{def.displayName}' ({def.achievementID}).");
        }

        private AchievementStatus BuildStatus(AchievementDefinition def)
        {
            AchievementProgressSaveData saved = GetOrCreateProgress(def.achievementID);
            bool unlocked = saved.isUnlocked || saved.currentProgress >= def.targetValue;
            bool hiddenLocked = def.isHidden && !unlocked;

            return new AchievementStatus
            {
                Definition = def,
                CurrentProgress = saved.currentProgress,
                IsUnlocked = unlocked,
                IsRewardClaimed = saved.isRewardClaimed,
                CanClaimReward = unlocked && !saved.isRewardClaimed,
                NormalizedProgress = def.targetValue > 0f ? Mathf.Clamp01(saved.currentProgress / def.targetValue) : 0f,
                VisibleName = hiddenLocked ? "???" : def.displayName,
                VisibleDescription = hiddenLocked
                    ? "Keep playing to discover this achievement."
                    : def.description
            };
        }

        private AchievementProgressSaveData GetOrCreateProgress(string achievementID)
        {
            if (_progressLookup.TryGetValue(achievementID, out AchievementProgressSaveData existing))
            {
                return existing;
            }

            AchievementProgressSaveData created = new AchievementProgressSaveData(achievementID, 0f, false);
            _progressLookup[achievementID] = created;

            SaveData data = GetSaveData();
            if (data != null)
            {
                if (data.achievements == null)
                {
                    data.achievements = new List<AchievementProgressSaveData>();
                }
                data.achievements.Add(created);
            }

            return created;
        }

        private void RebuildProgressLookup(SaveData data)
        {
            _progressLookup.Clear();
            if (data == null || data.achievements == null) return;

            for (int i = 0; i < data.achievements.Count; i++)
            {
                AchievementProgressSaveData entry = data.achievements[i];
                if (entry == null || string.IsNullOrEmpty(entry.achievementID)) continue;
                _progressLookup[entry.achievementID] = entry;
            }
        }

        private static void PersistSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveManager.Instance.SaveGame();
            }
        }

        private static SaveData GetSaveData()
        {
            return SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
        }

        #endregion
    }
}
