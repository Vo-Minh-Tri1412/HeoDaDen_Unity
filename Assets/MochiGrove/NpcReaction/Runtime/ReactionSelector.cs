namespace MochiGrove.NpcReaction.Runtime
{
    internal sealed class ReactionSelector : ReactionNode
    {
        private readonly ReactionNode[] children;
        internal ReactionSelector(ReactionNode[] children) => this.children = children;

        public bool Tick(NpcReactionAgent agent)
        {
            foreach (var child in children)
                if (child.Tick(agent)) return true;
            return false;
        }
    }
}
