using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueConditionGroup
    {
        [SerializeField] private DialogueCondition[] all = Array.Empty<DialogueCondition>();

        public IReadOnlyList<DialogueCondition> All => allView ??= Array.AsReadOnly(all ?? Array.Empty<DialogueCondition>());
        [NonSerialized] private IReadOnlyList<DialogueCondition> allView;
        public DialogueConditionGroup(DialogueCondition[] all)
        {
            this.all = all == null ? Array.Empty<DialogueCondition>() : (DialogueCondition[])all.Clone();
        }
    }
}
