using System;
using UnityEngine;

namespace EchoPets.Pet
{
    /// <summary>
    /// Manages state transitions, allowed care action checks per state,
    /// state enter/exit logic, and visual/animation callbacks for an Echo Pet.
    /// </summary>
    [Serializable]
    public class PetStateMachine
    {
        [Header("State Tracking")]
        [SerializeField] private PetStateType _currentState = PetStateType.Idle;
        [SerializeField] private PetStateType _previousState = PetStateType.Idle;

        #region Events

        /// <summary> Fired whenever state transitions (previousState, newState). </summary>
        public event Action<PetStateType, PetStateType> OnStateChanged;

        /// <summary> Fired when entering a state (newState). </summary>
        public event Action<PetStateType> OnStateEntered;

        /// <summary> Fired when exiting a state (exitedState). </summary>
        public event Action<PetStateType> OnStateExited;

        #endregion

        #region Properties

        /// <summary> Current active behavioral state of the pet. </summary>
        public PetStateType CurrentState
        {
            get => _currentState;
            private set => _currentState = value;
        }

        /// <summary> Previous state prior to current transition. </summary>
        public PetStateType PreviousState
        {
            get => _previousState;
            private set => _previousState = value;
        }

        /// <summary> Returns true if pet is currently dead. </summary>
        public bool IsDead => _currentState == PetStateType.Dead;

        /// <summary> Returns true if pet is currently sleeping. </summary>
        public bool IsSleeping => _currentState == PetStateType.Sleeping;

        #endregion

        #region Constructors

        /// <summary>
        /// Default constructor. Initializes to Idle state.
        /// </summary>
        public PetStateMachine()
        {
            _currentState = PetStateType.Idle;
            _previousState = PetStateType.Idle;
        }

        /// <summary>
        /// Constructor initializing starting state.
        /// </summary>
        public PetStateMachine(PetStateType initialState)
        {
            _currentState = initialState;
            _previousState = initialState;
        }

        #endregion

        #region State Transitions

        /// <summary>
        /// Attempts to transition the pet state to a new state.
        /// Returns true if transition succeeded.
        /// </summary>
        public bool ChangeState(PetStateType newState, bool force = false)
        {
            if (_currentState == newState && !force) return false;

            if (!force && !CanTransitionTo(newState))
            {
                Debug.LogWarning($"[PetStateMachine] Transition from {_currentState} to {newState} rejected.");
                return false;
            }

            PetStateType oldState = _currentState;
            OnStateExited?.Invoke(oldState);

            _previousState = oldState;
            _currentState = newState;

            OnStateEntered?.Invoke(newState);
            OnStateChanged?.Invoke(oldState, newState);

            Debug.Log($"[PetStateMachine] Pet state changed: {oldState} -> {newState}");
            return true;
        }

        /// <summary>
        /// Evaluates if transitioning from CurrentState to newState is allowed by rules.
        /// </summary>
        public bool CanTransitionTo(PetStateType newState)
        {
            // Once dead, cannot transition to any other state except by force/respawn
            if (_currentState == PetStateType.Dead)
            {
                return false;
            }

            // Cannot transition directly into timed action states if in Danger or Dead
            if (_currentState == PetStateType.Danger && (newState == PetStateType.Playing || newState == PetStateType.Eating))
            {
                return false;
            }

            return true;
        }

        #endregion

        #region Action Permission Checks

        /// <summary>
        /// Validates if a specific player care action is permitted in the current state and time.
        /// </summary>
        public bool IsActionAllowed(PetActionType action, bool isNightTime, out string reason)
        {
            reason = string.Empty;

            // Dead state blocks all actions
            if (_currentState == PetStateType.Dead)
            {
                reason = "Your pet has passed away. Select a new egg to continue.";
                return false;
            }

            // Sleeping state restricts most actions except WakeUp
            if (_currentState == PetStateType.Sleeping)
            {
                if (action == PetActionType.WakeUp || action == PetActionType.Sleep)
                {
                    return true;
                }
                reason = "Your pet is currently asleep! Wake it up first.";
                return false;
            }

            // Night time restrictions
            if (isNightTime && action == PetActionType.Play)
            {
                reason = "It's night time! Your pet is too sleepy to play.";
                return false;
            }

            // Specific state restrictions
            switch (_currentState)
            {
                case PetStateType.Sick:
                    if (action == PetActionType.Play)
                    {
                        reason = "Your pet is sick and needs medicine before playing!";
                        return false;
                    }
                    break;

                case PetStateType.Dirty:
                    if (action == PetActionType.Play)
                    {
                        reason = "Your pet is too dirty to play! Clean or give it a bath first.";
                        return false;
                    }
                    break;

                case PetStateType.Danger:
                    if (action == PetActionType.Play)
                    {
                        reason = "Your pet is in critical health! Treat its needs urgently.";
                        return false;
                    }
                    break;

                case PetStateType.Eating:
                case PetStateType.Bathing:
                case PetStateType.Playing:
                    if (action == PetActionType.Play || action == PetActionType.Feed || action == PetActionType.Bath)
                    {
                        reason = "Your pet is currently busy with another action!";
                        return false;
                    }
                    break;
            }

            return true;
        }

        /// <summary>
        /// Overload for checking action permission without passing night status (assumes day time).
        /// </summary>
        public bool IsActionAllowed(PetActionType action, out string reason)
        {
            return IsActionAllowed(action, false, out reason);
        }

        #endregion

        #region Animation & Visual Helpers

        /// <summary>
        /// Returns the standard Animator state/trigger string corresponding to a PetStateType.
        /// </summary>
        public static string GetAnimatorStateName(PetStateType state)
        {
            switch (state)
            {
                case PetStateType.Idle: return "Idle";
                case PetStateType.Eating: return "Eat";
                case PetStateType.Playing: return "Play";
                case PetStateType.Bathing: return "Bath";
                case PetStateType.Sleeping: return "Sleep";
                case PetStateType.Sick: return "Sick";
                case PetStateType.Dirty: return "Dirty";
                case PetStateType.Danger: return "Danger";
                case PetStateType.Dead: return "Dead";
                default: return "Idle";
            }
        }

        /// <summary>
        /// Returns the Animator state name for the current active state.
        /// </summary>
        public string GetCurrentAnimatorStateName()
        {
            return GetAnimatorStateName(_currentState);
        }

        #endregion
    }
}
