using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    internal sealed class RoutineTestWorld : IRoutineWorld
    {
        internal static readonly AgentWorldPoint First = new("region", Vector3.left);
        internal static readonly AgentWorldPoint Second = new("region", Vector3.right);

        internal readonly List<(AgentWorldPoint Point, long Tick)> Destinations = new();
        internal readonly List<Vector3> Facings = new();
        internal bool SitesReady = true;
        internal int Stops;
        internal Func<AgentWorldPoint, long, RoutineTravelStatus> Reading = (_, _) => RoutineTravelStatus.Arrived;

        public bool TryResolveSite(string siteId, out AgentWorldPoint position)
        {
            position = siteId == "first" ? First : Second;
            return SitesReady && (siteId == "first" || siteId == "second");
        }

        public RoutineTravelStatus TravelTo(AgentId actor, AgentWorldPoint destination, long tick)
        {
            Destinations.Add((destination, tick));
            return Reading(destination, tick);
        }

        public void StopTravel(AgentId actor) => Stops++;

        public void Look(AgentId actor, Vector3 direction) => Facings.Add(direction);
    }
}
