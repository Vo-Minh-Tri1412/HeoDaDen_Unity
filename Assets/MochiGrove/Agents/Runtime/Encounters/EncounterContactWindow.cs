using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    /// <summary>Movement/Schedule supplies one validated episode candidate for a shared contact window.</summary>
    public sealed class EncounterContactWindow
    {
        public string WindowId { get; }
        public long DueTick { get; }
        public long ExpiresTick { get; }
        public IReadOnlyList<SubjectRef> Participants { get; }
        public bool VerifiedOverlap { get; }

        public EncounterContactWindow(string windowId, long dueTick, long expiresTick,
            IEnumerable<SubjectRef> participants, bool verifiedOverlap)
        {
            var roster = participants?.ToArray() ?? throw new ArgumentNullException(nameof(participants));
            if (!InformationReadings.HasId(windowId) || dueTick < 0 || expiresTick <= dueTick || roster.Length < 2 ||
                roster.Any(actor => actor.Kind != SubjectKind.Agent || actor.Generation < 0 ||
                    !InformationReadings.HasId(actor.InstanceId)) ||
                roster.Select(actor => actor.InstanceId).Distinct(StringComparer.Ordinal).Count() != roster.Length)
                throw new ArgumentException("Invalid encounter window.");
            Array.Sort(roster, CompareSubjects);
            Participants = Array.AsReadOnly(roster);
            (WindowId, DueTick, ExpiresTick, VerifiedOverlap) = (windowId, dueTick, expiresTick, verifiedOverlap);
        }

        internal static int CompareSubjects(SubjectRef first, SubjectRef second)
        {
            int order = StringComparer.Ordinal.Compare(first.InstanceId, second.InstanceId);
            return order != 0 ? order : first.Generation.CompareTo(second.Generation);
        }
    }
}
