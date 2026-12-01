namespace MochiGrove.NpcReaction.Runtime
{
    internal sealed class ReactionSequence : ReactionNode
    {
        private readonly ReactionNode[] children;
        internal ReactionSequence(ReactionNode[] children) => this.children = children;

        public bool Tick(NpcReactionAgent agent)
        {
            foreach (var child in children)
                if (!child.Tick(agent)) return false;
            return true;
        }
    }
}
