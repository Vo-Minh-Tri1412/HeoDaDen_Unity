namespace MochiGrove.Agents.Runtime
{
    public interface IPhysicalActionWorld
    {
        bool TryReadActor(AgentId actor, out PhysicalActorReadings readings);
        bool TryReadContact(in PhysicalActionRequest request, PhysicalVerbDefinition verb, out PhysicalContact contact);
        bool TryCommit(in PhysicalActionEffect effect, out PhysicalActionOutcome outcome);
    }
}
