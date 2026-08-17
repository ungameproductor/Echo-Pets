using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;

namespace EchoPets.Pet
{
    /// <summary>
    /// Core MonoBehaviour attached to pet GameObject in room.
    /// Manages real-time stat decay ticks according to personality traits and species modifiers,
    /// health penalty when stats are critical, death condition when health remains at 0,
    /// speech bubble quotes per mood/state, and offline simulation logic.
    /// </summary>
    public class PetController : MonoBehaviour
    {
        public static PetController Instance { get; private set; }

        [Header("Data References")]
        [Tooltip("Local or runtime pet stats fallback container.")]
        [SerializeField] private PetStats _stats = new PetStats();

        [Tooltip("Local or runtime pet DNA fallback blueprint.")]
        [SerializeField] private PetDNA _dna = new PetDNA();

        [Header("Components & Visuals")]
        [Tooltip("Optional animator component on pet visual GameObject.")]
        [SerializeField] private Animator _animator;

        [Header("Decay Rates (Units per Hour)")]
        [SerializeField] private float _baseHungerDecayPerHour = 8.0f;
        [SerializeField] private float _baseEnergyDecayPerHour = 6.0f;
        [SerializeField] private float _baseEnergySleepRecoveryPerHour = 35.0f;
        [SerializeField] private float _baseHygieneDecayPerHour = 5.0f;
        [SerializeField] private float _baseBoredomIncreasePerHour = 10.0f;
        [SerializeField] private float _baseHappinessDecayPerHour = 4.0f;

        [Header("Health & Danger Settings")]
        [Tooltip("Health points lost per second when any primary need is at 0 or boredom at 100.")]
        [SerializeField] private float _healthPenaltyRatePerSecond = 0.25f;

        [Tooltip("Duration in seconds that pet can remain in critical condition before dying.")]
        [SerializeField] private float _dangerDurationBeforeDeath = 120.0f;

        #region Events

        /// <summary> Fired when pet triggers a speech bubble quote (message). </summary>
        public event Action<string> OnSpeechBubbleTriggered;

        /// <summary> Fired when speech bubble active duration expires. </summary>
        public event Action OnSpeechBubbleHidden;

        /// <summary> Fired when pet state changes (oldState, newState). </summary>
        public event Action<PetStateType, PetStateType> OnPetStateChanged;

        /// <summary> Fired when pet dies. </summary>
        public event Action OnPetDied;

        /// <summary> Global death signal for UI overlays. </summary>
        public static event Action OnAnyPetDied;

        #endregion

        #region Properties & State Machine

        /// <summary> Active state machine controlling pet states. </summary>
        public PetStateMachine StateMachine { get; private set; }

        /// <summary> Active PetStats reference (from SaveManager if loaded, else local). </summary>
        public PetStats Stats
        {
            get
            {
                if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
                {
                    return SaveManager.Instance.CurrentSaveData.petStats;
                }
                return _stats;
            }
        }

        /// <summary> Active PetDNA reference (from SaveManager if loaded, else local). </summary>
        public PetDNA DNA
        {
            get
            {
                if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
                {
                    return SaveManager.Instance.CurrentSaveData.petDNA;
                }
                return _dna;
            }
        }

        /// <summary> Time in seconds pet has spent at 0 health. </summary>
        private float _timeInDanger = 0f;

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

            if (_stats == null) _stats = new PetStats();
            if (_dna == null) _dna = new PetDNA();

            StateMachine = new PetStateMachine(PetStateType.Idle);
            StateMachine.OnStateChanged += HandleStateChanged;
        }

        private void Start()
        {
            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }

            UpdateAnimatorState();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            {
                return;
            }

            if (StateMachine.IsDead)
            {
                return;
            }

            ProcessRealTimeDecay(Time.deltaTime);
            EvaluateStateAndHealth(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (StateMachine != null)
            {
                StateMachine.OnStateChanged -= HandleStateChanged;
            }
        }

        private void OnMouseDown()
        {
            // Interactive click response
            if (!StateMachine.IsDead)
            {
                SpeakRandomQuote();
            }
        }

        #endregion

        #region Real-time Stat Decay & Modifiers

