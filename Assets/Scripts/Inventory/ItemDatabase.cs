using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Inventory
{
    /// <summary>
    /// Master database and lookup manager for all ItemData assets in Echo Pets.
    /// Provides case-insensitive ItemID lookups and generates default items for foods, soaps, toys, medicines, equipment, and room decorations.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Echo Pets/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        private static ItemDatabase _instance;
        private Dictionary<string, ItemData> _lookupDictionary;

        [Header("Registered Items")]
        [SerializeField] private List<ItemData> _items = new List<ItemData>();

        /// <summary>
        /// Gets the singleton or runtime default ItemDatabase instance.
        /// </summary>
        public static ItemDatabase Instance
        {
            get;
            private set;
        }

        /// <summary>
        /// Read-only access to all registered items in the database.
        /// </summary>
        public IReadOnlyList<ItemData> Items => _items;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            EnsureInstance();
        }

        /// <summary>
        /// Ensures an active instance of ItemDatabase exists, loading from Resources or creating a fallback default set.
        /// </summary>
        public static ItemDatabase EnsureInstance()
        {
            if (Instance != null) return Instance;

            // 1. Try loading from Resources
            Instance = Resources.Load<ItemDatabase>("ItemDatabase");

            // 2. If not found in Resources, create a runtime instance with default items
            if (Instance == null)
            {
                Instance = CreateInstance<ItemDatabase>();
                Instance.name = "ItemDatabase_Runtime";
                Instance.PopulateDefaultDatabase();
            }
            else
            {
                Instance.BuildLookup();
            }

            return Instance;
        }

        private void OnEnable()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            BuildLookup();
        }

        /// <summary>
        /// Rebuilds the fast string lookup dictionary.
        /// </summary>
        public void BuildLookup()
        {
            if (_lookupDictionary == null)
            {
                _lookupDictionary = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                _lookupDictionary.Clear();
            }

            foreach (ItemData item in _items)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemID))
                {
                    if (!_lookupDictionary.ContainsKey(item.ItemID))
                    {
                        _lookupDictionary.Add(item.ItemID, item);
                    }
                }
            }
        }

        /// <summary>
        /// Registers a new item into the database at runtime.
        /// </summary>
        public void RegisterItem(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemID)) return;

            if (_lookupDictionary == null) BuildLookup();

            if (!_lookupDictionary.ContainsKey(item.ItemID))
            {
                _items.Add(item);
                _lookupDictionary.Add(item.ItemID, item);
            }
        }

        /// <summary>
        /// Looks up an ItemData asset by unique itemID. Returns null if not found.
        /// </summary>
        public ItemData GetItem(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return null;

            EnsureInstance();

            if (_lookupDictionary == null) BuildLookup();

            if (_lookupDictionary.TryGetValue(itemID, out ItemData foundItem))
            {
                return foundItem;
            }

            return null;
        }

        /// <summary>
        /// Returns all items belonging to a specific ItemType category.
        /// </summary>
        public List<ItemData> GetItemsByType(ItemType type)
        {
            EnsureInstance();
            List<ItemData> result = new List<ItemData>();
            foreach (ItemData item in _items)
            {
                if (item != null && item.Type == type)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all equipment items for a specific equipment slot.
        /// </summary>
        public List<ItemData> GetEquipmentBySlot(EquipmentSlot slot)
        {
            EnsureInstance();
            List<ItemData> result = new List<ItemData>();
            foreach (ItemData item in _items)
            {
                if (item != null && item.Type == ItemType.Equipment && item.EquipSlot == slot)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all room decorations matching a target placement surface.
        /// </summary>
        public List<ItemData> GetDecorationsBySurface(DecorSurfaceType surface)
        {
            EnsureInstance();
            List<ItemData> result = new List<ItemData>();
            foreach (ItemData item in _items)
            {
                if (item != null && item.Type == ItemType.Decoration && item.SurfaceType == surface)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        /// <summary>
        /// Populates the database with default items for food, soaps, toys, medicines, equipment, and room decorations.
        /// </summary>
        public void PopulateDefaultDatabase()
        {
            _items.Clear();

            // --- 1. FOOD CONSUMABLES ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "food_berry",
                itemName: "Berry Snack",
                description: "Fresh juicy berries that pets love.",
                type: ItemType.Consumable,
                costCoins: 5, costGems: 0,
                modifiers: new StatModifiers(hunger: 20f, happiness: 5f, bond: 2f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "food_kibble",
                itemName: "Crunchy Kibble",
                description: "Nutritious daily pet food.",
                type: ItemType.Consumable,
                costCoins: 15, costGems: 0,
                modifiers: new StatModifiers(hunger: 40f, happiness: 10f, bond: 5f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "food_cake",
                itemName: "Yummy Cake",
                description: "Delicious sweet treat for special celebrations.",
                type: ItemType.Consumable,
                costCoins: 40, costGems: 0,
                modifiers: new StatModifiers(hunger: 60f, happiness: 25f, hygiene: -10f, bond: 10f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "food_golden_apple",
                itemName: "Golden Apple",
                description: "Rare magical fruit granting extreme vitality.",
                type: ItemType.Consumable,
                costCoins: 150, costGems: 5,
                modifiers: new StatModifiers(hunger: 100f, happiness: 50f, health: 20f, xp: 50f, bond: 20f)
            ));

            // --- 2. SOAPS & HYGIENE ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "soap_basic",
                itemName: "Bubble Soap",
                description: "Gentle lathering soap for routine cleaning.",
                type: ItemType.Consumable,
                costCoins: 10, costGems: 0,
                modifiers: new StatModifiers(hygiene: 35f, happiness: 5f, bond: 2f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "soap_deluxe",
                itemName: "Squeaky Bath Gel",
                description: "Rich foaming gel for thorough bathing.",
                type: ItemType.Consumable,
                costCoins: 30, costGems: 0,
                modifiers: new StatModifiers(hygiene: 70f, happiness: 15f, bond: 5f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "soap_organic",
                itemName: "Organic Shampoo",
                description: "All-natural herbal shampoo for glossy fur.",
                type: ItemType.Consumable,
                costCoins: 60, costGems: 0,
                modifiers: new StatModifiers(hygiene: 95f, happiness: 25f, bond: 8f)
            ));

            // --- 3. TOYS & ENTERTAINMENT ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "toy_ball",
                itemName: "Rubber Ball",
                description: "A bouncy rubber ball for playful fetch.",
                type: ItemType.Consumable,
                costCoins: 20, costGems: 0,
                modifiers: new StatModifiers(happiness: 15f, boredom: -30f, bond: 5f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "toy_plushie",
                itemName: "Plushie Bear",
                description: "Soft cuddly plush toy.",
                type: ItemType.Consumable,
                costCoins: 50, costGems: 0,
                modifiers: new StatModifiers(happiness: 30f, boredom: -50f, bond: 10f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "toy_laser",
                itemName: "Laser Pointer",
                description: "Fast red beam chase toy.",
                type: ItemType.Consumable,
                costCoins: 80, costGems: 0,
                modifiers: new StatModifiers(energy: -10f, happiness: 40f, boredom: -75f, bond: 12f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "toy_musicbox",
                itemName: "Enchanted Music Box",
                description: "Soothing melody box.",
                type: ItemType.Consumable,
                costCoins: 150, costGems: 2,
                modifiers: new StatModifiers(energy: 20f, happiness: 50f, boredom: -100f, bond: 20f)
            ));

            // --- 4. MEDICINES ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "med_health_potion",
                itemName: "Health Potion",
                description: "Restores vitality and cures minor ailments.",
                type: ItemType.Consumable,
                costCoins: 30, costGems: 0,
                modifiers: new StatModifiers(health: 40f, energy: 10f, bond: 3f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "med_super_cure",
                itemName: "Super Cure Pills",
                description: "Potent remedy for severe illness.",
                type: ItemType.Consumable,
                costCoins: 75, costGems: 0,
                modifiers: new StatModifiers(health: 80f, energy: 20f, bond: 5f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "med_vitamins",
                itemName: "Vitamin Drops",
                description: "Daily immunity booster.",
                type: ItemType.Consumable,
                costCoins: 25, costGems: 0,
                modifiers: new StatModifiers(health: 25f, energy: 15f, bond: 3f)
            ));

            // --- 5. EQUIPMENT (HEAD, BODY, ACCESSORY) ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_head_wizard",
                itemName: "Wizard Hat",
                description: "Magical hat granting bonus XP and happiness.",
                type: ItemType.Equipment,
                costCoins: 100, costGems: 0,
                modifiers: new StatModifiers(happiness: 10f, xp: 15f, bond: 5f),
                equipSlot: EquipmentSlot.Head
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_head_flower",
                itemName: "Flower Crown",
                description: "Charming floral wreath.",
                type: ItemType.Equipment,
                costCoins: 75, costGems: 0,
                modifiers: new StatModifiers(happiness: 15f, hygiene: 10f, bond: 5f),
                equipSlot: EquipmentSlot.Head
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_head_party",
                itemName: "Party Cap",
                description: "Festive hat for joyful celebrations.",
                type: ItemType.Equipment,
                costCoins: 50, costGems: 0,
                modifiers: new StatModifiers(happiness: 20f, boredom: -10f, bond: 3f),
                equipSlot: EquipmentSlot.Head
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_body_hero",
                itemName: "Super Hero Cape",
                description: "Heroic red cape inspiring high energy.",
                type: ItemType.Equipment,
                costCoins: 120, costGems: 0,
                modifiers: new StatModifiers(energy: 15f, happiness: 15f, bond: 8f),
                equipSlot: EquipmentSlot.Body
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_body_sweater",
                itemName: "Cozy Sweater",
                description: "Warm knitted sweater for comfort.",
                type: ItemType.Equipment,
                costCoins: 80, costGems: 0,
                modifiers: new StatModifiers(energy: 10f, happiness: 10f, bond: 5f),
                equipSlot: EquipmentSlot.Body
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_body_bowtie",
                itemName: "Dapper Bowtie",
                description: "Stylish bowtie that builds strong bond.",
                type: ItemType.Equipment,
                costCoins: 60, costGems: 0,
                modifiers: new StatModifiers(happiness: 5f, bond: 15f),
                equipSlot: EquipmentSlot.Body
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_acc_glasses",
                itemName: "Star Glasses",
                description: "Cool star-shaped sunglasses.",
                type: ItemType.Equipment,
                costCoins: 90, costGems: 0,
                modifiers: new StatModifiers(happiness: 10f, boredom: -15f, bond: 5f),
                equipSlot: EquipmentSlot.Accessory
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_acc_ribbon",
                itemName: "Ribbon Collar",
                description: "Silky ribbon with heart pendant.",
                type: ItemType.Equipment,
                costCoins: 50, costGems: 0,
                modifiers: new StatModifiers(happiness: 5f, bond: 10f),
                equipSlot: EquipmentSlot.Accessory
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "equip_acc_bell",
                itemName: "Golden Bell",
                description: "Jingling golden bell collar.",
                type: ItemType.Equipment,
                costCoins: 100, costGems: 1,
                modifiers: new StatModifiers(happiness: 10f, bond: 15f),
                equipSlot: EquipmentSlot.Accessory
            ));

            // --- 6. ROOM DECORATIONS (FLOOR / WALL) ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_rug",
                itemName: "Cozy Rug",
                description: "Soft plush rug for the pet room floor.",
                type: ItemType.Decoration,
                costCoins: 100, costGems: 0,
                modifiers: new StatModifiers(happiness: 10f),
                surfaceType: DecorSurfaceType.Floor
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_sofa",
                itemName: "Plush Sofa",
                description: "Comfortable miniature couch.",
                type: ItemType.Decoration,
                costCoins: 250, costGems: 0,
                modifiers: new StatModifiers(energy: 10f, happiness: 25f),
                surfaceType: DecorSurfaceType.Floor
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_cattree",
                itemName: "Cat Tree Tower",
                description: "Multi-level climbing tree.",
                type: ItemType.Decoration,
                costCoins: 400, costGems: 5,
                modifiers: new StatModifiers(happiness: 35f, boredom: -20f),
                surfaceType: DecorSurfaceType.Floor
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_poster",
                itemName: "Star Poster",
                description: "Colorful constellation wall poster.",
                type: ItemType.Decoration,
                costCoins: 75, costGems: 0,
                modifiers: new StatModifiers(happiness: 10f),
                surfaceType: DecorSurfaceType.Wall
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_clock",
                itemName: "Wall Clock",
                description: "Classic pendulum clock.",
                type: ItemType.Decoration,
                costCoins: 120, costGems: 0,
                modifiers: new StatModifiers(happiness: 15f),
                surfaceType: DecorSurfaceType.Wall
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_plant",
                itemName: "Hanging Plant",
                description: "Lush green pot plant for fresh air.",
                type: ItemType.Decoration,
                costCoins: 150, costGems: 0,
                modifiers: new StatModifiers(hygiene: 10f, happiness: 20f),
                surfaceType: DecorSurfaceType.Wall
            ));

            // --- 7. SEASONAL EVENT ITEMS ---
            RegisterItem(ItemData.CreateInstance(
                itemID: "food_blossom_cake",
                itemName: "Blossom Cake",
                description: "A petal-topped spring cake baked for Bloomtide.",
                type: ItemType.Consumable,
                costCoins: 45, costGems: 0,
                modifiers: new StatModifiers(hunger: 50f, happiness: 30f, bond: 8f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "food_popsicle",
                itemName: "Sunny Popsicle",
                description: "A chilled fruit pop for hot summer days.",
                type: ItemType.Consumable,
                costCoins: 35, costGems: 0,
                modifiers: new StatModifiers(hunger: 25f, happiness: 20f, energy: 10f, bond: 6f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "food_pumpkin_treat",
                itemName: "Pumpkin Treat",
                description: "Spiced autumn snack with a cozy aroma.",
                type: ItemType.Consumable,
                costCoins: 40, costGems: 0,
                modifiers: new StatModifiers(hunger: 45f, happiness: 20f, energy: 5f, bond: 7f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "food_hot_cocoa",
                itemName: "Hot Cocoa",
                description: "Warm winter drink that melts the chill away.",
                type: ItemType.Consumable,
                costCoins: 40, costGems: 0,
                modifiers: new StatModifiers(hunger: 20f, happiness: 25f, energy: 15f, bond: 8f)
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_sunflower",
                itemName: "Sunflower Pot",
                description: "A bright summer sunflower for the room floor.",
                type: ItemType.Decoration,
                costCoins: 180, costGems: 0,
                modifiers: new StatModifiers(happiness: 20f),
                surfaceType: DecorSurfaceType.Floor
            ));

            RegisterItem(ItemData.CreateInstance(
                itemID: "decor_snowflake",
                itemName: "Snowflake Banner",
                description: "A glittering winter banner for the wall.",
                type: ItemType.Decoration,
                costCoins: 160, costGems: 0,
                modifiers: new StatModifiers(happiness: 18f),
                surfaceType: DecorSurfaceType.Wall
            ));

            BuildLookup();
        }
    }
}
