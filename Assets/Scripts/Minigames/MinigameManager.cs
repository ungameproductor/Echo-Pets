using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using EchoPets.Core;
using EchoPets.Events;
using EchoPets.Inventory;
using EchoPets.Pet;

namespace EchoPets.Minigames
{
    /// <summary>
    /// Play hub: lists minigames, starts sessions at difficulty 1-5, applies night lock,
    /// scores rewards, tracks high scores, and notifies economy / pet / achievements.
    /// </summary>
    public class MinigameManager : MonoBehaviour
    {
        private static MinigameManager _instance;

        public static MinigameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<MinigameManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Session")]
        [SerializeField] private bool _listenToGameplayInput = true;

        private readonly List<MinigameDefinition> _catalog = new List<MinigameDefinition>();
        private MinigameSession _activeSession;
        private ReactionTimeGame _activeReactionGame;
        private MemoryMatchGame _activeMemoryGame;
        private EndlessRunnerGame _activeRunnerGame;

        #region Events

        /// <summary> Fired when a session starts (type, difficulty). </summary>
        public static event Action<MinigameType, int> OnMinigameStarted;

        /// <summary> Fired on phase/prompt changes for HUD. </summary>
        public static event Action<MinigamePhase, string> OnMinigamePhaseChanged;

        /// <summary> Fired after each Reaction Time round. </summary>
        public static event Action<int, ReactionRoundOutcome, float, int> OnReactionRoundResolved;

        /// <summary> Fired when the Memory Match board changes. </summary>
        public static event Action<IReadOnlyList<MemoryCard>> OnMemoryBoardChanged;

        /// <summary> Fired after two Memory Match cards are revealed (a, b, isMatch, mistakes). </summary>
        public static event Action<int, int, bool, int> OnMemoryPairResolved;

        /// <summary> Fired each Endless Runner tick (playerY, grounded, speed, score). </summary>
        public static event Action<float, bool, float, int> OnRunnerTick;

        /// <summary> Fired when Endless Runner crashes. </summary>
        public static event Action OnRunnerCrashed;

        /// <summary> Fired when a session completes and rewards are applied. </summary>
        public static event Action<MinigameResult> OnMinigameCompleted;

        /// <summary> Fired when the player abandons an active session. </summary>
        public static event Action<MinigameResult> OnMinigameAbandoned;

        /// <summary> Fired when StartGame is blocked (night, already playing, unimplemented). </summary>
        public static event Action<string> OnMinigameBlocked;

        #endregion

        #region Properties

        public IReadOnlyList<MinigameDefinition> Catalog => _catalog;
        public MinigameSession ActiveSession => _activeSession;
        public bool IsPlaying => _activeSession != null && _activeSession.IsActive;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildCatalog();
        }

        private void Update()
        {
            if (_activeSession == null || !_activeSession.IsActive) return;

            _activeSession.Tick(Time.unscaledDeltaTime);

            if (_activeSession is MemoryMatchGame)
            {
                int cardIndex = ReadDigitCardIndex();
                if (cardIndex >= 0)
                {
                    _activeSession.SelectIndex(cardIndex);
                }
            }
            else if (_listenToGameplayInput && WasGameplayTapPressed())
            {
                _activeSession.SubmitTap();
            }
        }

        #endregion

        #region Hub API

