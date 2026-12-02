using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalActorReadings
    {
        public AgentArchetype Archetype { get; }
        public PhysicalActorCondition Condition { get; }
        public IReadOnlyList<PartCondition> Parts { get; }
        public IReadOnlyList<SocketAttachment> Attachments { get; }
        public float Strength { get; }
        public float Courage01 { get; }

        public PhysicalActorReadings(AgentArchetype archetype, PhysicalActorCondition condition,
            IReadOnlyList<PartCondition> parts, IReadOnlyList<SocketAttachment> attachments, float strength,
            float courage01)
        {
            Archetype = archetype;
            Condition = condition;
            Parts = parts;
            Attachments = attachments;
            Strength = strength;
            Courage01 = courage01;
        }
    }
}
