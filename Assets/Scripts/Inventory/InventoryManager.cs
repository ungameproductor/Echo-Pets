using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Pet;

namespace EchoPets.Inventory
{
    /// <summary>
    /// Singleton MonoBehaviour manager handling player inventory capacity, stacking, item addition/removal,
    /// equipment 3-slot system (Head, Body, Accessory) with passive stat modifiers, item selling for coins,
    /// item consumption, category queries, and save/load persistence.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        private static InventoryManager _instance;

        public static InventoryManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<InventoryManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Capacity Settings")]
        [Tooltip("Maximum inventory capacity (number of slots).")]
        [SerializeField] private int _maxCapacity = 24;

        [Tooltip("Percentage ratio of purchase coin cost received when selling items (0.5 = 50%).")]
        [Range(0.1f, 1.0f)]
        [SerializeField] private float _sellRefundRatio = 0.5f;

        [Header("Equipment Slots")]
        [SerializeField] private ItemData _equippedHead;
        [SerializeField] private ItemData _equippedBody;
        [SerializeField] private ItemData _equippedAccessory;

        private readonly List<InventorySlot> _slots = new List<InventorySlot>();

        #region Properties & Events

        /// <summary> Maximum inventory slots available. </summary>
        public int MaxCapacity => _maxCapacity;

        /// <summary> Read-only list of all inventory slots. </summary>
        public IReadOnlyList<InventorySlot> Slots => _slots;

        /// <summary> Currently equipped Head item. </summary>
        public ItemData EquippedHead => _equippedHead;

        /// <summary> Currently equipped Body item. </summary>
        public ItemData EquippedBody => _equippedBody;

        /// <summary> Currently equipped Accessory item. </summary>
        public ItemData EquippedAccessory => _equippedAccessory;

        /// <summary> Fired whenever inventory slot contents or equipment changes. </summary>
        public static event Action OnInventoryUpdated;

        /// <summary> Fired when items are added to inventory (ItemData, count). </summary>
        public static event Action<ItemData, int> OnItemAdded;

        /// <summary> Fired when items are removed from inventory (ItemData, count). </summary>
        public static event Action<ItemData, int> OnItemRemoved;

        /// <summary> Fired when equipment is equipped (slot, item). </summary>
        public static event Action<EquipmentSlot, ItemData> OnItemEquipped;

        /// <summary> Fired when equipment is unequipped (slot, item). </summary>
        public static event Action<EquipmentSlot, ItemData> OnItemUnequipped;

        /// <summary> Fired when an item is sold (item, count, coinsEarned). </summary>
        public static event Action<ItemData, int, int> OnItemSold;