        /// <summary>
        /// Looks up a hub card by minigame type.
        /// </summary>
        public MinigameDefinition GetDefinition(MinigameType type)
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].type == type) return _catalog[i];
            }
            return null;
        }

        /// <summary>
        /// True if the selected game can start now.
        /// </summary>
        public bool CanStartGame(MinigameType type, int difficulty, out string reason)
        {
            reason = string.Empty;

            if (IsPlaying)
            {
                reason = "A mini-game is already in progress.";
                return false;
            }

            MinigameDefinition def = GetDefinition(type);
            if (def == null)
            {
                reason = "Unknown mini-game.";
                return false;
            }

            if (!def.isImplemented)
            {
                reason = $"{def.displayName} is coming soon.";
                return false;
            }

            if (difficulty < def.minDifficulty || difficulty > def.maxDifficulty)
            {
                reason = $"Difficulty must be between {def.minDifficulty} and {def.maxDifficulty}.";
                return false;
            }

            if (TimeManager.Instance != null && !TimeManager.Instance.CanPerformAction("minigame", out string nightReason))
            {
                reason = nightReason;
                return false;
            }

            if (PetController.Instance != null && PetController.Instance.StateMachine != null)
            {
                if (PetController.Instance.StateMachine.IsDead)
                {
                    reason = "Your pet has passed away. Select a new egg to continue.";
                    return false;
                }

                if (PetController.Instance.StateMachine.IsSleeping)
                {
                    reason = "Your pet is asleep. Wake it up before playing.";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Starts a minigame session at the requested difficulty (1-5).
        /// </summary>
        public bool StartGame(MinigameType type, int difficulty = 1)
        {
            if (!CanStartGame(type, difficulty, out string reason))
            {
                Debug.LogWarning($"[MinigameManager] Cannot start {type}: {reason}");
                OnMinigameBlocked?.Invoke(reason);
                return false;
            }

            MinigameSession session = CreateSession(type);
            if (session == null)
            {
                OnMinigameBlocked?.Invoke("This mini-game is not available yet.");
                return false;
            }

            BindSession(session);
            session.StartSession(difficulty);
            SetPetPlaying(true);
            OnMinigameStarted?.Invoke(type, difficulty);
            Debug.Log($"[MinigameManager] Started {type} at difficulty {difficulty}.");
            return true;
        }

        /// <summary>
        /// Forwards a tap from UI buttons into the active session.
        /// </summary>
        public void SubmitTap()
        {
            if (_activeSession != null && _activeSession.IsActive)
            {
                _activeSession.SubmitTap();
            }
        }

        /// <summary>
        /// Flips a Memory Match card by board index (from UI).
        /// </summary>
        public void SelectIndex(int index)
        {
            if (_activeSession != null && _activeSession.IsActive)
            {
                _activeSession.SelectIndex(index);
            }
        }

        /// <summary>
        /// Abandons the current session without full rewards.
        /// </summary>
        public bool AbandonCurrentGame()
        {
            if (_activeSession == null || !_activeSession.IsActive)
            {
                return false;
            }

            _activeSession.Abandon();
            return true;
        }

        /// <summary>
        /// Current high score for a game at a difficulty, or 0 if none.
        /// </summary>
        public int GetHighScore(MinigameType type, int difficulty)
        {
            MinigameDefinition def = GetDefinition(type);
            string id = def != null ? def.minigameID : type.ToString();
            return GetHighScoreByID(id, difficulty);
        }

        /// <summary>
        /// Reward preview for hub cards (full payout vs reduced if under threshold).
        /// </summary>
        public MinigameRewardPreview GetRewardPreview(MinigameType type, int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            int threshold;
            switch (type)
            {
                case MinigameType.ReactionTime:
                    threshold = ReactionTimeGame.GetScoreThreshold(clamped);
                    break;
                case MinigameType.MemoryMatch:
                    threshold = MemoryMatchGame.GetScoreThreshold(clamped);
                    break;
                case MinigameType.EndlessRunner:
                    threshold = EndlessRunnerGame.GetScoreThreshold(clamped);
                    break;
                default:
                    threshold = 300 * clamped;
                    break;
            }

            int maxCoins = 12 * clamped + 8;
            int minCoins = Mathf.Max(1, Mathf.RoundToInt(maxCoins * 0.4f));
            float maxXP = 10f * clamped + 6f;
            float minXP = maxXP * 0.4f;

            return new MinigameRewardPreview
            {
                minCoins = minCoins,
                maxCoins = maxCoins,
                minXP = minXP,
                maxXP = maxXP,
                scoreThreshold = threshold,
                currentHighScore = GetHighScore(type, clamped),
                fullBoosts = BuildStatBoosts(clamped, true)
            };
        }

        #endregion

        #region Session Wiring

        private void BuildCatalog()
        {
            _catalog.Clear();
            _catalog.Add(new MinigameDefinition(
                MinigameType.ReactionTime,
                ReactionTimeGame.GameID,
                "Reaction Time",
                "Wait for the signal, then tap as fast as you can. False starts and timeouts cost points.",
                true));
            _catalog.Add(new MinigameDefinition(
                MinigameType.MemoryMatch,
                MemoryMatchGame.GameID,
                "Memory Match",
                "Flip cards and find the pairs. Fewer mistakes mean a higher score.",
                true));
            _catalog.Add(new MinigameDefinition(
                MinigameType.EndlessRunner,
                EndlessRunnerGame.GameID,
                "Endless Runner",
                "Jump obstacles as speed ramps up with difficulty.",
                true));
        }

        private static MinigameSession CreateSession(MinigameType type)
        {
            switch (type)
            {
                case MinigameType.ReactionTime:
                    return new ReactionTimeGame();
                case MinigameType.MemoryMatch:
                    return new MemoryMatchGame();
                case MinigameType.EndlessRunner:
                    return new EndlessRunnerGame();
                default:
                    return null;
            }
        }

        private void BindSession(MinigameSession session)
        {
            UnbindSession();
            _activeSession = session;
            _activeReactionGame = session as ReactionTimeGame;
            _activeMemoryGame = session as MemoryMatchGame;
            _activeRunnerGame = session as EndlessRunnerGame;
            _activeSession.OnPhaseChanged += HandlePhaseChanged;
            _activeSession.OnFinished += HandleSessionFinished;

            if (_activeReactionGame != null)
            {
                _activeReactionGame.OnRoundResolved += HandleReactionRoundResolved;
            }

            if (_activeMemoryGame != null)
            {
                _activeMemoryGame.OnBoardChanged += HandleMemoryBoardChanged;
                _activeMemoryGame.OnPairResolved += HandleMemoryPairResolved;
            }

            if (_activeRunnerGame != null)
            {
                _activeRunnerGame.OnRunnerTick += HandleRunnerTick;
                _activeRunnerGame.OnCrashed += HandleRunnerCrashed;
            }
        }

        private void UnbindSession()
        {
            if (_activeSession != null)
            {
                _activeSession.OnPhaseChanged -= HandlePhaseChanged;
                _activeSession.OnFinished -= HandleSessionFinished;
            }

            if (_activeReactionGame != null)
            {
                _activeReactionGame.OnRoundResolved -= HandleReactionRoundResolved;
            }

            if (_activeMemoryGame != null)
            {
                _activeMemoryGame.OnBoardChanged -= HandleMemoryBoardChanged;
                _activeMemoryGame.OnPairResolved -= HandleMemoryPairResolved;
            }

            if (_activeRunnerGame != null)
            {
                _activeRunnerGame.OnRunnerTick -= HandleRunnerTick;
                _activeRunnerGame.OnCrashed -= HandleRunnerCrashed;
            }

            _activeSession = null;
            _activeReactionGame = null;
            _activeMemoryGame = null;
            _activeRunnerGame = null;
        }

        private void HandlePhaseChanged(MinigamePhase phase, string message)
        {
            OnMinigamePhaseChanged?.Invoke(phase, message);
        }

        private void HandleReactionRoundResolved(int round, ReactionRoundOutcome outcome, float reaction, int roundScore)
        {
            OnReactionRoundResolved?.Invoke(round, outcome, reaction, roundScore);
        }

        private void HandleMemoryBoardChanged(IReadOnlyList<MemoryCard> cards)
        {
            OnMemoryBoardChanged?.Invoke(cards);
        }

        private void HandleMemoryPairResolved(int first, int second, bool isMatch, int mistakes)
        {
            OnMemoryPairResolved?.Invoke(first, second, isMatch, mistakes);
        }

        private void HandleRunnerTick(float playerY, bool grounded, float speed, int score)
        {
            OnRunnerTick?.Invoke(playerY, grounded, speed, score);
        }

        private void HandleRunnerCrashed()
        {
            OnRunnerCrashed?.Invoke();
        }

        private void HandleSessionFinished(MinigameResult result)
        {
            ApplySessionOutcome(result);
            UnbindSession();
            SetPetPlaying(false);

            if (result.abandoned)
            {
                OnMinigameAbandoned?.Invoke(result);
            }
            else
            {
                OnMinigameCompleted?.Invoke(result);
            }
        }

        #endregion

        #region Rewards & Persistence

        private void ApplySessionOutcome(MinigameResult result)
        {
            if (result == null) return;

            if (result.abandoned)
            {
                result.coinsEarned = 0;
                result.xpEarned = 0f;
                result.statBoosts = default;
                result.isNewRecord = false;
                result.highScore = GetHighScoreByID(result.minigameID, result.difficulty);
                result.message = "You left the game. No rewards this time.";
                PersistSave();
                return;
            }

            int previousBest = GetHighScoreByID(result.minigameID, result.difficulty);
            result.highScore = Mathf.Max(previousBest, result.score);
            result.isNewRecord = result.score > previousBest;

            if (result.isNewRecord)
            {
                SaveHighScore(result.minigameID, result.difficulty, result.score);
            }

            float payoutScale = result.passedThreshold ? 1f : 0.4f;
            if (result.isNewRecord)
            {
                payoutScale *= 1.25f;
            }

            int maxCoins = 12 * result.difficulty + 8;
            result.coinsEarned = Mathf.Max(1, Mathf.RoundToInt(maxCoins * payoutScale));
            result.xpEarned = (10f * result.difficulty + 6f) * payoutScale;
            result.statBoosts = BuildStatBoosts(result.difficulty, result.passedThreshold);

            if (EconomyManager.Instance != null && result.coinsEarned > 0)
            {
                EconomyManager.Instance.AddCoins(result.coinsEarned, $"Minigame_{result.minigameID}");
            }

            SaveData data = GetSaveData();
            if (data != null && data.petStats != null)
            {
                data.petStats.AddXP(result.xpEarned);
                data.petStats.Happiness += result.statBoosts.happinessModifier;
                data.petStats.Boredom += result.statBoosts.boredomModifier;
                data.petStats.Energy += result.statBoosts.energyModifier;
                data.petStats.ClampAll();
            }

            if (AchievementManager.Instance != null)
            {
                AchievementManager.Instance.RegisterMinigameCompleted();
                if (result.isNewRecord)
                {
                    AchievementManager.Instance.RegisterMinigameRecord();
                }
            }

            if (SeasonalEventManager.Instance != null)
            {
                SeasonalEventManager.Instance.RegisterMinigameCompleted();
            }

            if (!result.passedThreshold)
            {
                result.message = $"Finished under the threshold. Reduced rewards — {result.coinsEarned} coins.";
            }
            else if (result.isNewRecord)
            {
                result.message = $"New record {result.score}! Bonus rewards — {result.coinsEarned} coins.";
            }
            else
            {
                result.message = $"Great run! Score {result.score}. You earned {result.coinsEarned} coins.";
            }

            PersistSave();
        }

        private static StatModifiers BuildStatBoosts(int difficulty, bool fullPayout)
        {
            float scale = fullPayout ? 1f : 0.5f;
            return new StatModifiers(
                energy: (-4f - difficulty) * scale,
                happiness: (6f + difficulty * 2f) * scale,
                boredom: (-12f - difficulty * 3f) * scale
            );
        }

        private int GetHighScoreByID(string minigameID, int difficulty)
        {
            SaveData data = GetSaveData();
            if (data == null || data.minigameHighScores == null || string.IsNullOrEmpty(minigameID))
            {
                return 0;
            }

            for (int i = 0; i < data.minigameHighScores.Count; i++)
            {
                MinigameHighScoreSaveData entry = data.minigameHighScores[i];
                if (entry != null &&
                    entry.difficulty == difficulty &&
                    entry.minigameID.Equals(minigameID, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.highScore;
                }
            }

            return 0;
        }

        private void SaveHighScore(string minigameID, int difficulty, int score)
        {
            SaveData data = GetSaveData();
            if (data == null) return;

            if (data.minigameHighScores == null)
            {
                data.minigameHighScores = new List<MinigameHighScoreSaveData>();
            }

            for (int i = 0; i < data.minigameHighScores.Count; i++)
            {
                MinigameHighScoreSaveData entry = data.minigameHighScores[i];
                if (entry != null &&
                    entry.difficulty == difficulty &&
                    entry.minigameID.Equals(minigameID, StringComparison.OrdinalIgnoreCase))
                {
                    entry.highScore = Mathf.Max(entry.highScore, score);
                    return;
                }
            }

            data.minigameHighScores.Add(new MinigameHighScoreSaveData(minigameID, difficulty, score));
        }

        private static void SetPetPlaying(bool playing)
        {
            PetController pet = PetController.Instance;
            if (pet == null || pet.StateMachine == null) return;

            if (playing)
            {
                pet.StateMachine.ChangeState(PetStateType.Playing);
            }
            else if (pet.StateMachine.CurrentState == PetStateType.Playing)
            {
                pet.StateMachine.ChangeState(PetStateType.Idle);
            }
        }

        private static int ReadDigitCardIndex()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return -1;

            if (keyboard.digit1Key.wasPressedThisFrame) return 0;
            if (keyboard.digit2Key.wasPressedThisFrame) return 1;
            if (keyboard.digit3Key.wasPressedThisFrame) return 2;
            if (keyboard.digit4Key.wasPressedThisFrame) return 3;
            if (keyboard.digit5Key.wasPressedThisFrame) return 4;
            if (keyboard.digit6Key.wasPressedThisFrame) return 5;
            if (keyboard.digit7Key.wasPressedThisFrame) return 6;
            if (keyboard.digit8Key.wasPressedThisFrame) return 7;
            if (keyboard.digit9Key.wasPressedThisFrame) return 8;
            if (keyboard.digit0Key.wasPressedThisFrame) return 9;
            return -1;
        }

        private static bool WasGameplayTapPressed()
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                return true;
            }

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }

            return false;
        }

        private static void PersistSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveManager.Instance.SaveGame();
            }
        }

        private static SaveData GetSaveData()
        {
            return SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
        }

        #endregion
    }
}
