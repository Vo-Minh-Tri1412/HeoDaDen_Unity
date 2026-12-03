using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueChoice
    {
        [SerializeField] private string id;
        [SerializeField] private string textKey;
        [SerializeField] private string nextNodeId;
        [SerializeField] private string commandId;
        [SerializeField] private DialogueConditionGroup[] conditions = Array.Empty<DialogueConditionGroup>();

        public string Id => id;
        public string TextKey => textKey;
        public string NextNodeId => nextNodeId;
        public string CommandId => commandId;
        public IReadOnlyList<DialogueConditionGroup> Conditions => conditionsView ??= Array.AsReadOnly(conditions ?? Array.Empty<DialogueConditionGroup>());
        [NonSerialized] private IReadOnlyList<DialogueConditionGroup> conditionsView;
        public DialogueChoice(string id, string textKey, string nextNodeId = null, string commandId = null, DialogueConditionGroup[] conditions = null)
        {
            this.id = id;
            this.textKey = textKey;
            this.nextNodeId = nextNodeId;
            this.commandId = commandId;
            this.conditions = conditions == null ? Array.Empty<DialogueConditionGroup>() : (DialogueConditionGroup[])conditions.Clone();
        }
    }
}
