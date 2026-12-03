using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public readonly struct EncounterPairRead
    {
        public readonly SubjectRef Observer, Subject;
        public readonly string ContactCandidateId;
        public readonly int Exposure;
        public readonly long ContactTick;
        public readonly bool ExitContested;

        // Non-null contact represents C07-certified window, support, part and coverage.
        public EncounterPairRead(SubjectRef observer, SubjectRef subject, int exposure, string contactCandidateId = null,
            long contactTick = 0, bool exitContested = false)
        {
            if (exposure < 0 || exposure > 100 || contactTick < 0 ||
                (contactCandidateId != null && !InformationReadings.HasId(contactCandidateId)))
                throw new ArgumentException("Invalid pair reading.");
            (Observer, Subject, Exposure, ContactCandidateId, ContactTick, ExitContested) =
                (observer, subject, exposure, contactCandidateId, contactTick, exitContested);
        }
    }
}
