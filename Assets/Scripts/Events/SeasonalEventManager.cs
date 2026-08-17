using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Inventory;
using EchoPets.Pet;
using EchoPets.Shop;

namespace EchoPets.Events
{
    /// <summary>
    /// Calendar season used to select the active live event.
    /// </summary>
    public enum SeasonType
    {
        Spring,
        Summer,
        Autumn,
        Winter
    }

    /// <summary>
    /// Progress metric tracked by a seasonal milestone.
    /// </summary>
    public enum SeasonalMilestoneType
    {
        CareActions,
        LoginStreak,
        ShopPurchases,
        MinigamesPlayed,
        DailyRewardsClaimed
    }

    /// <summary>
    /// One-shot milestone inside a seasonal event.
    /// </summary>
    [Serializable]
    public class SeasonalMilestoneData
    {
        public string milestoneID;
        public string displayName;
        public string description;
        public SeasonalMilestoneType type;
        public float targetValue;
        public int rewardCoins;
        public int rewardGems;
        public string rewardItemID;
        public int rewardItemCount;

        public SeasonalMilestoneData() { }

        public SeasonalMilestoneData(
            string id,
            string name,
            string desc,
            SeasonalMilestoneType type,
            float target,
            int coins,
            int gems = 0,
            string itemID = "",
            int itemCount = 1)
        {
            milestoneID = id;
            displayName = name;
            description = desc;
            this.type = type;
            targetValue = target;
            rewardCoins = coins;
            rewardGems = gems;
            rewardItemID = itemID;
            rewardItemCount = itemCount;
        }
    }

    /// <summary>
    /// Full seasonal event definition: identity, calendar season, milestones, and timed shop offers.
    /// </summary>
    [Serializable]
    public class SeasonalEventDefinition
    {
        public string eventID;
        public string displayName;
        public string description;
        public SeasonType season;
        public List<SeasonalMilestoneData> milestones = new List<SeasonalMilestoneData>();
        public List<string> featuredShopItemIDs = new List<string>();

        public SeasonalEventDefinition() { }
    }

    /// <summary>
    /// Runtime snapshot of a single milestone used by UI and save code.
    /// </summary>
    public struct SeasonalMilestoneStatus
    {
        public SeasonalMilestoneData Definition;
        public float CurrentProgress;
        public bool IsComplete;
        public bool IsClaimed;
        public float NormalizedProgress;
    }

    /// <summary>
    /// Singleton manager for calendar seasonal events: shop offers, milestone tracking,
    /// one-shot reward claims, and persistence through SaveData.
    /// </summary>
    public class SeasonalEventManager : MonoBehaviour
    {
        private static SeasonalEventManager _instance;

        public static SeasonalEventManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<SeasonalEventManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Event Catalog")]
        [SerializeField] private List<SeasonalEventDefinition> _events = new List<SeasonalEventDefinition>();

        private SeasonalEventDefinition _activeEvent;
        private readonly List<string> _injectedShopItemIDs = new List<string>();
        private readonly Dictionary<string, SeasonalMilestoneSaveData> _progressLookup =
            new Dictionary<string, SeasonalMilestoneSaveData>(StringComparer.OrdinalIgnoreCase);
        private bool _injectingShopOffers;

        #region Events

        /// <summary> Fired when the active seasonal event changes (event, or null if none). </summary>
        public static event Action<SeasonalEventDefinition> OnSeasonalEventChanged;

        /// <summary> Fired when a milestone's tracked progress changes (milestone, currentProgress). </summary>
        public static event Action<SeasonalMilestoneData, float> OnMilestoneProgressUpdated;

        /// <summary> Fired when a milestone target is reached and is ready to claim. </summary>
        public static event Action<SeasonalMilestoneData> OnMilestoneCompleted;

        /// <summary> Fired after a milestone reward is successfully claimed. </summary>
        public static event Action<SeasonalMilestoneData> OnMilestoneClaimed;

        #endregion

        #region Properties

        /// <summary> Currently active seasonal event, or null if none. </summary>
        public SeasonalEventDefinition ActiveEvent => _activeEvent;

        /// <summary> True if a seasonal event is running right now. </summary>
        public bool HasActiveEvent => _activeEvent != null;

        /// <summary> All configured seasonal events. </summary>
        public IReadOnlyList<SeasonalEventDefinition> Events => _events;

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
            InitializeDefaultEventsIfEmpty();
        }

