using System;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public readonly struct EncounterStep : IEquatable<EncounterStep>
    {
        public readonly string AttemptId, EncounterId, RulesRevision;
        public readonly int Ordinal;
        public readonly EncounterPhase Phase;
        public readonly long Tick;

        internal EncounterStep(string attemptId, string encounterId, string rulesRevision, int ordinal, EncounterPhase phase, long tick) =>
            (AttemptId, EncounterId, RulesRevision, Ordinal, Phase, Tick) = (attemptId, encounterId, rulesRevision, ordinal, phase, tick);

        public bool Equals(EncounterStep other) => AttemptId == other.AttemptId && EncounterId == other.EncounterId &&
            RulesRevision == other.RulesRevision && Ordinal == other.Ordinal && Phase == other.Phase && Tick == other.Tick;
        public override bool Equals(object obj) => obj is EncounterStep other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(AttemptId, EncounterId, RulesRevision, Ordinal, Phase, Tick);
    }
}
