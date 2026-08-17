using System;

namespace EchoPets.Minigames
{
    /// <summary>
    /// Mini-games available from the Play hub.
    /// </summary>
    public enum MinigameType
    {
        ReactionTime,
        MemoryMatch,
        EndlessRunner
    }

    /// <summary>
    /// High-level session phase used by hub UI and game sessions.
    /// </summary>
    public enum MinigamePhase
    {
        Idle,
        Countdown,
        Waiting,
        Playing,
        Signal,
        BetweenRounds,
        Result,
        Abandoned
    }

    /// <summary>
    /// Outcome of a single Reaction Time round.
    /// </summary>
    public enum ReactionRoundOutcome
    {
        Success,
        FalseStart,
        Timeout
    }

    /// <summary>
    /// Catalog entry shown as a Play hub card.
    /// </summary>
    [Serializable]
    public class MinigameDefinition
    {
        public MinigameType type;
        public string minigameID;
        public string displayName;
        public string description;
        public bool isImplemented;
        public int minDifficulty = 1;
        public int maxDifficulty = 5;

        public MinigameDefinition() { }

        public MinigameDefinition(MinigameType type, string id, string name, string desc, bool implemented)
        {
            this.type = type;
            minigameID = id;
            displayName = name;
            description = desc;
            isImplemented = implemented;
        }
    }
}