        private void ProcessRealTimeDecay(float deltaTime)
        {
            PetStats stats = Stats;
            PetDNA dna = DNA;
            if (stats == null || dna == null) return;

            // Calculate species & personality multipliers
            GetSpeciesDecayModifiers(dna.Species, out float hgMult, out float enMult, out float hyMult, out float bdMult, out float hpMult);
            GetPersonalityDecayModifiers(dna.PersonalityTraits, out float pHgMult, out float pEnMult, out float pHyMult, out float pBdMult, out float pHpMult, out float _);

            float totalHungerMult = hgMult * pHgMult;
            float totalEnergyMult = enMult * pEnMult;
            float totalHygieneMult = hyMult * pHyMult;
            float totalBoredomMult = bdMult * pBdMult;
            float totalHappinessMult = hpMult * pHpMult;

            // Night time energy modification
            bool isNight = TimeManager.Instance != null && TimeManager.Instance.IsNightTime;
            if (isNight && dna.Species == SpeciesType.Murkwing)
            {
                totalEnergyMult *= 0.7f;
            }

            float hoursDelta = deltaTime / 3600f;

            if (StateMachine.IsSleeping)
            {
                // Energy recovers when sleeping
                stats.Energy += _baseEnergySleepRecoveryPerHour * hoursDelta;

                // Wake up when fully rested
                if (stats.Energy >= 100f)
                {
                    StateMachine.ChangeState(PetStateType.Idle);
                    TriggerSpeechBubble("Yawn... I feel fully rested!");
                }
            }
            else
            {
                // Active stats decay
                stats.Hunger -= _baseHungerDecayPerHour * totalHungerMult * hoursDelta;
                stats.Energy -= _baseEnergyDecayPerHour * totalEnergyMult * hoursDelta;
                stats.Hygiene -= _baseHygieneDecayPerHour * totalHygieneMult * hoursDelta;
                stats.Boredom += _baseBoredomIncreasePerHour * totalBoredomMult * hoursDelta;
                stats.Happiness -= _baseHappinessDecayPerHour * totalHappinessMult * hoursDelta;
            }

            stats.ClampAll();
        }

        private void EvaluateStateAndHealth(float deltaTime)
        {
            PetStats stats = Stats;
            PetDNA dna = DNA;
            if (stats == null) return;

            GetPersonalityDecayModifiers(dna.PersonalityTraits, out _, out _, out _, out _, out _, out float healthPenaltyMult);

            // Check critical need penalties
            bool hasZeroNeed = stats.Hunger <= 0f || stats.Energy <= 0f || stats.Hygiene <= 0f || stats.Boredom >= 100f || stats.Happiness <= 0f;

            if (hasZeroNeed)
            {
                stats.Health -= _healthPenaltyRatePerSecond * healthPenaltyMult * deltaTime;
                stats.ClampAll();
            }

            // Health death conditions
            if (stats.Health <= 0f)
            {
                _timeInDanger += deltaTime;

                if (StateMachine.CurrentState != PetStateType.Danger)
                {
                    StateMachine.ChangeState(PetStateType.Danger);
                    TriggerSpeechBubble("Please help me... I'm feeling so weak!");
                }

                if (_timeInDanger >= _dangerDurationBeforeDeath)
                {
                    StateMachine.ChangeState(PetStateType.Dead);
                    OnPetDied?.Invoke();
                    OnAnyPetDied?.Invoke();
                    TriggerSpeechBubble("Goodbye my friend...");
                }
                return;
            }
            else
            {
                _timeInDanger = 0f;
            }

            // Automatic state checks when Idle
            if (StateMachine.CurrentState == PetStateType.Idle)
            {
                if (stats.Health < 25f)
                {
                    StateMachine.ChangeState(PetStateType.Danger);
                }
                else if (stats.Hygiene < 20f)
                {
                    StateMachine.ChangeState(PetStateType.Dirty);
                }
                else if (stats.Health < 50f && stats.HasCriticalNeed())
                {
                    StateMachine.ChangeState(PetStateType.Sick);
                }
            }
            // Recovery checks to transition back to Idle
            else if (StateMachine.CurrentState == PetStateType.Dirty && stats.Hygiene >= 30f)
            {
                StateMachine.ChangeState(PetStateType.Idle);
            }
            else if (StateMachine.CurrentState == PetStateType.Sick && stats.Health >= 50f)
            {
                StateMachine.ChangeState(PetStateType.Idle);
            }
            else if (StateMachine.CurrentState == PetStateType.Danger && stats.Health >= 30f)
            {
                StateMachine.ChangeState(PetStateType.Idle);
            }
        }

        #endregion

        #region Offline Decay Simulation

