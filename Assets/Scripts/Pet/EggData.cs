using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Pet
{
    /// <summary>
    /// Weight entry mapping a species to its probability weight.
    /// </summary>
    [Serializable]
    public struct SpeciesWeight
    {
        [Tooltip("Target species classification.")]
        public SpeciesType species;

        [Tooltip("Relative probability weight.")]
        [Range(0f, 100f)]
        public float weight;

        public SpeciesWeight(SpeciesType species, float weight)
        {
            this.species = species;
            this.weight = weight;
        }
    }

    /// <summary>
    /// Weight entry mapping a rarity tier to its probability weight.
    /// </summary>
    [Serializable]
    public struct RarityWeight
    {
        [Tooltip("Target rarity tier.")]
        public Rarity rarity;

        [Tooltip("Relative probability weight.")]
        [Range(0f, 100f)]
        public float weight;

        public RarityWeight(Rarity rarity, float weight)
        {
            this.rarity = rarity;
            this.weight = weight;
        }
    }

    /// <summary>
    /// ScriptableObject defining egg theme promise descriptions, species probability weights,
    /// rarity distribution tables, and theme visual colors.
    /// </summary>
    [CreateAssetMenu(fileName = "NewEggData", menuName = "Echo Pets/Egg Data")]
    public class EggData : ScriptableObject
    {
        [Header("Theme Identity")]
        [Tooltip("Egg theme classification.")]
        [SerializeField] private EggTheme _theme = EggTheme.Fire;

        [Tooltip("Display name of the egg theme.")]
        [SerializeField] private string _themeName = "Fire Egg";

        [Tooltip("Promise description explaining the traits and species this egg tends to yield.")]
        [TextArea(2, 4)]
        [SerializeField] private string _promiseDescription = "A warm, glowing egg filled with fierce energy. High chance of hatching energetic Sparkites!";

        [Header("Theme Visuals")]
        [Tooltip("Primary theme accent color.")]
        [SerializeField] private Color _primaryThemeColor = new Color(1.0f, 0.45f, 0.3f);

        [Tooltip("Secondary theme accent color.")]
        [SerializeField] private Color _secondaryThemeColor = new Color(1.0f, 0.8f, 0.4f);

        [Header("Probability Tables")]
        [Tooltip("Probability weights for hatching specific species.")]
        [SerializeField] private List<SpeciesWeight> _speciesWeights = new List<SpeciesWeight>();

        [Tooltip("Probability weights for hatching specific rarity tiers.")]
        [SerializeField] private List<RarityWeight> _rarityWeights = new List<RarityWeight>();

        #region Properties

        /// <summary> Egg theme classification. </summary>
        public EggTheme Theme
        {
            get => _theme;
            set => _theme = value;
        }

        /// <summary> Display name of the egg theme. </summary>
        public string ThemeName
        {
            get => _themeName;
            set => _themeName = value;
        }

        /// <summary> Promise description explaining expected pet traits and species. </summary>
        public string PromiseDescription
        {
            get => _promiseDescription;
            set => _promiseDescription = value;
        }

        /// <summary> Primary theme accent color. </summary>
        public Color PrimaryThemeColor
        {
            get => _primaryThemeColor;
            set => _primaryThemeColor = value;
        }

        /// <summary> Secondary theme accent color. </summary>
        public Color SecondaryThemeColor
        {
            get => _secondaryThemeColor;
            set => _secondaryThemeColor = value;
        }

        /// <summary> Read-only list of species probability weights. </summary>
        public IReadOnlyList<SpeciesWeight> SpeciesWeights => _speciesWeights;

        /// <summary> Read-only list of rarity probability weights. </summary>
        public IReadOnlyList<RarityWeight> RarityWeights => _rarityWeights;

        #endregion

        #region Public Methods

        /// <summary>
        /// Selects a species using weighted random selection based on configured species weights.
        /// </summary>
        public SpeciesType GetRandomSpecies()
        {
            if (_speciesWeights == null || _speciesWeights.Count == 0)
            {
                return SpeciesType.EchoPet;
            }

            float totalWeight = 0f;
            foreach (var sw in _speciesWeights)
            {
                totalWeight += Mathf.Max(0f, sw.weight);
            }

            if (totalWeight <= 0f)
            {
                return SpeciesType.EchoPet;
            }

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;

            foreach (var sw in _speciesWeights)
            {
                cumulative += Mathf.Max(0f, sw.weight);
                if (roll <= cumulative)
                {
                    return sw.species;
                }
            }

            return _speciesWeights[_speciesWeights.Count - 1].species;
        }

        /// <summary>
        /// Selects a rarity tier using weighted random selection based on configured rarity weights.
        /// </summary>
        public Rarity GetRandomRarity()
        {
            if (_rarityWeights == null || _rarityWeights.Count == 0)
            {
                return Rarity.Common;
            }

            float totalWeight = 0f;
            foreach (var rw in _rarityWeights)
            {
                totalWeight += Mathf.Max(0f, rw.weight);
            }

            if (totalWeight <= 0f)
            {
                return Rarity.Common;
            }

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;

            foreach (var rw in _rarityWeights)
            {
                cumulative += Mathf.Max(0f, rw.weight);
                if (roll <= cumulative)
                {
                    return rw.rarity;
                }
            }

            return _rarityWeights[_rarityWeights.Count - 1].rarity;
        }

        #endregion

        #region Factory Method for Presets

        /// <summary>
        /// Creates a runtime instance of EggData with default promise descriptions,
        /// colors, species weights, and rarity probability tables for the given EggTheme.
        /// </summary>
        public static EggData GetDefaultEggData(EggTheme theme)
        {
            var data = ScriptableObject.CreateInstance<EggData>();
            data._theme = theme;

            switch (theme)
            {
                case EggTheme.Fire:
                    data._themeName = "Fire Egg";
                    data._promiseDescription = "Warm and crackling with thermal magic! High chance of hatching energetic Sparkites or balanced EchoPets with vibrant flame hues.";
                    data._primaryThemeColor = new Color(1.0f, 0.45f, 0.35f);
                    data._secondaryThemeColor = new Color(1.0f, 0.82f, 0.4f);
                    data._speciesWeights = new List<SpeciesWeight>
                    {
                        new SpeciesWeight(SpeciesType.Sparkite, 45f),
                        new SpeciesWeight(SpeciesType.EchoPet, 30f),
                        new SpeciesWeight(SpeciesType.Fluffling, 15f),
                        new SpeciesWeight(SpeciesType.Murkwing, 10f)
                    };
                    data._rarityWeights = GetStandardRarityWeights();
                    break;

                case EggTheme.Plant:
                    data._themeName = "Plant Egg";
                    data._promiseDescription = "Nurtured by gentle forest aura. Promises affectionate Flufflings and soft floral companions.";
                    data._primaryThemeColor = new Color(0.45f, 0.85f, 0.5f);
                    data._secondaryThemeColor = new Color(0.95f, 0.85f, 0.55f);
                    data._speciesWeights = new List<SpeciesWeight>
                    {
                        new SpeciesWeight(SpeciesType.Fluffling, 50f),
                        new SpeciesWeight(SpeciesType.EchoPet, 30f),
                        new SpeciesWeight(SpeciesType.Sparkite, 10f),
                        new SpeciesWeight(SpeciesType.Murkwing, 10f)
                    };
                    data._rarityWeights = GetStandardRarityWeights();
                    break;

                case EggTheme.Water:
                    data._themeName = "Water Egg";
                    data._promiseDescription = "Cool and soothing like fresh ocean waves. High chance of hatching mysterious Murkwings and playful Flufflings.";
                    data._primaryThemeColor = new Color(0.35f, 0.7f, 0.95f);
                    data._secondaryThemeColor = new Color(0.6f, 0.95f, 0.85f);
                    data._speciesWeights = new List<SpeciesWeight>
                    {
                        new SpeciesWeight(SpeciesType.Murkwing, 40f),
                        new SpeciesWeight(SpeciesType.Fluffling, 30f),
                        new SpeciesWeight(SpeciesType.EchoPet, 20f),
                        new SpeciesWeight(SpeciesType.Sparkite, 10f)
                    };
                    data._rarityWeights = GetStandardRarityWeights();
                    break;

                case EggTheme.Thunder:
                    data._themeName = "Thunder Egg";
                    data._promiseDescription = "Humming with static electricity and high frequency vibrations! Boosted chance for rare electric mutations.";
                    data._primaryThemeColor = new Color(0.75f, 0.45f, 0.95f);
                    data._secondaryThemeColor = new Color(1.0f, 0.9f, 0.35f);
                    data._speciesWeights = new List<SpeciesWeight>
                    {
                        new SpeciesWeight(SpeciesType.Sparkite, 50f),
                        new SpeciesWeight(SpeciesType.Murkwing, 25f),
                        new SpeciesWeight(SpeciesType.EchoPet, 15f),
                        new SpeciesWeight(SpeciesType.Fluffling, 10f)
                    };
                    data._rarityWeights = new List<RarityWeight>
                    {
                        new RarityWeight(Rarity.Common, 40f),
                        new RarityWeight(Rarity.Uncommon, 32f),
                        new RarityWeight(Rarity.Rare, 18f),
                        new RarityWeight(Rarity.Epic, 7f),
                        new RarityWeight(Rarity.Legendary, 3f)
                    };
                    break;

                case EggTheme.Aurora:
                    data._themeName = "Aurora Egg";
                    data._promiseDescription = "Radiating mystical iridescent light! Grants significantly higher chances for Rare, Epic, and Legendary pets with special mutations.";
                    data._primaryThemeColor = new Color(0.95f, 0.55f, 0.85f);
                    data._secondaryThemeColor = new Color(0.45f, 0.9f, 0.95f);
                    data._speciesWeights = new List<SpeciesWeight>
                    {
                        new SpeciesWeight(SpeciesType.Murkwing, 30f),
                        new SpeciesWeight(SpeciesType.Sparkite, 30f),
                        new SpeciesWeight(SpeciesType.Fluffling, 20f),
                        new SpeciesWeight(SpeciesType.EchoPet, 20f)
                    };
                    data._rarityWeights = new List<RarityWeight>
                    {
                        new RarityWeight(Rarity.Common, 20f),
                        new RarityWeight(Rarity.Uncommon, 35f),
                        new RarityWeight(Rarity.Rare, 25f),
                        new RarityWeight(Rarity.Epic, 14f),
                        new RarityWeight(Rarity.Legendary, 6f)
                    };
                    break;
            }

            return data;
        }

        private static List<RarityWeight> GetStandardRarityWeights()
        {
            return new List<RarityWeight>
            {
                new RarityWeight(Rarity.Common, 50f),
                new RarityWeight(Rarity.Uncommon, 30f),
                new RarityWeight(Rarity.Rare, 12f),
                new RarityWeight(Rarity.Epic, 6f),
                new RarityWeight(Rarity.Legendary, 2f)
            };
        }

        #endregion
    }
}
