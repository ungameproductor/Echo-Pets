using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Inventory;

namespace EchoPets.Shop
{
    /// <summary>
    /// Failure reasons when validating or attempting a shop purchase.
    /// </summary>
    public enum PurchaseFailureReason
    {
        None,
        InvalidItem,
        DailyLimitReached,
        InsufficientCoins,
        InsufficientGems,
        InventoryFull,
        Unknown
    }

    /// <summary>
    /// Validation result status for a shop purchase request.
    /// </summary>
    public struct PurchaseValidationResult
    {
        public bool IsValid;
        public PurchaseFailureReason Reason;
        public string Message;

        public PurchaseValidationResult(bool isValid, PurchaseFailureReason reason, string message)
        {
            IsValid = isValid;
            Reason = reason;
            Message = message;
        }
    }

    /// <summary>
    /// Result payload returned upon executing a shop transaction.
    /// </summary>
    public struct PurchaseResult
    {
        public bool Success;
        public PurchaseFailureReason FailureReason;
        public string Message;
        public ShopItem Item;

        public PurchaseResult(bool success, PurchaseFailureReason reason, string message, ShopItem item)
        {
            Success = success;
            FailureReason = reason;
            Message = message;
            Item = item;
        }
    }

    /// <summary>
    /// Singleton MonoBehaviour manager handling shop item catalog, category filtering,
    /// purchase validation (inventory capacity checks via InventoryManager, currency checks via EconomyManager),
    /// fund deduction, item delivery, daily purchase limit tracking, and premium/bundle packages.
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        private static ShopManager _instance;

        public static ShopManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<ShopManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Shop Catalog")]
        [Tooltip("List of all shop items registered in the catalog.")]
        [SerializeField] private List<ShopItem> _catalog = new List<ShopItem>();

        #region Events

        /// <summary> Fired when a purchase completes successfully (shopItem). </summary>
        public static event Action<ShopItem> OnPurchaseSuccess;

        /// <summary> Fired when a purchase fails (shopItem, reason). </summary>
        public static event Action<ShopItem, PurchaseFailureReason> OnPurchaseFailed;

        /// <summary> Fired when the shop catalog or daily remaining limits update. </summary>
        public static event Action OnShopCatalogUpdated;

        /// <summary> Fired when daily purchase limits reset for a new calendar day. </summary>
        public static event Action OnDailyLimitsReset;

        #endregion

        #region Properties

