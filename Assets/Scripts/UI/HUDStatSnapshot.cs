using System;
using UnityEngine;
using EchoPets.Pet;

namespace EchoPets.UI
{
    /// <summary>
    /// One HUD stat bar snapshot, including optional care-action preview delta.
    /// </summary>
    [Serializable]
    public struct HUDStatSnapshot
    {
        public string id;
        public string label;
        public float value;
        public float previewDelta;
        public StatThreshold threshold;
        public bool invertGoodness;

        public float Normalized => Mathf.Clamp01(value / PetStats.MaxStatValue);
    }
}
