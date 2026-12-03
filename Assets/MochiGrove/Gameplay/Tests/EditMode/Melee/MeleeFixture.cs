using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Melee;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    internal sealed class MeleeFixture
    {
        internal static readonly SubjectRef A = new(SubjectKind.Agent, "a", 1);
        internal static readonly SubjectRef B = new(SubjectKind.Agent, "b", 1);
        internal static readonly SubjectRef C = new(SubjectKind.Agent, "c", 1);
        internal readonly MeleeFixtureWorld World = new();
        internal readonly MeleeFixtureGate Gate = new();
        internal readonly MeleeDefinitions Definitions;
        internal readonly MeleeCombat Combat;
        internal readonly List<HitResolved> Hits = new();
        internal readonly List<(ActionExecutionId execution, string definitionId, int sequence,
            MeleePhase phase, long startTick, long? endTick)> Phases = new();

        internal MeleeFixture(int parryTicks = 0, float guardUpkeep = 0, float balance = 50, float stunImpact = 26)
        {
            // TODO(author) SD2 tuning seeds used only by the fixtures.
            var resources = new MeleeResourceProfile("fixture.resource", 100, balance, 75, 10,
                (18, 45), (20, 30), 60, (new MeleeCurve((0, 1), (1, 2)), 1, 2),
                (6, stunImpact, 35), 6, 18, 30, 48);
            var slash = new MeleeImpactProfile("fixture.cut", MeleeChannel.Cut, 20, 24, true, false, "fixture.trace");
            var blunt = new MeleeImpactProfile("fixture.blunt", MeleeChannel.Blunt, 10, 12, true, false, "fixture.trace");
            var heavy = new MeleeImpactProfile("fixture.heavy", MeleeChannel.Blunt, 20, 20, true, false, "fixture.trace");
            var subdual = new MeleeImpactProfile("fixture.subdual", MeleeChannel.Blunt, 20, 24, false, false,
                "fixture.trace", ("fixture.wake", 1, 18, 0));
            var guard = new MeleeGuardProfile("guard", "fixture.hand", null, MeleeChannel.Blunt, 60,
                guardUpkeep, (8, parryTicks), (2, 0.4f, 0, 0));
            var outer = new MeleeCoverageProfile("outer", "metal", new[] { "fixture.part" },
                (-60, 120, false), (0.25f, 0.25f, 0.25f, 0.75f));
            var inner = new MeleeCoverageProfile("inner", "cloth", new[] { "fixture.part" },
                (-180, 360, true), (0.8f, 0.8f, 0.8f, 1));
            var coarse = new MeleeCoverageProfile("coarse", "coarse", Array.Empty<string>(), (-180, 360, true), (0.5f, 0.5f, 0.5f, 1));
            var moves = new[]
            {
                Move("slash", 22, 8, 31, 21, slash, 1),
                Move("punch", 14, 5, 23, 12, blunt, 1),
                Move("kick", 22, 6, 32, 20, heavy, 1),
                Move("swing", 1, 2, 3, 12, heavy, 2),
                Move("repeat", 1, 2, 3, 12, blunt, 1,
                    new[] { new MeleeWindow("first", 1, 2), new MeleeWindow("second", 2, 3) }),
                Move("capture", 1, 1, 3, 12, subdual, 1),
                new MeleeMove("step", MeleeIntentKind.Step, new ActionTiming(0, 1, 2, 0), 14, 0, null,
                    null, null, null, null, 1, false, default, default)
            };
            foreach (var move in moves)
            {
                var frames = new (Vector3, Vector3, Vector3, float)[move.Timing.MotionEnd + 1];
                if (move.Kind == MeleeIntentKind.Step)
                    for (int i = 1; i < frames.Length; i++) frames[i].Item1 = Vector3.right * 0.55f;
                World.Tracks.Add(move.Id, new MeleeTrack(move.Id, 0.1f, 0.6f, 0, frames));
            }
            Definitions = new MeleeDefinitions(moves, new[] { guard }, new[] { outer, inner, coarse },
                new[] { resources }, new[] { new MeleeLandingProfile("throw", blunt, 3, 2, 6) });
            Combat = new MeleeCombat(Definitions, Gate, World, World);
        }

        internal void Add(SubjectRef actor, float stamina = 1, float balance = 1, bool exact = true)
        {
            World.Actors.Add(actor, new MeleeFixtureActor { Exact = exact });
            Assert.That(Combat.Register(actor, "fixture.resource", stamina, balance), Is.True);
        }

        internal MeleeAdmission Submit(SubjectRef actor, long number, long tick, string move,
            MeleeIntentKind kind = MeleeIntentKind.Attack) =>
            Combat.Submit(Intent(actor, number, tick, move, kind));

        internal static MeleeIntent Intent(SubjectRef actor, long number, long tick, string move,
            MeleeIntentKind kind = MeleeIntentKind.Attack) =>
            new(new ActionExecutionId(actor, number), number, tick, kind, move, default, null);

        internal void Step(long tick) => Combat.Step(tick, Hits, Phases);

        internal void Advance(long first, long last)
        {
            for (long tick = first; tick <= last; tick++) Step(tick);
        }

        internal (float stamina, float staminaCap, float balance, float balanceCap, long reactionUntil) Resources(SubjectRef actor)
        {
            Assert.That(Combat.TryReadResources(actor, out var resources), Is.True);
            return resources;
        }

        internal static ContactRead Contact(SubjectRef? target, ContactKind kind = ContactKind.Part,
            ushort time = 100, string feature = "proxy", int priority = 0, bool behind = false) =>
            new(target, kind, time, priority, "fixture.contact.region", feature,
                kind == ContactKind.Part ? "fixture.part" : null, "flesh", (0, 1, 0),
                (0, 0, behind ? 1 : -1));

        internal static LandingRead Landing(long tick, SubjectRef recipient)
        {
            var key = new ImpactKey(new ActionExecutionId(A, 42), "landing", recipient, null);
            return new LandingRead(key, tick, "throw", 5, Contact(recipient));
        }

        private static MeleeMove Move(string id, int windup, int active, int recovery, float cost,
            MeleeImpactProfile impact, int cap, MeleeWindow[] windows = null)
        {
            int end = windup + active;
            return new MeleeMove(id, MeleeIntentKind.Attack, new ActionTiming(windup, end, end + recovery, 0),
                cost, 1, "fixture.capability", null, "fixture.hand", impact,
                windows ?? new[] { new MeleeWindow("hit", windup, end) }, cap, false,
                (6, end + 1, end + recovery, new[] { "step", "swing" }), (20, 0, 5), "fixture.miss");
        }
    }
}
