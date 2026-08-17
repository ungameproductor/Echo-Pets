using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Inventory;

namespace EchoPets.Events
{
    /// <summary>
    /// Data structure describing the rewards granted for a specific calendar day in the 7-day login streak.
    /// </summary>
    [Serializable]
    public class DailyRewardData
    {
        public int day;
        public int rewardCoins;
        public int rewardGems;
        public string rewardItemID;
        public int rewardItemCount;
        public string description;

        public DailyRewardData() { }

        public DailyRewardData(int day, int coins, int gems, string itemID = "", int itemCount = 1, string desc = "")
        {
            this.day = day;
            this.rewardCoins = coins;
            this.rewardGems = gems;
            this.rewardItemID = itemID;
            this.rewardItemCount = itemCount;
            this.description = string.IsNullOrEmpty(desc) ? FormatDefaultDescription() : desc;
        }

        private string FormatDefaultDescription()
        {
            List<string> parts = new List<string>();
            if (rewardCoins > 0) parts.Add($"{rewardCoins} Coins");
            if (rewardGems > 0) parts.Add($"{rewardGems} Gems");
            if (!string.IsNullOrEmpty(rewardItemID)) parts.Add($"Item x{rewardItemCount}");
            return string.Join(" + ", parts);
        }
    }

    /// <summary>
    /// Singleton manager handling 7-day daily login streak calendar, claim logic, streak resets on missed days,
    /// reward distribution, and integration with SaveData / SaveManager.
    /// </summary>
    public class DailyRewardManager : MonoBehaviour
    {
        private static DailyRewardManager _instance;

        public static DailyRewardManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<DailyRewardManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Calendar Configuration")]
        [Tooltip("Custom 7-day reward calendar configuration. If empty, default rewards will be generated.")]
        [SerializeField] private List<DailyRewardData> _customCalendar = new List<DailyRewardData>();

        #region Events

        /// <summary> Fired when a daily reward is claimed (rewardData, streakDay). </summary>
        public static event Action<DailyRewardData, int> OnRewardClaimed;

        /// <summary> Fired when the login streak day changes (streakDay). </summary>
        public static event Action<int> OnStreakUpdated;

        /// <summary> Fired when claim status changes (canClaimToday). </summary>
        public static event Action<bool> OnClaimStatusChanged;

        /// <summary> Fired when the login streak resets due to a missed calendar day. </summary>
        public static event Action OnStreakReset;

        #endregion

        #region Properties

        /// <summary> Returns the total 7-day calendar reward entries. </summary>
        public IReadOnlyList<DailyRewardData> RewardCalendar => Get7DayCalendar();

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

            InitializeDefaultCalendarIfEmpty();
        }

        private void OnEnable()
        {
            GameManager.OnSaveDataLoaded += HandleSaveDataLoaded;
        }

        private void OnDisable()
        {
            GameManager.OnSaveDataLoaded -= HandleSaveDataLoaded;
        }

        private void Start()
        {
            CheckStreakStatus();
        }

        #endregion

        #region Calendar Initialization

        private void InitializeDefaultCalendarIfEmpty()
        {
            if (_customCalendar == null || _customCalendar.Count == 0)
            {
                _customCalendar = new List<DailyRewardData>
                {
                    new DailyRewardData(1, 150, 0, "", 0, "150 Coins"),
                    new DailyRewardData(2, 250, 5, "", 0, "250 Coins + 5 Gems"),
                    new DailyRewardData(3, 350, 10, "", 0, "350 Coins + 10 Gems"),
                    new DailyRewardData(4, 500, 15, "food_cake", 2, "500 Coins + 15 Gems + Yummy Cake x2"),
                    new DailyRewardData(5, 750, 20, "toy_plushie", 1, "750 Coins + 20 Gems + Plushie Bear"),
                    new DailyRewardData(6, 1000, 30, "med_vitamins", 2, "1,000 Coins + 30 Gems + Vitamin Drops x2"),
                    new DailyRewardData(7, 2000, 50, "equip_head_party", 1, "2,000 Coins + 50 Gems + Party Cap!")
                };
            }
        }

