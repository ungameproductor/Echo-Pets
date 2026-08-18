using UnityEngine;
using EchoPets.Inventory;

namespace EchoPets.Minigames
{
    /// <summary>
    /// Shared coin / XP / stat boost math for hub previews and session results.
    /// </summary>
    public static class MinigamePayout
    {
        public static int MaxCoins(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            return 12 * clamped + 8;
        }

        public static float MaxXp(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            return 10f * clamped + 6f;
        }

        public static StatModifiers StatBoosts(int difficulty, bool fullPayout)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            float scale = fullPayout ? 1f : 0.5f;
            return new StatModifiers(
                energy: (-4f - clamped) * scale,
                happiness: (6f + clamped * 2f) * scale,
                boredom: (-12f - clamped * 3f) * scale
            );
        }

        public static void ApplyToResult(MinigameResult result, int previousBest)
        {
            if (result == null) return;

            if (result.abandoned)
            {
                result.coinsEarned = 0;
                result.xpEarned = 0f;
                result.statBoosts = default;
                result.isNewRecord = false;
                result.highScore = previousBest;
                result.message = "You left the game. No rewards this time.";
                return;
            }

            result.highScore = Mathf.Max(previousBest, result.score);
            result.isNewRecord = result.score > previousBest;

            float payoutScale = result.passedThreshold ? 1f : 0.4f;
            if (result.isNewRecord)
            {
                payoutScale *= 1.25f;
            }

            int maxCoins = MaxCoins(result.difficulty);
            result.coinsEarned = Mathf.Max(1, Mathf.RoundToInt(maxCoins * payoutScale));
            result.xpEarned = MaxXp(result.difficulty) * payoutScale;
            result.statBoosts = StatBoosts(result.difficulty, result.passedThreshold);
        }
    }
}
