using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct PhysicalVerbStage
    {
        [SerializeField] private string effectId;
        [SerializeField, Min(0)] private int holdTicks;

        public string EffectId => effectId;
        public int HoldTicks => holdTicks;
    }
}
