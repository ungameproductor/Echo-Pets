using System;
using UnityEngine;

namespace EchoPets.Core
{
    /// <summary>
    /// Manages player currency (Coins and Gems), wallet caps, daily earning limits,
    /// and dispatches currency transaction events.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        private static EconomyManager _instance;

        public static EconomyManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<EconomyManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public const int MaxWalletCapacity = 999999;

        [Header("Earning Limits")]
        [Tooltip("Maximum amount of coins that can be earned per calendar day.")]
        [SerializeField] private int _maxDailyCoinEarnings = 10000;

        #region Transaction Events

        /// <summary> Fired whenever coin total changes (currentCoins, delta). </summary>
        public static event Action<int, int> OnCoinsChanged;

        /// <summary> Fired whenever gem total changes (currentGems, delta). </summary>
        public static event Action<int, int> OnGemsChanged;

        /// <summary> Fired when coins are added (amountEarned, sourceDescription). </summary>
        public static event Action<int, string> OnCoinsEarned;

        /// <summary> Fired when coins are spent (amountSpent, categoryDescription). </summary>
        public static event Action<int, string> OnCoinsSpent;

        /// <summary> Fired when gems are added (amountEarned, sourceDescription). </summary>
        public static event Action<int, string> OnGemsEarned;

        /// <summary> Fired when gems are spent (amountSpent, categoryDescription). </summary>
        public static event Action<int, string> OnGemsSpent;

        /// <summary> Fired when player attempts to earn coins after reaching the daily cap. </summary>
        public static event Action OnDailyCapReached;

        #endregion

        #region Properties

        /// <summary> Maximum daily coin earnings threshold. </summary>
        public int MaxDailyCoinEarnings => _maxDailyCoinEarnings;

        /// <summary> Current coins stored in SaveData. </summary>
        public int Coins
        {
            get => GetSaveData() != null ? GetSaveData().coins : 0;
            private set
            {
                SaveData data = GetSaveData();
                if (data != null)
                {
                    data.coins = Mathf.Clamp(value, 0, MaxWalletCapacity);
                }
            }
        }

        /// <summary> Current gems stored in SaveData. </summary>
        public int Gems
        {
            get => GetSaveData() != null ? GetSaveData().gems : 0;
            private set
            {
                SaveData data = GetSaveData();
                if (data != null)
                {
                    data.gems = Mathf.Clamp(value, 0, MaxWalletCapacity);
                }
            }
        }

        /// <summary> Total coins earned today. </summary>
        public int DailyCoinEarnings
        {
            get => GetSaveData() != null ? GetSaveData().dailyCoinEarnings : 0;
            private set
            {
                SaveData data = GetSaveData();
                if (data != null)
                {
                    data.dailyCoinEarnings = Mathf.Max(0, value);
                }
            }
        }