        /// <summary>
        /// Simulates offline stat decay across elapsedSeconds.
        /// Applies species and personality decay modifiers and updates pet state accordingly.
        /// </summary>
        public void SimulateOfflineDecay(float elapsedSeconds)
        {
            PetStats stats = Stats;
            PetDNA dna = DNA;
            if (stats == null || dna == null || elapsedSeconds <= 0f) return;

            float hoursDelta = elapsedSeconds / 3600f;

            GetSpeciesDecayModifiers(dna.Species, out float hgMult, out float enMult, out float hyMult, out float bdMult, out float hpMult);
            GetPersonalityDecayModifiers(dna.PersonalityTraits, out float pHgMult, out float pEnMult, out float pHyMult, out float pBdMult, out float pHpMult, out float healthPenaltyMult);

            float totalHungerMult = hgMult * pHgMult;
            float totalEnergyMult = enMult * pEnMult;
            float totalHygieneMult = hyMult * pHyMult;
            float totalBoredomMult = bdMult * pBdMult;
            float totalHappinessMult = hpMult * pHpMult;

            if (StateMachine.IsSleeping)
            {
                stats.Energy += _baseEnergySleepRecoveryPerHour * hoursDelta;
                if (stats.Energy >= 100f)
                {
                    StateMachine.ChangeState(PetStateType.Idle, force: true);
                }
            }
            else
            {
                stats.Hunger -= _baseHungerDecayPerHour * totalHungerMult * hoursDelta;
                stats.Energy -= _baseEnergyDecayPerHour * totalEnergyMult * hoursDelta;
                stats.Hygiene -= _baseHygieneDecayPerHour * totalHygieneMult * hoursDelta;
                stats.Boredom += _baseBoredomIncreasePerHour * totalBoredomMult * hoursDelta;
                stats.Happiness -= _baseHappinessDecayPerHour * totalHappinessMult * hoursDelta;
            }

            // Health penalty calculation if stats hit zero during offline time
            if (stats.Hunger <= 0f || stats.Energy <= 0f || stats.Hygiene <= 0f || stats.Boredom >= 100f || stats.Happiness <= 0f)
            {
                float penaltyLoss = _healthPenaltyRatePerSecond * healthPenaltyMult * (elapsedSeconds * 0.25f);
                stats.Health -= penaltyLoss;
            }

            stats.ClampAll();

            // Evaluate offline state result
            if (stats.Health <= 0f)
            {
                StateMachine.ChangeState(PetStateType.Danger, force: true);
            }
            else if (stats.Hygiene < 20f)
            {
                StateMachine.ChangeState(PetStateType.Dirty, force: true);
            }
            else if (stats.Health < 50f && stats.HasCriticalNeed())
            {
                StateMachine.ChangeState(PetStateType.Sick, force: true);
            }

            Debug.Log($"[PetController] Offline simulation complete ({hoursDelta:F2} hrs). Pet state: {StateMachine.CurrentState}, Health: {stats.Health:F1}");
        }

        #endregion

        #region Species & Personality Modifier Helpers

        /// <summary>
        /// Gets stat decay rate multipliers for a specific pet species.
        /// </summary>
        public static void GetSpeciesDecayModifiers(SpeciesType species, out float hungerMult, out float energyMult, out float hygieneMult, out float boredomMult, out float happinessMult)
        {
            hungerMult = 1.0f;
            energyMult = 1.0f;
            hygieneMult = 1.0f;
            boredomMult = 1.0f;
            happinessMult = 1.0f;

            switch (species)
            {
                case SpeciesType.Fluffling:
                    boredomMult = 0.8f;
                    happinessMult = 0.8f;
                    energyMult = 1.1f;
                    break;

                case SpeciesType.Sparkite:
                    energyMult = 1.25f;
                    boredomMult = 1.3f;
                    happinessMult = 0.85f;
                    break;

                case SpeciesType.Murkwing:
                    hygieneMult = 0.9f;
                    energyMult = 0.9f;
                    break;

                case SpeciesType.EchoPet:
                default:
                    break;
            }
        }

        /// <summary>
        /// Calculates combined personality trait decay multipliers from DNA traits list.
        /// </summary>
        public static void GetPersonalityDecayModifiers(List<string> traits, out float hungerMult, out float energyMult, out float hygieneMult, out float boredomMult, out float happinessMult, out float healthPenaltyMult)
        {
            hungerMult = 1.0f;
            energyMult = 1.0f;
            hygieneMult = 1.0f;
            boredomMult = 1.0f;
            happinessMult = 1.0f;
            healthPenaltyMult = 1.0f;

            if (traits == null) return;

            foreach (string trait in traits)
            {
                string t = trait.Trim().ToLowerInvariant();

                if (t == "lazy" || t == "pigro" || t == "sleepy" || t == "assonnato")
                {
                    energyMult *= 1.2f;
                    boredomMult *= 0.8f;
                }
                else if (t == "energetic" || t == "energico" || t == "playful" || t == "giocoso")
                {
                    energyMult *= 1.15f;
                    boredomMult *= 0.7f;
                    hungerMult *= 1.15f;
                }
                else if (t == "gluttonous" || t == "goloso")
                {
                    hungerMult *= 1.3f;
                }
                else if (t == "picky" || t == "schizzinoso")
                {
                    happinessMult *= 1.15f;
                }
                else if (t == "resilient" || t == "resiliente" || t == "robust" || t == "robusto")
                {
                    healthPenaltyMult *= 0.6f;
                    hungerMult *= 0.9f;
                    energyMult *= 0.9f;
                }
                else if (t == "melancholic" || t == "malinconico")
                {
                    happinessMult *= 1.25f;
                }
            }
        }

