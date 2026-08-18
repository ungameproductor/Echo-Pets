using UnityEngine;
using EchoPets.Pet;

namespace EchoPets.Core
{
    /// <summary>
    /// Offline stat decay used on load. Rates are mild; elapsed time is capped before this runs.
    /// </summary>
    public static class OfflineProgression
    {
        public const float HungerDecayPerHour = 5.0f;
        public const float EnergyDecayPerHour = 3.0f;
        public const float HygieneDecayPerHour = 4.0f;
        public const float BoredomIncreasePerHour = 6.0f;
        public const float DefaultMaxHours = 8.0f;

        public static void Apply(PetStats stats, float offlineSeconds)
        {
            if (stats == null || offlineSeconds <= 0f) return;

            float hours = offlineSeconds / 3600f;
            stats.Hunger -= hours * HungerDecayPerHour;
            stats.Energy -= hours * EnergyDecayPerHour;
            stats.Hygiene -= hours * HygieneDecayPerHour;
            stats.Boredom += hours * BoredomIncreasePerHour;
            stats.ClampAll();
        }

        public static float ExpectedHunger(float start, float hours)
        {
            return Mathf.Clamp(start - hours * HungerDecayPerHour, PetStats.MinStatValue, PetStats.MaxStatValue);
        }

        public static float ExpectedEnergy(float start, float hours)
        {
            return Mathf.Clamp(start - hours * EnergyDecayPerHour, PetStats.MinStatValue, PetStats.MaxStatValue);
        }

        public static float ExpectedHygiene(float start, float hours)
        {
            return Mathf.Clamp(start - hours * HygieneDecayPerHour, PetStats.MinStatValue, PetStats.MaxStatValue);
        }

        public static float ExpectedBoredom(float start, float hours)
        {
            return Mathf.Clamp(start + hours * BoredomIncreasePerHour, PetStats.MinStatValue, PetStats.MaxStatValue);
        }
    }
}