        /// <summary> Read-only list of all shop items in the active catalog. </summary>
        public IReadOnlyList<ShopItem> Catalog => _catalog;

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
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                LoadFromSaveData(SaveManager.Instance.CurrentSaveData);
            }
            else
            {
                // Populate default catalog if catalog is empty
                if (_catalog.Count == 0)
                {
                    PopulateDefaultCatalog();
                }
            }

            CheckDailyReset();
        }

        #endregion

        #region Catalog Management

        /// <summary>
        /// Returns all shop items belonging to a specific ShopCategory.
        /// </summary>
        public List<ShopItem> GetCatalogByCategory(ShopCategory category)
        {
            List<ShopItem> result = new List<ShopItem>();
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i] != null && _catalog[i].Category == category)
                {
                    result.Add(_catalog[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Looks up a shop item listing by unique shopItemID.
        /// </summary>
        public ShopItem GetShopItem(string shopItemID)
        {
            if (string.IsNullOrEmpty(shopItemID)) return null;

            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i] != null && _catalog[i].ShopItemID.Equals(shopItemID, StringComparison.OrdinalIgnoreCase))
                {
                    return _catalog[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Registers a new ShopItem into the active catalog.
        /// </summary>
        public void AddShopItem(ShopItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.ShopItemID)) return;

            if (GetShopItem(item.ShopItemID) == null)
            {
                _catalog.Add(item);
                OnShopCatalogUpdated?.Invoke();
            }
        }

        /// <summary>
        /// Removes a shop listing by ID (used when a seasonal offer expires).
        /// </summary>
        public bool RemoveShopItem(string shopItemID)
        {
            if (string.IsNullOrEmpty(shopItemID)) return false;

            for (int i = _catalog.Count - 1; i >= 0; i--)
            {
                if (_catalog[i] != null && _catalog[i].ShopItemID.Equals(shopItemID, StringComparison.OrdinalIgnoreCase))
                {
                    _catalog.RemoveAt(i);
                    OnShopCatalogUpdated?.Invoke();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Populates default catalog with standard items, daily limited items, cosmetic bundles, and currency packs.
        /// </summary>
        public void PopulateDefaultCatalog()
        {
            _catalog.Clear();
            ItemDatabase db = ItemDatabase.EnsureInstance();

            // --- 1. CONSUMABLES ---
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_food_berry",
                item: db.GetItem("food_berry"),
                costCoins: 5, costGems: 0,
                category: ShopCategory.Consumables
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_food_kibble",
                item: db.GetItem("food_kibble"),
                costCoins: 15, costGems: 0,
                category: ShopCategory.Consumables
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_food_cake",
                item: db.GetItem("food_cake"),
                costCoins: 40, costGems: 0,
                category: ShopCategory.Consumables
            ));

            // Daily Limited Special Food
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_food_golden_apple",
                item: db.GetItem("food_golden_apple"),
                costCoins: 150, costGems: 5,
                category: ShopCategory.Consumables,
                purchaseLimitPerDay: 2
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_soap_basic",
                item: db.GetItem("soap_basic"),
                costCoins: 10, costGems: 0,
                category: ShopCategory.Consumables
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_soap_organic",
                item: db.GetItem("soap_organic"),
                costCoins: 60, costGems: 0,
                category: ShopCategory.Consumables
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_toy_plushie",
                item: db.GetItem("toy_plushie"),
                costCoins: 50, costGems: 0,
                category: ShopCategory.Consumables
            ));

            // Daily Limited Medicine
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_med_super_cure",
                item: db.GetItem("med_super_cure"),
                costCoins: 75, costGems: 0,
                category: ShopCategory.Consumables,
                purchaseLimitPerDay: 3
            ));

            // --- 2. EQUIPMENT ---
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_equip_wizard_hat",
                item: db.GetItem("equip_head_wizard"),
                costCoins: 100, costGems: 0,
                category: ShopCategory.Equipment
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_equip_hero_cape",
                item: db.GetItem("equip_body_hero"),
                costCoins: 120, costGems: 0,
                category: ShopCategory.Equipment
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_equip_star_glasses",
                item: db.GetItem("equip_acc_glasses"),
                costCoins: 90, costGems: 0,
                category: ShopCategory.Equipment
            ));

            // --- 3. DECORATIONS ---
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_decor_cozy_rug",
                item: db.GetItem("decor_rug"),
                costCoins: 100, costGems: 0,
                category: ShopCategory.Decorations
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_decor_sofa",
                item: db.GetItem("decor_sofa"),
                costCoins: 250, costGems: 0,
                category: ShopCategory.Decorations
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_decor_cattree",
                item: db.GetItem("decor_cattree"),
                costCoins: 400, costGems: 5,
                category: ShopCategory.Decorations
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "shop_decor_poster",
                item: db.GetItem("decor_poster"),
                costCoins: 75, costGems: 0,
                category: ShopCategory.Decorations
            ));

            // --- 4. BUNDLES ---
            var starterItems = new List<BundleItemEntry>
            {
                new BundleItemEntry(db.GetItem("food_berry"), 3),
                new BundleItemEntry(db.GetItem("soap_basic"), 2),
                new BundleItemEntry(db.GetItem("toy_plushie"), 1)
            };
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "bundle_starter_care",
                item: null,
                costCoins: 100, costGems: 0,
                category: ShopCategory.Bundles,
                isPremium: false,
                purchaseLimitPerDay: 1,
                rewardCoins: 50,
                rewardGems: 0,
                bundleItems: starterItems,
                displayName: "Starter Care Bundle",
                description: "Essential care kit with berries, soap, plushie, and 50 bonus coins!"
            ));

            var wizardStyleItems = new List<BundleItemEntry>
            {
                new BundleItemEntry(db.GetItem("equip_head_wizard"), 1),
                new BundleItemEntry(db.GetItem("equip_acc_glasses"), 1)
            };
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "bundle_wizard_style",
                item: null,
                costCoins: 0, costGems: 10,
                category: ShopCategory.Bundles,
                isPremium: true,
                purchaseLimitPerDay: 0,
                rewardCoins: 100,
                rewardGems: 5,
                bundleItems: wizardStyleItems,
                displayName: "Wizard Style Bundle",
                description: "Magical cosmetics bundle including Wizard Hat, Star Glasses, Coins, and Gems!"
            ));

            // --- 5. CURRENCY & PREMIUM PACKAGES ---
            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "currency_gem_handful",
                item: null,
                costCoins: 500, costGems: 0,
                category: ShopCategory.Currency,
                isPremium: false,
                purchaseLimitPerDay: 5,
                rewardCoins: 0,
                rewardGems: 10,
                displayName: "Handful of Gems",
                description: "Exchange 500 Coins for 10 shiny Gems."
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "currency_bucket_of_gems",
                item: null,
                costCoins: 0, costGems: 0,
                category: ShopCategory.Currency,
                isPremium: true,
                purchaseLimitPerDay: 0,
                rewardCoins: 1000,
                rewardGems: 50,
                displayName: "Bucket of Gems (Premium)",
                description: "Premium package containing 50 Gems and 1,000 bonus Coins!"
            ));

            AddShopItem(ShopItem.CreateInstance(
                shopItemID: "currency_treasure_coins",
                item: null,
                costCoins: 0, costGems: 20,
                category: ShopCategory.Currency,
                isPremium: false,
                purchaseLimitPerDay: 0,
                rewardCoins: 5000,
                rewardGems: 0,
                displayName: "Treasure Chest of Coins",
                description: "Exchange 20 Gems for 5,000 Coins."
            ));

            OnShopCatalogUpdated?.Invoke();
            Debug.Log($"[ShopManager] Default shop catalog populated with {_catalog.Count} items.");
        }

        #endregion

        #region Daily Reset Mechanics

        /// <summary>
        /// Checks current UTC date against saved last shop reset date. Resets daily limits if date has changed.
        /// </summary>
        public void CheckDailyReset()
        {
            SaveData data = GetSaveData();
            string todayUtc = DateTime.UtcNow.ToString("yyyy-MM-dd");

            if (data != null && data.lastShopResetDate == todayUtc)
            {
                return;
            }

            // Reset all daily purchase limits in active catalog
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i] != null)
                {
                    _catalog[i].ResetDailyLimit();
                }
            }

            if (data != null)
            {
                data.lastShopResetDate = todayUtc;
                data.dailyShopPurchases.Clear();
                SaveToSaveData(data);
            }

            OnDailyLimitsReset?.Invoke();
            OnShopCatalogUpdated?.Invoke();
            Debug.Log($"[ShopManager] Daily shop limits reset for date: {todayUtc}");
        }

        #endregion

        #region Purchase Validation

        /// <summary>
        /// Validates whether a shop item can be purchased based on availability, daily limits,
        /// coin/gem balances, and inventory capacity.
        /// </summary>
        public PurchaseValidationResult ValidatePurchase(ShopItem shopItem)
        {
            if (shopItem == null)
            {
                return new PurchaseValidationResult(false, PurchaseFailureReason.InvalidItem, "Shop item does not exist.");
            }

            // 1. Check daily purchase cap
            if (shopItem.IsSoldOut)
            {
                return new PurchaseValidationResult(false, PurchaseFailureReason.DailyLimitReached,
                    $"Daily purchase limit of {shopItem.PurchaseLimitPerDay} reached for '{shopItem.DisplayName}'.");
            }

            // 2. Check coin balance
            if (shopItem.CostCoins > 0 && EconomyManager.Instance != null)
            {
                if (!EconomyManager.Instance.CanAffordCoins(shopItem.CostCoins))
                {
                    return new PurchaseValidationResult(false, PurchaseFailureReason.InsufficientCoins,
                        $"Not enough Coins! Need {shopItem.CostCoins}, have {EconomyManager.Instance.Coins}.");
                }
            }

            // 3. Check gem balance
            if (shopItem.CostGems > 0 && EconomyManager.Instance != null)
            {
                if (!EconomyManager.Instance.CanAffordGems(shopItem.CostGems))
                {
                    return new PurchaseValidationResult(false, PurchaseFailureReason.InsufficientGems,
                        $"Not enough Gems! Need {shopItem.CostGems}, have {EconomyManager.Instance.Gems}.");
                }
            }

            // 4. Check inventory capacity
            if (!HasInventoryCapacity(shopItem, out string capacityReason))
            {
                return new PurchaseValidationResult(false, PurchaseFailureReason.InventoryFull, capacityReason);
            }

            return new PurchaseValidationResult(true, PurchaseFailureReason.None, "Purchase validation successful.");
        }

        /// <summary>
        /// Checks if InventoryManager has enough capacity to receive all items delivered by this shop listing.
        /// </summary>
        public bool HasInventoryCapacity(ShopItem shopItem, out string reason)
        {
            reason = string.Empty;
            if (shopItem == null) return true;

            if (InventoryManager.Instance == null)
            {
                // If InventoryManager is missing (e.g. unit test scene without inventory), bypass
                return true;
            }

            // Standard single item check
            if (shopItem.Item != null)
            {
                if (!CheckSpaceForSingleItem(shopItem.Item, 1))
                {
                    reason = $"Inventory is full! Free up space to purchase '{shopItem.Item.ItemName}'.";
                    return false;
                }
            }

            // Bundle items check
            if (shopItem.BundleItems != null && shopItem.BundleItems.Count > 0)
            {
                foreach (BundleItemEntry entry in shopItem.BundleItems)
                {
                    if (entry.item != null && !CheckSpaceForSingleItem(entry.item, entry.count))
                    {
                        reason = $"Inventory is full! Free up space to purchase bundle '{shopItem.DisplayName}'.";
                        return false;
                    }
                }
            }

            return true;
        }

        private bool CheckSpaceForSingleItem(ItemData item, int count)
        {
            if (item == null || count <= 0) return true;

            int remainingToFit = count;
            var slots = InventoryManager.Instance.Slots;

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (!slot.IsEmpty && slot.CanStackWith(item))
                {
                    int availableStackSpace = item.MaxStackSize - slot.Count;
                    remainingToFit -= availableStackSpace;
                    if (remainingToFit <= 0) return true;
                }
            }

            int emptySlotsCount = InventoryManager.Instance.GetEmptySlots().Count;
            int spaceInEmptySlots = emptySlotsCount * item.MaxStackSize;
            remainingToFit -= spaceInEmptySlots;

            return remainingToFit <= 0;
        }

        #endregion

        #region Purchase Execution

        /// <summary>
        /// Attempts to purchase a shop listing by ID.
        /// </summary>
        public PurchaseResult BuyItemByID(string shopItemID)
        {
            ShopItem item = GetShopItem(shopItemID);
            if (item == null)
            {
                Debug.LogWarning($"[ShopManager] ShopItemID '{shopItemID}' not found in catalog!");
                return new PurchaseResult(false, PurchaseFailureReason.InvalidItem, $"Shop item '{shopItemID}' not found.", null);
            }
            return BuyItem(item);
        }

        /// <summary>
        /// Executes purchase of specified ShopItem after validating funds, limits, and inventory space.
        /// Deducts coins/gems, grants items/currency, decrements daily limits, and persists save data.
        /// </summary>
        public PurchaseResult BuyItem(ShopItem shopItem)
        {
            // 1. Validate purchase conditions
            PurchaseValidationResult validation = ValidatePurchase(shopItem);
            if (!validation.IsValid)
            {
                Debug.LogWarning($"[ShopManager] Purchase failed for '{shopItem?.DisplayName}': {validation.Message}");
                OnPurchaseFailed?.Invoke(shopItem, validation.Reason);
                return new PurchaseResult(false, validation.Reason, validation.Message, shopItem);
            }

            // 2. Deduct currency
            if (shopItem.CostCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SpendCoins(shopItem.CostCoins, $"Shop_{shopItem.ShopItemID}");
            }

            if (shopItem.CostGems > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SpendGems(shopItem.CostGems, $"Shop_{shopItem.ShopItemID}");
            }

            // 3. Award reward currency
            if (shopItem.RewardCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(shopItem.RewardCoins, $"ShopReward_{shopItem.ShopItemID}");
            }

            if (shopItem.RewardGems > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddGems(shopItem.RewardGems, $"ShopReward_{shopItem.ShopItemID}");
            }

            // 4. Deliver single item to Inventory
            if (shopItem.Item != null && InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(shopItem.Item, 1);
            }

            // 5. Deliver bundle items to Inventory
            if (shopItem.BundleItems != null && shopItem.BundleItems.Count > 0 && InventoryManager.Instance != null)
            {
                foreach (BundleItemEntry entry in shopItem.BundleItems)
                {
                    if (entry.item != null)
                    {
                        InventoryManager.Instance.AddItem(entry.item, entry.count);
                    }
                }
            }

            // 6. Track daily purchase limits
            shopItem.DecrementRemainingPurchases(1);

            // 7. Sync and persist save state
            SyncToSaveData();

            // 8. Fire success notifications
            OnPurchaseSuccess?.Invoke(shopItem);
            OnShopCatalogUpdated?.Invoke();

            Debug.Log($"[ShopManager] Successfully purchased '{shopItem.DisplayName}' ({shopItem.ShopItemID}).");
            return new PurchaseResult(true, PurchaseFailureReason.None, "Purchase completed successfully.", shopItem);
        }

        #endregion

        #region Save / Load Integration

        private void HandleSaveDataLoaded()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                LoadFromSaveData(SaveManager.Instance.CurrentSaveData);
            }
        }

        /// <summary>
        /// Loads daily remaining purchases from SaveData.
        /// </summary>
        public void LoadFromSaveData(SaveData saveData)
        {
            if (saveData == null) return;

            if (_catalog.Count == 0)
            {
                PopulateDefaultCatalog();
            }

            CheckDailyReset();

            if (saveData.dailyShopPurchases != null)
            {
                foreach (ShopPurchaseSaveData savedPurchase in saveData.dailyShopPurchases)
                {
                    ShopItem item = GetShopItem(savedPurchase.shopItemID);
                    if (item != null && item.HasDailyLimit)
                    {
                        item.RemainingPurchasesToday = savedPurchase.remainingPurchasesToday;
                    }
                }
            }

            OnShopCatalogUpdated?.Invoke();
        }

        /// <summary>
        /// Serializes daily remaining purchase limits into SaveData.
        /// </summary>
        public void SaveToSaveData(SaveData saveData)
        {
            if (saveData == null) return;

            saveData.lastShopResetDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            saveData.dailyShopPurchases.Clear();

            for (int i = 0; i < _catalog.Count; i++)
            {
                ShopItem item = _catalog[i];
                if (item != null && item.HasDailyLimit)
                {
                    saveData.dailyShopPurchases.Add(new ShopPurchaseSaveData(
                        item.ShopItemID,
                        item.RemainingPurchasesToday
                    ));
                }
            }
        }

        /// <summary>
        /// Syncs current shop state to SaveManager active save data.
        /// </summary>
        public void SyncToSaveData()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveToSaveData(SaveManager.Instance.CurrentSaveData);
                SaveManager.Instance.SaveGame();
            }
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