        /// <summary> Fired when an item is consumed (item). </summary>
        public static event Action<ItemData> OnItemConsumed;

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
            InitializeSlots(_maxCapacity);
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
                // Give player initial starter items if inventory is empty
                ProvideStarterItemsIfEmpty();
            }
        }

        #endregion

        #region Initialization & Capacity

        /// <summary>
        /// Initializes inventory slot list to target capacity.
        /// </summary>
        public void InitializeSlots(int capacity)
        {
            _maxCapacity = Mathf.Max(1, capacity);

            while (_slots.Count < _maxCapacity)
            {
                _slots.Add(new InventorySlot(_slots.Count));
            }

            while (_slots.Count > _maxCapacity)
            {
                _slots.RemoveAt(_slots.Count - 1);
            }
        }

        /// <summary>
        /// Adds a default set of starter items if inventory has zero items.
        /// </summary>
        public void ProvideStarterItemsIfEmpty()
        {
            if (GetOccupiedSlots().Count > 0) return;

            ItemDatabase db = ItemDatabase.EnsureInstance();

            AddItem(db.GetItem("food_berry"), 3);
            AddItem(db.GetItem("food_kibble"), 2);
            AddItem(db.GetItem("soap_basic"), 2);
            AddItem(db.GetItem("toy_ball"), 1);
            AddItem(db.GetItem("med_vitamins"), 1);
            AddItem(db.GetItem("equip_head_party"), 1);
            AddItem(db.GetItem("decor_rug"), 1);
        }

        #endregion

        #region Item Management (Add, Remove, Has, Query)

        /// <summary>
        /// Attempts to add an item to the inventory, stacking into existing stacks first, then empty slots.
        /// Out parameter 'remainder' returns any count that could not fit due to full capacity.
        /// </summary>
        public bool AddItem(ItemData item, int count, out int remainder)
        {
            remainder = count;
            if (item == null || count <= 0) return false;

            int initialCount = count;

            // Step 1: Stack into existing matching non-full slots
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].CanStackWith(item))
                {
                    remainder = _slots[i].Add(item, remainder);
                    if (remainder <= 0) break;
                }
            }

            // Step 2: Fill into empty slots if remainder > 0
            if (remainder > 0)
            {
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].IsEmpty)
                    {
                        remainder = _slots[i].Add(item, remainder);
                        if (remainder <= 0) break;
                    }
                }
            }

            int addedCount = initialCount - remainder;

            if (addedCount > 0)
            {
                SyncToSaveData();
                OnItemAdded?.Invoke(item, addedCount);
                OnInventoryUpdated?.Invoke();
            }

            return remainder == 0;
        }

        /// <summary>
        /// Convenience overload adding items. Returns true if the entire count was added successfully.
        /// </summary>
        public bool AddItem(ItemData item, int count = 1)
        {
            return AddItem(item, count, out _);
        }

        /// <summary>
        /// Adds an item by its string ID. Returns true if added completely.
        /// </summary>
        public bool AddItemByID(string itemID, int count = 1)
        {
            ItemData item = ItemDatabase.EnsureInstance().GetItem(itemID);
            if (item == null)
            {
                Debug.LogWarning($"[InventoryManager] ItemID '{itemID}' not found in ItemDatabase!");
                return false;
            }
            return AddItem(item, count);
        }

        /// <summary>
        /// Adds an item directly to a specific slot index. Returns remaining unadded count.
        /// </summary>
        public int AddItemToSlot(int slotIndex, ItemData item, int count)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count || item == null || count <= 0)
                return count;

            int remainder = _slots[slotIndex].Add(item, count);
            int added = count - remainder;

            if (added > 0)
            {
                SyncToSaveData();
                OnItemAdded?.Invoke(item, added);
                OnInventoryUpdated?.Invoke();
            }

            return remainder;
        }

        /// <summary>
        /// Removes a specified amount of an item ID across inventory slots, starting from index 0.
        /// </summary>
        public bool RemoveItem(string itemID, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0) return false;

            int remainingToRemove = amount;
            ItemData removedItemData = null;

            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].Item.ItemID.Equals(itemID, StringComparison.OrdinalIgnoreCase))
                {
                    removedItemData = _slots[i].Item;
                    int removed = _slots[i].Remove(remainingToRemove);
                    remainingToRemove -= removed;

                    if (remainingToRemove <= 0) break;
                }
            }

            int totalRemoved = amount - remainingToRemove;
            if (totalRemoved > 0)
            {
                SyncToSaveData();
                if (removedItemData != null)
                {
                    OnItemRemoved?.Invoke(removedItemData, totalRemoved);
                }
                OnInventoryUpdated?.Invoke();
            }

            return remainingToRemove == 0;
        }

        /// <summary>
        /// Removes item count from a specific slot index.
        /// </summary>
        public bool RemoveItemFromSlot(int slotIndex, int amount = 1)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count || amount <= 0) return false;

            InventorySlot slot = _slots[slotIndex];
            if (slot.IsEmpty) return false;

            ItemData item = slot.Item;
            int removed = slot.Remove(amount);

            if (removed > 0)
            {
                SyncToSaveData();
                OnItemRemoved?.Invoke(item, removed);
                OnInventoryUpdated?.Invoke();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Checks if total quantity of specified item ID in inventory is >= required count.
        /// </summary>
        public bool HasItem(string itemID, int count = 1)
        {
            return GetItemCount(itemID) >= count;
        }

        /// <summary>
        /// Returns total count of a specific item ID stored across all inventory slots.
        /// </summary>
        public int GetItemCount(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return 0;

            int total = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].Item.ItemID.Equals(itemID, StringComparison.OrdinalIgnoreCase))
                {
                    total += _slots[i].Count;
                }
            }
            return total;
        }

        /// <summary>
        /// Swaps contents between two inventory slots.
        /// </summary>
        public bool SwapSlots(int slotIndexA, int slotIndexB)
        {
            if (slotIndexA < 0 || slotIndexA >= _slots.Count || slotIndexB < 0 || slotIndexB >= _slots.Count)
                return false;

            if (slotIndexA == slotIndexB) return true;

            ItemData itemA = _slots[slotIndexA].Item;
            int countA = _slots[slotIndexA].Count;

            ItemData itemB = _slots[slotIndexB].Item;
            int countB = _slots[slotIndexB].Count;

            _slots[slotIndexA].SetItem(itemB, countB);
            _slots[slotIndexB].SetItem(itemA, countA);

            SyncToSaveData();
            OnInventoryUpdated?.Invoke();
            return true;
        }

        #endregion

        #region Selling Mechanics

        /// <summary>
        /// Sells items from a slot for soft currency coins based on cost and sell refund ratio.
        /// </summary>
        public bool SellItem(int slotIndex, int count = 1)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count || count <= 0) return false;

            InventorySlot slot = _slots[slotIndex];
            if (slot.IsEmpty) return false;

            ItemData item = slot.Item;
            int actualCountToSell = Mathf.Min(slot.Count, count);

            // Calculate selling price
            int unitPrice = Mathf.Max(1, Mathf.RoundToInt(item.CostCoins * _sellRefundRatio));
            int totalCoinsEarned = unitPrice * actualCountToSell;

            // Remove items
            slot.Remove(actualCountToSell);

            // Award Coins
            if (EconomyManager.Instance != null && totalCoinsEarned > 0)
            {
                EconomyManager.Instance.AddCoins(totalCoinsEarned, $"Sell_{item.ItemID}");
            }

            SyncToSaveData();
            OnItemSold?.Invoke(item, actualCountToSell, totalCoinsEarned);
            OnInventoryUpdated?.Invoke();

            Debug.Log($"[InventoryManager] Sold {actualCountToSell}x '{item.ItemName}' for {totalCoinsEarned} Coins.");
            return true;
        }

        #endregion

        #region Equipment System

        /// <summary>
        /// Equips an item stored in a given inventory slot index to its matching equipment slot.
        /// Swaps with any currently equipped item, returning it to inventory.
        /// </summary>
        public bool EquipItem(int inventorySlotIndex)
        {
            if (inventorySlotIndex < 0 || inventorySlotIndex >= _slots.Count) return false;

            InventorySlot slot = _slots[inventorySlotIndex];
            if (slot.IsEmpty) return false;

            ItemData newEquip = slot.Item;
            if (newEquip.Type != ItemType.Equipment || newEquip.EquipSlot == EquipmentSlot.None)
            {
                Debug.LogWarning($"[InventoryManager] Item '{newEquip.ItemName}' is not wearable equipment!");
                return false;
            }

            EquipmentSlot targetSlot = newEquip.EquipSlot;
            ItemData currentEquipped = GetEquippedItem(targetSlot);

            // Consume 1 count of new item from inventory slot
            slot.Remove(1);

            // Set new equipped item
            SetEquippedItem(targetSlot, newEquip);

            // Put old item back into inventory if present
            if (currentEquipped != null)
            {
                AddItem(currentEquipped, 1);
            }

            SyncToSaveData();
            OnItemEquipped?.Invoke(targetSlot, newEquip);
            OnInventoryUpdated?.Invoke();

            Debug.Log($"[InventoryManager] Equipped '{newEquip.ItemName}' to slot '{targetSlot}'.");
            return true;
        }

        /// <summary>
        /// Unequips item from specified equipment slot and places it back into inventory.
        /// </summary>
        public bool UnequipSlot(EquipmentSlot slot)
        {
            ItemData currentlyEquipped = GetEquippedItem(slot);
            if (currentlyEquipped == null) return false;

            // Attempt to add back to inventory
            if (!AddItem(currentlyEquipped, 1))
            {
                Debug.LogWarning($"[InventoryManager] Cannot unequip '{currentlyEquipped.ItemName}': Inventory is full!");
                return false;
            }

            SetEquippedItem(slot, null);

            SyncToSaveData();
            OnItemUnequipped?.Invoke(slot, currentlyEquipped);
            OnInventoryUpdated?.Invoke();

            Debug.Log($"[InventoryManager] Unequipped item from slot '{slot}'.");
            return true;
        }

        /// <summary>
        /// Returns the item equipped in a specific equipment slot.
        /// </summary>
        public ItemData GetEquippedItem(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Head: return _equippedHead;
                case EquipmentSlot.Body: return _equippedBody;
                case EquipmentSlot.Accessory: return _equippedAccessory;
                default: return null;
            }
        }

        private void SetEquippedItem(EquipmentSlot slot, ItemData item)
        {
            switch (slot)
            {
                case EquipmentSlot.Head: _equippedHead = item; break;
                case EquipmentSlot.Body: _equippedBody = item; break;
                case EquipmentSlot.Accessory: _equippedAccessory = item; break;
            }
        }

        /// <summary>
        /// Calculates the total combined passive StatModifiers granted by all 3 equipment slots.
        /// </summary>
        public StatModifiers GetTotalEquipmentModifiers()
        {
            StatModifiers total = new StatModifiers();

            ApplyItemModifiers(ref total, _equippedHead);
            ApplyItemModifiers(ref total, _equippedBody);
            ApplyItemModifiers(ref total, _equippedAccessory);

            return total;
        }

        private void ApplyItemModifiers(ref StatModifiers total, ItemData item)
        {
            if (item == null) return;
            StatModifiers mod = item.Modifiers;

            total.hungerModifier += mod.hungerModifier;
            total.energyModifier += mod.energyModifier;
            total.happinessModifier += mod.happinessModifier;
            total.hygieneModifier += mod.hygieneModifier;
            total.boredomModifier += mod.boredomModifier;
            total.healthModifier += mod.healthModifier;
            total.xpModifier += mod.xpModifier;
            total.bondModifier += mod.bondModifier;
        }

        #endregion

        #region Consumption Mechanics

        /// <summary>
        /// Consumes an item from specified inventory slot index (applying care action if consumable).
        /// </summary>
        public bool ConsumeItemFromSlot(int slotIndex, PetStats targetStats = null)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count) return false;

            InventorySlot slot = _slots[slotIndex];
            if (slot.IsEmpty) return false;

            ItemData item = slot.Item;
            if (item.Type != ItemType.Consumable)
            {
                Debug.LogWarning($"[InventoryManager] Item '{item.ItemName}' is not consumable!");
                return false;
            }

            CareActionType actionType = MapItemToCareAction(item);

            // Execute via CareActionHandler if available
            if (CareActionHandler.Instance != null)
            {
                CareActionResult result = CareActionHandler.Instance.ExecuteAction(actionType, item);
                if (!result.Success)
                {
                    return false;
                }
            }
            else if (targetStats != null)
            {
                // Fallback direct stat application
                StatModifiers mod = item.Modifiers;
                targetStats.Hunger += mod.hungerModifier;
                targetStats.Energy += mod.energyModifier;
                targetStats.Happiness += mod.happinessModifier;
                targetStats.Hygiene += mod.hygieneModifier;
                targetStats.Boredom += mod.boredomModifier;
                targetStats.Health += mod.healthModifier;
                targetStats.BondLevel += mod.bondModifier;
                targetStats.ClampAll();
            }

            // Decrement item count
            slot.Remove(1);

            SyncToSaveData();
            OnItemConsumed?.Invoke(item);
            OnInventoryUpdated?.Invoke();

            return true;
        }

        private CareActionType MapItemToCareAction(ItemData item)
        {
            if (item == null) return CareActionType.Feed;

            if (item.ItemID.StartsWith("soap_", StringComparison.OrdinalIgnoreCase))
                return CareActionType.Clean;

            if (item.ItemID.StartsWith("toy_", StringComparison.OrdinalIgnoreCase))
                return CareActionType.Play;

            if (item.ItemID.StartsWith("med_", StringComparison.OrdinalIgnoreCase))
                return CareActionType.Cure;

            return CareActionType.Feed;
        }

        #endregion

        #region Category Queries

        /// <summary>
        /// Returns all inventory slots holding an item of a specific ItemType category.
        /// </summary>
        public List<InventorySlot> GetSlotsByCategory(ItemType category)
        {
            List<InventorySlot> result = new List<InventorySlot>();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].Item.Type == category)
                {
                    result.Add(_slots[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all occupied inventory slots.
        /// </summary>
        public List<InventorySlot> GetOccupiedSlots()
        {
            List<InventorySlot> result = new List<InventorySlot>();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty)
                {
                    result.Add(_slots[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all empty inventory slots.
        /// </summary>
        public List<InventorySlot> GetEmptySlots()
        {
            List<InventorySlot> result = new List<InventorySlot>();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    result.Add(_slots[i]);
                }
            }
            return result;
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
        /// Loads inventory slots and equipment from SaveData.
        /// </summary>
        public void LoadFromSaveData(SaveData saveData)
        {
            if (saveData == null) return;

            InitializeSlots(saveData.maxInventorySlots > 0 ? saveData.maxInventorySlots : 24);

            // Clear all slots
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Clear();
            }

            ItemDatabase db = ItemDatabase.EnsureInstance();

            // Load saved items
            if (saveData.inventoryItems != null)
            {
                foreach (InventoryItemSaveData savedItem in saveData.inventoryItems)
                {
                    if (savedItem.slotIndex >= 0 && savedItem.slotIndex < _slots.Count)
                    {
                        ItemData item = db.GetItem(savedItem.itemID);
                        if (item != null && savedItem.count > 0)
                        {
                            _slots[savedItem.slotIndex].SetItem(item, savedItem.count);
                        }
                    }
                }
            }

            // Load equipment
            _equippedHead = db.GetItem(saveData.equippedHeadItemID);
            _equippedBody = db.GetItem(saveData.equippedBodyItemID);
            _equippedAccessory = db.GetItem(saveData.equippedAccessoryItemID);

            OnInventoryUpdated?.Invoke();
        }

        /// <summary>
        /// Serializes current inventory slots and equipment state into SaveData.
        /// </summary>
        public void SaveToSaveData(SaveData saveData)
        {
            if (saveData == null) return;

            saveData.maxInventorySlots = _maxCapacity;
            saveData.inventoryItems.Clear();

            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty)
                {
                    saveData.inventoryItems.Add(new InventoryItemSaveData(
                        _slots[i].Item.ItemID,
                        _slots[i].Count,
                        _slots[i].SlotIndex
                    ));
                }
            }

            saveData.equippedHeadItemID = _equippedHead != null ? _equippedHead.ItemID : string.Empty;
            saveData.equippedBodyItemID = _equippedBody != null ? _equippedBody.ItemID : string.Empty;
            saveData.equippedAccessoryItemID = _equippedAccessory != null ? _equippedAccessory.ItemID : string.Empty;
        }

        /// <summary>
        /// Syncs current state to SaveManager active save data and persists if SaveManager exists.
        /// </summary>
        public void SyncToSaveData()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveToSaveData(SaveManager.Instance.CurrentSaveData);
            }
        }

        #endregion
    }
}
