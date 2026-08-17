using System;
using UnityEngine;

namespace EchoPets.Pet
{
    /// <summary>
    /// Stat threshold levels for visual indicators and logic checks.
    /// </summary>
    public enum StatThreshold
    {
        Critical, // 0 - 25%
        Low,      // 25 - 50%
        Normal,   // 50 - 85%
        High      // 85 - 100%
    }

    /// <summary>
    /// Holds all real-time stats, progression, level, age, and generation for an Echo Pet.
    /// All stat values range from 0.0 to 100.0.
    /// </summary>
    [Serializable]
    public class PetStats
    {
        public const float MinStatValue = 0f;
        public const float MaxStatValue = 100f;

        [Header("Identity & Info")]
        [Tooltip("Custom display name given to the pet.")]
        [SerializeField] private string _petName = "Echo";

        [Tooltip("Age of the pet in days.")]
        [SerializeField] private int _age = 0;

        [Tooltip("Generation count incremented on each egg hatch.")]
        [SerializeField] private int _generation = 1;

        [Header("Progression")]
        [Tooltip("Current experience points.")]
        [SerializeField] private float _xp = 0f;

        [Tooltip("Current pet level.")]
        [SerializeField] private int _level = 1;

        [Tooltip("Bond level between player and pet (0-100).")]
        [SerializeField] private float _bondLevel = 10f;

        [Header("Primary Care Stats (0 - 100)")]
        [Tooltip("Hunger level (100 = full, 0 = starving).")]
        [SerializeField] private float _hunger = 100f;

        [Tooltip("Energy level (100 = fully rested, 0 = exhausted).")]
        [SerializeField] private float _energy = 100f;

        [Tooltip("Happiness level (100 = ecstatic, 0 = miserable).")]
        [SerializeField] private float _happiness = 100f;

        [Tooltip("Hygiene level (100 = squeaky clean, 0 = filthy).")]
        [SerializeField] private float _hygiene = 100f;

        [Tooltip("Boredom level (0 = entertained, 100 = extremely bored).")]
        [SerializeField] private float _boredom = 0f;

        [Tooltip("Health level (100 = healthy, 0 = sick/critical).")]
        [SerializeField] private float _health = 100f;

        #region Properties

        /// <summary> Custom display name given to the pet. </summary>
        public string PetName
        {
            get => _petName;
            set => _petName = value;
        }

        /// <summary> Age of the pet in days. </summary>
        public int Age
        {
            get => _age;
            set => _age = Mathf.Max(0, value);
        }

        /// <summary> Generation count of the pet line. </summary>
        public int Generation
        {
            get => _generation;
            set => _generation = Mathf.Max(1, value);
        }

        /// <summary> Current experience points. </summary>
        public float XP
        {
            get => _xp;
            set => _xp = Mathf.Max(0f, value);
        }

        /// <summary> Current pet level. </summary>
        public int Level
        {
            get => _level;
            set => _level = Mathf.Max(1, value);
        }

        /// <summary> Bond level between player and pet (0-100). </summary>
        public float BondLevel
        {
            get => _bondLevel;
            set => _bondLevel = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        /// <summary> Hunger level (100 = full, 0 = starving). </summary>
        public float Hunger
        {
            get => _hunger;
            set => _hunger = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        /// <summary> Energy level (100 = rested, 0 = exhausted). </summary>
        public float Energy
        {
            get => _energy;
            set => _energy = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        /// <summary> Happiness level (100 = ecstatic, 0 = miserable). </summary>
        public float Happiness
        {
            get => _happiness;
            set => _happiness = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        /// <summary> Hygiene level (100 = squeaky clean, 0 = filthy). </summary>
        public float Hygiene
        {
            get => _hygiene;
            set => _hygiene = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        /// <summary> Boredom level (0 = entertained, 100 = extremely bored). </summary>
        public float Boredom
        {
            get => _boredom;
            set => _boredom = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        /// <summary> Health level (100 = healthy, 0 = critical). </summary>
        public float Health
        {
            get => _health;
            set => _health = Mathf.Clamp(value, MinStatValue, MaxStatValue);
        }

        #endregion

        /// <summary>
        /// Default constructor.
        /// </summary>
        public PetStats()
        {
            _petName = "Echo";
            _hunger = 100f;
            _energy = 100f;
            _happiness = 100f;
            _hygiene = 100f;
            _boredom = 0f;
            _health = 100f;
            _bondLevel = 10f;
            _level = 1;
            _generation = 1;
        }

        /// <summary>
        /// Clamps all stats within valid ranges.
        /// </summary>
        public void ClampAll()
        {
            Hunger = _hunger;
            Energy = _energy;
            Happiness = _happiness;
            Hygiene = _hygiene;
            Boredom = _boredom;
            Health = _health;
            BondLevel = _bondLevel;
        }

        /// <summary>
        /// Evaluates the threshold level for a 0-100 stat value (standard direction: higher is better).
        /// </summary>
        public static StatThreshold GetThreshold(float statValue)
        {
            if (statValue <= 25f) return StatThreshold.Critical;
            if (statValue <= 50f) return StatThreshold.Low;
            if (statValue <= 85f) return StatThreshold.Normal;
            return StatThreshold.High;
        }

        /// <summary>
        /// Evaluates boredom threshold (inverted direction: lower boredom is better).
        /// </summary>
        public static StatThreshold GetBoredomThreshold(float boredomValue)
        {
            if (boredomValue >= 75f) return StatThreshold.Critical;
            if (boredomValue >= 50f) return StatThreshold.Low;
            if (boredomValue >= 15f) return StatThreshold.Normal;
            return StatThreshold.High;
        }

        /// <summary>
        /// Checks if any core needs (hunger, energy, hygiene, happiness) are in critical condition (< 20).
        /// </summary>
        public bool HasCriticalNeed()
        {
            return _hunger < 20f || _energy < 20f || _hygiene < 20f || _happiness < 20f || _boredom > 80f;
        }

        /// <summary>
        /// Adds XP and handles leveling up. Returns true if pet leveled up.
        /// </summary>
        public bool AddXP(float amount)
        {
            if (amount <= 0f) return false;
            _xp += amount;

            float xpNeeded = GetRequiredXPForLevel(_level);
            bool leveledUp = false;

            while (_xp >= xpNeeded)
            {
                _xp -= xpNeeded;
                _level++;
                leveledUp = true;
                xpNeeded = GetRequiredXPForLevel(_level);
            }

            return leveledUp;
        }

        /// <summary>
        /// Calculates XP required to advance to the next level.
        /// </summary>
        public static float GetRequiredXPForLevel(int currentLevel)
        {
            return 100f * Mathf.Pow(currentLevel, 1.25f);
        }

        /// <summary>
        /// Creates a clone of this stats instance.
        /// </summary>
        public PetStats Clone()
        {
            return new PetStats
            {
                PetName = this.PetName,
                Age = this.Age,
                Generation = this.Generation,
                XP = this.XP,
                Level = this.Level,
                BondLevel = this.BondLevel,
                Hunger = this.Hunger,
                Energy = this.Energy,
                Happiness = this.Happiness,
                Hygiene = this.Hygiene,
                Boredom = this.Boredom,
                Health = this.Health
            };
        }
    }
}
