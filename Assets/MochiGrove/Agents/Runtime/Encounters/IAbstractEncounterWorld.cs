using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public interface IAbstractEncounterWorld
    {
        /// <summary>Evaluate live Near gates, cohort certification, support and owner reads at admission.
        /// Return RequiresNear for player/orb gameplay interaction, exact actions or unsupported proxy.
        /// Perception and Appraisal retain their own directional tracks, trace reads and next-tick decisions.</summary>
        EncounterStatus Read(in EncounterStep step, IReadOnlyList<SubjectRef> participants, out EncounterFrame frame);

        /// <summary>C01 and effect owners revalidate lease, tick, revisions and candidate. Prepare the whole step before
        /// finalizing any effect. Resolve contact order through C07 and recheck later effects after earlier impacts.
        /// A retry returns original keys. Observation, casualty, trace, movement and courier facts come from the
        /// normal owners and their normal publication phase. A stale or deferred response has no committed effect.</summary>
        EncounterStatus TryCommit(EncounterFrame frame, IReadOnlyList<EncounterOrder> orders, out EncounterStepReceipt receipt);

        /// <summary>Discard uncommitted Far reservations and offer the current cursor and committed state to Near.
        /// Return false while the detail transfer cannot be completed safely.</summary>
        bool TryTransferNear(in EncounterStep step, IReadOnlyList<SubjectRef> participants);
    }
}
