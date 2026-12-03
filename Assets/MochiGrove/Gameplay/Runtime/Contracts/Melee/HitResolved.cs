using System;

namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>Melee publishes the committed hit for Information, presentation, and MissionFlow.</summary>
    public readonly struct HitResolved
    {
        public readonly ImpactKey Key;
        public readonly long Tick;
        public readonly ImpactKind Kind;
        public readonly ContactRead Contact;
        public readonly string SourceRegionId;
        public readonly (float x, float y, float z) SourcePosition;
        public readonly (float appliedHp, float remainingHp) Health;
        public readonly (float impact, float balanceLoad) Impact;
        public readonly ReactionKind Reaction;
        public readonly bool Subdued;
        public readonly Guid? ReleasedEntry;
        public HitResolved(ImpactKey key, long tick, ImpactKind kind, ContactRead contact,
            string sourceRegionId, (float x, float y, float z) sourcePosition, (float appliedHp, float remainingHp) health,
            (float impact, float balanceLoad) impact, ReactionKind reaction, bool subdued, Guid? releasedEntry) =>
            (Key, Tick, Kind, Contact, SourceRegionId, SourcePosition, Health, Impact, Reaction, Subdued, ReleasedEntry) =
            (key, tick, kind, contact, sourceRegionId, sourcePosition, health, impact, reaction, subdued, releasedEntry);
    }
}