        private void OnEnable()
        {
            GameManager.OnSaveDataLoaded += HandleSaveDataLoaded;
            GameManager.OnNewGameStarted += HandleNewGameStarted;
            TimeManager.OnDayPassed += HandleDayPassed;
            CareActionHandler.OnCareActionExecuted += HandleCareActionExecuted;
            DailyRewardManager.OnRewardClaimed += HandleDailyRewardClaimed;
            DailyRewardManager.OnStreakUpdated += HandleStreakUpdated;
            ShopManager.OnPurchaseSuccess += HandleShopPurchase;
            ShopManager.OnShopCatalogUpdated += HandleShopCatalogUpdated;
        }

        private void OnDisable()
        {
            GameManager.OnSaveDataLoaded -= HandleSaveDataLoaded;
            GameManager.OnNewGameStarted -= HandleNewGameStarted;
            TimeManager.OnDayPassed -= HandleDayPassed;
            CareActionHandler.OnCareActionExecuted -= HandleCareActionExecuted;
            DailyRewardManager.OnRewardClaimed -= HandleDailyRewardClaimed;
            DailyRewardManager.OnStreakUpdated -= HandleStreakUpdated;
            ShopManager.OnPurchaseSuccess -= HandleShopPurchase;
            ShopManager.OnShopCatalogUpdated -= HandleShopCatalogUpdated;
        }

        private void Start()
        {
            EvaluateActiveEvent();
        }

        #endregion

        #region Event Catalog

        private void InitializeDefaultEventsIfEmpty()
        {
            if (_events != null && _events.Count > 0) return;

            _events = new List<SeasonalEventDefinition>
            {
                CreateSpringEvent(),
                CreateSummerEvent(),
                CreateAutumnEvent(),
                CreateWinterEvent()
            };
        }

        private static SeasonalEventDefinition CreateSpringEvent()
        {
            return new SeasonalEventDefinition
            {
                eventID = "event_bloomtide",
                displayName = "Bloomtide Festival",
                description = "Welcome spring with blossoms, care, and a petal-sweet shop.",
                season = SeasonType.Spring,
                featuredShopItemIDs = new List<string> { "seasonal_food_blossom_cake", "seasonal_equip_flower_crown" },
                milestones = new List<SeasonalMilestoneData>
                {
                    new SeasonalMilestoneData("bloom_care_10", "Spring Care", "Perform 10 care actions.", SeasonalMilestoneType.CareActions, 10f, 250, 5),
                    new SeasonalMilestoneData("bloom_streak_3", "Fresh Start", "Reach a 3-day login streak.", SeasonalMilestoneType.LoginStreak, 3f, 150, 10),
                    new SeasonalMilestoneData("bloom_shop_2", "Bloom Market", "Buy 2 shop items during Bloomtide.", SeasonalMilestoneType.ShopPurchases, 2f, 200, 0, "food_blossom_cake", 1),
                    new SeasonalMilestoneData("bloom_daily_5", "Petal Week", "Claim 5 daily login rewards.", SeasonalMilestoneType.DailyRewardsClaimed, 5f, 400, 15, "equip_head_flower", 1)
                }
            };
        }

        private static SeasonalEventDefinition CreateSummerEvent()
        {
            return new SeasonalEventDefinition
            {
                eventID = "event_sunny_days",
                displayName = "Sunny Days Festival",
                description = "Keep your pet cool with popsicles, play, and sunlit room decor.",
                season = SeasonType.Summer,
                featuredShopItemIDs = new List<string> { "seasonal_food_popsicle", "seasonal_decor_sunflower" },
                milestones = new List<SeasonalMilestoneData>
                {
                    new SeasonalMilestoneData("sunny_care_15", "Summer Care", "Perform 15 care actions.", SeasonalMilestoneType.CareActions, 15f, 300, 5),
                    new SeasonalMilestoneData("sunny_streak_5", "Sunshine Streak", "Reach a 5-day login streak.", SeasonalMilestoneType.LoginStreak, 5f, 200, 15),
                    new SeasonalMilestoneData("sunny_games_5", "Beach Games", "Play 5 mini-games.", SeasonalMilestoneType.MinigamesPlayed, 5f, 350, 10, "food_popsicle", 2),
                    new SeasonalMilestoneData("sunny_daily_7", "Full Heatwave", "Claim all 7 daily login rewards.", SeasonalMilestoneType.DailyRewardsClaimed, 7f, 750, 25, "decor_sunflower", 1)
                }
            };
        }

