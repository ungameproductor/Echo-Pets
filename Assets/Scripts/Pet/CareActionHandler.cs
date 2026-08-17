using System;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Inventory;

namespace EchoPets.Pet
{
    /// <summary>
    /// Manager component handling execution of player care actions (Feed, Clean, Bath, Sleep, Wake, Play, Cure).
    /// Validates conditions against time phase and pet state machine, calculates stat change previews for UI,
    /// awards coins/XP subject to daily limits, triggers favorite item discoveries, and transitions pet states.
    /// </summary>
    public class CareActionHandler : MonoBehaviour
    {
        public static CareActionHandler Instance { get; private set; }

        [Header("Reward Settings")]
        [Tooltip("Base coins awarded per successful care action.")]
        [SerializeField] private int _baseCoinReward = 5;

        [Tooltip("Base XP awarded per successful care action.")]
        [SerializeField] private float _baseXPReward = 10f;

        [Tooltip("Maximum coins that can be earned specifically from care actions per calendar day.")]
        [SerializeField] private int _dailyCareCoinCap = 500;

        #region Events

        /// <summary> Fired when a care action completes successfully. </summary>
        public static event Action<CareActionType, CareActionResult> OnCareActionExecuted;

        /// <summary> Fired when a care action fails condition checks. </summary>
        public static event Action<CareActionType, string> OnCareActionFailed;

        /// <summary> Fired when stat preview is requested for UI hover/display. </summary>
        public static event Action<CareActionType, StatModifiers> OnStatPreviewRequested;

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
        }

        #endregion

        #region Action Permission Checks

        /// <summary>
        /// Validates if a care action can be performed given current pet state and time phase.
        /// </summary>
        public bool CanPerformAction(CareActionType action, out string reason)
        {
            return CanPerformAction(action, null, out reason);
        }

        /// <summary>
        /// Validates if a care action can be performed given current pet state, time phase, and optional item requirement.
        /// </summary>
        public bool CanPerformAction(CareActionType action, ItemData item, out string reason)
        {
            reason = string.Empty;

            // 1. Get active state machine and night status
            PetController pet = PetController.Instance != null ? PetController.Instance : GetComponent<PetController>();
            PetStateMachine stateMachine = pet != null ? pet.StateMachine : null;
            bool isNight = TimeManager.Instance != null && TimeManager.Instance.IsNightTime;

            // 2. Validate against PetStateMachine if available
            if (stateMachine != null)
            {
                PetActionType petAction = action.ToPetActionType();
                if (!stateMachine.IsActionAllowed(petAction, isNight, out reason))
                {
                    return false;
                }
            }

            // 3. Item specific validations
            switch (action)
            {
                case CareActionType.Feed:
                    if (item != null && item.Type != ItemType.Consumable)
                    {
                        reason = "Item is not a food consumable!";
                        return false;
                    }
                    break;

                case CareActionType.Cure:
                    if (stateMachine != null && stateMachine.CurrentState != PetStateType.Sick && stateMachine.CurrentState != PetStateType.Danger)
                    {
                        reason = "Your pet is healthy and does not need medicine right now!";
                        return false;
                    }
                    if (item != null && item.Type != ItemType.Consumable)
                    {
                        reason = "Item is not a medicine consumable!";
                        return false;
                    }
                    break;

                case CareActionType.Sleep:
                    if (stateMachine != null && stateMachine.IsSleeping)
                    {
                        reason = "Your pet is already sleeping!";
                        return false;
                    }
                    break;

                case CareActionType.Wake:
                    if (stateMachine != null && !stateMachine.IsSleeping)
                    {
                        reason = "Your pet is already awake!";
                        return false;
                    }
                    break;

                case CareActionType.Bath:
                    if (stateMachine != null && stateMachine.CurrentState == PetStateType.Bathing)
                    {
                        reason = "Your pet is already taking a bath!";
                        return false;
                    }
                    break;
            }

            return true;
        }

        #endregion

        #region Stat Preview Logic

        /// <summary>
        /// Calculates predicted pet stats after applying the specified action and item modifier.
        /// Useful for UI hover and preview cards.
        /// </summary>
        public PetStats CalculateStatPreview(CareActionType action, ItemData item = null)
        {
            PetStats currentStats = GetActiveStats();
            PetStats previewStats = currentStats != null ? currentStats.Clone() : new PetStats();

            StatModifiers modifiers = GetActionStatModifiers(action, item);
            ApplyModifiersToStats(previewStats, modifiers);

            OnStatPreviewRequested?.Invoke(action, modifiers);
            return previewStats;
        }

