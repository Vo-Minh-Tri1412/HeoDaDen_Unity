using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Food;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode.Food
{
    internal sealed class FoodFixture
    {
        internal static readonly Guid Attempt = new("b17a5f7e-013e-4e02-9ca9-443d1ed59763");
        internal static readonly SubjectRef Player = new(SubjectKind.Agent, "tuxedo", 0);
        internal static readonly SubjectRef Hunter = new(SubjectKind.Agent, "fixture-wildlife", 0);
        internal static readonly SubjectRef Tabby = new(SubjectKind.Agent, "tabby", 0);
        internal static readonly SubjectRef Body = new(SubjectKind.Body, "fixture-body", 0);
        internal static readonly Guid Tool = new("d29a191c-aa3a-4f0a-b28e-54d7c551e640");

        internal readonly FoodTestWorld World = new();
        internal readonly Dictionary<SubjectRef, ActionCoordinator> Actors = new()
        {
            [Player] = new(), [Hunter] = new(), [Tabby] = new()
        };
        internal readonly List<FoodCommitted> Facts = new();
        internal readonly List<FoodStageChanged> Stages = new();
        internal readonly List<FoodTrace> Traces = new();
        internal readonly FoodDefinitions Definitions;
        internal FoodActions Food { get; private set; }

        internal FoodFixture(int rowCount = 1, int portionsPerRow = 1, FoodRate cook = null, FoodRate burn = null,
            FoodRate age = null, FoodRate carcassAge = null)
        {
            // TODO(author): profile and timings are deterministic prototype values for the fixture.
            var freshness = age ?? new FoodRate(new FoodRatePoint(-4, 1.0 / 28800), new FoodRatePoint(18, 1.0 / 7200));
            var scent = new FoodTraceSpec(0.4, 22, 70);
            var portion = new FoodDefinition("fixture-food", "fixture-item", freshness,
                cook ?? new FoodRate(55, new FoodRatePoint(55, 0.4)),
                burn ?? new FoodRate(95, new FoodRatePoint(95, 0.5), new FoodRatePoint(110, 2)),
                Constant(1), scent, scent, scent, new FoodTraceSpec(0.9, 22, 70),
                new FoodTraceSpec(0.4, 24, 70), new FoodTraceSpec(0.8, 24, 70));
            var rows = Enumerable.Range(0, rowCount)
                .Select(i => new CutRow(i, 3, 1.4, "fixture-cut", "fixture-blade", 1, "fixture-diet-wild",
                    0.4f, Enumerable.Repeat(portion.Id, portionsPerRow).ToArray())).ToArray();
            var harvest = new HarvestDefinition("fixture-yield", 1, carcassAge ?? Constant(0), scent,
                new FoodTraceSpec(0.7, 14, 120), new FoodTraceSpec(0.5, 10, 20), rows);
            var human = new FoodDiet("fixture-diet-human", 2, 32, 0, 60, 25, 0.1, 3, 1, FoodStage.Cooked);
            var animal = new FoodDiet("fixture-diet-wild", 2, 0.3f, 0, 60, 25, 0, 0, 1, FoodStage.Raw);
            Definitions = new FoodDefinitions(new[] { portion }, new[] { harvest }, new[] { human, animal }, 5, 60);
            Food = new FoodActions(Attempt, 0, Definitions, Gate(), World);
            Observe();
        }

        internal ActionParticipation Gate() => new(subject => Actors.TryGetValue(subject, out var actor) ? actor : null);

        internal static FoodRate Constant(double rate) => new(new FoodRatePoint(18, rate));

        internal static SubjectRef PortionTarget(Guid portion) => new(SubjectKind.WorldObject, portion.ToString("D"), 0);

        internal static ActionEffectKey WorldKey(long number) =>
            new(new ActionExecutionId(new SubjectRef(SubjectKind.WorldObject, "fixture-hazard", 0), number),
                "fixture-world-effect", 0, null);

        internal HarvestSource Death(long number = 0, SubjectRef? body = null) =>
            new(body ?? Body, "fixture-yield", WorldKey(number), Food.Tick);

        internal FoodRequest Cut(long number = 0, SubjectRef? actor = null, Guid? tool = null, SubjectRef? body = null) =>
            new(new ActionExecutionId(actor ?? Player, number), FoodVerb.Butcher, body ?? Body, null,
                Guid.Empty, tool ?? Tool, Food.Tick);

        internal FoodRequest Feed(long number = 0) =>
            new(new ActionExecutionId(Hunter, number), FoodVerb.FeedOnCarcass, Body, null, Guid.Empty, Guid.Empty, Food.Tick);

        internal FoodRequest Use(Guid entry, FoodVerb verb = FoodVerb.Eat, long number = 1, SubjectRef? actor = null)
        {
            var recipient = verb == FoodVerb.Offer ? Tabby : (SubjectRef?)null;
            return new FoodRequest(new ActionExecutionId(actor ?? Player, number), verb,
                PortionTarget(World.Ledger[entry].Portion), recipient, entry, Guid.Empty, Food.Tick);
        }

        internal Guid Harvest()
        {
            Assert.That(Food.RegisterDeath(Death()), Is.EqualTo(FoodResult.Accepted));
            Assert.That(Food.Start(Cut()), Is.EqualTo(FoodResult.Accepted));
            Advance(3);
            return World.Ledger.Keys.Single();
        }

        internal void Reload()
        {
            var saved = Food.Capture();
            foreach (var actor in Actors.Values) actor.CancelAll();
            Food = FoodActions.Restore(saved, Definitions, Gate(), World);
            Observe();
        }

        internal void Advance(int ticks)
        {
            for (int i = 0; i < ticks; i++) Food.Step(Food.Tick + 1);
        }

        internal FoodRead Read(Guid portion)
        {
            Assert.That(Food.TryRead(portion, Food.Tick, out var read), Is.True);
            return read;
        }

        internal FoodResult Result(in FoodRequest request)
        {
            Assert.That(Food.TryResult(request.Execution, out var result), Is.True);
            return result;
        }

        private void Observe()
        {
            Food.Committed += Facts.Add;
            Food.Trace += Traces.Add;
            Food.StageChanged += Stages.Add;
        }
    }
}
