using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueNode
    {
        [SerializeField] private string id;
        [SerializeField] private DialogueNodeKind kind;
        [SerializeField] private DialogueRole role;
        [SerializeField] private string textKey;
        [SerializeField] private string voiceProfileId;
        [SerializeField] private string nextNodeId;
        [SerializeField] private DialogueChoice[] options = Array.Empty<DialogueChoice>();
        [SerializeField] private string fallbackNodeId;

        public string Id => id;
        public DialogueNodeKind Kind => kind;
        public DialogueRole Role => role;
        public string TextKey => textKey;
        public string VoiceProfileId => voiceProfileId;
        public string NextNodeId => nextNodeId;
        public IReadOnlyList<DialogueChoice> Options => optionsView ??= Array.AsReadOnly(options ?? Array.Empty<DialogueChoice>());
        public string FallbackNodeId => fallbackNodeId;
        [NonSerialized] private IReadOnlyList<DialogueChoice> optionsView;
        public DialogueNode(string id, DialogueNodeKind kind, DialogueRole role = DialogueRole.Initiator, string textKey = null, string voiceProfileId = null, string nextNodeId = null, DialogueChoice[] options = null, string fallbackNodeId = null)
        {
            this.id = id;
            this.kind = kind;
            this.role = role;
            this.textKey = textKey;
            this.voiceProfileId = voiceProfileId;
            this.nextNodeId = nextNodeId;
            this.options = options == null ? Array.Empty<DialogueChoice>() : (DialogueChoice[])options.Clone();
            this.fallbackNodeId = fallbackNodeId;
        }
    }
}
