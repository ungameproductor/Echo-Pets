using System;

namespace EchoPets.Pet
{
    /// <summary>
    /// Core behavioral and physical states for an Echo Pet.
    /// </summary>
    public enum PetStateType
    {
        /// <summary> Default calm/normal state when pet is content and resting. </summary>
        Idle,

        /// <summary> Active state while eating food or treats. </summary>
        Eating,

        /// <summary> Active state while playing with toys or in mini-games. </summary>
        Playing,

        /// <summary> Active state while taking a bath or getting cleaned. </summary>
        Bathing,

        /// <summary> Rest state while sleeping to recover energy. </summary>
        Sleeping,

        /// <summary> Unwell state due to critical health or uncared needs. </summary>
        Sick,

        /// <summary> Dirty state triggered by low hygiene level (< 20%). </summary>
        Dirty,

        /// <summary> Critical health state (< 15%) requiring urgent player intervention. </summary>
        Danger,

        /// <summary> Life cycle end state when health remains at 0 for too long. </summary>
        Dead
    }

    /// <summary>
    /// Player care actions that can be performed on the pet.
    /// </summary>
    public enum PetActionType
    {
        /// <summary> Feed pet with food consumable. </summary>
        Feed,

        /// <summary> Quick clean action for hygiene. </summary>
        Clean,

        /// <summary> Full bath timed action for large hygiene restoration. </summary>
        Bath,

        /// <summary> Put pet to sleep. </summary>
        Sleep,

        /// <summary> Wake pet up from sleep. </summary>
        WakeUp,

        /// <summary> Play with pet or launch mini-game. </summary>
        Play,

        /// <summary> Administer medicine to cure sickness. </summary>
        Cure
    }
}
