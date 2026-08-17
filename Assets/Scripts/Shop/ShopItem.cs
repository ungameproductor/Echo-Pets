using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Inventory;

namespace EchoPets.Shop
{
    /// <summary>
    /// Shop category classification.
    /// </summary>
    public enum ShopCategory
    {
        Consumables,
        Equipment,
        Decorations,
        Bundles,
        Currency
    }

    /// <summary>
    /// Entry representing an item and quantity within a shop bundle.
    /// </summary>
    [Serializable]
    public struct BundleItemEntry
    {
        [Tooltip("The item data reference.")]
        public ItemData item;

        [Tooltip("Quantity of this item granted in the bundle.")]
        public int count;

        public BundleItemEntry(ItemData item, int count = 1)
        {
            this.item = item;
            this.count = Mathf.Max(1, count);
        }
    }

    /// <summary>
    /// ScriptableObject defining shop catalog items, prices in coins/gems, daily purchase limits,
    /// premium flags, and bundle/currency contents in Echo Pets.
    /// </summary>
    [CreateAssetMenu(fileName = "NewShopItem", menuName = "Echo Pets/Shop Item")]
    public class ShopItem : ScriptableObject
    {
        [Header("Shop Identity")]
        [Tooltip("Unique string identifier for this shop listing.")]
        [SerializeField] private string _shopItemID = "shop_item_default";

        [Tooltip("Custom display name shown in Shop UI (falls back to item name if empty).")]
        [SerializeField] private string _displayName = string.Empty;

        [Tooltip("Custom description (falls back to item description if empty).")]
        [TextArea(2, 4)]
        [SerializeField] private string _description = string.Empty;

        [Tooltip("Custom icon override (falls back to item icon if empty).")]
        [SerializeField] private Sprite _icon;

        [Tooltip("Catalog category.")]
        [SerializeField] private ShopCategory _category = ShopCategory.Consumables;

        [Header("Single Item Payload")]
        [Tooltip("Target item granted on purchase (for single-item listings).")]
        [SerializeField] private ItemData _item;

        [Header("Pricing")]
        [Tooltip("Cost in soft currency (Coins).")]
        [SerializeField] private int _costCoins = 10;

        [Tooltip("Cost in hard currency (Gems).")]
        [SerializeField] private int _costGems = 0;

        [Tooltip("True if this is a real-money or premium special package.")]
        [SerializeField] private bool _isPremium = false;

        [Header("Daily Limits")]
        [Tooltip("Maximum number of purchases allowed per day (0 or negative = unlimited).")]
        [SerializeField] private int _purchaseLimitPerDay = 0;

        [Tooltip("Remaining purchases allowed today.")]
        [SerializeField] private int _remainingPurchasesToday = 0;

        [Header("Bundle & Currency Contents")]
        [Tooltip("Bonus Coins awarded upon purchasing this shop package.")]
        [SerializeField] private int _rewardCoins = 0;

        [Tooltip("Gems awarded upon purchasing this shop package (e.g., Gem packs).")]
        [SerializeField] private int _rewardGems = 0;

        [Tooltip("List of items included if this listing is a multi-item bundle.")]
        [SerializeField] private List<BundleItemEntry> _bundleItems = new List<BundleItemEntry>();

        #region Properties

        /// <summary> Unique shop item ID. </summary>
        public string ShopItemID => _shopItemID;

