namespace MochiGrove.NpcReaction.Runtime
{
    internal sealed class ReactionConditionNode : ReactionNode
    {
        private readonly ReactionCondition condition;
        internal ReactionConditionNode(ReactionCondition condition) => this.condition = condition;

        public bool Tick(NpcReactionAgent agent)
        {
            var memory = agent.Memory;
            return condition switch
            {
                ReactionCondition.ConfirmedVisible => memory.ConfirmedIdentity != null,
                ReactionCondition.Visible => memory.Visible,
                ReactionCondition.HasClue => memory.HasClue,
                ReactionCondition.RemembersSight => memory.HasLastSeen,
                ReactionCondition.Always => true,
                _ => false
            };
        }
    }
}
