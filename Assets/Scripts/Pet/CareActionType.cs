using System;

namespace EchoPets.Pet
{
    /// <summary>
    /// Player care action types available for interacting with an Echo Pet.
    /// </summary>
    public enum CareActionType
    {
        /// <summary> Feed pet with food consumable. </summary>
        Feed,

        /// <summary> Quick clean action for hygiene. </summary>
        Clean,

        /// <summary> Full bath timed action for large hygiene restoration. </summary>
        Bath,

        /// <summary> Put pet to sleep. </summary>
        Sleep,

        /// <summary> Wake pet up from sleep. </summary>
        Wake,

        /// <summary> Play with pet or launch mini-game. </summary>
        Play,

        /// <summary> Administer medicine to cure sickness. </summary>
        Cure
    }

    /// <summary>
    /// Helper extension methods for converting between CareActionType and PetActionType.
    /// </summary>
    public static class CareActionTypeExtensions
    {
        /// <summary>
        /// Converts CareActionType to corresponding PetActionType.
        /// </summary>
        public static PetActionType ToPetActionType(this CareActionType careAction)
        {
            switch (careAction)
            {
                case CareActionType.Feed: return PetActionType.Feed;
                case CareActionType.Clean: return PetActionType.Clean;
                case CareActionType.Bath: return PetActionType.Bath;
                case CareActionType.Sleep: return PetActionType.Sleep;
                case CareActionType.Wake: return PetActionType.WakeUp;
                case CareActionType.Play: return PetActionType.Play;
                case CareActionType.Cure: return PetActionType.Cure;
                default: return PetActionType.Feed;
            }
        }
    }
}
