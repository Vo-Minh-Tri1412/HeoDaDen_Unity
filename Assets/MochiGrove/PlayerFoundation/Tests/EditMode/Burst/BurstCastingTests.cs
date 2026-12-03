using System;
using System.Collections.Generic;
using System.Reflection;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerFoundation.Runtime.Burst;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.PlayerFoundation.Tests.EditMode.Burst
{
    public sealed class BurstCastingTests
    {
        private static readonly SubjectRef Caster = new(SubjectKind.Agent, "traveller", 1);
        private readonly List<Object> assets = new();
        private CastMethod method;
        private MagicElement element;
        private BurstRadialProfile radial;
        private AbilityBudget budget;
        private BurstTestGate gate;
        private BurstTestPreparation world;
        private BurstCasting casts;

        [SetUp]
        public void SetUp()
        {
            // TODO(author): provisional design fixtures.
            radial = Create<BurstRadialProfile>("pulse");
            var settings = new BurstMethodSettings();
            Set(settings, "radial", radial);
            Set(settings, "bindingActionId", "d8b38f5e-339b-46c0-8f6f-0a047a267649");
            Set(settings, "windUpSeconds", 0.1f);
            method = Create<CastMethod>("burst");
            Set(method, "delivery", CastDelivery.Burst);
            Set(method, "manaPerMetre", 4f);
            Set(method, "cooldownSeconds", 3f);
            Set(method, "burst", settings);
            element = Create<MagicElement>("practice");
            Set(element, "influences", new WorldInfluenceProfile[] { Create<WindImpulseProfile>(null) });
            budget = new AbilityBudget(60, 0, 0);
            gate = new BurstTestGate();
            world = new BurstTestPreparation();
            casts = NewCasting(Caster, budget, gate, world);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in assets) Object.DestroyImmediate(asset);
            assets.Clear();
        }

        [TestCase(11.999999f, 0, 0)]
        [TestCase(12, 1, 12)]
        [TestCase(12.999999f, 1, 12)]
        [TestCase(13, 1.25f, 13)]
        [TestCase(32, 6, 32)]
        [TestCase(60, 6, 32)]
        public void PriceRespectsMinimumQuantumAndCap(float available, float radius, float cost)
        {
            bool ok = method.BurstSettings.TryPrice(available, 8, 4, out float extent, out float quote);
            Assert.That(ok, Is.EqualTo(radius > 0));
            Assert.That(extent, Is.EqualTo(radius));
            Assert.That(quote, Is.EqualTo(cost));
        }

        [Test]
        public void GatedOverrideWinsAndPureManaCannotFallBackToMatter()
        {
            var cloak = Create<BurstCloakProfile>("veil");
            Set(element, "pureMana", true);
            Assert.That(SpellComposer.ResolveBurst(element, method, _ => true, out _),
                Is.EqualTo(AbilityFailure.InvalidRequest));
            Set(element, "overrides", new[]
            {
                new MagicElement.MethodOverride { method = method, burst = cloak, requiredFlag = "permit" }
            });
            Assert.That(SpellComposer.ResolveBurst(element, method, _ => false, out _),
                Is.EqualTo(AbilityFailure.InvalidRequest));
            Assert.That(SpellComposer.ResolveBurst(element, method, _ => true, out var chosen),
                Is.EqualTo(AbilityFailure.None));
            Assert.That(chosen, Is.SameAs(cloak));
        }

        [Test]
        public void BusyAndLockedAdmissionDoNotOpenWorldLease()
        {
            gate.TryAcquire(Key(99), ActionKind.Physical, null);
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.Busy));
            gate.Release(Key(99));
            var locked = NewCasting(Caster, budget, gate, world, unlocked: false);
            Assert.That(locked.TryStart(Key(1), element.Id, method.Id, 0, 0), Is.EqualTo(AbilityFailure.InvalidRequest));
            Assert.That(world.Opens, Is.Zero);
        }

        [Test]
        public void InterruptedWindUpChangesNeitherManaNorCooldownAndCannotReplayTheLease()
        {
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
            casts.Step(5, "lake", Vector3.zero);
            gate.Release(Key(1));
            Assert.That(casts.Step(6, "lake", Vector3.one), Is.EqualTo(AbilityFailure.Cancelled));
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.StaleHandle));
            Assert.That(world.Opens, Is.Zero);
            Assert.That(budget.Mana, Is.EqualTo(60));
            Assert.That(budget.RemainingCooldown("practice.burst", 6), Is.Zero);
        }

        [TestCase(AbilityFailure.SpawnBlocked, AbilityFailure.None)]
        [TestCase(AbilityFailure.None, AbilityFailure.InvalidTrajectory)]
        public void PreparedFailureReturnsTheLeaseAndSkipsPayment(AbilityFailure preparation, AbilityFailure revalidation)
        {
            world.Failure = preparation;
            world.Revalidation = revalidation;
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
            Assert.That(casts.Step(6, "lake", Vector3.one),
                Is.EqualTo(preparation == AbilityFailure.None ? revalidation : preparation));
            Assert.That(world.Applies, Is.Zero);
            Assert.That(world.Disposals, Is.EqualTo(1));
            Assert.That(budget.Mana, Is.EqualTo(60));
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.StaleHandle));
        }

        [Test]
        public void ReleaseRechecksFinalReserveAgainstCurrentMana()
        {
            Assert.That(Start(1, reserve: 28), Is.EqualTo(AbilityFailure.None));
            world.BeforeCommit = () => budget.RestoreMana(59);
            Assert.That(casts.Step(6, "lake", Vector3.one), Is.EqualTo(AbilityFailure.InsufficientMana));
            Assert.That(budget.Mana, Is.EqualTo(59));
            Assert.That(world.Applies, Is.Zero);
            Assert.That(world.Disposals, Is.EqualTo(1));

            budget.RestoreMana(60);
            world.BeforeCommit = null;
            Assert.That(Start(2, reserve: 28, tick: 7), Is.EqualTo(AbilityFailure.None));
            Assert.That(casts.Step(13, "lake", Vector3.one), Is.EqualTo(AbilityFailure.None));
            Assert.That(budget.Mana, Is.EqualTo(28));
        }

        [Test]
        public void InterruptDuringPreparationReturnsTheLeaseWithoutPayment()
        {
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
            world.BeforeCommit = casts.Interrupt;
            Assert.That(casts.Step(6, "lake", Vector3.one), Is.EqualTo(AbilityFailure.Cancelled));
            Assert.That(world.Applies, Is.Zero);
            Assert.That(world.Disposals, Is.EqualTo(1));
            Assert.That(budget.Mana, Is.EqualTo(60));
        }

        [Test]
        public void RecoveryReplayAndReloadPreserveOneReleaseAndExactCooldown()
        {
            var released = new List<BurstRelease>();
            casts.Released += released.Add;
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
            Assert.That(Start(1, reserve: 1), Is.EqualTo(AbilityFailure.InvalidRequest));
            Assert.That(casts.Step(6, "lake", Vector3.up), Is.EqualTo(AbilityFailure.None));
            Assert.That(released.Count, Is.EqualTo(1));
            Assert.That(released[0].Plan.Origin, Is.EqualTo(Vector3.up));
            Assert.That(casts.InRecovery, Is.True);
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
            var snapshot = casts.Capture();
            var cooldowns = new List<(string SkillId, long ReadyTick)>();
            budget.CollectCooldowns(6, cooldowns);
            Assert.That(cooldowns, Is.EqualTo(new[] { ("practice.burst", 186L) }));

            var restored = NewCasting(Caster, budget, new BurstTestGate(), world);
            restored.Released += released.Add;
            Assert.That(restored.TryRestore(6, snapshot), Is.True);
            Assert.That(restored.InRecovery, Is.True);
            Assert.That(restored.TryStart(Key(1), element.Id, method.Id, 6, 0), Is.EqualTo(AbilityFailure.None));
            restored.Interrupt();
            Assert.That(restored.TryStart(Key(2), element.Id, method.Id, 185, 0), Is.EqualTo(AbilityFailure.Cooldown));
            Assert.That(restored.TryStart(Key(2), element.Id, method.Id, 186, 0), Is.EqualTo(AbilityFailure.None));
            Assert.That(released.Count, Is.EqualTo(1));
            Assert.That(world.Applies, Is.EqualTo(1));
            Assert.That(budget.Mana, Is.EqualTo(28));
        }

        [Test]
        public void TwoIncarnationsAndTwoActorsCanReuseASequenceWithIndependentBudgets()
        {
            foreach (var subject in new[] { new SubjectRef(SubjectKind.Agent, Caster.InstanceId, 2),
                new SubjectRef(SubjectKind.Agent, "guard", 1) })
            {
                var otherBudget = new AbilityBudget(60, 0, 0);
                var other = NewCasting(subject, otherBudget, gate, world);
                var key = new ActionExecutionId(subject, 1);
                Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
                Assert.That(other.TryStart(key, element.Id, method.Id, 0, 0), Is.EqualTo(AbilityFailure.None));
                other.Step(6, "lake", Vector3.left);
                Assert.That(otherBudget.Mana, Is.EqualTo(28));
            }
            casts.Step(6, "lake", Vector3.right);
            Assert.That(world.Applies, Is.EqualTo(3));
        }

        [Test]
        public void WindUpRestoresAsCancelledAndAnUnsupportedOwnerVersionIsRejected()
        {
            Assert.That(Start(1), Is.EqualTo(AbilityFailure.None));
            var saved = casts.Capture();
            var loaded = NewCasting(Caster, budget, new BurstTestGate(), world);
            Assert.That(loaded.TryRestore(4, new BurstCastingSnapshot(1, 0, Array.Empty<BurstCastRecord>(), 2)),
                Is.False);
            Assert.That(loaded.TryRestore(4, saved), Is.True);
            Assert.That(loaded.Step(6, "lake", Vector3.one), Is.EqualTo(AbilityFailure.None));
            Assert.That(loaded.TryStart(Key(1), element.Id, method.Id, 6, 0), Is.EqualTo(AbilityFailure.StaleHandle));
            Assert.That(world.Opens, Is.Zero);
            Assert.That(budget.Mana, Is.EqualTo(60));
        }

        private BurstCasting NewCasting(SubjectRef subject, AbilityBudget resources, BurstTestGate actionGate,
            IBurstPreparation preparation, bool unlocked = true) =>
            new(subject, resources, actionGate, _ => element, _ => method, (_, _) => unlocked, _ => true, preparation);

        private AbilityFailure Start(long number, float reserve = 0, long tick = 0) =>
            casts.TryStart(Key(number), element.Id, method.Id, tick, reserve);
        private static ActionExecutionId Key(long number) => new(Caster, number);

        private T Create<T>(string id) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            if (id != null) Set(asset, "id", id);
            return asset;
        }

        internal static void Set(object asset, string field, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            for (Type type = asset.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetField(field, flags | BindingFlags.DeclaredOnly);
                if (property == null) continue;
                property.SetValue(asset, value);
                return;
            }
            throw new MissingFieldException(asset.GetType().Name, field);
        }
    }
}
