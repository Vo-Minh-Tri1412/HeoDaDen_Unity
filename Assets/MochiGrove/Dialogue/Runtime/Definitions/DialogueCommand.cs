using System;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueCommand
    {
        [SerializeField] private string id;
        [SerializeField] private DialogueCommandKind kind;
        [SerializeField] private string ownerTargetId;
        [SerializeField] private string ownerOptionId;
        [SerializeField] private DialogueRole sender;
        [SerializeField] private DialogueRole recipient;
        [SerializeField] private DialogueRole owner;

        public string Id => id;
        public DialogueCommandKind Kind => kind;
        public string OwnerTargetId => ownerTargetId;
        public string OwnerOptionId => ownerOptionId;
        public DialogueRole Sender => sender;
        public DialogueRole Recipient => recipient;
        public DialogueRole Owner => owner;

        public DialogueCommand(string id, DialogueCommandKind kind, string ownerTargetId, string ownerOptionId, DialogueRole sender, DialogueRole recipient, DialogueRole owner)
        {
            this.id = id;
            this.kind = kind;
            this.ownerTargetId = ownerTargetId;
            this.ownerOptionId = ownerOptionId;
            this.sender = sender;
            this.recipient = recipient;
            this.owner = owner;
        }
    }
}
