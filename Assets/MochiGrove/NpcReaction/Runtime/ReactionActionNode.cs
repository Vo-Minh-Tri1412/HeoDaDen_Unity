namespace MochiGrove.NpcReaction.Runtime
{
    internal sealed class ReactionActionNode : ReactionNode
    {
        private readonly ReactionAction action;
        internal ReactionActionNode(ReactionAction action) => this.action = action;

        public bool Tick(NpcReactionAgent agent)
        {
            agent.Choose(action);
            return true;
        }
    }
}
