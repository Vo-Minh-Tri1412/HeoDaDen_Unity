using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Letters
{
    public readonly struct OrbMessageRef : IEquatable<OrbMessageRef>
    {
        public readonly string AttemptId, MessageId;
        public readonly SubjectRef Sender, Recipient;
        public readonly OrbPurpose Purpose;
        public readonly int Revision;

        public OrbMessageRef(string attemptId, string messageId, SubjectRef sender, SubjectRef recipient,
            OrbPurpose purpose, int revision) =>
            (AttemptId, MessageId, Sender, Recipient, Purpose, Revision) =
            (attemptId, messageId, sender, recipient, purpose, revision);

        public bool Equals(OrbMessageRef other) => AttemptId == other.AttemptId && MessageId == other.MessageId &&
            Sender.Equals(other.Sender) && Recipient.Equals(other.Recipient) && Purpose == other.Purpose && Revision == other.Revision;

        public override bool Equals(object obj) => obj is OrbMessageRef other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(AttemptId, MessageId, Sender, Recipient, Purpose, Revision);
    }
}
