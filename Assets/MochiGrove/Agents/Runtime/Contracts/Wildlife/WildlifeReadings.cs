using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct WildlifeReadings
    {
        public AgentRecord Actor { get; }
        public PhysicalActorCondition Condition { get; }
        public RoutineActivity? Routine { get; }
        public IReadOnlyList<WildlifeOpportunity> Opportunities { get; }

        public WildlifeReadings(AgentRecord actor, PhysicalActorCondition condition, RoutineActivity? routine,
            IReadOnlyList<WildlifeOpportunity> opportunities)
        {
            Actor = actor;
            Condition = condition;
            Routine = routine;
            Opportunities = opportunities;
        }
    }
}
