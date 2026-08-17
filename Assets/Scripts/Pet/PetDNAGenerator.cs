using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;

namespace EchoPets.Pet
{
    /// <summary>
    /// Result structure returned when testing an item against a pet's hidden favorite preferences.
    /// </summary>
    [Serializable]
    public struct ItemDiscoveryResult
    {
        [Tooltip("True if the item is either the pet's favorite food or favorite toy.")]
        public bool isFavorite;

        [Tooltip("True if the item matches the pet's favorite food.")]
        public bool isFavoriteFood;

        [Tooltip("True if the item matches the pet's favorite toy.")]
        public bool isFavoriteToy;

        [Tooltip("True if this test newly discovered a previously undiscovered favorite item.")]
        public bool isNewDiscovery;

        [Tooltip("Bonus bond points granted when a favorite item is discovered or used.")]
        public float bondBonus;

        [Tooltip("Toast notification message formatted for display in the UI.")]
        public string notificationMessage;

        public ItemDiscoveryResult(bool isFavorite, bool isFavoriteFood, bool isFavoriteToy, bool isNewDiscovery, float bondBonus, string notificationMessage)
        {
            this.isFavorite = isFavorite;
            this.isFavoriteFood = isFavoriteFood;
            this.isFavoriteToy = isFavoriteToy;
            this.isNewDiscovery = isNewDiscovery;
            this.bondBonus = bondBonus;
            this.notificationMessage = notificationMessage;
        }
    }

    /// <summary>
    /// Static generator class for procedurally creating PetDNA based on EggTheme / EggData configurations,
    /// generating pastel colors, species, rarity tiers, mutations, traits, hidden favorite items,
    /// and providing favorite item discovery logic.
    /// </summary>
    public static class PetDNAGenerator
    {
        #region Item Pools

        private static readonly string[] FoodPool = new string[]
        {
            "food_berry",
            "food_cake",
            "food_fish",
            "food_leaf_crunch",
            "food_fire_pepper",
            "food_golden_apple",
            "food_milk",
            "food_cookie",
            "food_honey_comb",
            "food_star_fruit"
        };

        private static readonly string[] ToyPool = new string[]
        {
            "toy_ball",
            "toy_bell",
            "toy_plushie",
            "toy_wand",
            "toy_laser",
            "toy_puzzle",
            "toy_yarn",
            "toy_feather",
            "toy_drum",
            "toy_music_box"
        };

        private static readonly string[] PersonalityPool = new string[]
        {
            "Playful",
            "Glutton",
            "Sleepy",
            "Energetic",
            "Shy",
            "Curious",
            "Bold",
            "Cuddly",
            "PickyEater",
            "NeatFreak",
            "Adventurous",
            "Mischievous"
        };

        private static readonly string[] MutationPool = new string[]
        {
            "Bioluminescent",
            "Chrono Shimmer",
            "Giant",
            "Miniature",
            "Albino",
            "Melanistic",
            "Metallic",
            "Rainbow Glow",
            "Nebula Aura",
            "Dual Element"
        };

        #endregion

        #region Procedural DNA Generation

        /// <summary>
        /// Procedurally generates a new PetDNA blueprint based on the specified EggTheme using default presets.
        /// </summary>
        public static PetDNA GenerateDNA(EggTheme theme)
        {
            EggData defaultData = EggData.GetDefaultEggData(theme);
            return GenerateDNA(defaultData);
        }

        /// <summary>
        /// Procedurally generates a new PetDNA blueprint based on the provided EggData configuration.
        /// </summary>
        public static PetDNA GenerateDNA(EggData eggData)
        {
            if (eggData == null)
            {
                eggData = EggData.GetDefaultEggData(EggTheme.Fire);
            }

            PetDNA dna = new PetDNA();

            // 1. Species & Rarity
            dna.Species = eggData.GetRandomSpecies();
            dna.Rarity = eggData.GetRandomRarity();

            // 2. Body Shape
            Array shapes = Enum.GetValues(typeof(BodyShape));
            dna.BodyShape = (BodyShape)shapes.GetValue(UnityEngine.Random.Range(0, shapes.Length));

            // 3. Primary & Secondary Pastel Colors
            GenerateThemeColors(eggData.Theme, out Color primary, out Color secondary);
            dna.PrimaryColor = primary;
            dna.SecondaryColor = secondary;

            // 4. Special Traits based on Species, Theme, and Rarity
            dna.SpecialTraits = GenerateSpecialTraits(eggData.Theme, dna.Species, dna.Rarity);

            // 5. Mutations based on Rarity weights
            dna.Mutations = GenerateMutations(dna.Rarity);

            // 6. Personality Traits
            dna.PersonalityTraits = GeneratePersonalityTraits(dna.Rarity);

            // 7. Hidden Favorite Food & Toy
            dna.FavoriteFoodID = FoodPool[UnityEngine.Random.Range(0, FoodPool.Length)];
            dna.FavoriteToyID = ToyPool[UnityEngine.Random.Range(0, ToyPool.Length)];

            return dna;
        }

