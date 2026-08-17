using System;
using EchoPets.Inventory;

namespace EchoPets.Minigames
{
    /// <summary>
    /// Payload returned when a minigame session ends (complete, fail threshold, or abandon).
    /// </summary>
    [Serializable]
    public class MinigameResult
    {
        public MinigameType type;
        public string minigameID;
        public int difficulty;
        public int score;
        public int highScore;
        public bool isNewRecord;
        public bool passedThreshold;
        public bool abandoned;
        public int coinsEarned;
        public float xpEarned;
        public StatModifiers statBoosts;
        public int falseStartCount;
        public int timeoutCount;
        public float bestReactionSeconds;
        public string message;

        public MinigameResult() { }
    }

    /// <summary>
    /// Preview of coins/XP/stat boosts for a given game and difficulty (before playing).
    /// </summary>
    [Serializable]
    public class MinigameRewardPreview
    {
        public int minCoins;
        public int maxCoins;
        public float minXP;
        public float maxXP;
        public StatModifiers fullBoosts;
        public int scoreThreshold;
        public int currentHighScore;
    }
}
