using System;
using System.Linq;
using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    public readonly struct LetterCondition
    {
        public readonly LetterConditionKind Kind;
        public readonly string Id;
        public readonly int Minimum, Maximum;
        public readonly bool Negated;

        public LetterCondition(LetterConditionKind kind, string id, bool negated = false)
        {
            if (!Enum.IsDefined(typeof(LetterConditionKind), kind) ||
                kind == LetterConditionKind.Affinity || kind == LetterConditionKind.Health || !InformationReadings.HasId(id))
                throw new ArgumentException("Invalid letter predicate.");
            (Kind, Id, Negated, Minimum, Maximum) = (kind, id, negated, 0, 0);
        }

        public LetterCondition(LetterConditionKind kind, int minimum, int maximum, bool negated = false)
        {
            if ((kind != LetterConditionKind.Affinity && kind != LetterConditionKind.Health) ||
                minimum < 0 || maximum > 100 || minimum > maximum)
                throw new ArgumentException("Invalid letter predicate range.");
            (Kind, Id, Negated, Minimum, Maximum) = (kind, null, negated, minimum, maximum);
        }

        internal bool UsesEntry => Kind == LetterConditionKind.Event || Kind == LetterConditionKind.EventPlace ||
            Kind == LetterConditionKind.RecognizedSubject;

        internal bool Passes(in LetterDay day, JournalFact? entry, JournalFact[] entries)
        {
            string id = Id;
            LetterTruth truth = Kind switch
            {
                LetterConditionKind.Event => Compare(entry?.EventKindId),
                LetterConditionKind.EventPlace => Compare(entry?.PlaceTypeId),
                LetterConditionKind.ClosingPlace => Compare(day.PlaceTypeId),
                LetterConditionKind.Mission => Compare(day.MissionStateId),
                LetterConditionKind.LastReply => Compare(day.LastReplyChoiceId),
                LetterConditionKind.RecognizedSubject => Compare(entry?.RecognizedSubject?.InstanceId),
                LetterConditionKind.Affinity => Compare(day.Affinity),
                LetterConditionKind.Health => Compare(day.HealthPercent),
                LetterConditionKind.DayEvent => entries.Length == 0 ? LetterTruth.Unknown :
                    entries.Any(value => value.EventKindId == id) ? LetterTruth.True : LetterTruth.False,
                _ => LetterTruth.Unknown
            };
            return truth == (Negated ? LetterTruth.False : LetterTruth.True);
        }

        private LetterTruth Compare(string value) =>
            string.IsNullOrEmpty(value) ? LetterTruth.Unknown : value == Id ? LetterTruth.True : LetterTruth.False;

        private LetterTruth Compare(int? value) =>
            !value.HasValue ? LetterTruth.Unknown : value >= Minimum && value <= Maximum ? LetterTruth.True : LetterTruth.False;
    }
}
