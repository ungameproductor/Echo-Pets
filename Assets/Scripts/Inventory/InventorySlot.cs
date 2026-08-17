using System;
using UnityEngine;

namespace EchoPets.Inventory
{
    /// <summary>
    /// Represents a single slot within the inventory, holding reference to an ItemData,
    /// current stack count, and slot index.
    /// </summary>
    [Serializable]
    public class InventorySlot
    {
        [SerializeField] private ItemData _item;
        [SerializeField] private int _count;
        [SerializeField] private int _slotIndex;

        /// <summary> Gets the ItemData stored in this slot (or null if empty). </summary>
        public ItemData Item => _item;

        /// <summary> Gets the current stack count of items in this slot. </summary>
        public int Count => _count;

        /// <summary> Gets the zero-based slot index in the inventory layout. </summary>
        public int SlotIndex => _slotIndex;

        /// <summary> True if this slot holds no item or has a count of 0. </summary>
        public bool IsEmpty => _item == null || _count <= 0;

        /// <summary> True if this slot holds an item and has reached max stack size. </summary>
        public bool IsFull => !IsEmpty && _count >= _item.MaxStackSize;

        /// <summary> Gets the remaining capacity available in this slot stack. </summary>
        public int SpaceRemaining => IsEmpty ? (Item != null ? Item.MaxStackSize : 99) : Mathf.Max(0, _item.MaxStackSize - _count);

        /// <summary>
        /// Constructor for an empty slot at a specific index.
        /// </summary>
        public InventorySlot(int slotIndex)
        {
            _slotIndex = slotIndex;
            _item = null;
            _count = 0;
        }

        /// <summary>
        /// Constructor for an occupied slot with specified item and initial count.
        /// </summary>
        public InventorySlot(ItemData item, int count, int slotIndex)
        {
            _slotIndex = slotIndex;
            SetItem(item, count);
        }

        /// <summary>
        /// Sets the item and count directly for this slot.
        /// </summary>
        public void SetItem(ItemData item, int count)
        {
            if (item == null || count <= 0)
            {
                Clear();
                return;
            }

            _item = item;
            _count = Mathf.Min(count, item.MaxStackSize);
        }

        /// <summary>
        /// Checks if a given item can stack into this slot.
        /// </summary>
        public bool CanStackWith(ItemData item)
        {
            if (item == null) return false;
            if (IsEmpty) return true;
            return _item.ItemID.Equals(item.ItemID, StringComparison.OrdinalIgnoreCase) && !IsFull;
        }

        /// <summary>
        /// Adds a specified amount of the given item to this slot up to its max stack limit.
        /// Returns any remaining amount that could not fit.
        /// </summary>
        public int Add(ItemData item, int amount)
        {
            if (amount <= 0 || item == null) return amount;

            if (IsEmpty)
            {
                _item = item;
                _count = 0;
            }
            else if (!CanStackWith(item))
            {
                return amount;
            }

            int availableSpace = _item.MaxStackSize - _count;
            int toAdd = Mathf.Min(availableSpace, amount);
            _count += toAdd;

            return amount - toAdd;
        }

        /// <summary>
        /// Removes up to the specified amount from this slot stack.
        /// Returns the actual amount removed.
        /// </summary>
        public int Remove(int amount)
        {
            if (IsEmpty || amount <= 0) return 0;

            int toRemove = Mathf.Min(_count, amount);
            _count -= toRemove;

            if (_count <= 0)
            {
                Clear();
            }

            return toRemove;
        }

        /// <summary>
        /// Clears the item data and resets count to zero.
        /// </summary>
        public void Clear()
        {
            _item = null;
            _count = 0;
        }
    }
}
