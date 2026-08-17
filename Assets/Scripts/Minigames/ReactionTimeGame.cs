using System;
using UnityEngine;

namespace EchoPets.Minigames
{
    /// <summary>
    /// Reaction Time session: countdown, random wait, tap on signal.
    /// False starts (tap too early) and timeouts (too slow) score 0 for that round.
    /// </summary>
    public class ReactionTimeGame : MinigameSession
    {
        public const string GameID = "reaction_time";
        public const int RoundCount = 5;

        /// <summary> Fired after each round resolves (roundIndex, outcome, reactionSeconds, roundScore). </summary>
        public event Action<int, ReactionRoundOutcome, float, int> OnRoundResolved;

        private float _timer;
        private float _waitDuration;
        private float _timeoutDuration;
        private float _signalTimestamp;
        private float _bestReactionSeconds = -1f;
        private bool _roundResolved;

        public ReactionTimeGame()
        {
            Type = MinigameType.ReactionTime;
            MinigameID = GameID;
            TotalRounds = RoundCount;
        }

        public override void StartSession(int difficulty)
        {
            Difficulty = Mathf.Clamp(difficulty, 1, 5);
            Score = 0;
            FalseStartCount = 0;
            TimeoutCount = 0;
            CurrentRound = 0;
            _bestReactionSeconds = -1f;
            BeginCountdown();
        }

        public override void Tick(float deltaTime)
        {
            if (!IsActive) return;

            _timer += deltaTime;

            switch (Phase)
            {
                case MinigamePhase.Countdown:
                    CountdownValue = Mathf.Ceil(_timer <= 0f ? 3f : Mathf.Max(0f, 3f - _timer));
                    if (_timer >= 3f)
                    {
                        BeginWait();
                    }
                    break;

                case MinigamePhase.Waiting:
                    if (_timer >= _waitDuration)
                    {
                        BeginSignal();
                    }
                    break;

                case MinigamePhase.Signal:
                    if (_timer >= _timeoutDuration)
                    {
                        ResolveRound(ReactionRoundOutcome.Timeout, _timeoutDuration, 0);
                    }
                    break;

                case MinigamePhase.BetweenRounds:
                    if (_timer >= 0.85f)
                    {
                        BeginCountdown();
                    }
                    break;
            }
        }

        public override void SubmitTap()
        {
            if (!IsActive || _roundResolved) return;

            if (Phase == MinigamePhase.Waiting)
            {
                ResolveRound(ReactionRoundOutcome.FalseStart, 0f, 0);
                return;
            }

            if (Phase == MinigamePhase.Signal)
            {
                float reaction = Mathf.Max(0f, Time.realtimeSinceStartup - _signalTimestamp);
                int roundScore = CalculateRoundScore(reaction);
                ResolveRound(ReactionRoundOutcome.Success, reaction, roundScore);
            }
        }

        public override void Abandon()
        {
            if (!IsActive) return;
            Finish(true);
        }

        public override MinigameResult BuildResult(bool abandoned)
        {
            return new MinigameResult
            {
                type = Type,
                minigameID = MinigameID,
                difficulty = Difficulty,
                score = Score,
                abandoned = abandoned,
                falseStartCount = FalseStartCount,
                timeoutCount = TimeoutCount,
                bestReactionSeconds = _bestReactionSeconds,
                passedThreshold = !abandoned && Score >= GetScoreThreshold(Difficulty),
                message = abandoned
                    ? "You left the game. No rewards this time."
                    : $"Reaction Time finished! Score {Score}."
            };
        }

        /// <summary>
        /// Minimum score required at this difficulty to earn full rewards.
        /// </summary>
        public static int GetScoreThreshold(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            return 350 * clamped;
        }

        /// <summary>
        /// Max wait before the GO signal. Higher difficulty = longer, more unpredictable wait.
        /// </summary>
        public static Vector2 GetWaitRange(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            float min = 0.7f + clamped * 0.12f;
            float max = 1.6f + clamped * 0.45f;
            return new Vector2(min, max);
        }

        /// <summary>
        /// Time after GO before a timeout. Higher difficulty = shorter window.
        /// </summary>
        public static float GetTimeoutSeconds(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            return Mathf.Lerp(1.15f, 0.42f, (clamped - 1) / 4f);
        }

        private void BeginCountdown()
        {
            CurrentRound++;
            _timer = 0f;
            _roundResolved = false;
            CountdownValue = 3f;
            _timeoutDuration = GetTimeoutSeconds(Difficulty);
            SetPhase(MinigamePhase.Countdown, $"Round {CurrentRound}/{TotalRounds} — Get ready!");
        }

        private void BeginWait()
        {
            Vector2 wait = GetWaitRange(Difficulty);
            _waitDuration = UnityEngine.Random.Range(wait.x, wait.y);
            _timer = 0f;
            _roundResolved = false;
            SetPhase(MinigamePhase.Waiting, "Wait for the signal...");
        }

        private void BeginSignal()
        {
            _timer = 0f;
            _signalTimestamp = Time.realtimeSinceStartup;
            SetPhase(MinigamePhase.Signal, "GO!");
        }

        private void ResolveRound(ReactionRoundOutcome outcome, float reactionSeconds, int roundScore)
        {
            if (_roundResolved) return;
            _roundResolved = true;

            if (outcome == ReactionRoundOutcome.FalseStart)
            {
                FalseStartCount++;
            }
            else if (outcome == ReactionRoundOutcome.Timeout)
            {
                TimeoutCount++;
            }
            else
            {
                Score += roundScore;
                if (_bestReactionSeconds < 0f || reactionSeconds < _bestReactionSeconds)
                {
                    _bestReactionSeconds = reactionSeconds;
                }
            }

            OnRoundResolved?.Invoke(CurrentRound, outcome, reactionSeconds, roundScore);

            string prompt = outcome switch
            {
                ReactionRoundOutcome.FalseStart => "Too soon! False start.",
                ReactionRoundOutcome.Timeout => "Too slow! Timed out.",
                _ => $"Nice! {(reactionSeconds * 1000f):0} ms (+{roundScore})"
            };

            if (CurrentRound >= TotalRounds)
            {
                SetPhase(MinigamePhase.Result, prompt);
                Finish(false);
                return;
            }

            _timer = 0f;
            SetPhase(MinigamePhase.BetweenRounds, prompt);
        }

        private int CalculateRoundScore(float reactionSeconds)
        {
            float timeout = GetTimeoutSeconds(Difficulty);
            float remaining = Mathf.Clamp01((timeout - reactionSeconds) / timeout);
            int baseScore = Mathf.RoundToInt(remaining * 1000f);
            return Mathf.Max(0, baseScore * Difficulty);
        }
    }
}
