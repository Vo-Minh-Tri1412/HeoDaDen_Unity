using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Routine Route")]
    public sealed class RoutineRoute : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private bool loop;
        [SerializeField] private RoutineWaypoint[] waypoints = Array.Empty<RoutineWaypoint>();

        public string Id => id;
        public bool Loop => loop;
        public IReadOnlyList<RoutineWaypoint> Waypoints => waypoints;
    }
}
