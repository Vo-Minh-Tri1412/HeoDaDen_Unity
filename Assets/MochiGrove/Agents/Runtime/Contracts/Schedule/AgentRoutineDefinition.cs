using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Daily Routine")]
    public sealed class AgentRoutineDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private RoutineTimeBlock[] blocks = Array.Empty<RoutineTimeBlock>();

        public string Id => id;
        public IReadOnlyList<RoutineTimeBlock> Blocks => blocks;
    }
}