        #endregion

        #region Color Generation

        private static void GenerateThemeColors(EggTheme theme, out Color primary, out Color secondary)
        {
            float primaryHue = 0f;
            float secondaryHueOffset = UnityEngine.Random.Range(0.08f, 0.20f) * (UnityEngine.Random.value > 0.5f ? 1f : -1f);

            switch (theme)
            {
                case EggTheme.Fire:
                    // Warm reds, corals, oranges
                    primaryHue = UnityEngine.Random.Range(0.98f, 1.08f) % 1.0f;
                    break;

                case EggTheme.Plant:
                    // Soft greens, sage, mint
                    primaryHue = UnityEngine.Random.Range(0.22f, 0.40f);
                    break;

                case EggTheme.Water:
                    // Sky blue, ocean cyan, teal
                    primaryHue = UnityEngine.Random.Range(0.52f, 0.65f);
                    break;

                case EggTheme.Thunder:
                    // Electric violet, lilac or lemon
                    if (UnityEngine.Random.value > 0.3f)
                        primaryHue = UnityEngine.Random.Range(0.72f, 0.82f);
                    else
                        primaryHue = UnityEngine.Random.Range(0.12f, 0.16f);
                    break;

                case EggTheme.Aurora:
                    // Iridescent magenta, pink, pastel aquamarine
                    if (UnityEngine.Random.value > 0.5f)
                        primaryHue = UnityEngine.Random.Range(0.82f, 0.95f);
                    else
                        primaryHue = UnityEngine.Random.Range(0.45f, 0.58f);
                    break;
            }

            float secondaryHue = (primaryHue + secondaryHueOffset + 1.0f) % 1.0f;

            // Pastel saturation (0.3 - 0.55) and high value (0.85 - 1.0)
            float primarySat = UnityEngine.Random.Range(0.32f, 0.55f);
            float primaryVal = UnityEngine.Random.Range(0.88f, 1.00f);

            float secondarySat = UnityEngine.Random.Range(0.25f, 0.48f);
            float secondaryVal = UnityEngine.Random.Range(0.85f, 1.00f);

            primary = Color.HSVToRGB(primaryHue, primarySat, primaryVal);
            secondary = Color.HSVToRGB(secondaryHue, secondarySat, secondaryVal);
        }

        #endregion

        #region Trait & Mutation Generators

        private static List<string> GenerateSpecialTraits(EggTheme theme, SpeciesType species, Rarity rarity)
        {
            List<string> candidates = new List<string>();

            // Theme traits
            switch (theme)
            {
                case EggTheme.Fire:
                    candidates.AddRange(new[] { "Flame Crest", "Ember Aura", "Fiery Tail", "Phoenix Feather" });
                    break;
                case EggTheme.Plant:
                    candidates.AddRange(new[] { "Leaf Crown", "Floral Wings", "Sprout Horns", "Vine Tail" });
                    break;
                case EggTheme.Water:
                    candidates.AddRange(new[] { "Bubble Aura", "Coral Horns", "Fin Tail", "Pearl Crest" });
                    break;
                case EggTheme.Thunder:
                    candidates.AddRange(new[] { "Lightning Antennae", "Electric Aura", "Volt Wings", "Plasma Horns" });
                    break;
                case EggTheme.Aurora:
                    candidates.AddRange(new[] { "Starlight Aura", "Celestial Wings", "Prismatic Crown", "Nebula Tail" });
                    break;
            }

            // Species traits
            switch (species)
            {
                case SpeciesType.Fluffling:
                    candidates.AddRange(new[] { "Extra Fluff", "Heart Mark" });
                    break;
                case SpeciesType.Sparkite:
                    candidates.AddRange(new[] { "Lightning Tail", "Speed Stripes" });
                    break;
                case SpeciesType.Murkwing:
                    candidates.AddRange(new[] { "Shadow Wings", "Glow Eyes" });
                    break;
                case SpeciesType.EchoPet:
                    candidates.AddRange(new[] { "Echo Resonance", "Star Marking" });
                    break;
            }

            // Determine count based on rarity
            int traitCount = 1;
            switch (rarity)
            {
                case Rarity.Common: traitCount = 1; break;
                case Rarity.Uncommon: traitCount = UnityEngine.Random.Range(1, 3); break;
                case Rarity.Rare: traitCount = 2; break;
                case Rarity.Epic: traitCount = UnityEngine.Random.Range(2, 4); break;
                case Rarity.Legendary: traitCount = 3; break;
            }

            List<string> selected = new List<string>();
            for (int i = 0; i < traitCount && candidates.Count > 0; i++)
            {
                int index = UnityEngine.Random.Range(0, candidates.Count);
                selected.Add(candidates[index]);
                candidates.RemoveAt(index);
            }

            return selected;
        }

