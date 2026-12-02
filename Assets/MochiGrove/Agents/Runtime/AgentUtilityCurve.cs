using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AgentUtilityCurve
    {
        [SerializeField] private string inputId;
        [SerializeField] private AnimationCurve curve;

        public string InputId => inputId;
        public AnimationCurve Curve => curve;
    }
}