        /// <summary> Remaining coin earnings allowed today before hitting daily cap. </summary>
        public int RemainingDailyCoinEarnings => Mathf.Max(0, _maxDailyCoinEarnings - DailyCoinEarnings);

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
            CheckDailyReset();
        }

        #endregion

        #region Public Methods - Daily Reset & Wallet

        /// <summary>
        /// Checks UTC date against saved last reset date and resets daily earnings counter on new calendar day.
        /// </summary>
        public void CheckDailyReset()
        {
            SaveData data = GetSaveData();
            if (data == null) return;

            string todayUtc = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (data.lastEarningResetDate != todayUtc)
            {
                data.dailyCoinEarnings = 0;
                data.lastEarningResetDate = todayUtc;
                Debug.Log($"[EconomyManager] Daily coin earning limit reset for date: {todayUtc}");
            }
        }

        /// <summary>
        /// Checks if player has at least the specified amount of coins.
        /// </summary>
        public bool CanAffordCoins(int amount) => Coins >= amount && amount >= 0;

        /// <summary>
        /// Checks if player has at least the specified amount of gems.
        /// </summary>
        public bool CanAffordGems(int amount) => Gems >= amount && amount >= 0;

        /// <summary>
        /// Adds coins to player wallet subject to daily earning cap and total wallet capacity (999,999).
        /// </summary>
        /// <param name="amount">Amount of coins to award.</param>
        /// <param name="source">Description of earning source (e.g. Minigame, Quest, Care).</param>
        /// <param name="bypassDailyCap">If true, login/event rewards ignore the daily earning cap and do not consume it.</param>
        /// <returns>True if at least 1 coin was awarded, false if cap reached or invalid amount.</returns>
        public bool AddCoins(int amount, string source = "General", bool bypassDailyCap = false)
        {
            if (amount <= 0) return false;

            CheckDailyReset();

            int remainingCap = RemainingDailyCoinEarnings;
            if (!bypassDailyCap && remainingCap <= 0)
            {
                Debug.LogWarning("[EconomyManager] Daily coin earning cap reached! Cannot earn more coins today.");
                OnDailyCapReached?.Invoke();
                return false;
            }

            int allowedAmount = bypassDailyCap ? amount : Mathf.Min(amount, remainingCap);
            int availableWalletSpace = MaxWalletCapacity - Coins;

            if (availableWalletSpace <= 0)
            {
                Debug.LogWarning("[EconomyManager] Wallet capacity (999,999) reached! Cannot hold more coins.");
                return false;
            }

            int finalAward = Mathf.Min(allowedAmount, availableWalletSpace);
            if (finalAward <= 0) return false;

            Coins += finalAward;
            if (!bypassDailyCap)
            {
                DailyCoinEarnings += finalAward;
            }

            OnCoinsChanged?.Invoke(Coins, finalAward);
            OnCoinsEarned?.Invoke(finalAward, source);

            if (!bypassDailyCap && RemainingDailyCoinEarnings <= 0)
            {
                OnDailyCapReached?.Invoke();
            }

            Debug.Log($"[EconomyManager] Added {finalAward} coins from '{source}'. Wallet: {Coins}, Today: {DailyCoinEarnings}/{_maxDailyCoinEarnings}");
            return true;
        }

        /// <summary>
        /// Spends specified amount of coins if available.
        /// </summary>
        /// <param name="amount">Amount of coins to deduct.</param>
        /// <param name="category">Spending reason (e.g. Shop, Furniture, Treatment).</param>
        /// <returns>True if payment succeeded, false if insufficient funds.</returns>
        public bool SpendCoins(int amount, string category = "General")
        {
            if (amount <= 0) return false;
            if (!CanAffordCoins(amount))
            {
                Debug.LogWarning($"[EconomyManager] Insufficient coins! Tried spending {amount}, had {Coins}.");
                return false;
            }

            Coins -= amount;

            OnCoinsChanged?.Invoke(Coins, -amount);
            OnCoinsSpent?.Invoke(amount, category);

            Debug.Log($"[EconomyManager] Spent {amount} coins on '{category}'. Remaining wallet: {Coins}");
            return true;
        }

        /// <summary>
        /// Adds gems to player wallet clamped at max capacity (999,999).
        /// </summary>
        /// <param name="amount">Amount of gems to award.</param>
        /// <param name="source">Source description.</param>
        /// <returns>True if gems added successfully.</returns>
        public bool AddGems(int amount, string source = "General")
        {
            if (amount <= 0) return false;

            int availableSpace = MaxWalletCapacity - Gems;
            if (availableSpace <= 0) return false;

            int finalAward = Mathf.Min(amount, availableSpace);
            Gems += finalAward;

            OnGemsChanged?.Invoke(Gems, finalAward);
            OnGemsEarned?.Invoke(finalAward, source);

            Debug.Log($"[EconomyManager] Added {finalAward} gems from '{source}'. Total gems: {Gems}");
            return true;
        }

        /// <summary>
        /// Spends specified amount of gems if available.
        /// </summary>
        /// <param name="amount">Amount of gems to deduct.</param>
        /// <param name="category">Spending reason.</param>
        /// <returns>True if payment succeeded, false if insufficient gems.</returns>
        public bool SpendGems(int amount, string category = "General")
        {
            if (amount <= 0) return false;
            if (!CanAffordGems(amount))
            {
                Debug.LogWarning($"[EconomyManager] Insufficient gems! Tried spending {amount}, had {Gems}.");
                return false;
            }

            Gems -= amount;

            OnGemsChanged?.Invoke(Gems, -amount);
            OnGemsSpent?.Invoke(amount, category);

            Debug.Log($"[EconomyManager] Spent {amount} gems on '{category}'. Remaining gems: {Gems}");
            return true;
        }

        #endregion

        #region Private Helpers

        private SaveData GetSaveData()
        {
            return SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
        }

        #endregion
    }
}