        private static List<string> GenerateMutations(Rarity rarity)
        {
            List<string> mutations = new List<string>();
            float mutationChance = 0.05f;
            int maxMutations = 1;

            switch (rarity)
            {
                case Rarity.Common:
                    mutationChance = 0.05f;
                    maxMutations = 1;
                    break;
                case Rarity.Uncommon:
                    mutationChance = 0.15f;
                    maxMutations = 1;
                    break;
                case Rarity.Rare:
                    mutationChance = 0.45f;
                    maxMutations = 1;
                    break;
                case Rarity.Epic:
                    mutationChance = 0.80f;
                    maxMutations = 2;
                    break;
                case Rarity.Legendary:
                    mutationChance = 1.00f;
                    maxMutations = UnityEngine.Random.Range(2, 4);
                    break;
            }

            if (UnityEngine.Random.value <= mutationChance)
            {
                List<string> pool = new List<string>(MutationPool);
                int count = UnityEngine.Random.Range(1, maxMutations + 1);

                for (int i = 0; i < count && pool.Count > 0; i++)
                {
                    int index = UnityEngine.Random.Range(0, pool.Count);
                    mutations.Add(pool[index]);
                    pool.RemoveAt(index);
                }
            }

            return mutations;
        }

        private static List<string> GeneratePersonalityTraits(Rarity rarity)
        {
            List<string> traits = new List<string>();
            List<string> pool = new List<string>(PersonalityPool);

            int traitCount = (rarity == Rarity.Legendary || rarity == Rarity.Epic) ? UnityEngine.Random.Range(2, 4) : UnityEngine.Random.Range(1, 3);

            for (int i = 0; i < traitCount && pool.Count > 0; i++)
            {
                int index = UnityEngine.Random.Range(0, pool.Count);
                traits.Add(pool[index]);
                pool.RemoveAt(index);
            }

            return traits;
        }

        #endregion

        #region Favorite Item Discovery Logic

        /// <summary>
        /// Tests whether an item ID matches the pet's hidden favorite food or toy preferences.
        /// Automatically records new discoveries into active SaveData if SaveManager is available.
        /// Returns an ItemDiscoveryResult with favorite flags, bond bonus, and toast notification message.
        /// </summary>
        public static ItemDiscoveryResult TestItemDiscovery(PetDNA dna, string itemId)
        {
            SaveData activeSave = (SaveManager.Instance != null) ? SaveManager.Instance.CurrentSaveData : null;
            return TestItemDiscovery(dna, itemId, activeSave);
        }

        /// <summary>
        /// Overload accepting explicit SaveData instance for testing or offline calculation.
        /// </summary>
        public static ItemDiscoveryResult TestItemDiscovery(PetDNA dna, string itemId, SaveData saveData)
        {
            if (dna == null || string.IsNullOrEmpty(itemId))
            {
                return new ItemDiscoveryResult(false, false, false, false, 0f, "Invalid item or pet DNA.");
            }

            bool isFavoriteFood = string.Equals(dna.FavoriteFoodID, itemId, StringComparison.OrdinalIgnoreCase);
            bool isFavoriteToy = string.Equals(dna.FavoriteToyID, itemId, StringComparison.OrdinalIgnoreCase);
            bool isFavorite = isFavoriteFood || isFavoriteToy;

            if (!isFavorite)
            {
                return new ItemDiscoveryResult(false, false, false, false, 0f, "Not a favorite item.");
            }

            bool isNewDiscovery = false;
            if (saveData != null)
            {
                if (!saveData.discoveredFavoriteItemIDs.Contains(itemId))
                {
                    saveData.discoveredFavoriteItemIDs.Add(itemId);
                    isNewDiscovery = true;
                }
            }

            float bondBonus = 15.0f;
            string category = isFavoriteFood ? "favorite food" : "favorite toy";
            string msg = isNewDiscovery
                ? $"★ DISCOVERY! {dna.Species} loves this {category}! (+{bondBonus} Bonus Bond)"
                : $"Favorite Choice! {dna.Species} adores this {category}! (+{bondBonus} Bonus Bond)";

            return new ItemDiscoveryResult(true, isFavoriteFood, isFavoriteToy, isNewDiscovery, bondBonus, msg);
        }

        #endregion
    }
}
