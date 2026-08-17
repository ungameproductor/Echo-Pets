using System;

namespace EchoPets.Pet
{
    /// <summary>
    /// Defines elemental egg themes available in Echo Pets.
    /// Influences species probabilities, rarity tables, color palettes, and visual mutations.
    /// </summary>
    public enum EggTheme
    {
        /// <summary> Fire element egg - warm pastel palettes, fire species bias. </summary>
        Fire,

        /// <summary> Plant element egg - natural flora hues, affectionate species bias. </summary>
        Plant,

        /// <summary> Water element egg - oceanic pastel blues, aquatic/nocturnal species bias. </summary>
        Water,

        /// <summary> Thunder element egg - energetic violet and electric hues, higher rare species chance. </summary>
        Thunder,

        /// <summary> Aurora element egg - rare mystical theme with boosted epic/legendary rarity rates. </summary>
        Aurora
    }
}
