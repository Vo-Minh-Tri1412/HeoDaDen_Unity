using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class PhysicalActionsTests
    {
        private static readonly AgentId Player = new("fixture.player");
        private static readonly AgentId Npc = new("fixture.npc");
        private static readonly AgentId Target = new("fixture.target");
        private const string Corpse = "fixture.body";
        private readonly List<Object> assets = new();
        private PhysicalActionTestWorld world;
        private AgentArchetype archetype;
        private PhysicalActions actions;
        private IPhysicalActions service;

        [SetUp]
        public void SetUp()
        {
            world = new PhysicalActionTestWorld();
            var plan = Create<AgentBodyPlan>(
                "{\"wholeBodyPartId\":\"root\",\"parts\":[{\"id\":\"root\"}," +
                "{\"id\":\"hand\",\"parentId\":\"root\"},{\"id\":\"contact\",\"parentId\":\"root\"}]," +
                "\"sockets\":[{\"id\":\"fixture.socket\",\"partId\":\"contact\"}]}");
            archetype = Create<AgentArchetype>("{\"contentId\":\"fixture\",\"capabilities\":[\"fixture.action\"]}");
            using (var serialized = new SerializedObject(archetype))
            {
                serialized.FindProperty("body").objectReferenceValue = plan;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            world.Actors[Player] = Readings(strength: 8);
            world.Actors[Npc] = Readings(strength: 8);
            world.Actors[Target] = Readings(strength: 4);
            service = actions = NewService();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in assets)
                Object.DestroyImmediate(asset);
            assets.Clear();
        }

        [Test]
        public void ProtectiveEquipmentBlocksBothPlayerAndNpcUsingSameVerb()
        {
            Register("contact", "{\"effectId\":\"fixture.touch\"}",
                ",\"blockingEquipmentTags\":[\"fixture.armour\"]");
            world.Contact = new PhysicalContact("hand", "contact", "fixture.socket", new[] { "fixture.armour" });
            Assert.That(service.TryStart(Living(Player, "contact")), Is.False);

            world.Contact = new PhysicalContact("hand", "contact", "fixture.socket", null);
            Assert.That(service.TryStart(Living(Player, "contact")), Is.True);
            service.Step(Player, 0);
            Assert.That(service.TryStart(Living(Npc, "contact")), Is.True);
            service.Step(Npc, 0);

            Assert.That(world.Applied.Count, Is.EqualTo(2));
            Assert.That(world.Applied[0].Request.Actor, Is.EqualTo(Player));
            Assert.That(world.Applied[1].Request.Actor, Is.EqualTo(Npc));
        }

        [TestCase("missing", "fixture.socket")]
        [TestCase("contact", "missing")]
        [TestCase("root", "fixture.socket")]
        public void PreciseContactRequiresAnAuthoredPartAndMatchingSocket(string targetPart, string socket)
        {
            actions.Register(CreateVerb("precision", "{\"effectId\":\"fixture.touch\"}",
                $",\"targetPartId\":\"{targetPart}\",\"targetSocketId\":\"{socket}\"",
                includeDefaultTarget: false));
            world.Contact = new PhysicalContact("hand", targetPart, socket, null);
            Assert.That(service.TryStart(Living(Player, "precision")), Is.False);
            Assert.That(world.Attempts, Is.Empty);
        }

        [Test]
        public void RequiredAttachmentAndWorkingActorPartAreReadAgainBeforeCommit()
        {
            Register("attachment", "{\"effectId\":\"fixture.detach\",\"holdTicks\":2}", requiresAttachment: true);
            Assert.That(service.TryStart(Living(Player, "attachment")), Is.False);
            var attachment = new SocketAttachment { socketId = "fixture.socket", itemInstanceId = "fixture.item" };
            world.Actors[Target] = Readings(attachments: new[] { attachment });
            Assert.That(service.TryStart(Living(Player, "attachment")), Is.True);
            world.Actors[Player] = Readings(parts: new[] { new PartCondition { partId = "hand", condition = 0 } });
            service.Step(Player, 2);

            Assert.That(world.Attempts, Is.Empty);
            world.Actors[Player] = Readings();
            Assert.That(service.TryStart(Living(Player, "attachment", execution: 2, tick: 2)), Is.True);
            world.Actors[Target] = Readings();
            service.Step(Player, 4);
            Assert.That(world.Attempts, Is.Empty);

            world.Actors[Target] = Readings(attachments: new[] { attachment });
            Assert.That(service.TryStart(Living(Player, "attachment", execution: 3, tick: 4)), Is.True);
            service.Step(Player, 6);
            Assert.That(world.Actors[Target].Attachments, Is.Empty);
            Assert.That(world.Applied.Count, Is.EqualTo(1));
        }

        [Test]
        public void StrengthAndTheTargetsOwnAwarenessAndCourageGateContact()
        {
            Register("approach", "{\"effectId\":\"fixture.touch\"}",
                ",\"minimumStrength\":5,\"targetStrengthFactor\":1.5,\"maximumTargetAttitude\":1," +
                "\"maximumTargetDetection01\":0.5,\"maximumTargetCourage01\":0.5");
            world.Actors[Player] = Readings(strength: 4);
            Assert.That(service.TryStart(Living(Player, "approach")), Is.False);
            world.Actors[Player] = Readings(strength: 5);
            Assert.That(service.TryStart(Living(Player, "approach")), Is.False);
            world.Actors[Player] = Readings(strength: 6);
            world.Actors[Target] = Readings(courage: .6f);
            Assert.That(service.TryStart(Living(Player, "approach")), Is.False);

            world.Actors[Target] = Readings(courage: .5f);
            world.Attention[(Player, Target)] = Attention(Player, Target, AgentAttitude.Hostile, 1);
            world.Attention[(Target, Player)] = Attention(Target, Player, AgentAttitude.Suspicious, .1f);
            Assert.That(service.TryStart(Living(Player, "approach")), Is.False);
            world.Attention[(Target, Player)] = Attention(Target, Player, AgentAttitude.Normal, .6f);
            Assert.That(service.TryStart(Living(Player, "approach")), Is.False);
            Assert.That(service.TryStart(Living(Player, "approach", tick: 1)), Is.True);
            service.Step(Player, 1);
            Assert.That(world.Applied.Count, Is.EqualTo(1));
        }

        [TestCase(SightStatus.Unknown, AgentDetail.Near, 1, 4)]
        [TestCase(SightStatus.NotVisible, AgentDetail.Near, 1, 2)]
        [TestCase(SightStatus.NotVisible, AgentDetail.Near, 3, 4)]
        [TestCase(SightStatus.NotVisible, AgentDetail.Far, 1, 4)]
        public void TakedownRequiresFreshNearDefenderSightAtAdmission(SightStatus status, AgentDetail detail,
            long sampleTick, long expiresTick)
        {
            var request = RegisterTakedown();
            world.Surprise[(request.Target.Subject, request.ExecutionId.Driver)] =
                (new SightReading(status, detail, 0, sampleTick, expiresTick, null, null), AgentAttitude.Normal);

            Assert.That(service.TryStart(request), Is.False);
            Assert.That(world.Attempts, Is.Empty);
        }

        [Test]
        public void TakedownRequiresTheDefendersSampleForTheCurrentInitiatorGeneration()
        {
            var request = RegisterTakedown();
            var initiator = request.ExecutionId.Driver;
            var defender = request.Target.Subject;
            var reading = TakedownWindow();
            world.Surprise[(initiator, defender)] = reading;
            world.Surprise[(defender, new SubjectRef(SubjectKind.Agent, initiator.InstanceId, 0))] = reading;
            Assert.That(service.TryStart(request), Is.False);

            world.Surprise[(defender, initiator)] = reading;
            Assert.That(service.TryStart(request), Is.True);
        }

        [TestCase(AgentAttitude.Hostile, 0.1f, 10)]
        [TestCase(AgentAttitude.Normal, 0.51f, 10)]
        [TestCase(AgentAttitude.Normal, 0.1f, 4)]
        public void TakedownLosingSurpriseBeforeFirstContactInterruptsWithoutAnEffect(AgentAttitude attitude,
            float detection, long expiresTick)
        {
            var request = RegisterTakedown();
            var key = (request.Target.Subject, request.ExecutionId.Driver);
            world.Surprise[key] = TakedownWindow();
            Assert.That(service.TryStart(request), Is.True);
            world.Surprise[key] = TakedownWindow(attitude, detection, expiresTick);
            service.Step(Player, 4);
            world.Surprise[key] = TakedownWindow();
            service.Step(Player, 5);

            Assert.That(world.Attempts, Is.Empty);
        }

        [Test]
        public void TakedownUsesCommitTimeSightAndAllowsAwarenessAfterFirstContact()
        {
            var request = RegisterTakedown();
            var key = (request.Target.Subject, request.ExecutionId.Driver);
            world.Surprise[key] = TakedownWindow(expiresTick: 3);
            Assert.That(service.TryStart(request), Is.True);
            service.Step(Player, 3);
            Assert.That(world.Applied, Is.Empty);

            world.Surprise[key] = TakedownWindow(detection: .5f);
            service.Step(Player, 4);
            Assert.That(world.Applied.Count, Is.EqualTo(1));
            world.Surprise[key] = TakedownWindow(AgentAttitude.Hostile, 1);
            service.Step(Player, 5);
            service.Step(Player, 5);
            Assert.That(world.Applied.Count, Is.EqualTo(2));
        }

        [Test]
        public void TakedownWithoutASurpriseProviderCannotStart()
        {
            var request = RegisterTakedown(useSurpriseProvider: false);
            Assert.That(service.TryStart(request), Is.False);
        }

        [Test]
        public void SelfTargetedPostureNeedsNoOtherObserverOrPreciseBodyContact()
        {
            actions.Register(CreateVerb("posture", "{\"effectId\":\"fixture.posture\"}", "", includeDefaultTarget: false));
            world.Contact = new PhysicalContact("hand", null, null, null);
            var request = new PhysicalActionRequest(Player, 1, new PhysicalActionTarget(Player, null), "posture", 0);
            Assert.That(service.TryStart(request), Is.True);
            service.Step(Player, 0);
            Assert.That(world.Applied[0].Request.Target.Actor, Is.EqualTo(Player));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContinuedHoldAndInterruptedHoldHaveDifferentCommittedOutcomes(bool interrupted)
        {
            RegisterHold();
            Assert.That(service.TryStart(Living(Player, "hold")), Is.True);
            service.Step(Player, 1);
            Assert.That(world.Applied, Is.Empty);
            service.Step(Player, 2);
            Assert.That(world.Actors[Target].Condition.WakeTick, Is.EqualTo(7));
            if (interrupted)
                Assert.That(service.TryCancel(Player, 1, 3), Is.True);
            service.Step(Player, 4);
            Assert.That(world.Actors[Target].Condition.IsDead, Is.False);
            service.Step(Player, 5);
            service.Step(Player, 5);

            Assert.That(world.Actors[Target].Condition.IsDead, Is.EqualTo(!interrupted));
            Assert.That(world.Applied.Count, Is.EqualTo(2));
            Assert.That(world.Applied[1].StageIndex,
                Is.EqualTo(interrupted ? PhysicalActions.ReleaseStageIndex : 1));
        }

        [Test]
        public void DelayedObservationDoesNotBackdateContactOrInstantlyExtendHold()
        {
            RegisterHold();
            Assert.That(service.TryStart(Living(Player, "hold")), Is.True);
            service.Step(Player, 10);
            Assert.That(world.Applied.Count, Is.EqualTo(1));
            Assert.That(world.Applied[0].CommitTick, Is.EqualTo(10));
            service.Step(Player, 12);
            Assert.That(world.Actors[Target].Condition.IsDead, Is.False);
            service.Step(Player, 13);
            Assert.That(world.Actors[Target].Condition.IsDead, Is.True);
        }

        [Test]
        public void InterruptedHoldRecoversOnTargetsTickEvenIfInitiatorIsUnavailable()
        {
            RegisterHold();
            Assert.That(service.TryStart(Living(Player, "hold")), Is.True);
            service.Step(Player, 2);
            Assert.That(service.TryRelease(Player, 1, 3), Is.True);
            world.Actors.Remove(Player);
            world.InReach = false;

            service.Step(Target, 6);
            Assert.That(world.Actors[Target].Condition.WakeTick, Is.EqualTo(7));
            service.Step(Target, 7);
            service.Step(Target, 7);
            Assert.That(world.Actors[Target].Condition.WakeTick, Is.Null);
            Assert.That(world.Applied.Count, Is.EqualTo(3));
            Assert.That(world.Applied[2].StageIndex, Is.EqualTo(PhysicalActions.WakeStageIndex(0)));
        }

        [Test]
        public void SameWakeDeadlineFromAnotherExecutionDoesNotAuthorizeOldTimer()
        {
            RegisterHold();
            Assert.That(service.TryStart(Living(Player, "hold")), Is.True);
            service.Step(Player, 2);
            Assert.That(service.TryRelease(Player, 1, 3), Is.True);
            world.ReplaceSleepSource(Target, Npc, 10);
            service.Step(Target, 7);

            Assert.That(world.Actors[Target].Condition.WakeTick, Is.EqualTo(7));
            Assert.That(world.Applied.Count, Is.EqualTo(2));
            Assert.That(world.Attempts[2].StageIndex, Is.EqualTo(PhysicalActions.WakeStageIndex(0)));
        }

        [Test]
        public void RestoredEqualDeadlineRecoversThroughTheExecutionThatOwnsTheCurrentSleep()
        {
            var verb = Register("sleep", "{\"effectId\":\"fixture.sleep\"}", ",\"wakeEffectId\":\"fixture.wake\"");
            Assert.That(service.TryStart(Living(Player, "sleep")), Is.True);
            service.Step(Player, 0);
            Assert.That(service.TryStart(Living(Npc, "sleep")), Is.True);
            service.Step(Npc, 0);

            var saved = JsonUtility.FromJson<PhysicalActionsSnapshot>(JsonUtility.ToJson(actions.CaptureSnapshot()));
            var restored = NewService();
            restored.Register(verb);
            Assert.That(restored.TryRestore(saved), Is.True);
            restored.Step(Target, 5);

            Assert.That(world.Actors[Target].Condition.WakeTick, Is.Null);
            Assert.That(world.Applied.Count, Is.EqualTo(3));
            Assert.That(world.Applied[2].Request.Actor, Is.EqualTo(Npc));
        }

        [Test]
        public void RepeatedEffectIdsUseDistinctStageKeysAndPublishStableContact()
        {
            Register("sequence", "{\"effectId\":\"fixture.touch\"},{\"effectId\":\"fixture.touch\"}");
            var tags = new List<string> { "fixture.gear" };
            world.Contact = new PhysicalContact("hand", "contact", "fixture.socket", tags);
            var outcomes = new List<PhysicalActionOutcome>();
            service.Committed += outcomes.Add;
            Assert.That(service.TryStart(Living(Player, "sequence")), Is.True);
            service.Step(Player, 0);
            service.Step(Player, 0);
            tags[0] = "fixture.replacement";

            Assert.That(world.Attempts.Count, Is.EqualTo(2));
            Assert.That(outcomes.Count, Is.EqualTo(2));
            Assert.That(outcomes[0].Effect.StageIndex, Is.Zero);
            Assert.That(outcomes[1].Effect.StageIndex, Is.EqualTo(1));
            Assert.That(outcomes[0].Effect.Contact.ProtectiveEquipmentTags, Is.EqualTo(new[] { "fixture.gear" }));
        }

        [Test]
        public void LivingCustodyCanRejectAfterStartAndReleaseUsesTheOriginalExecution()
        {
            Register("carry", "{\"effectId\":\"fixture.carry\",\"holdTicks\":1}", release: "fixture.release");
            Assert.That(service.TryStart(Living(Player, "carry")), Is.True);
            world.SlotAvailable = false;
            service.Step(Player, 1);
            Assert.That(world.Actors[Target].Condition.Carrier.IsValid, Is.False);
            Assert.That(world.Applied, Is.Empty);

            world.SlotAvailable = true;
            Assert.That(service.TryStart(Living(Player, "carry", execution: 2, tick: 1)), Is.True);
            service.Step(Player, 2);
            Assert.That(world.Actors[Target].Condition.Carrier, Is.EqualTo(Player));
            world.Reject = effect => effect.StageIndex == PhysicalActions.ReleaseStageIndex;
            Assert.That(service.TryRelease(Player, 2, 2), Is.True);
            Assert.That(world.Actors[Target].Condition.Carrier, Is.EqualTo(Player));
            world.Reject = null;
            service.Step(Player, 3);
            Assert.That(service.TryRelease(Player, 2, 3), Is.False);
            Assert.That(world.Actors[Target].Condition.Carrier.IsValid, Is.False);
            Assert.That(world.Applied[1].Request.Execution, Is.EqualTo(2));
        }

        [Test]
        public void CorpseMassAndLiveCustodySeparateDragFromCarry()
        {
            Register("carry", "{\"effectId\":\"fixture.carry\"}", ",\"targetStrengthFactor\":1", "fixture.release");
            Register("drag", "{\"effectId\":\"fixture.drag\",\"holdTicks\":1}", ",\"targetStrengthFactor\":0.5",
                "fixture.release");
            world.SetCondition(Target, new PhysicalActorCondition(true, null, false, false, false, default, null));
            world.Bodies[Corpse] = Evidence(BodyDisposition.AtRest);
            Assert.That(service.TryStart(Dead("carry", 1, 0)), Is.False);
            Assert.That(service.TryStart(Dead("drag", 1, 0)), Is.True);
            world.Bodies[Corpse] = Evidence(BodyDisposition.Carried, Npc);
            service.Step(Player, 1);
            Assert.That(world.Attempts, Is.Empty);

            world.Bodies[Corpse] = Evidence(BodyDisposition.AtRest);
            Assert.That(service.TryStart(Dead("drag", 2, 1)), Is.True);
            service.Step(Player, 2);
            Assert.That(world.Bodies[Corpse].Carrier, Is.EqualTo(Player));
            Assert.That(service.TryRelease(Player, 2, 2), Is.True);
            Assert.That(world.Bodies[Corpse].Disposition, Is.EqualTo(BodyDisposition.AtRest));
            Assert.That(world.Bodies[Corpse].LootContainerId, Is.EqualTo("fixture.loot"));
            Assert.That(world.Bodies[Corpse].Revision, Is.EqualTo(2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LostReachOrLivingTargetInterruptsBeforeAnotherEffect(bool lostReach)
        {
            RegisterHold();
            Assert.That(service.TryStart(Living(Player, "hold")), Is.True);
            service.Step(Player, 2);
            if (lostReach)
                world.InReach = false;
            else
                world.SetCondition(Target, new PhysicalActorCondition(true, null, false, false, false, default, null));
            service.Step(Player, 5);
            Assert.That(world.Applied.Count, Is.EqualTo(2));
            Assert.That(world.Applied[1].StageIndex, Is.EqualTo(PhysicalActions.ReleaseStageIndex));
        }

        [Test]
        public void SnapshotRestoresNextStageAndRejectsReplayedRequestWithoutRepeatingCommit()
        {
            var verb = RegisterHold();
            var request = Living(Player, "hold");
            Assert.That(service.TryStart(request), Is.True);
            service.Step(Player, 2);
            var saved = JsonUtility.FromJson<PhysicalActionsSnapshot>(JsonUtility.ToJson(actions.CaptureSnapshot()));
            var restored = NewService();
            restored.Register(verb, "fixture.release");
            Assert.That(restored.TryRestore(saved), Is.True);
            Assert.That(restored.TryStart(request), Is.False);
            restored.Step(Player, 4);
            Assert.That(world.Applied.Count, Is.EqualTo(1));
            restored.Step(Player, 5);
            restored.Step(Player, 5);
            Assert.That(world.Attempts.Count, Is.EqualTo(2));
            Assert.That(world.Applied[1].StageIndex, Is.EqualTo(1));
            Assert.That(restored.TryRelease(Player, 1, 5), Is.True);
            Assert.That(restored.TryStart(Living(Player, "hold", tick: 5)), Is.False);
        }

        [Test]
        public void PendingReleaseRetainsItsCauseAndIncarnationsAcrossCheckpoint()
        {
            var verb = RegisterHold();
            var driver = new SubjectRef(SubjectKind.Agent, Player.Value, 4);
            var target = new SubjectRef(SubjectKind.Agent, Target.Value, 11);
            var execution = new ActionExecutionId(driver, 1);
            var downed = new List<Incapacitated>();
            service.IncapacitationCommitted += downed.Add;
            Assert.That(service.TryStart(new PhysicalActionRequest(execution, new PhysicalActionTarget(target), "hold", 0)),
                Is.True);
            service.Step(Player, 2);
            service.Step(Player, 2);
            Assert.That(downed.Count, Is.EqualTo(1));
            Assert.That(downed[0].Cause.Execution, Is.EqualTo(execution));
            Assert.That(downed[0].Target, Is.EqualTo(target));
            Assert.That(downed[0].WakeTick, Is.EqualTo(7));

            var older = new ActionExecutionId(new SubjectRef(driver.Kind, driver.InstanceId, driver.Generation - 1), 1);
            Assert.That(service.TryEnd(older, PhysicalReleaseCause.Voluntary, 3), Is.EqualTo(PhysicalReleaseResult.Rejected));
            world.Reject = effect => effect.StageIndex == PhysicalActions.ReleaseStageIndex;
            Assert.That(service.TryEnd(execution, PhysicalReleaseCause.Voluntary, 3),
                Is.EqualTo(PhysicalReleaseResult.PendingPlacement));

            var saved = JsonUtility.FromJson<PhysicalActionsSnapshot>(JsonUtility.ToJson(actions.CaptureSnapshot()));
            var restored = NewService();
            restored.Register(verb, "fixture.release");
            Assert.That(restored.TryRestore(saved), Is.True);
            var outcomes = new List<PhysicalActionOutcome>();
            restored.Committed += outcomes.Add;
            restored.IncapacitationCommitted += downed.Add;
            world.Reject = null;
            restored.Step(Player, 4);
            restored.Step(Player, 4);
            Assert.That(restored.TryEnd(execution, PhysicalReleaseCause.Restore, 4),
                Is.EqualTo(PhysicalReleaseResult.AlreadyReleased));
            Assert.That(downed.Count, Is.EqualTo(1));
            Assert.That(outcomes.Count, Is.EqualTo(1));
            Assert.That(outcomes[0].Effect.Request.ExecutionId, Is.EqualTo(execution));
            Assert.That(outcomes[0].Effect.Request.Target.Subject, Is.EqualTo(target));
            Assert.That(outcomes[0].ReleaseCause, Is.EqualTo(PhysicalReleaseCause.Voluntary));
        }

        private PhysicalActions NewService() => new(world, world, world);

        private PhysicalActionRequest RegisterTakedown(bool useSurpriseProvider = true)
        {
            service = actions = new PhysicalActions(world, world, world, useSurpriseProvider ? world : null);
            Register("fixture.takedown",
                "{\"effectId\":\"fixture.touch\",\"holdTicks\":2},{\"effectId\":\"fixture.hold\",\"holdTicks\":1}",
                ",\"requiresFreshSurprise\":true,\"maximumTargetAttitude\":1,\"maximumTargetDetection01\":0.5");
            var initiator = new SubjectRef(SubjectKind.Agent, Player.Value, 7);
            var defender = new SubjectRef(SubjectKind.Agent, Target.Value, 3);
            return new PhysicalActionRequest(new ActionExecutionId(initiator, 1), new PhysicalActionTarget(defender),
                "fixture.takedown", 2);
        }

        private static (SightReading, AgentAttitude) TakedownWindow(AgentAttitude attitude = AgentAttitude.Normal,
            float detection = 0, long expiresTick = 10) =>
            (new SightReading(SightStatus.NotVisible, AgentDetail.Near, detection, 2, expiresTick, null, null), attitude);

        private PhysicalVerbDefinition RegisterHold() => Register("hold",
            "{\"effectId\":\"fixture.sleep\",\"holdTicks\":2},{\"effectId\":\"fixture.extended\",\"holdTicks\":3}",
            ",\"wakeEffectId\":\"fixture.wake\"", "fixture.release");

        private PhysicalVerbDefinition Register(string id, string stages, string fields = "", string release = null,
            bool requiresAttachment = false)
        {
            var verb = CreateVerb(id, stages, fields);
            actions.Register(verb, release, requiresAttachment);
            return verb;
        }

        private PhysicalVerbDefinition CreateVerb(string id, string stages, string fields, bool includeDefaultTarget = true) =>
            Create<PhysicalVerbDefinition>($"{{\"id\":\"{id}\",\"capabilityId\":\"fixture.action\",\"actorPartId\":\"hand\"," +
                (includeDefaultTarget ? "\"targetPartId\":\"contact\",\"targetSocketId\":\"fixture.socket\"," : "") +
                $"\"stages\":[{stages}]{fields}}}");

        private T Create<T>(string data) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            JsonUtility.FromJsonOverwrite(data, asset);
            return asset;
        }

        private PhysicalActorReadings Readings(float strength = 4, float courage = .2f,
            PartCondition[] parts = null, SocketAttachment[] attachments = null) =>
            new(archetype, default, parts, attachments, strength, courage);

        private static AgentAttention Attention(AgentId observer, AgentId actor, AgentAttitude attitude, float detection) =>
            new(observer, actor, default, attitude, detection, 0, 1);

        private static PhysicalActionRequest Living(AgentId actor, string verb, long execution = 1, long tick = 0) =>
            new(actor, execution, new PhysicalActionTarget(Target, null), verb, tick);

        private static PhysicalActionRequest Dead(string verb, long execution, long tick) =>
            new(Player, execution, new PhysicalActionTarget(default, Corpse), verb, tick);

        private static BodyEvidence Evidence(BodyDisposition disposition, AgentId carrier = default) =>
            new(Corpse, Target, new AgentWorldPoint("fixture.region", Vector3.zero), Quaternion.identity, 12,
                "fixture.material", "fixture.loot", disposition, carrier, null, 0);
    }
}