        /// <summary>
        /// Returns the effective StatModifiers that would be applied by executing an action with an optional item.
        /// </summary>
        public StatModifiers GetActionStatModifiers(CareActionType action, ItemData item = null)
        {
            StatModifiers baseModifiers = GetDefaultActionModifiers(action);

            if (item != null)
            {
                StatModifiers itemMod = item.Modifiers;
                baseModifiers.hungerModifier += itemMod.hungerModifier;
                baseModifiers.energyModifier += itemMod.energyModifier;
                baseModifiers.happinessModifier += itemMod.happinessModifier;
                baseModifiers.hygieneModifier += itemMod.hygieneModifier;
                baseModifiers.boredomModifier += itemMod.boredomModifier;
                baseModifiers.healthModifier += itemMod.healthModifier;
                baseModifiers.xpModifier += itemMod.xpModifier;
                baseModifiers.bondModifier += itemMod.bondModifier;
            }

            // Check favorite item bonus preview
            PetDNA dna = GetActiveDNA();
            if (dna != null && item != null)
            {
                ItemDiscoveryResult discovery = PetDNAGenerator.TestItemDiscovery(dna, item.ItemID);
                if (discovery.isFavorite)
                {
                    baseModifiers.bondModifier += discovery.bondBonus;
                }
            }

            return baseModifiers;
        }

        /// <summary>
        /// Gets baseline default stat modifiers for standard care actions without items.
        /// </summary>
        public StatModifiers GetDefaultActionModifiers(CareActionType action)
        {
            switch (action)
            {
                case CareActionType.Feed:
                    return new StatModifiers(hunger: 35f, happiness: 10f, xp: _baseXPReward, bond: 2f);

                case CareActionType.Clean:
                    return new StatModifiers(hygiene: 35f, happiness: 5f, xp: 5f, bond: 1f);

                case CareActionType.Bath:
                    return new StatModifiers(hygiene: 85f, happiness: 15f, boredom: -15f, xp: 15f, bond: 3f);

                case CareActionType.Sleep:
                    return new StatModifiers(energy: 40f, happiness: 5f, xp: 5f, bond: 1f);

                case CareActionType.Wake:
                    return new StatModifiers(happiness: 5f, xp: 2f);

                case CareActionType.Play:
                    return new StatModifiers(hunger: -10f, energy: -15f, happiness: 25f, boredom: -40f, xp: 20f, bond: 5f);

                case CareActionType.Cure:
                    return new StatModifiers(happiness: 10f, health: 50f, xp: 15f, bond: 3f);

                default:
                    return default;
            }
        }

        #endregion

        #region Action Execution

        /// <summary>
        /// Executes a care action on the active pet. Validates conditions, applies stat modifiers,
        /// tests favorite item discoveries, awards XP and coins, and triggers state transitions.
        /// </summary>
        public CareActionResult ExecuteAction(CareActionType action, ItemData item = null)
        {
            // 1. Condition check
            if (!CanPerformAction(action, item, out string failureReason))
            {
                OnCareActionFailed?.Invoke(action, failureReason);
                Debug.LogWarning($"[CareActionHandler] Action '{action}' failed check: {failureReason}");
                return CareActionResult.Failure(failureReason);
            }

            // 2. Get active pet references
            PetController pet = PetController.Instance != null ? PetController.Instance : GetComponent<PetController>();
            PetStats stats = GetActiveStats();
            PetDNA dna = GetActiveDNA();

            if (stats == null)
            {
                string error = "No active pet stats found to perform care action!";
                OnCareActionFailed?.Invoke(action, error);
                return CareActionResult.Failure(error);
            }

            // 3. Compute final stat modifiers
            StatModifiers finalModifiers = GetActionStatModifiers(action, item);

            // 4. Test favorite item discovery if item is provided
            string discoveryMessage = string.Empty;
            if (dna != null && item != null)
            {
                ItemDiscoveryResult discovery = PetDNAGenerator.TestItemDiscovery(dna, item.ItemID);
                if (discovery.isFavorite)
                {
                    discoveryMessage = discovery.notificationMessage;
                }
            }

            // 5. Apply modifiers to pet stats
            ApplyModifiersToStats(stats, finalModifiers);

            // 6. Award Economy Coins (respecting wallet and daily limit)
            int earnedCoins = CalculateCoinReward(action, item);
            if (EconomyManager.Instance != null && earnedCoins > 0)
            {
                EconomyManager.Instance.AddCoins(earnedCoins, $"CareAction_{action}");
            }

            // 7. Transition pet state machine and trigger speech/quote
            ExecuteStateTransition(action, pet, stats);

            // 8. Construct response message
            string resultMessage = FormatSuccessMessage(action, item, discoveryMessage, earnedCoins, finalModifiers.xpModifier);

            // 9. Persist progress
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveManager.Instance.SaveGame(SaveManager.Instance.CurrentSaveData);
            }

            CareActionResult result = CareActionResult.Successful(resultMessage, earnedCoins, finalModifiers.xpModifier, finalModifiers);
            OnCareActionExecuted?.Invoke(action, result);