        private static SeasonalEventDefinition CreateAutumnEvent()
        {
            return new SeasonalEventDefinition
            {
                eventID = "event_harvest_glow",
                displayName = "Harvest Glow",
                description = "Cozy autumn cares, pumpkin treats, and a harvest market.",
                season = SeasonType.Autumn,
                featuredShopItemIDs = new List<string> { "seasonal_food_pumpkin_treat", "seasonal_equip_sweater" },
                milestones = new List<SeasonalMilestoneData>
                {
                    new SeasonalMilestoneData("harvest_care_12", "Harvest Care", "Perform 12 care actions.", SeasonalMilestoneType.CareActions, 12f, 280, 5),
                    new SeasonalMilestoneData("harvest_shop_3", "Fall Market", "Buy 3 shop items during Harvest Glow.", SeasonalMilestoneType.ShopPurchases, 3f, 250, 0, "food_pumpkin_treat", 2),
                    new SeasonalMilestoneData("harvest_streak_4", "Crisp Mornings", "Reach a 4-day login streak.", SeasonalMilestoneType.LoginStreak, 4f, 180, 12),
                    new SeasonalMilestoneData("harvest_daily_7", "Full Harvest", "Claim 7 daily login rewards.", SeasonalMilestoneType.DailyRewardsClaimed, 7f, 600, 20, "equip_body_sweater", 1)
                }
            };
        }

        private static SeasonalEventDefinition CreateWinterEvent()
        {
            return new SeasonalEventDefinition
            {
                eventID = "event_frostlight",
                displayName = "Frostlight Festival",
                description = "Warm drinks, snowy decor, and cozy winter milestones.",
                season = SeasonType.Winter,
                featuredShopItemIDs = new List<string> { "seasonal_food_hot_cocoa", "seasonal_decor_snowflake" },
                milestones = new List<SeasonalMilestoneData>
                {
                    new SeasonalMilestoneData("frost_care_10", "Winter Care", "Perform 10 care actions.", SeasonalMilestoneType.CareActions, 10f, 300, 8),
                    new SeasonalMilestoneData("frost_streak_7", "Snowy Streak", "Reach a 7-day login streak.", SeasonalMilestoneType.LoginStreak, 7f, 250, 20),
                    new SeasonalMilestoneData("frost_games_3", "Fireside Games", "Play 3 mini-games.", SeasonalMilestoneType.MinigamesPlayed, 3f, 200, 10, "food_hot_cocoa", 2),
                    new SeasonalMilestoneData("frost_daily_7", "Full Frostlight", "Claim 7 daily login rewards.", SeasonalMilestoneType.DailyRewardsClaimed, 7f, 800, 30, "decor_snowflake", 1)
                }
            };
        }

        #endregion

        #region Season Evaluation

        /// <summary>
        /// Returns the calendar season for a UTC date (meteorological quarters).
        /// </summary>
        public SeasonType GetSeasonForDate(DateTime utcDate)
        {
            int month = utcDate.Month;
            if (month >= 3 && month <= 5) return SeasonType.Spring;
            if (month >= 6 && month <= 8) return SeasonType.Summer;
            if (month >= 9 && month <= 11) return SeasonType.Autumn;
            return SeasonType.Winter;
        }

        /// <summary>
        /// Current meteorological season based on UTC now.
        /// </summary>
        public SeasonType GetCurrentSeason() => GetSeasonForDate(DateTime.UtcNow);

