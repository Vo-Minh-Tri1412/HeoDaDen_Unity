using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Melee;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    internal sealed class MeleeFixtureWorld : IMeleeWorld, IMeleeBindings
    {
        internal readonly Dictionary<SubjectRef, MeleeFixtureActor> Actors = new();
        internal readonly Dictionary<SubjectRef, List<ContactRead>> Contacts = new();
        internal readonly Dictionary<string, MeleeTrack> Tracks = new(StringComparer.Ordinal);
        internal readonly Dictionary<ImpactKey, (float hp, float remaining, bool subdued, Guid? release)> Receipts = new();
        internal readonly List<(ushort from, ushort to)> Sweeps = new();
        internal bool RefuseSubdual, RefuseDrop, Stale, FaultAfterWrite, BlockMovement, Overflow, FailSecondPartition;
        internal bool Stunnable = true;
        internal bool BlockerUnavailable, StaleFirstGuard;
        internal Action<ImpactKey> OnCommit;
        internal int OwnerWrites, WakeWrites, HoldEnds;
        internal float StepLength;
        public long GeometryRevision { get; private set; }

        public bool TryRead(in SubjectRef agent, out (long revision, string bodyPlanId, string poseId,
            float hp, float massKg, float support01, float load01, float functionalSupport01,
            bool canAct, bool grounded) state)
        {
            state = default;
            if (!Actors.TryGetValue(agent, out var a)) return false;
            state = (a.Revision, "fixture.body", "fixture.standing", a.Hp, 75, a.Support, a.Load,
                a.FunctionalSupport, a.CanAct, a.Grounded);
            return true;
        }

        public bool TryReadPose(in SubjectRef actor, long revision, out MeleePose pose)
        {
            var a = Actors[actor];
            pose = new MeleePose("fixture.attacker.region", a.Position, 0, a.Stance, a.Exact,
                a.LoadLegal, a.Held, a.Holding, a.FreeMovement, a.LostSupport, 1, "fixture.coarse.surface");
            return a.Revision == revision;
        }

        public bool TryBindMove(in SubjectRef actor, long revision, MeleeMove move, out MeleeTrack track, out float damageBonus)
        {
            damageBonus = 0;
            return Tracks.TryGetValue(move.Id, out track) && Actors[actor].Revision == revision;
        }

        public bool TryBindGuard(in SubjectRef actor, long revision, MeleeGuardProfile guard) =>
            Actors[actor].Revision == revision;

        public bool TryReadPart(in SubjectRef target, long revision, string partId,
            out (float condition01, float multiplier, bool exact, bool coverable) part)
        {
            var a = Actors[target];
            part = (a.Condition, partId == "fixture.uncovered" ? 2 : 1, a.Exact, true);
            return a.Revision == revision && partId is "fixture.part" or "fixture.uncovered";
        }

        public bool TryReadGrip(in SubjectRef agent, long revision, string socketId,
            out (Guid entryId, string itemCombatId, bool usable) grip)
        {
            var a = Actors[agent];
            grip = (a.Grip, a.Grip == Guid.Empty ? null : "fixture.item", a.GripUsable);
            return a.Revision == revision;
        }

        public bool TryReadPartRules(in SubjectRef actor, long revision, string partId, out MeleePartRules rules)
        {
            var a = Actors[actor];
            rules = new MeleePartRules(40, Stunnable, a.Subduable, 0.4f, "fixture.hand");
            return a.Revision == revision;
        }

        public bool TryReadReleaseSource(in LandingRead landing, out string regionId, out Vector3 position)
        {
            // The fixture treats each supplied landing key as a previously committed Motor release.
            regionId = "fixture.release.region";
            position = Vector3.right;
            return true;
        }

        public bool TryMove(in SubjectRef actor, in ActionExecutionId execution, Vector3 localDelta,
            float yaw, float stepX, float stepZ)
        {
            if (!BlockMovement) Actors[actor].Position += localDelta;
            StepLength += localDelta.magnitude;
            return true;
        }

        public void EndHoldForExhaustion(in SubjectRef actor, long tick)
        {
            HoldEnds++;
            Actors[actor].Holding = false;
        }

        internal void InvalidateGeometry() => GeometryRevision++;

        public ContactQuery CollectContacts(in SubjectRef driver, long tick,
            in (string trackId, long startTick, ushort from, ushort to, float yaw) sweep, List<ContactRead> destination)
        {
            Sweeps.Add((sweep.from, sweep.to));
            if (Overflow || (FailSecondPartition && (sweep.to == ushort.MaxValue))) return ContactQuery.Indeterminate;
            if (!Contacts.TryGetValue(driver, out var hits)) return ContactQuery.Complete;
            foreach (var hit in hits)
            {
                if (hit.TimeOfImpact < sweep.from || hit.TimeOfImpact > sweep.to) continue;
                if (hit.Recipient.HasValue && Actors[hit.Recipient.Value].Position.x > 0.4f) continue;
                destination.Add(hit);
            }
            return ContactQuery.Complete;
        }

        public ContactQuery CollectCoverage(in SubjectRef target, long revision, in ContactRead contact,
            List<(Guid entryId, string coverageId, int layer)> destination)
        {
            if (Actors[target].Revision != revision) return ContactQuery.Indeterminate;
            destination.AddRange(Actors[target].Coverage);
            return ContactQuery.Complete;
        }

        public HitCommitStatus TryCommit(in ImpactKey key, in ContactRead contact,
            in (long tick, long sourceRevision, long targetRevision, float damageHp, float partInjuryCapacityHp,
                string subdualEffectId, string releaseGripSocketId, Guid? releaseEntryId) request,
            out (float appliedHp, float remainingHp, bool subdued, Guid? releasedEntry) receipt)
        {
            if (Receipts.TryGetValue(key, out receipt)) return HitCommitStatus.AlreadyCommitted;
            if (Stale || (request.sourceRevision != 0 && Actors[key.Execution.Driver].Revision != request.sourceRevision))
                return HitCommitStatus.Stale;
            if (!key.Recipient.HasValue)
            {
                if (BlockerUnavailable) return HitCommitStatus.Unavailable;
                Receipts.Add(key, default);
                OwnerWrites++;
                return HitCommitStatus.Committed;
            }
            var actor = Actors[key.Recipient.Value];
            if (StaleFirstGuard && contact.Kind == ContactKind.Guard)
            {
                StaleFirstGuard = false;
                return HitCommitStatus.Stale;
            }
            if (actor.Revision != request.targetRevision) return HitCommitStatus.Stale;
            if ((request.subdualEffectId != null && RefuseSubdual) || (request.releaseEntryId.HasValue && RefuseDrop))
                return HitCommitStatus.Rejected;

            float damage = Math.Min(actor.Hp, request.damageHp);
            actor.Hp -= damage;
            ++actor.Revision;
            if (request.partInjuryCapacityHp > 0)
                actor.Condition = MeleeRules.PartCondition(actor.Condition, damage, request.partInjuryCapacityHp);
            if (request.releaseEntryId.HasValue) actor.Grip = Guid.Empty;
            bool subdued = request.subdualEffectId != null;
            if (subdued) WakeWrites++;
            receipt = (damage, actor.Hp, subdued, request.releaseEntryId);
            Receipts.Add(key, receipt);
            OwnerWrites++;
            if (FaultAfterWrite) throw new InvalidOperationException("Fixture owner finalized before invariant fault.");
            OnCommit?.Invoke(key);
            return HitCommitStatus.Committed;
        }
    }
}
