using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>World Integration supplies owner reads and commits prepared health, part, subdual, and grip effects for Melee.</summary>
    public interface IMeleeWorld
    {
        bool TryRead(in SubjectRef agent, out (long revision, string bodyPlanId, string poseId,
            float hp, float massKg, float support01, float load01, float functionalSupport01,
            bool canAct, bool grounded) state);
        bool TryReadPart(in SubjectRef target, long revision, string partId,
            out (float condition01, float multiplier, bool exact, bool coverable) part);
        bool TryReadGrip(in SubjectRef agent, long revision, string socketId,
            out (Guid entryId, string itemCombatId, bool usable) grip);
        ContactQuery CollectContacts(in SubjectRef driver, long tick,
            in (string trackId, long startTick, ushort from, ushort to, float yaw) sweep,
            List<ContactRead> destination);
        ContactQuery CollectCoverage(in SubjectRef target, long revision, in ContactRead contact,
            List<(Guid entryId, string coverageId, int layer)> destination);
        HitCommitStatus TryCommit(in ImpactKey key, in ContactRead contact,
            in (long tick, long sourceRevision, long targetRevision, float damageHp,
                float partInjuryCapacityHp, string subdualEffectId,
                string releaseGripSocketId, Guid? releaseEntryId) request,
            out (float appliedHp, float remainingHp, bool subdued, Guid? releasedEntry) receipt);
    }
}
