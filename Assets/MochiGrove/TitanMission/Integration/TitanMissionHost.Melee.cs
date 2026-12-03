using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Melee;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IMeleeWorld, IMeleeBindings
    {
        private const string PunchResources = "sandbox.punch.resources";
        internal static readonly ProfilerMarker MeleeMarker = new("MochiGrove.Sandbox.Melee");
        private readonly Dictionary<SubjectRef, MissionCombatTarget> punchTargets = new();
        private readonly Dictionary<IDamageReceiver, SubjectRef> punchSubjects = new();
        private readonly List<HitResolved> punchHits = new();
        private readonly List<(ActionExecutionId execution, string definitionId, int sequence,
            MeleePhase phase, long startTick, long? endTick)> punchPhases = new();
        private readonly RaycastHit[] punchQueries = new RaycastHit[64];
        private ActionParticipation sessionActions;
        private MeleeCombat punchCombat;
        private MeleeTrack punchTrack;
        private Vector3 punchOrigin;
        private long punchGeometryRevision, sessionExecution;
        internal float PunchStamina => punchCombat.TryReadResources(TravellerSubject, out var state) ? state.stamina : 0;

        private void BindSandboxMelee()
        {
            sessionExecution = Math.Max(0, agentCheckpoint?.sessionExecution ?? 0);
            sessionActions = new ActionParticipation(subject => subject.Equals(TravellerSubject) ? actor.ActionGate :
                subject.Equals(HorseSubject) ? horseActionGate :
                perceptionWitnesses.TryGetValue(new AgentId(subject.InstanceId), out var witness) ? witness.ActionGate : null);
            foreach (var witness in witnesses)
                if (witness.TryGetComponent<MissionCombatTarget>(out var target)) AddPunchTarget(WitnessSubject(witness), target);
            if (titan.TryGetComponent<MissionCombatTarget>(out var titanTarget)) AddPunchTarget(titanSubject, titanTarget);
            punchOrigin = actor.transform.InverseTransformPoint(actor.MeleeContactOrigin);
            var tuning = actor.MeleeTuning;
            // TODO(author): replace the first-playable whole-body punch curve and resource tuning with authored SD2 data.
            var samples = new (Vector3 root, Vector3 a, Vector3 b, float yaw)[tuning.MotionTicks + 1];
            for (int i = 0; i < samples.Length; i++)
            {
                float reach = i < tuning.ActiveStartTick ? Mathf.InverseLerp(0, tuning.ActiveStartTick, i) :
                    1 - Mathf.InverseLerp(tuning.ActiveEndTick, tuning.MotionTicks, i);
                samples[i] = (Vector3.zero, punchOrigin, punchOrigin + Vector3.forward * (tuning.Reach * reach), 0);
            }
            punchTrack = new MeleeTrack(actor.MeleeId, tuning.Radius, tuning.Reach, 0, samples);
            var move = new MeleeMove(actor.MeleeId, MeleeIntentKind.Attack, tuning.Timing, 12, tuning.Reach,
                null, null, null, new MeleeImpactProfile("sandbox.punch.blunt", MeleeChannel.Blunt, tuning.Damage, 12,
                    false, false, null),
                new[] { new MeleeWindow("contact", tuning.ActiveStartTick, tuning.ActiveEndTick) },
                1, true, default, default);
            var resources = new MeleeResourceProfile(PunchResources, 100, 50, 75, 10, (18, 45), (20, 30), 0,
                (new MeleeCurve((0, 1), (1, 2)), 1, 2), (6, 26, 35), 6, 18, 30, 48);
            punchCombat = new MeleeCombat(new MeleeDefinitions(new[] { move }, Array.Empty<MeleeGuardProfile>(),
                Array.Empty<MeleeCoverageProfile>(), new[] { resources }, Array.Empty<MeleeLandingProfile>()),
                sessionActions, this, this);
            if (agentCheckpoint?.melee is { } saved)
            {
                if (saved.Tick > AgentTick || !punchCombat.TryRestore(saved))
                    throw new InvalidDataException("Melee checkpoint is incompatible with the sandbox punch.");
                if (saved.Tick >= 0 && saved.Tick < AgentTick && !punchCombat.TryAdvanceIdle(AgentTick))
                    throw new InvalidDataException("Melee checkpoint could not reach the mission clock.");
                foreach (var row in saved.Actors) sessionExecution = Math.Max(sessionExecution, row.ExecutionNumber);
            }
            EnsurePunchActor(TravellerSubject);
            foreach (var subject in punchTargets.Keys) EnsurePunchActor(subject);
            actor.BindMeleeOwner(TryStartPunch);
        }

        private void AddPunchTarget(in SubjectRef subject, MissionCombatTarget target)
        {
            punchTargets.Add(subject, target);
            punchSubjects.Add(target, subject);
        }

        private void EnsurePunchActor(in SubjectRef subject)
        {
            if (!punchCombat.TryReadResources(subject, out _) && !punchCombat.Register(subject, PunchResources))
                throw new InvalidOperationException("Unable to enroll sandbox punch participant " + subject.InstanceId);
        }

        private bool TryStartPunch()
        {
            long number = ++sessionExecution;
            if (!TrySubmitPunch(TravellerSubject, number, actor.transform.eulerAngles.y)) return false;
            actor.BeginExternalMeleePresentation();
            return true;
        }

        private bool TrySubmitPunch(in SubjectRef driver, long number, float yaw) =>
            punchCombat.Submit(new MeleeIntent(new ActionExecutionId(driver, number), number, AgentTick, MeleeIntentKind.Attack,
                actor.MeleeId, (yaw, 0, 0), null)) == MeleeAdmission.Accepted;

        private void StepSandboxMelee()
        {
            using var sample = MeleeMarker.Auto();
            punchCombat.Step(AgentTick, punchHits, punchPhases);
            foreach (var move in punchPhases)
            {
                if (!animationScout || !move.execution.Driver.Equals(WitnessSubject(animationScout))) continue;
                if (move.phase == MeleePhase.Entry) StartScoutPunch(animationScout, move.execution.Number);
                else if (move.phase is MeleePhase.Interrupt or MeleePhase.Finished && move.execution.Number == scoutHitNumber)
                    scoutHitTick = -1;
            }
            foreach (var hit in punchHits)
            {
                if (featureLab && hit.Key.Execution.Driver.Equals(TravellerSubject)) RecordLabMeleeHit(hit);
                var point = Point(hit.Contact.Point);
                if (hit.Kind == ImpactKind.World)
                    CommitWorldImpact("combat.hit_armor", point, hit.Contact.SurfaceId, .72f,
                        new AgentId(hit.Key.Execution.Driver.InstanceId));
                if (!hit.Key.Recipient.HasValue || hit.Health.appliedHp <= 0) continue;
                var request = PunchHitRequest(hit.Key, hit.Contact, hit.Health.appliedHp);
                var result = new DamageResult(hit.Health.appliedHp, hit.Health.remainingHp);
                if (hit.Key.Execution.Driver.Equals(TravellerSubject)) actor.ReportMeleeHit(request, result);
                else if (hit.Key.Recipient.Value.Equals(TravellerSubject))
                {
                    var witness = PerceptionWitness(hit.Key.Execution.Driver);
                    if (witness == animationScout && scoutActions != null)
                    {
                        int elapsed = (int)(clock.Tick - scoutHitTick);
                        scoutActions.ReadMelee(actor.MeleeId, hit.Key.Execution.Number, actor.MeleeTiming, elapsed, clock.Tick);
                        scoutActions.CommitMeleeContact(clock.Tick);
                    }
                    ShowAgentHit(witness.transform.position);
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.DamageTaken, request.Point, request.Direction,
                        result.AppliedDamage, isKill: result.RemainingHealth <= 0));
                }
            }
            punchHits.Clear();
            punchPhases.Clear();
        }

        private MeleeSaveSection CaptureSandboxMelee() =>
            punchCombat != null && punchCombat.TryCapture(out var section) ? section : null;

        private HitRequest PunchHitRequest(in ImpactKey key, in ContactRead contact, float damage) =>
            new(key.Execution.Driver.Equals(TravellerSubject) ? actor.ActorId : 3, key.Execution.Number,
                actor.MeleeId, damage, Point(contact.Point), Point(contact.Incoming));

        private static Vector3 Point((float x, float y, float z) value) => new(value.x, value.y, value.z);
        private static (float x, float y, float z) Point(Vector3 value) => (value.x, value.y, value.z);

        long IMeleeBindings.GeometryRevision => punchGeometryRevision;

        bool IMeleeWorld.TryRead(in SubjectRef subject, out (long revision, string bodyPlanId, string poseId,
            float hp, float massKg, float support01, float load01, float functionalSupport01, bool canAct, bool grounded) state)
        {
            bool player = subject.Equals(TravellerSubject);
            state = default;
            if (!player && !punchTargets.TryGetValue(subject, out _)) return false;
            float hp = player ? vitals.Health : subject.Equals(titanSubject) ? Session.Data.titanHp : Session.Fact(subject.InstanceId).health;
            bool grounded = !player || actor.Motor.Grounded;
            bool canAct = player && !recovering && !Mounted && !sneaking && Session.Data.restUntil <= Session.Data.clock &&
                Session.IsField && !actor.Interaction.IsCapturing && !CarriesAgent && heldPhysicalExecution == 0;
            if (!player && !subject.Equals(titanSubject)) canAct = PerceptionWitness(subject).CanReactToPlayer(Session);
            state = (punchGeometryRevision, null, null, hp, 75, grounded ? 1 : 0, 0, 1, canAct, grounded);
            return true;
        }

        bool IMeleeBindings.TryReadPose(in SubjectRef subject, long revision, out MeleePose pose)
        {
            var root = subject.Equals(TravellerSubject) ? actor.transform : punchTargets[subject].transform;
            pose = new MeleePose(Session.TraceRegion, root.position, root.eulerAngles.y, 1, false,
                true, false, false, true, false, 1, "body");
            return revision == punchGeometryRevision;
        }

        bool IMeleeBindings.TryBindMove(in SubjectRef subject, long revision, MeleeMove move, out MeleeTrack track, out float damageBonus)
        {
            track = punchTrack;
            damageBonus = subject.Equals(TravellerSubject) ? actor.MeleeDamageBonus :
                (PerceptionWitness(subject).Physical?.disarmed == true ? tuning.meleeThreat * .4f : tuning.meleeThreat) - move.Impact.Damage;
            return revision == punchGeometryRevision;
        }

        ContactQuery IMeleeWorld.CollectContacts(in SubjectRef driver, long tick,
            in (string trackId, long startTick, ushort from, ushort to, float yaw) sweep, List<ContactRead> destination)
        {
            bool player = driver.Equals(TravellerSubject);
            var driverRoot = player ? actor.transform : PerceptionWitness(driver).transform;
            var sample = punchTrack.Sample((int)(tick - sweep.startTick));
            var rotation = Quaternion.Euler(0, sweep.yaw, 0);
            Vector3 direction = rotation * Vector3.forward;
            Vector3 origin = driverRoot.position + rotation * sample.a - (player ? Vector3.zero : Vector3.up * .86f);
            float range = (sample.b - sample.a).magnitude;
            int count = Physics.SphereCastNonAlloc(origin, punchTrack.Thickness, direction, punchQueries, range,
                actor.CollisionMask, QueryTriggerInteraction.Collide);
            if (count == punchQueries.Length) return ContactQuery.Indeterminate;
            for (int i = 0; i < count; i++)
            {
                var hit = punchQueries[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(driverRoot)) continue;
                ushort time = (ushort)Mathf.Clamp(Mathf.RoundToInt(hit.distance / range * ushort.MaxValue), 0, ushort.MaxValue);
                if (time < sweep.from || time > sweep.to) continue;
                var box = hit.collider.GetComponent<Hurtbox>();
                if (!player && hit.collider.transform.IsChildOf(actor.transform))
                    destination.Add(new ContactRead(TravellerSubject, ContactKind.WholeBody, time, 0, Session.TraceRegion,
                        TravellerSubject.InstanceId, null, "body", Point(hit.point), Point(direction)));
                else if (player && box && box.Receiver != null && punchSubjects.TryGetValue(box.Receiver, out var subject))
                {
                    if (box.Receiver.CanReceiveHits)
                        destination.Add(new ContactRead(subject, ContactKind.WholeBody, time, 0, Session.TraceRegion,
                            subject.InstanceId, null, "body", Point(hit.point), Point(direction)));
                }
                else if (!hit.collider.isTrigger)
                    destination.Add(new ContactRead(null, ContactKind.Blocker, time, 0, Session.TraceRegion,
                        hit.collider.name, null, "world", Point(hit.point), Point(direction)));
            }
            return ContactQuery.Complete;
        }

        HitCommitStatus IMeleeWorld.TryCommit(in ImpactKey key, in ContactRead contact,
            in (long tick, long sourceRevision, long targetRevision, float damageHp, float partInjuryCapacityHp,
                string subdualEffectId, string releaseGripSocketId, Guid? releaseEntryId) request,
            out (float appliedHp, float remainingHp, bool subdued, Guid? releasedEntry) receipt)
        {
            receipt = default;
            if (request.sourceRevision != punchGeometryRevision) return HitCommitStatus.Stale;
            if (!key.Recipient.HasValue) return HitCommitStatus.Committed;
            if (request.targetRevision != punchGeometryRevision) return HitCommitStatus.Stale;
            var hit = PunchHitRequest(key, contact, request.damageHp);
            var damage = key.Recipient.Value.Equals(TravellerSubject) ? sandboxPlayerHealth.ReceiveHit(hit) :
                punchTargets[key.Recipient.Value].ReceiveHit(hit);
            if (!damage.Applied) return HitCommitStatus.Unavailable;
            receipt = (damage.AppliedDamage, damage.RemainingHealth, false, null);
            punchGeometryRevision++;
            return HitCommitStatus.Committed;
        }

        ContactQuery IMeleeWorld.CollectCoverage(in SubjectRef target, long revision, in ContactRead contact,
            List<(Guid entryId, string coverageId, int layer)> destination) => ContactQuery.Complete;

        bool IMeleeWorld.TryReadPart(in SubjectRef target, long revision, string partId,
            out (float condition01, float multiplier, bool exact, bool coverable) part) { part = default; return false; }

        bool IMeleeWorld.TryReadGrip(in SubjectRef subject, long revision, string socketId,
            out (Guid entryId, string itemCombatId, bool usable) grip) { grip = default; return false; }

        bool IMeleeBindings.TryReadPartRules(in SubjectRef subject, long revision, string partId, out MeleePartRules rules)
        { rules = default; return false; }

        bool IMeleeBindings.TryReadReleaseSource(in LandingRead landing, out string regionId, out Vector3 position)
        { regionId = null; position = default; return false; }

        bool IMeleeBindings.TryBindGuard(in SubjectRef subject, long revision, MeleeGuardProfile guard) => false;
        bool IMeleeBindings.TryMove(in SubjectRef subject, in ActionExecutionId execution, Vector3 localDelta,
            float yaw, float stepX, float stepZ) => localDelta == Vector3.zero;
        void IMeleeBindings.EndHoldForExhaustion(in SubjectRef subject, long tick) { }
    }
}