            Debug.Log($"[CareActionHandler] Executed action '{action}'. Result: {resultMessage}");
            return result;
        }

        #endregion

        #region Private Execution Helpers

        private void ExecuteStateTransition(CareActionType action, PetController pet, PetStats stats)
        {
            if (pet == null || pet.StateMachine == null) return;

            PetStateMachine sm = pet.StateMachine;

            switch (action)
            {
                case CareActionType.Feed:
                    sm.ChangeState(PetStateType.Eating);
                    pet.TriggerSpeechBubble("Yum! Thank you for the treat!");
                    break;

                case CareActionType.Clean:
                    pet.TriggerSpeechBubble("Squeaky clean!");
                    if (sm.CurrentState == PetStateType.Dirty && stats.Hygiene >= 30f)
                    {
                        sm.ChangeState(PetStateType.Idle);
                    }
                    break;

                case CareActionType.Bath:
                    sm.ChangeState(PetStateType.Bathing);
                    pet.TriggerSpeechBubble("Splish splash! Bath time is fun!");
                    break;

                case CareActionType.Sleep:
                    sm.ChangeState(PetStateType.Sleeping);
                    pet.TriggerSpeechBubble("Zzz... Goodnight!");
                    break;

                case CareActionType.Wake:
                    sm.ChangeState(PetStateType.Idle);
                    pet.TriggerSpeechBubble("Yawn... Good morning!");
                    break;

                case CareActionType.Play:
                    sm.ChangeState(PetStateType.Playing);
                    pet.TriggerSpeechBubble("Yay! Let's play!");
                    break;

                case CareActionType.Cure:
                    pet.TriggerSpeechBubble("I feel much better now!");
                    if (stats.Health >= 50f && (sm.CurrentState == PetStateType.Sick || sm.CurrentState == PetStateType.Danger))
                    {
                        sm.ChangeState(PetStateType.Idle);
                    }
                    break;
            }
        }

        private void ApplyModifiersToStats(PetStats stats, StatModifiers modifiers)
        {
            if (stats == null) return;

            stats.Hunger += modifiers.hungerModifier;
            stats.Energy += modifiers.energyModifier;
            stats.Happiness += modifiers.happinessModifier;
            stats.Hygiene += modifiers.hygieneModifier;

            // Boredom: negative modifier reduces boredom
            stats.Boredom += modifiers.boredomModifier;

            stats.Health += modifiers.healthModifier;
            stats.BondLevel += modifiers.bondModifier;

            if (modifiers.xpModifier > 0f)
            {
                stats.AddXP(modifiers.xpModifier);
            }

            stats.ClampAll();
        }

        private int CalculateCoinReward(CareActionType action, ItemData item)
        {
            int coins = _baseCoinReward;

            switch (action)
            {
                case CareActionType.Bath:
                    coins += 5;
                    break;
                case CareActionType.Play:
                    coins += 10;
                    break;
                case CareActionType.Cure:
                    coins += 5;
                    break;
            }

            if (item != null && item.CostCoins > 0)
            {
                coins += Mathf.Min(10, Mathf.RoundToInt(item.CostCoins * 0.1f));
            }

            return coins;
        }

        private string FormatSuccessMessage(CareActionType action, ItemData item, string discoveryMsg, int coins, float xp)
        {
            string petName = GetActiveStats()?.PetName ?? "Pet";
            string itemName = item != null ? item.ItemName : string.Empty;

            string baseActionStr = string.Empty;

            switch (action)
            {
                case CareActionType.Feed:
                    baseActionStr = !string.IsNullOrEmpty(itemName)
                        ? $"Fed {petName} with {itemName}!"
                        : $"Fed {petName}!";
                    break;

                case CareActionType.Clean:
                    baseActionStr = $"Cleaned {petName}!";
                    break;

                case CareActionType.Bath:
                    baseActionStr = $"Gave {petName} a refreshing bath!";
                    break;

                case CareActionType.Sleep:
                    baseActionStr = $"Tucked {petName} in for sleep.";
                    break;

                case CareActionType.Wake:
                    baseActionStr = $"Woke up {petName}.";
                    break;

                case CareActionType.Play:
                    baseActionStr = !string.IsNullOrEmpty(itemName)
                        ? $"Played with {petName} using {itemName}!"
                        : $"Played with {petName}!";
                    break;

                case CareActionType.Cure:
                    baseActionStr = $"Administered medicine to {petName}!";
                    break;

                default:
                    baseActionStr = $"Cared for {petName}!";
                    break;
            }

            if (!string.IsNullOrEmpty(discoveryMsg))
            {
                return $"{baseActionStr} {discoveryMsg} (+{coins} Coins, +{xp} XP)";
            }

            return $"{baseActionStr} (+{coins} Coins, +{xp} XP)";
        }

        private PetStats GetActiveStats()
        {
            if (PetController.Instance != null && PetController.Instance.Stats != null)
            {
                return PetController.Instance.Stats;
            }
            PetController localPet = GetComponent<PetController>();
            if (localPet != null && localPet.Stats != null)
            {
                return localPet.Stats;
            }
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                return SaveManager.Instance.CurrentSaveData.petStats;
            }
            return null;
        }

        private PetDNA GetActiveDNA()
        {
            if (PetController.Instance != null && PetController.Instance.DNA != null)
            {
                return PetController.Instance.DNA;
            }
            PetController localPet = GetComponent<PetController>();
            if (localPet != null && localPet.DNA != null)
            {
                return localPet.DNA;
            }
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                return SaveManager.Instance.CurrentSaveData.petDNA;
            }
            return null;
        }

        #endregion
    }
}
