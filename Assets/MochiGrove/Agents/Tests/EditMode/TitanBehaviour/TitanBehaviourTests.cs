using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.TitanBehaviour;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.TitanBehaviour
{
    public sealed class TitanBehaviourTests
    {
        private static readonly SubjectRef Mother = new(SubjectKind.Agent, "mother.probe", 2);
        private static readonly SubjectRef Stranger = new(SubjectKind.Agent, "stranger.probe", 3);
        private readonly AgentId motherId = new(Mother.InstanceId);
        private AgentArchetype archetype;

        [SetUp]
        public void SetUp() => archetype = ScriptableObject.CreateInstance<AgentArchetype>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(archetype);

        [Test]
        public void NeedsChangeChoiceAndTiesUseDefinitionId()
        {
            var world = new TitanTestWorld();
            var actor = Actor();
            var titan = System(world, actor);
            actor.needs = new AgentNeeds { hunger = .8f, fatigue = .8f };
            Evaluate(titan, 1);
            Assert.That(titan.Decision.Task, Is.EqualTo(TitanTask.Forage));
            actor.needs = new AgentNeeds { hunger = .2f, fatigue = .9f };
            Evaluate(titan, 2);
            Assert.That(titan.Decision.Task, Is.EqualTo(TitanTask.Rest));
        }

        [Test]
        public void ScentUsesCheckedUncertainPointsAndExpiresWithoutRevealingTheItem()
        {
            var world = new TitanTestWorld();
            var titan = System(world, Actor());
            var clue = Evidence("old-sample", "scent.matched", 7, StimulusChannel.Scent, 1, 6);
            Assert.That(titan.Observe(Mother, clue, 1), Is.True);
            Assert.That(titan.Observe(new SubjectRef(SubjectKind.Agent, Mother.InstanceId, 1), clue, 1), Is.False);
            Assert.That(titan.Observe(Mother, Evidence("wrong", "scent.foreign", 90, StimulusChannel.Scent, 1, 6), 1),
                Is.False);
            Evaluate(titan, 1);
            Assert.That(titan.Decision.Target.Value.Position.x, Is.EqualTo(7));
            Assert.That(titan.CheckedLocation(clue.ObservationId, Point(7)), Is.True);
            Evaluate(titan, 2);
            Assert.That(titan.Decision.Target.Value.Position.x, Is.EqualTo(9));
            var moved = new TraceEstimate(clue.ObservationId, Point(12), 2, StimulusChannel.Scent, 1, 3, 6);
            Assert.That(titan.RefreshEggScent(Stranger, moved, 3), Is.False);
            Assert.That(titan.RefreshEggScent(Mother, moved, 3), Is.True);
            Assert.That(titan.RefreshEggScent(Mother, moved, 3), Is.False);
            Evaluate(titan, 3);
            Assert.That(titan.Decision.Target.Value.Position.x, Is.EqualTo(12));
            world.SensorReady = false;
            Evaluate(titan, 4);
            Assert.That(titan.Decision.Task, Is.Not.EqualTo(TitanTask.Investigate));
            world.SensorReady = true;
            Evaluate(titan, 6);
            Assert.That(titan.Decision.Task, Is.Not.EqualTo(TitanTask.Investigate));
        }

        [Test]
        public void IntrusionPressureRequiresLocalEvidenceAndAWorkingSense()
        {
            var world = new TitanTestWorld();
            var titan = System(world, Actor());
            var outside = Evidence("far", "intrusion", 70, StimulusChannel.Hearing, 1, 12);
            var inside = Evidence("near", "intrusion", 1, StimulusChannel.Hearing, 2, 12);
            titan.Observe(Mother, outside, 1);
            Evaluate(titan, 1);
            Assert.That(titan.Decision.Task, Is.EqualTo(TitanTask.Wait));
            titan.Observe(Mother, inside, 2);
            Evaluate(titan, 2);
            Assert.That(titan.Decision.IntentId, Is.EqualTo("guard"));
            world.SensorReady = false;
            Evaluate(titan, 3);
            Assert.That(titan.Decision.Task, Is.EqualTo(TitanTask.Wait));
        }

        [Test]
        public void AcceptedHitUsesDirectPerceptionOneTimeThenResumesPriorCarryAfterTimeout()
        {
            var world = new TitanTestWorld { Carrying = true };
            var actor = Actor();
            var titan = System(world, actor);
            Evaluate(titan, 1);
            Assert.That(titan.Decision.Task, Is.EqualTo(TitanTask.ReturnToNest));
            var sight = Evidence("direct", "intrusion", 1, StimulusChannel.Sight, 2, 4, true);
            var hit = Impact(2);
            Assert.That(titan.ReceiveHit("hit", hit, Stranger, sight), Is.True);
            Assert.That(titan.ReceiveHit("second-collider", Impact(2, "torso"), Stranger, sight), Is.False);
            Assert.That(titan.Capture().PriorIntentId, Is.EqualTo("home"));

            Evaluate(titan, 2);
            Assert.That(world.Attacks.Count, Is.EqualTo(1));
            Assert.That(world.Attacks[0].TargetHint, Is.EqualTo(Stranger));
            world.Clear = false;
            Evaluate(titan, 3);
            Assert.That(world.Cancels, Is.EqualTo(1));

            var saved = titan.Capture();
            titan = new TitanBehaviourSystem(actor, archetype, Profile(), world, world, saved);
            world.Clear = true;
            Evaluate(titan, 3);
            Assert.That(world.Attacks.Count, Is.EqualTo(1));
            Evaluate(titan, 9);
            Assert.That(titan.Decision.Task, Is.EqualTo(TitanTask.ReturnToNest));
            Assert.That(world.Resumes, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnonymousAndOutOfPursuitThreatsNeverSubmitAnAttack(bool far)
        {
            var world = new TitanTestWorld();
            var titan = System(world, Actor());
            var evidence = Evidence("source", "intrusion", far ? 90 : 2, StimulusChannel.Sight, 1, 8, far);
            Assert.That(titan.ReceiveHit("impact", Impact(1), Stranger, evidence), Is.True);
            Evaluate(titan, 1);
            Assert.That(world.Attacks, Is.Empty);
            if (far) Assert.That(titan.Decision.Target, Is.Null);
            else Assert.That(titan.Decision.Target.Value.Position.x, Is.EqualTo(1));
        }

        private AgentRecord Actor() => new(motherId, "profile.fixture") { regionId = "snow", detail = AgentDetail.Near };

        private TitanBehaviourSystem System(TitanTestWorld world, AgentRecord actor) =>
            new(actor, archetype, Profile(), world, world, new TitanState
            {
                Version = TitanBehaviourSystem.SectionVersion,
                Mother = Mother, Egg = new Guid("7f0bb677-8466-45b1-b32c-5d23ee798ac3"), DefinitionId = "mother.test",
                Memory = new[]
                {
                    new TitanMemory { ObservationId = "nest", Kind = TitanMemoryKind.Nest, Region = Point(0),
                        Confidence = 1, Expires = long.MaxValue },
                    new TitanMemory { ObservationId = "meal", Kind = TitanMemoryKind.Food, Region = Point(-1),
                        Confidence = 1, Expires = 100 }
                }
            });

        // TODO(author) Utility weights, pursuit and cool-down are fixture values.
        private static TitanDefinition Profile() => new("mother.test", AgentScheduleProfile.Default, .1f,
            8, 10, 6, 10, "strike.test", "defend.test", .9f, .05f, new[]
            {
                Intent("wait", TitanTask.Wait, TitanDrive.Constant, .15f),
                Intent("food", TitanTask.Forage, TitanDrive.Hunger, 1, TitanMemoryKind.Food),
                Intent("rest", TitanTask.Rest, TitanDrive.Fatigue, 1),
                Intent("scent", TitanTask.Investigate, TitanDrive.Curiosity, 1, TitanMemoryKind.EggScent, "sense"),
                Intent("guard", TitanTask.Investigate, TitanDrive.Territory, 1, TitanMemoryKind.Intrusion, "sense"),
                Intent("home", TitanTask.ReturnToNest, TitanDrive.Constant, .6f, TitanMemoryKind.Nest, null, true),
                Intent("threat", TitanTask.Confront, TitanDrive.Confidence, 1, TitanMemoryKind.Danger, null, true)
            }, new[] { Vector2.zero, Vector2.right }, new Dictionary<string, TitanMemoryKind>
            {
                ["scent.matched"] = TitanMemoryKind.EggScent,
                ["scent.foreign"] = TitanMemoryKind.EggScent,
                ["intrusion"] = TitanMemoryKind.Intrusion
            });

        private static TitanIntentDefinition Intent(string id, TitanTask task, TitanDrive drive, float scale,
            TitanMemoryKind? kind = null, string part = null, bool carrying = false) =>
            new(id, task, kind, null, part, carrying, new TitanUtilityTerm(drive, 1, AnimationCurve.Linear(0, 0, 1, scale)));

        private AgentEvidence Evidence(string id, string kind, float x, StimulusChannel channel, long tick,
            long expires, bool recognized = false) =>
            new(id, recognized ? AgentEvidenceKind.ConfirmedSighting : AgentEvidenceKind.IndirectClue, kind, motherId,
                recognized ? new AgentId(Stranger.InstanceId) : default, Point(x), 2, channel, 1, tick, expires);

        private static HitResolved Impact(long tick, string part = "leg") =>
            new(new ImpactKey(new ActionExecutionId(Stranger, 2), "window.test", Mother, null), tick,
                ImpactKind.Landed, new ContactRead(Mother, ContactKind.Part, 0, 0, "snow", null, part, null,
                    (1, 0, 0), default), "snow", (90, 0, 0), (2, 10), (1, 0), default, false, null);

        private static AgentWorldPoint Point(float x) => new("snow", new Vector3(x, 0, 0));

        private static void Evaluate(TitanBehaviourSystem titan, long tick) =>
            titan.Step(tick, AgentUpdate.Evaluate, new RoutineTime(tick, 0, 14));
    }
}
