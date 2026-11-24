using System;
using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    [Serializable]
    public sealed class ReactionRule
    {
        [SerializeField] private ReactionCondition[] all;
        [SerializeField] private ReactionAction action;
        internal ReactionCondition[] All => all;
        internal ReactionAction Action => action;
    }
}
