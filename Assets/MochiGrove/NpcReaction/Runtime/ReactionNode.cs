namespace MochiGrove.NpcReaction.Runtime
{
    internal interface ReactionNode
    {
        bool Tick(NpcReactionAgent agent);
    }
}
