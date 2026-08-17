using System;
using UnityEngine;

namespace EchoPets.Inventory
{
    /// <summary>
    /// Category types for inventory items.
    /// </summary>
    public enum ItemType
    {
        Consumable,  // Food, soaps, medicine, snacks
        Equipment,   // Wearable cosmetics with passive stats
        Decoration,  // Room furniture (floor/wall)
        Material     // Crafting or event materials
    }

    /// <summary>
    /// Target surface type for decoration placement in the room.
    /// </summary>
    public enum DecorSurfaceType
    {
        None,
        Floor,
        Wall
    }

    /// <summary>
    /// Equipment slots available on the pet.
    /// </summary>
    public enum EquipmentSlot
    {
        None,
        Head,
        Body,
        Accessory
    }

    /// <summary>
    /// Stat modifiers applied when an item is consumed or equipped.
    /// Positive values increase stats, negative values decrease them.
    /// </summary>
    [Serializable]
    public struct StatModifiers
    {
        [Tooltip("Hunger delta (+ increases fullness).")]
        public float hungerModifier;

        [Tooltip("Energy delta.")]
        public float energyModifier;

        [Tooltip("Happiness delta.")]
        public float happinessModifier;

        [Tooltip("Hygiene delta.")]
        public float hygieneModifier;

        [Tooltip("Boredom delta (- decreases boredom, which is good).")]
        public float boredomModifier;

        [Tooltip("Health delta.")]
        public float healthModifier;

        [Tooltip("Bonus XP granted on use.")]
        public float xpModifier;

        [Tooltip("Bonus Bond granted on use.")]
        public float bondModifier;

        public StatModifiers(float hunger = 0f, float energy = 0f, float happiness = 0f,
                             float hygiene = 0f, float boredom = 0f, float health = 0f,
                             float xp = 0f, float bond = 0f)
        {
            hungerModifier = hunger;
            energyModifier = energy;
            happinessModifier = happiness;
            hygieneModifier = hygiene;
            boredomModifier = boredom;
            healthModifier = health;
            xpModifier = xp;
            bondModifier = bond;
        }
    }

    /// <summary>
    /// ScriptableObject defining static data and properties for items in Echo Pets.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemData", menuName = "Echo Pets/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("General Identity")]
        [Tooltip("Unique string identifier for this item.")]
        [SerializeField] private string _itemID = "item_default";

        [Tooltip("Display name shown in UI.")]
        [SerializeField] private string _itemName = "New Item";

        [Tooltip("Detailed description of the item.")]
        [TextArea(2, 5)]
        [SerializeField] private string _description = string.Empty;

        [Tooltip("Visual icon used in inventory and shop UI.")]
        [SerializeField] private Sprite _icon;

        [Header("Classification")]
        [Tooltip("Category of the item.")]
        [SerializeField] private ItemType _type = ItemType.Consumable;

        [Tooltip("Placement surface for room decorations.")]
        [SerializeField] private DecorSurfaceType _surfaceType = DecorSurfaceType.None;

        [Tooltip("Equipment slot if item is wearable.")]
        [SerializeField] private EquipmentSlot _equipSlot = EquipmentSlot.None;

        [Header("Economy & Stacking")]
        [Tooltip("Purchase cost in Coins (soft currency).")]
        [SerializeField] private int _costCoins = 10;

        [Tooltip("Purchase cost in Gems (hard currency).")]
        [SerializeField] private int _costGems = 0;

        [Tooltip("Maximum stack size in a single inventory slot.")]
        [SerializeField] private int _maxStackSize = 99;

        [Header("Stat Effects")]
        [Tooltip("Stat modifications applied upon consuming or equipping.")]
        [SerializeField] private StatModifiers _statModifiers;

        [Header("Room Object Reference")]
        [Tooltip("Prefab instantiated in room when decoration is placed.")]
        [SerializeField] private GameObject _furniturePrefab;

        #region Properties

        /// <summary> Unique string identifier. </summary>
        public string ItemID => _itemID;

        /// <summary> Display name shown in UI. </summary>
        public string ItemName => _itemName;

        /// <summary> Detailed description of the item. </summary>
        public string Description => _description;

        /// <summary> Visual icon sprite. </summary>
        public Sprite Icon => _icon;

        /// <summary> Item type category. </summary>
        public ItemType Type => _type;

        /// <summary> Surface placement restriction for room decor. </summary>
        public DecorSurfaceType SurfaceType => _surfaceType;

        /// <summary> Equipment slot for wearables. </summary>
        public EquipmentSlot EquipSlot => _equipSlot;

        /// <summary> Purchase cost in soft currency (Coins). </summary>
        public int CostCoins => _costCoins;

        /// <summary> Purchase cost in hard currency (Gems). </summary>
        public int CostGems => _costGems;

        /// <summary> Max stack size in inventory slot. </summary>
        public int MaxStackSize => Mathf.Max(1, _maxStackSize);

        /// <summary> Stat modifiers applied by this item. </summary>
        public StatModifiers Modifiers => _statModifiers;

        /// <summary> Optional room prefab for decoration items. </summary>
        public GameObject FurniturePrefab => _furniturePrefab;

        #endregion

        /// <summary>
        /// Creates an in-memory ScriptableObject instance of ItemData for runtime defaults or testing.
        /// </summary>
        public static ItemData CreateInstance(
            string itemID,
            string itemName,
            string description,
            ItemType type,
            int costCoins,
            int costGems,
            StatModifiers modifiers,
            EquipmentSlot equipSlot = EquipmentSlot.None,
            DecorSurfaceType surfaceType = DecorSurfaceType.None,
            int maxStackSize = 99,
            Sprite icon = null,
            GameObject furniturePrefab = null)
        {
            ItemData instance = ScriptableObject.CreateInstance<ItemData>();
            instance._itemID = itemID;
            instance._itemName = itemName;
            instance._description = description;
            instance._type = type;
            instance._costCoins = costCoins;
            instance._costGems = costGems;
            instance._statModifiers = modifiers;
            instance._equipSlot = equipSlot;
            instance._surfaceType = surfaceType;
            instance._maxStackSize = maxStackSize;
            instance._icon = icon;
            instance._furniturePrefab = furniturePrefab;
            return instance;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_itemID))
            {
                _itemID = name.ToLower().Replace(" ", "_");
            }
        }
#endif
    }
}
