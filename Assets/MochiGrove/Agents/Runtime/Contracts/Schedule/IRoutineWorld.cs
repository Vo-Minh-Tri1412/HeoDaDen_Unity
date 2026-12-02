using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public interface IRoutineWorld
    {
        bool TryResolveSite(string siteId, out AgentWorldPoint position);
        RoutineTravelStatus TravelTo(AgentId actor, AgentWorldPoint destination, long tick);
        void StopTravel(AgentId actor);
        void Look(AgentId actor, Vector3 direction);
    }
}