        /// <summary>
        /// Looks up a configured event by ID.
        /// </summary>
        public SeasonalEventDefinition GetEventByID(string eventID)
        {
            if (string.IsNullOrEmpty(eventID) || _events == null) return null;

            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i] != null && _events[i].eventID.Equals(eventID, StringComparison.OrdinalIgnoreCase))
                {
                    return _events[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Activates the event matching the current calendar season, resetting progress if the season changed.
        /// </summary>
        public void EvaluateActiveEvent()
        {
            InitializeDefaultEventsIfEmpty();

            SeasonType season = GetCurrentSeason();
            SeasonalEventDefinition matching = null;
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i] != null && _events[i].season == season)
                {
                    matching = _events[i];
                    break;
                }
            }

            string matchingID = matching != null ? matching.eventID : string.Empty;
            SaveData data = GetSaveData();
            string savedID = data != null ? data.activeSeasonalEventID : string.Empty;

            bool seasonChanged = !string.Equals(matchingID, savedID, StringComparison.OrdinalIgnoreCase);
            if (seasonChanged)
            {
                ClearSeasonalProgress(data);
                if (data != null)
                {
                    data.activeSeasonalEventID = matchingID;
                }
                PersistSave();
            }

            RebuildProgressLookup(data);

            if (_activeEvent != matching)
            {
                RemoveInjectedShopOffers();
                _activeEvent = matching;
                InjectActiveShopOffers();
                OnSeasonalEventChanged?.Invoke(_activeEvent);

                if (_activeEvent != null)
                {
                    Debug.Log($"[SeasonalEventManager] Active event: {_activeEvent.displayName} ({_activeEvent.eventID}).");
                }
                else
                {
                    Debug.Log("[SeasonalEventManager] No seasonal event is active.");
                }
            }
            else
            {
                InjectActiveShopOffers();
            }
        }

        #endregion

        #region Milestone Progress

        /// <summary>
        /// Returns UI-ready status for every milestone on the active event.
        /// </summary>
        public List<SeasonalMilestoneStatus> GetActiveMilestoneStatuses()
        {
            List<SeasonalMilestoneStatus> result = new List<SeasonalMilestoneStatus>();
            if (_activeEvent == null || _activeEvent.milestones == null) return result;

            for (int i = 0; i < _activeEvent.milestones.Count; i++)
            {
                SeasonalMilestoneData milestone = _activeEvent.milestones[i];
                if (milestone == null) continue;

                float progress = GetMilestoneProgress(milestone.milestoneID);
                bool claimed = IsMilestoneClaimed(milestone.milestoneID);
                bool complete = progress >= milestone.targetValue;

                result.Add(new SeasonalMilestoneStatus
                {
                    Definition = milestone,
                    CurrentProgress = progress,
                    IsComplete = complete,
                    IsClaimed = claimed,
                    NormalizedProgress = milestone.targetValue > 0f
                        ? Mathf.Clamp01(progress / milestone.targetValue)
                        : 0f
                });
            }

            return result;
        }

        /// <summary>
        /// Average completion of the active event (claimed milestones / total).
        /// </summary>
        public float GetEventCompletionNormalized()
        {
            if (_activeEvent == null || _activeEvent.milestones == null || _activeEvent.milestones.Count == 0)
            {
                return 0f;
            }

            int claimed = 0;
            for (int i = 0; i < _activeEvent.milestones.Count; i++)
            {
                SeasonalMilestoneData milestone = _activeEvent.milestones[i];
                if (milestone != null && IsMilestoneClaimed(milestone.milestoneID))
                {
                    claimed++;
                }
            }

            return claimed / (float)_activeEvent.milestones.Count;
        }

        /// <summary>
        /// Current numeric progress for a milestone ID.
        /// </summary>
        public float GetMilestoneProgress(string milestoneID)
        {
            if (string.IsNullOrEmpty(milestoneID)) return 0f;
            return _progressLookup.TryGetValue(milestoneID, out SeasonalMilestoneSaveData saved) ? saved.currentProgress : 0f;
        }

        /// <summary>
        /// True if the milestone reward has already been claimed.
        /// </summary>
        public bool IsMilestoneClaimed(string milestoneID)
        {
            if (string.IsNullOrEmpty(milestoneID)) return false;
            if (_progressLookup.TryGetValue(milestoneID, out SeasonalMilestoneSaveData saved) && saved.isClaimed)
            {
                return true;
            }

            SaveData data = GetSaveData();
            return data != null && data.claimedSeasonalMilestones != null && data.claimedSeasonalMilestones.Contains(milestoneID);
        }

        /// <summary>
        /// True if the milestone is complete and not yet claimed.
        /// </summary>
        public bool CanClaimMilestone(string milestoneID)
        {
            SeasonalMilestoneData milestone = FindActiveMilestone(milestoneID);
            if (milestone == null) return false;
            return GetMilestoneProgress(milestoneID) >= milestone.targetValue && !IsMilestoneClaimed(milestoneID);
        }

        /// <summary>
        /// Claims a completed milestone and grants its one-shot rewards.
        /// </summary>
        public bool ClaimMilestone(string milestoneID)
        {
            SeasonalMilestoneData milestone = FindActiveMilestone(milestoneID);
            if (milestone == null)
            {
                Debug.LogWarning($"[SeasonalEventManager] Cannot claim '{milestoneID}': not part of the active event.");
                return false;
            }

            if (IsMilestoneClaimed(milestoneID))
            {
                Debug.LogWarning($"[SeasonalEventManager] Milestone '{milestoneID}' was already claimed.");
                return false;
            }

            if (GetMilestoneProgress(milestoneID) < milestone.targetValue)
            {
                Debug.LogWarning($"[SeasonalEventManager] Milestone '{milestoneID}' is not complete yet.");
                return false;
            }

            if (milestone.rewardCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(milestone.rewardCoins, $"Seasonal_{milestone.milestoneID}", bypassDailyCap: true);
            }

            if (milestone.rewardGems > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddGems(milestone.rewardGems, $"Seasonal_{milestone.milestoneID}");
            }

            if (!string.IsNullOrEmpty(milestone.rewardItemID) && InventoryManager.Instance != null)
            {
                ItemData item = ItemDatabase.EnsureInstance().GetItem(milestone.rewardItemID);
                if (item != null)
                {
                    InventoryManager.Instance.AddItem(item, Mathf.Max(1, milestone.rewardItemCount));
                }
                else
                {
                    Debug.LogWarning($"[SeasonalEventManager] Reward item '{milestone.rewardItemID}' not found.");
                }
            }

            SeasonalMilestoneSaveData saved = GetOrCreateProgress(milestoneID);
            saved.isClaimed = true;
            saved.currentProgress = Mathf.Max(saved.currentProgress, milestone.targetValue);

            SaveData data = GetSaveData();
            if (data != null)
            {
                if (data.claimedSeasonalMilestones == null)
                {
                    data.claimedSeasonalMilestones = new List<string>();
                }

                if (!data.claimedSeasonalMilestones.Contains(milestoneID))
                {
                    data.claimedSeasonalMilestones.Add(milestoneID);
                }
            }

            PersistSave();
            OnMilestoneClaimed?.Invoke(milestone);
            Debug.Log($"[SeasonalEventManager] Claimed milestone '{milestone.displayName}' ({milestone.milestoneID}).");
            return true;
        }

        /// <summary>
        /// Records a completed mini-game so seasonal milestones can progress before the minigame hub exists.
        /// </summary>
        public void RegisterMinigameCompleted()
        {
            AddProgressForType(SeasonalMilestoneType.MinigamesPlayed, 1f);
        }

        #endregion

        #region Shop Offers

        /// <summary>
        /// Shop listing IDs currently injected by the active seasonal event.
        /// </summary>
        public IReadOnlyList<string> ActiveShopOfferIDs => _injectedShopItemIDs;

        private void InjectActiveShopOffers()
        {
            if (_injectingShopOffers) return;
            if (_activeEvent == null || ShopManager.Instance == null) return;
            if (ShopManager.Instance.Catalog.Count == 0) return;

            ItemDatabase db = ItemDatabase.EnsureInstance();
            List<string> featured = _activeEvent.featuredShopItemIDs;
            if (featured == null) return;

            _injectingShopOffers = true;
            try
            {
                for (int i = 0; i < featured.Count; i++)
                {
                    string shopItemID = featured[i];
                    if (string.IsNullOrEmpty(shopItemID)) continue;
                    if (ShopManager.Instance.GetShopItem(shopItemID) != null)
                    {
                        if (!_injectedShopItemIDs.Contains(shopItemID))
                        {
                            _injectedShopItemIDs.Add(shopItemID);
                        }
                        continue;
                    }

                    ShopItem offer = CreateSeasonalShopOffer(shopItemID, db);
                    if (offer == null) continue;

                    ShopManager.Instance.AddShopItem(offer);
                    _injectedShopItemIDs.Add(shopItemID);
                }
            }
            finally
            {
                _injectingShopOffers = false;
            }
        }

        private void RemoveInjectedShopOffers()
        {
            _injectingShopOffers = true;
            try
            {
                if (ShopManager.Instance != null)
                {
                    for (int i = 0; i < _injectedShopItemIDs.Count; i++)
                    {
                        ShopManager.Instance.RemoveShopItem(_injectedShopItemIDs[i]);
                    }
                }

                _injectedShopItemIDs.Clear();
            }
            finally
            {
                _injectingShopOffers = false;
            }
        }

        private static ShopItem CreateSeasonalShopOffer(string shopItemID, ItemDatabase db)
        {
            switch (shopItemID)
            {
                case "seasonal_food_blossom_cake":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("food_blossom_cake"),
                        costCoins: 30, costGems: 0,
                        category: ShopCategory.Consumables,
                        purchaseLimitPerDay: 3,
                        displayName: "Bloomtide Cake",
                        description: "Limited spring cake. Bloomtide Festival exclusive.");

                case "seasonal_equip_flower_crown":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("equip_head_flower"),
                        costCoins: 60, costGems: 0,
                        category: ShopCategory.Equipment,
                        purchaseLimitPerDay: 1,
                        displayName: "Bloomtide Crown",
                        description: "A discounted flower crown for Bloomtide.");

                case "seasonal_food_popsicle":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("food_popsicle"),
                        costCoins: 20, costGems: 0,
                        category: ShopCategory.Consumables,
                        purchaseLimitPerDay: 5,
                        displayName: "Sunny Popsicle",
                        description: "Limited summer treat. Sunny Days exclusive.");

                case "seasonal_decor_sunflower":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("decor_sunflower"),
                        costCoins: 120, costGems: 0,
                        category: ShopCategory.Decorations,
                        purchaseLimitPerDay: 1,
                        displayName: "Festival Sunflower",
                        description: "Bright floor decor for the Sunny Days Festival.");

                case "seasonal_food_pumpkin_treat":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("food_pumpkin_treat"),
                        costCoins: 25, costGems: 0,
                        category: ShopCategory.Consumables,
                        purchaseLimitPerDay: 4,
                        displayName: "Harvest Pumpkin Treat",
                        description: "Limited autumn snack. Harvest Glow exclusive.");

                case "seasonal_equip_sweater":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("equip_body_sweater"),
                        costCoins: 55, costGems: 0,
                        category: ShopCategory.Equipment,
                        purchaseLimitPerDay: 1,
                        displayName: "Harvest Sweater",
                        description: "A cozy discounted sweater for Harvest Glow.");

                case "seasonal_food_hot_cocoa":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("food_hot_cocoa"),
                        costCoins: 25, costGems: 0,
                        category: ShopCategory.Consumables,
                        purchaseLimitPerDay: 4,
                        displayName: "Frostlight Cocoa",
                        description: "Limited winter drink. Frostlight exclusive.");

                case "seasonal_decor_snowflake":
                    return ShopItem.CreateInstance(
                        shopItemID, db.GetItem("decor_snowflake"),
                        costCoins: 110, costGems: 0,
                        category: ShopCategory.Decorations,
                        purchaseLimitPerDay: 1,
                        displayName: "Frostlight Banner",
                        description: "Glittering wall decor for the Frostlight Festival.");

                default:
                    Debug.LogWarning($"[SeasonalEventManager] Unknown seasonal shop offer '{shopItemID}'.");
                    return null;
            }
        }

        #endregion

        #region Gameplay Listeners

        private void HandleCareActionExecuted(CareActionType action, CareActionResult result)
        {
            if (!result.Success) return;
            AddProgressForType(SeasonalMilestoneType.CareActions, 1f);
        }

        private void HandleDailyRewardClaimed(DailyRewardData reward, int streakDay)
        {
            AddProgressForType(SeasonalMilestoneType.DailyRewardsClaimed, 1f);
            SetProgressFloorForType(SeasonalMilestoneType.LoginStreak, streakDay);
        }

        private void HandleStreakUpdated(int streakDay)
        {
            SetProgressFloorForType(SeasonalMilestoneType.LoginStreak, streakDay);
        }

        private void HandleShopPurchase(ShopItem item)
        {
            AddProgressForType(SeasonalMilestoneType.ShopPurchases, 1f);
        }

        private void HandleShopCatalogUpdated()
        {
            InjectActiveShopOffers();
        }

        private void HandleDayPassed()
        {
            EvaluateActiveEvent();
        }

        private void HandleSaveDataLoaded()
        {
            EvaluateActiveEvent();
        }

        private void HandleNewGameStarted()
        {
            EvaluateActiveEvent();
        }

        #endregion

        #region Progress Helpers

        private void AddProgressForType(SeasonalMilestoneType type, float amount)
        {
            if (_activeEvent == null || _activeEvent.milestones == null || amount <= 0f) return;

            for (int i = 0; i < _activeEvent.milestones.Count; i++)
            {
                SeasonalMilestoneData milestone = _activeEvent.milestones[i];
                if (milestone == null || milestone.type != type) continue;
                if (IsMilestoneClaimed(milestone.milestoneID)) continue;

                SeasonalMilestoneSaveData saved = GetOrCreateProgress(milestone.milestoneID);
                float previous = saved.currentProgress;
                saved.currentProgress = Mathf.Min(milestone.targetValue, saved.currentProgress + amount);

                if (!Mathf.Approximately(previous, saved.currentProgress))
                {
                    OnMilestoneProgressUpdated?.Invoke(milestone, saved.currentProgress);
                    if (previous < milestone.targetValue && saved.currentProgress >= milestone.targetValue)
                    {
                        OnMilestoneCompleted?.Invoke(milestone);
                        Debug.Log($"[SeasonalEventManager] Milestone complete: {milestone.displayName}");
                    }
                }
            }
        }

        private void SetProgressFloorForType(SeasonalMilestoneType type, float value)
        {
            if (_activeEvent == null || _activeEvent.milestones == null) return;

            for (int i = 0; i < _activeEvent.milestones.Count; i++)
            {
                SeasonalMilestoneData milestone = _activeEvent.milestones[i];
                if (milestone == null || milestone.type != type) continue;
                if (IsMilestoneClaimed(milestone.milestoneID)) continue;

                SeasonalMilestoneSaveData saved = GetOrCreateProgress(milestone.milestoneID);
                float previous = saved.currentProgress;
                saved.currentProgress = Mathf.Min(milestone.targetValue, Mathf.Max(saved.currentProgress, value));

                if (!Mathf.Approximately(previous, saved.currentProgress))
                {
                    OnMilestoneProgressUpdated?.Invoke(milestone, saved.currentProgress);
                    if (previous < milestone.targetValue && saved.currentProgress >= milestone.targetValue)
                    {
                        OnMilestoneCompleted?.Invoke(milestone);
                        Debug.Log($"[SeasonalEventManager] Milestone complete: {milestone.displayName}");
                    }
                }
            }
        }

        private SeasonalMilestoneData FindActiveMilestone(string milestoneID)
        {
            if (_activeEvent == null || _activeEvent.milestones == null || string.IsNullOrEmpty(milestoneID))
            {
                return null;
            }

            for (int i = 0; i < _activeEvent.milestones.Count; i++)
            {
                SeasonalMilestoneData milestone = _activeEvent.milestones[i];
                if (milestone != null && milestone.milestoneID.Equals(milestoneID, StringComparison.OrdinalIgnoreCase))
                {
                    return milestone;
                }
            }

            return null;
        }

        private SeasonalMilestoneSaveData GetOrCreateProgress(string milestoneID)
        {
            if (_progressLookup.TryGetValue(milestoneID, out SeasonalMilestoneSaveData existing))
            {
                return existing;
            }

            SeasonalMilestoneSaveData created = new SeasonalMilestoneSaveData(milestoneID, 0f, false);
            _progressLookup[milestoneID] = created;

            SaveData data = GetSaveData();
            if (data != null)
            {
                if (data.seasonalEventProgress == null)
                {
                    data.seasonalEventProgress = new List<SeasonalMilestoneSaveData>();
                }
                data.seasonalEventProgress.Add(created);
            }

            return created;
        }

        private void RebuildProgressLookup(SaveData data)
        {
            _progressLookup.Clear();
            if (data == null || data.seasonalEventProgress == null) return;

            for (int i = 0; i < data.seasonalEventProgress.Count; i++)
            {
                SeasonalMilestoneSaveData entry = data.seasonalEventProgress[i];
                if (entry == null || string.IsNullOrEmpty(entry.milestoneID)) continue;
                _progressLookup[entry.milestoneID] = entry;
            }
        }

        private static void ClearSeasonalProgress(SaveData data)
        {
            if (data == null) return;

            if (data.seasonalEventProgress == null)
            {
                data.seasonalEventProgress = new List<SeasonalMilestoneSaveData>();
            }
            else
            {
                data.seasonalEventProgress.Clear();
            }

            if (data.claimedSeasonalMilestones == null)
            {
                data.claimedSeasonalMilestones = new List<string>();
            }
            else
            {
                data.claimedSeasonalMilestones.Clear();
            }
        }

        private void PersistSave()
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