        /// <summary>
        /// Gets the list of 7 daily reward configurations.
        /// </summary>
        public List<DailyRewardData> Get7DayCalendar()
        {
            InitializeDefaultCalendarIfEmpty();
            return _customCalendar;
        }

        /// <summary>
        /// Gets the daily reward configuration for a specific streak day (1 to 7).
        /// </summary>
        public DailyRewardData GetRewardForDay(int day)
        {
            List<DailyRewardData> calendar = Get7DayCalendar();
            int clampedDay = Mathf.Clamp(day, 1, 7);
            return calendar.Find(r => r.day == clampedDay) ?? calendar[clampedDay - 1];
        }

        #endregion

        #region Streak & Claim Logic

        /// <summary>
        /// Checks the player's current streak status against UTC calendar dates.
        /// Resets streak if a day was missed or wraps around if 7 days were completed.
        /// </summary>
        public void CheckStreakStatus()
        {
            SaveData data = GetSaveData();
            if (data == null) return;

            DateTime today = DateTime.UtcNow.Date;

            if (string.IsNullOrEmpty(data.lastLoginClaimTimestampUtc))
            {
                // Never claimed before -> streak = 0 (Day 1 ready to claim)
                OnClaimStatusChanged?.Invoke(true);
                return;
            }

            if (DateTime.TryParse(data.lastLoginClaimTimestampUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastClaimUtc))
            {
                DateTime lastClaimDate = lastClaimUtc.ToUniversalTime().Date;
                int daysDiff = (today - lastClaimDate).Days;

                if (daysDiff == 0)
                {
                    // Already claimed today
                    OnClaimStatusChanged?.Invoke(false);
                }
                else if (daysDiff == 1)
                {
                    // Claimed yesterday -> streak preserved!
                    if (data.loginStreak >= 7)
                    {
                        // Wrap around: 7 days completed yesterday, now ready for Day 1
                        data.loginStreak = 0;
                        OnStreakReset?.Invoke();
                    }
                    OnClaimStatusChanged?.Invoke(true);
                }
                else if (daysDiff > 1)
                {
                    // Missed one or more days -> reset calendar streak and consecutive login days.
                    data.loginStreak = 0;
                    data.consecutiveLoginDays = 0;
                    OnStreakReset?.Invoke();
                    OnClaimStatusChanged?.Invoke(true);
                    Debug.Log($"[DailyRewardManager] Login streak reset due to missed days (Days elapsed: {daysDiff}).");
                }
                else
                {
                    // System clock manipulated backwards
                    OnClaimStatusChanged?.Invoke(false);
                }
            }
            else
            {
                OnClaimStatusChanged?.Invoke(true);
            }
        }

        /// <summary>
        /// Returns whether the player has already claimed today's daily reward.
        /// </summary>
        public bool HasClaimedToday()
        {
            SaveData data = GetSaveData();
            if (data == null || string.IsNullOrEmpty(data.lastLoginClaimTimestampUtc))
            {
                return false;
            }

            if (DateTime.TryParse(data.lastLoginClaimTimestampUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastClaimUtc))
            {
                return lastClaimUtc.ToUniversalTime().Date == DateTime.UtcNow.Date;
            }

            return false;
        }

        /// <summary>
        /// Returns whether the daily reward is ready to be claimed today.
        /// </summary>
        public bool CanClaimToday() => !HasClaimedToday();

        /// <summary>
        /// Gets the day index (1 to 7) that will be claimed next.
        /// </summary>
        public int GetNextClaimDay()
        {
            SaveData data = GetSaveData();
            if (data == null) return 1;

            if (HasClaimedToday())
            {
                return Mathf.Clamp(data.loginStreak, 1, 7);
            }

            int currentStreak = data.loginStreak;
            if (currentStreak >= 7 || currentStreak <= 0)
            {
                return 1;
            }

            return currentStreak + 1;
        }