        #endregion

        #region New Life

        /// <summary>
        /// Clears danger timers and forces Idle after hatching a successor or new game.
        /// </summary>
        public void BeginNewLife()
        {
            _timeInDanger = 0f;
            if (StateMachine != null)
            {
                StateMachine.ChangeState(PetStateType.Idle, force: true);
            }
        }

        #endregion

        #region Speech Bubble & Dialogue System

        /// <summary>
        /// Triggers a speech bubble display event with custom text.
        /// </summary>
        public void TriggerSpeechBubble(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            OnSpeechBubbleTriggered?.Invoke(message);
            Debug.Log($"[PetController] Speech Bubble: \"{message}\"");
        }

        /// <summary>
        /// Selects and triggers a contextual quote based on pet's current state and mood.
        /// </summary>
        public void SpeakRandomQuote()
        {
            string quote = GetSpeechQuoteForState(StateMachine.CurrentState);
            TriggerSpeechBubble(quote);
        }

        /// <summary>
        /// Generates a random contextual quote string based on state and stat levels.
        /// </summary>
        public string GetSpeechQuoteForState(PetStateType state)
        {
            PetStats stats = Stats;
            string petName = stats != null ? stats.PetName : "Echo";

            switch (state)
            {
                case PetStateType.Sleeping:
                    return GetRandomString(new[] { "Zzz...", "Snore... Zzz...", "Sweet dreams...", "*Mumbles in sleep*" });

                case PetStateType.Eating:
                    return GetRandomString(new[] { "Nom nom!", "Yummy!", "So delicious!", "Crunch crunch!" });

                case PetStateType.Playing:
                    return GetRandomString(new[] { "Wheee!", "This is so much fun!", "Catch me if you can!", "Yay!" });

                case PetStateType.Bathing:
                    return GetRandomString(new[] { "Splish splash!", "Squeaky clean!", "Warm bubble bath~", "Rub a dub dub!" });

                case PetStateType.Sick:
                    return GetRandomString(new[] { "Achoo...", "I don't feel so good...", "Need medicine...", "Cough cough..." });

                case PetStateType.Dirty:
                    return GetRandomString(new[] { "Eww, I need a bath!", "I feel stinky...", "So messy!", "Bath time please?" });

                case PetStateType.Danger:
                    return GetRandomString(new[] { "Please help me!", "I'm feeling so weak...", "Care for me...", "Emergency!" });

                case PetStateType.Dead:
                    return "...";

                case PetStateType.Idle:
                default:
                    if (stats != null)
                    {
                        if (stats.Hunger < 30f)
                        {
                            return GetRandomString(new[] { "My tummy is rumbling!", "I'm hungry!", "Is it lunchtime yet?" });
                        }
                        if (stats.Energy < 30f)
                        {
                            return GetRandomString(new[] { "Yawn... so sleepy.", "I need a nap.", "Getting tired..." });
                        }
                        if (stats.Boredom > 70f)
                        {
                            return GetRandomString(new[] { "So bored...", "Let me play!", "Can we do something fun?" });
                        }
                        if (stats.Happiness > 80f)
                        {
                            return GetRandomString(new[] { $"I love hanging out with you!", $"{petName} is super happy today!", "La la la~♪", "Best day ever!" });
                        }
                    }
                    return GetRandomString(new[] { $"Hi! I'm {petName}!", "Boop!", "What are we doing today?", "Happy to see you!" });
            }
        }

        private static string GetRandomString(string[] choices)
        {
            if (choices == null || choices.Length == 0) return string.Empty;
            return choices[UnityEngine.Random.Range(0, choices.Length)];
        }

        #endregion

        #region Private Handlers

        private void HandleStateChanged(PetStateType oldState, PetStateType newState)
        {
            UpdateAnimatorState();
            OnPetStateChanged?.Invoke(oldState, newState);
        }

        private void UpdateAnimatorState()
        {
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                string stateName = StateMachine.GetCurrentAnimatorStateName();
                _animator.Play(stateName);
            }
        }

        #endregion
    }
}