        /// <summary> Display title shown in shop UI. </summary>
        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(_displayName)) return _displayName;
                if (_item != null) return _item.ItemName;
                return "Shop Package";
            }
        }

        /// <summary> Description text for the shop listing. </summary>
        public string Description
        {
            get
            {
                if (!string.IsNullOrEmpty(_description)) return _description;
                if (_item != null) return _item.Description;
                return string.Empty;
            }
        }

        /// <summary> Visual icon sprite. </summary>
        public Sprite Icon => _icon != null ? _icon : (_item != null ? _item.Icon : null);

        /// <summary> Shop catalog category. </summary>
        public ShopCategory Category => _category;

        /// <summary> Primary item data granted by this shop listing. </summary>
        public ItemData Item => _item;

        /// <summary> Soft currency price (Coins). </summary>
        public int CostCoins => Mathf.Max(0, _costCoins);

        /// <summary> Hard currency price (Gems). </summary>
        public int CostGems => Mathf.Max(0, _costGems);

        /// <summary> True if premium real-money or featured bundle. </summary>
        public bool IsPremium => _isPremium;

        /// <summary> Maximum daily purchase cap (0 or negative = unlimited). </summary>
        public int PurchaseLimitPerDay => _purchaseLimitPerDay;

        /// <summary> Remaining purchases allowed today before sold out. </summary>
        public int RemainingPurchasesToday
        {
            get => _remainingPurchasesToday;
            set => _remainingPurchasesToday = Mathf.Max(0, value);
        }

        /// <summary> Coins granted directly to wallet on purchase. </summary>
        public int RewardCoins => Mathf.Max(0, _rewardCoins);

        /// <summary> Gems granted directly to wallet on purchase. </summary>
        public int RewardGems => Mathf.Max(0, _rewardGems);

        /// <summary> Items included in bundle purchase. </summary>
        public IReadOnlyList<BundleItemEntry> BundleItems => _bundleItems;

        /// <summary> Returns true if this shop item has a daily purchase cap. </summary>
        public bool HasDailyLimit => _purchaseLimitPerDay > 0;

        /// <summary> Returns true if daily purchase limit is reached today. </summary>
        public bool IsSoldOut => HasDailyLimit && _remainingPurchasesToday <= 0;

        /// <summary> Returns true if listing is a multi-item or currency bundle. </summary>
        public bool IsBundle => (_bundleItems != null && _bundleItems.Count > 0) || _rewardCoins > 0 || _rewardGems > 0;

        #endregion

        #region Helper Methods

        /// <summary>
        /// Resets daily purchases to daily limit capacity.
        /// </summary>
        public void ResetDailyLimit()
        {
            if (HasDailyLimit)
            {
                _remainingPurchasesToday = _purchaseLimitPerDay;
            }
            else
            {
                _remainingPurchasesToday = 999;
            }
        }

        /// <summary>
        /// Consumes 1 daily purchase attempt if a daily limit is active.
        /// </summary>
        public void DecrementRemainingPurchases(int count = 1)
        {
            if (HasDailyLimit)
            {
                _remainingPurchasesToday = Mathf.Max(0, _remainingPurchasesToday - count);
            }
        }

        /// <summary>
        /// Creates a runtime ScriptableObject instance of ShopItem for catalog population and unit tests.
        /// </summary>
        public static ShopItem CreateInstance(
            string shopItemID,
            ItemData item,
            int costCoins,
            int costGems,
            ShopCategory category = ShopCategory.Consumables,
            bool isPremium = false,
            int purchaseLimitPerDay = 0,
            int rewardCoins = 0,
            int rewardGems = 0,
            List<BundleItemEntry> bundleItems = null,
            string displayName = null,
            string description = null,
            Sprite icon = null)
        {
            ShopItem instance = ScriptableObject.CreateInstance<ShopItem>();
            instance._shopItemID = shopItemID;
            instance._item = item;
            instance._costCoins = costCoins;
            instance._costGems = costGems;
            instance._category = category;
            instance._isPremium = isPremium;
            instance._purchaseLimitPerDay = purchaseLimitPerDay;
            instance._remainingPurchasesToday = purchaseLimitPerDay > 0 ? purchaseLimitPerDay : 999;
            instance._rewardCoins = rewardCoins;
            instance._rewardGems = rewardGems;
            instance._bundleItems = bundleItems ?? new List<BundleItemEntry>();
            instance._displayName = displayName ?? string.Empty;
            instance._description = description ?? string.Empty;
            instance._icon = icon;
            return instance;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_shopItemID))
            {
                _shopItemID = name.ToLower().Replace(" ", "_");
            }

            if (_purchaseLimitPerDay > 0 && _remainingPurchasesToday > _purchaseLimitPerDay)
            {
                _remainingPurchasesToday = _purchaseLimitPerDay;
            }
        }
#endif

        #endregion
    }
}