        /// <summary>
        /// Gets the current recorded streak day in SaveData.
        /// </summary>
        public int GetCurrentStreakDay()
        {
            SaveData data = GetSaveData();
            return data != null ? Mathf.Clamp(data.loginStreak, 0, 7) : 0;
        }

        /// <summary>
        /// Consecutive calendar days claimed, independent of the 7-day reward wrap.
        /// </summary>
        public int GetConsecutiveLoginDays()
        {
            SaveData data = GetSaveData();
            return data != null ? Mathf.Max(0, data.consecutiveLoginDays) : 0;
        }

        /// <summary>
        /// Attempts to claim today's daily login reward.
        /// Grants coins, gems, and items, updates streak tracking, and persists save state.
        /// </summary>
        public bool ClaimTodayReward()
        {
            CheckStreakStatus();

            if (HasClaimedToday())
            {
                Debug.LogWarning("[DailyRewardManager] Cannot claim daily reward - already claimed today.");
                return false;
            }

            int claimDay = GetNextClaimDay();
            DailyRewardData reward = GetRewardForDay(claimDay);

            SaveData data = GetSaveData();
            if (data == null)
            {
                Debug.LogError("[DailyRewardManager] Cannot claim daily reward - SaveData unavailable.");
                return false;
            }

            // 1. Award Soft Currency (Coins)
            if (reward.rewardCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(reward.rewardCoins, "DailyReward_Day" + claimDay, bypassDailyCap: true);
            }

            // 2. Award Hard Currency (Gems)
            if (reward.rewardGems > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddGems(reward.rewardGems, "DailyReward_Day" + claimDay);
            }

            // 3. Award Item if present
            if (!string.IsNullOrEmpty(reward.rewardItemID) && InventoryManager.Instance != null)
            {
                ItemDatabase db = ItemDatabase.EnsureInstance();
                ItemData item = db != null ? db.GetItem(reward.rewardItemID) : null;
                if (item != null)
                {
                    InventoryManager.Instance.AddItem(item, Mathf.Max(1, reward.rewardItemCount));
                }
                else
                {
                    Debug.LogWarning($"[DailyRewardManager] Item '{reward.rewardItemID}' not found in ItemDatabase.");
                }
            }

            // 4. Update Save Data
            data.loginStreak = claimDay;
            data.consecutiveLoginDays = Mathf.Max(0, data.consecutiveLoginDays) + 1;
            data.lastLoginClaimTimestampUtc = DateTime.UtcNow.ToString("o");

            // 5. Fire Events & Save
            OnRewardClaimed?.Invoke(reward, claimDay);
            OnStreakUpdated?.Invoke(claimDay);
            OnClaimStatusChanged?.Invoke(false);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame();
            }

            Debug.Log($"[DailyRewardManager] Successfully claimed Day {claimDay} Daily Reward: {reward.description}");
            return true;
        }

        /// <summary>
        /// Calculates remaining TimeSpan until next UTC midnight reset.
        /// </summary>
        public TimeSpan GetTimeToNextClaim()
        {
            DateTime nextMidnightUtc = DateTime.UtcNow.Date.AddDays(1);
            TimeSpan remaining = nextMidnightUtc - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        /// <summary>
        /// Resets login streak tracking back to 0 (for testing or debugging).
        /// </summary>
        public void ResetStreak()
        {
            SaveData data = GetSaveData();
            if (data != null)
            {
                data.loginStreak = 0;
                data.consecutiveLoginDays = 0;
                data.lastLoginClaimTimestampUtc = string.Empty;
            }
            OnStreakReset?.Invoke();
            OnClaimStatusChanged?.Invoke(true);
            OnStreakUpdated?.Invoke(0);
        }

        #endregion

        #region Save / Load Integration

        private void HandleSaveDataLoaded()
        {
            CheckStreakStatus();
            OnStreakUpdated?.Invoke(GetCurrentStreakDay());
        }

        private SaveData GetSaveData()
        {
            return SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
        }

        #endregion
    }
}
