using System;

namespace EchoPets.Minigames
{
    /// <summary>
    /// Abstract play session ticked by MinigameManager. Concrete games implement start, tap, and scoring.
    /// </summary>
    public abstract class MinigameSession
    {
        public MinigameType Type { get; protected set; }
        public string MinigameID { get; protected set; }
        public int Difficulty { get; protected set; } = 1;
        public MinigamePhase Phase { get; protected set; } = MinigamePhase.Idle;
        public int CurrentRound { get; protected set; }
        public int TotalRounds { get; protected set; } = 1;
        public int Score { get; protected set; }
        public int FalseStartCount { get; protected set; }
        public int TimeoutCount { get; protected set; }
        public string StatusMessage { get; protected set; } = string.Empty;
        public float CountdownValue { get; protected set; }

        public bool IsActive =>
            Phase != MinigamePhase.Idle &&
            Phase != MinigamePhase.Result &&
            Phase != MinigamePhase.Abandoned;

        /// <summary> Fired when the session phase or UI prompt changes. </summary>
        public event Action<MinigamePhase, string> OnPhaseChanged;

        /// <summary> Fired when the session finishes (completed or abandoned). </summary>
        public event Action<MinigameResult> OnFinished;

        public abstract void StartSession(int difficulty);
        public abstract void Tick(float deltaTime);
        public abstract void SubmitTap();
        public abstract void Abandon();
        public abstract MinigameResult BuildResult(bool abandoned);

        /// <summary>
        /// Optional indexed input (card flip, lane select). Default is ignored.
        /// </summary>
        public virtual void SelectIndex(int index) { }

        protected void SetPhase(MinigamePhase phase, string message)
        {
            Phase = phase;
            StatusMessage = message ?? string.Empty;
            OnPhaseChanged?.Invoke(Phase, StatusMessage);
        }

        protected void Finish(bool abandoned)
        {
            MinigameResult result = BuildResult(abandoned);
            Phase = abandoned ? MinigamePhase.Abandoned : MinigamePhase.Result;
            StatusMessage = result.message;
            OnFinished?.Invoke(result);
        }
    }
}
