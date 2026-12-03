using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public sealed class EncounterFrame
    {
        public EncounterStep Step { get; }
        public long WorldRevision { get; }
        public IReadOnlyList<EncounterActorRead> Actors { get; }
        public IReadOnlyList<EncounterPairRead> Pairs { get; }
        public int SideAStealthBonus { get; }
        public int SideBStealthBonus { get; }

        // Bonuses use ordinal side ID order and only include advantage known to that side.
        public EncounterFrame(EncounterStep step, long worldRevision, IEnumerable<EncounterActorRead> actors,
            IEnumerable<EncounterPairRead> pairs, int sideAStealthBonus = 0, int sideBStealthBonus = 0)
        {
            var participants = actors?.ToArray() ?? throw new ArgumentNullException(nameof(actors));
            var contacts = pairs?.ToArray() ?? throw new ArgumentNullException(nameof(pairs));
            if (worldRevision < 0 || sideAStealthBonus < 0 || sideAStealthBonus > 20 ||
                sideBStealthBonus < 0 || sideBStealthBonus > 20 ||
                participants.Any(actor => !InformationReadings.HasId(actor.SideId)) ||
                participants.Select(actor => actor.Actor).Distinct().Count() != participants.Length ||
                contacts.Select(pair => (pair.Observer, pair.Subject)).Distinct().Count() != contacts.Length ||
                contacts.Any(pair => pair.Observer.Equals(pair.Subject) ||
                    !participants.Any(actor => actor.Actor.Equals(pair.Observer)) ||
                    !participants.Any(actor => actor.Actor.Equals(pair.Subject)) ||
                    (pair.ContactCandidateId != null && pair.ContactTick != step.Tick)))
                throw new ArgumentException("Invalid verified encounter frame.");

            (Step, WorldRevision, SideAStealthBonus, SideBStealthBonus) =
                (step, worldRevision, sideAStealthBonus, sideBStealthBonus);
            Actors = Array.AsReadOnly(participants);
            Pairs = Array.AsReadOnly(contacts);
        }
    }
}
