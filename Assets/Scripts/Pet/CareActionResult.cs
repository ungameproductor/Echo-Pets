using System;
using EchoPets.Inventory;

namespace EchoPets.Pet
{
    /// <summary>
    /// Result structure returned when executing a care action on an Echo Pet.
    /// Tracks success, status message, rewards earned, and stat modifiers applied.
    /// </summary>
    [Serializable]
    public struct CareActionResult
    {
        /// <summary> True if care action was successfully executed. </summary>
        public bool Success;

        /// <summary> User-facing feedback message, discovery toast, or failure reason. </summary>
        public string Message;

        /// <summary> Soft currency (coins) awarded for performing this action. </summary>
        public float CoinsEarned;

        /// <summary> Experience points (XP) awarded for performing this action. </summary>
        public float XPEarned;

        /// <summary> Stat modifiers applied to the pet by this action. </summary>
        public StatModifiers AppliedModifiers;

        /// <summary>
        /// Full constructor for CareActionResult.
        /// </summary>
        public CareActionResult(bool success, string message, float coinsEarned = 0f, float xpEarned = 0f, StatModifiers appliedModifiers = default)
        {
            Success = success;
            Message = message;
            CoinsEarned = coinsEarned;
            XPEarned = xpEarned;
            AppliedModifiers = appliedModifiers;
        }

        /// <summary>
        /// Factory method creating a failed care action result.
        /// </summary>
        public static CareActionResult Failure(string reason)
        {
            return new CareActionResult(false, reason, 0f, 0f, default);
        }

        /// <summary>
        /// Factory method creating a successful care action result.
        /// </summary>
        public static CareActionResult Successful(string message, float coins = 0f, float xp = 0f, StatModifiers modifiers = default)
        {
            return new CareActionResult(true, message, coins, xp, modifiers);
        }
    }
}
