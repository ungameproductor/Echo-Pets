using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Pet
{
    /// <summary>
    /// Species available for Echo Pets.
    /// </summary>
    public enum SpeciesType
    {
        /// <summary> Default balanced species. </summary>
        EchoPet,
        /// <summary> Soft and affectionate creature. </summary>
        Fluffling,
        /// <summary> Energetic and fast species. </summary>
        Sparkite,
        /// <summary> Mysterious nocturnal species. </summary>
        Murkwing
    }

    /// <summary>
    /// Rarity tiers determining visual complexity, mutation count, and personality traits.
    /// </summary>
    public enum Rarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    /// <summary>
    /// Base body shapes for pets.
    /// </summary>
    public enum BodyShape
    {
        Standard,
        Chubby,
        Slender,
        Round,
        Mini
    }

    /// <summary>
    /// Represents the immutable genetic blueprint and visual features of an Echo Pet.
    /// </summary>
    [Serializable]
    public class PetDNA
    {
        [Header("Species & Rarity")]
        [Tooltip("Species classification of the pet.")]
        [SerializeField] private SpeciesType _species = SpeciesType.EchoPet;

        [Tooltip("Rarity tier of the pet.")]
        [SerializeField] private Rarity _rarity = Rarity.Common;

        [Header("Colors & Mesh")]
        [Tooltip("Primary color of the pet sprite/mesh.")]
        [SerializeField] private Color _primaryColor = Color.white;

        [Tooltip("Secondary color for markings, accents, or belly.")]
        [SerializeField] private Color _secondaryColor = Color.gray;

        [Tooltip("Body shape variation.")]
        [SerializeField] private BodyShape _bodyShape = BodyShape.Standard;

        [Header("Traits & Mutations")]
        [Tooltip("Special visual traits (e.g., wings, horns, aura, crown).")]
        [SerializeField] private List<string> _specialTraits = new List<string>();

        [Tooltip("Visual mutations (e.g., albino, melanistic, giant, bioluminescent).")]
        [SerializeField] private List<string> _mutations = new List<string>();

        [Tooltip("Personality traits affecting stat decay and behavior.")]
        [SerializeField] private List<string> _personalityTraits = new List<string>();

        [Header("Hidden Preferences")]
        [Tooltip("ItemID of the pet's favorite food item (hidden until discovered).")]
        [SerializeField] private string _favoriteFoodID = string.Empty;

        [Tooltip("ItemID of the pet's favorite toy item (hidden until discovered).")]
        [SerializeField] private string _favoriteToyID = string.Empty;

        #region Properties

        /// <summary> Species classification of the pet. </summary>
        public SpeciesType Species
        {
            get => _species;
            set => _species = value;
        }

        /// <summary> Rarity tier of the pet. </summary>
        public Rarity Rarity
        {
            get => _rarity;
            set => _rarity = value;
        }

        /// <summary> Primary color of the pet. </summary>
        public Color PrimaryColor
        {
            get => _primaryColor;
            set => _primaryColor = value;
        }

        /// <summary> Secondary color for markings, accents, or belly. </summary>
        public Color SecondaryColor
        {
            get => _secondaryColor;
            set => _secondaryColor = value;
        }

        /// <summary> Body shape variation. </summary>
        public BodyShape BodyShape
        {
            get => _bodyShape;
            set => _bodyShape = value;
        }

        /// <summary> Special visual traits (e.g. wings, horns, crown). </summary>
        public List<string> SpecialTraits
        {
            get => _specialTraits;
            set => _specialTraits = value ?? new List<string>();
        }

        /// <summary> Visual mutations (e.g. albino, melanistic, bioluminescent). </summary>
        public List<string> Mutations
        {
            get => _mutations;
            set => _mutations = value ?? new List<string>();
        }

        /// <summary> Personality traits affecting decay rates and behavior. </summary>
        public List<string> PersonalityTraits
        {
            get => _personalityTraits;
            set => _personalityTraits = value ?? new List<string>();
        }

        /// <summary> ItemID of the pet's favorite food item. </summary>
        public string FavoriteFoodID
        {
            get => _favoriteFoodID;
            set => _favoriteFoodID = value;
        }

        /// <summary> ItemID of the pet's favorite toy item. </summary>
        public string FavoriteToyID
        {
            get => _favoriteToyID;
            set => _favoriteToyID = value;
        }

        #endregion

        /// <summary>
        /// Default constructor initializing default lists.
        /// </summary>
        public PetDNA()
        {
            _specialTraits = new List<string>();
            _mutations = new List<string>();
            _personalityTraits = new List<string>();
        }

        /// <summary>
        /// Creates a deep copy of this PetDNA instance.
        /// </summary>
        public PetDNA Clone()
        {
            return new PetDNA
            {
                Species = this.Species,
                Rarity = this.Rarity,
                PrimaryColor = this.PrimaryColor,
                SecondaryColor = this.SecondaryColor,
                BodyShape = this.BodyShape,
                SpecialTraits = new List<string>(this.SpecialTraits),
                Mutations = new List<string>(this.Mutations),
                PersonalityTraits = new List<string>(this.PersonalityTraits),
                FavoriteFoodID = this.FavoriteFoodID,
                FavoriteToyID = this.FavoriteToyID
            };
        }
    }
}
