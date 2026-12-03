using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using UnityEngine;

namespace MochiGrove.Audio.Tests.EditMode
{
    internal static class AcousticFixture
    {
        public static readonly AgentWorldPoint Origin = new("island", Vector3.zero);
        public static readonly AgentId Actor = new("agent");
        public static readonly SubjectRef Subject = new(SubjectKind.Agent, Actor.Value, 1);
        public static readonly AcousticCurve Linear = new((0, 0), (1, 1));
        public static readonly AcousticCurve Constant = new((0, 1));
        public static readonly AcousticCurve Silent = new((0, 0));
        public static readonly AcousticCurve Load = new((0, 1), (1, 1.2f));

        public static AcousticProfile Pulse(string id, string cue, float intensity = 1, float reference = 1,
            AcousticCurve curve = null) => new(id, "noise", cue, 16, 60, intensity, reference, curve ?? Linear);

        public static AcousticProfile Loop(string id, string cue, bool background = false) =>
            new(id, background ? "noise.background" : "noise", cue, 16, 61, 1, 1, Linear, 30, background);

        // TODO(author) Confirm cue audition, placeholder material/biome IDs and acoustic tuning.
        public static AcousticCatalog Catalog()
        {
            var profiles = new List<AcousticProfile>
            {
                Pulse("grass", "move.footstep.grass"), Pulse("stone", "move.footstep.stone"),
                Pulse("hoof", "mount.hoof.stone"), Pulse("water_step", "move.footstep.water"),
                Pulse("flesh", "combat.hit_flesh"), Pulse("armor", "combat.hit_armor"),
                Pulse("splash", "magic.impact.water", reference: 8),
                Pulse("roar", "titan.vocal_search"), Pulse("alarm", "witness.alert_guard"),
                Pulse("freeze", "magic.river_freeze", curve: Silent), Loop("burning", "magic.campfire_loop"),
                Loop("day", "amb.plains_day", true), Loop("night", "amb.plains_night", true),
                Loop("snow", "amb.snow_wind", true), Loop("rain", "amb.river_water", true)
            };
            foreach (string element in new[] { "fire", "water", "wind", "ice", "earth", "light", "shadow" })
            {
                profiles.Add(Pulse("cast." + element, "magic.cast." + element));
                profiles.Add(Pulse("world." + element, "magic.impact." + element));
            }

            var footfalls = new[]
            {
                new FootfallDefinition("shoe", null, null, null, 0, "grass", .55f, 1, Linear, Load, 1.35f),
                new FootfallDefinition("shoe", "grass", "creep", null, 0, "grass", .30f, .60f, Linear, Load, 1.35f),
                new FootfallDefinition("shoe", "stone", "run", null, 0, "stone", .85f, 1.2f, Linear, Load, 1.35f),
                new FootfallDefinition("shoe", "water", null, null, 0, "water_step", .55f, .8f, Linear, Load, 1.35f),
                new FootfallDefinition("hoof", "stone", null, null, 0, "hoof", .85f, 1.2f, Linear, Load, 1.35f)
            };

            var impacts = new[]
            {
                new ImpactDefinition("melee", "steel", "flesh", true, "flesh", ImpactSeverityUnit.ImpactPoints, .5f),
                new ImpactDefinition("melee", "steel", "armor", true, "armor", ImpactSeverityUnit.ImpactPoints, 1),
                new ImpactDefinition("melee", "steel", "stone", true, "stone", ImpactSeverityUnit.ImpactPoints, .8f),
                new ImpactDefinition("drop", "stone", "water", false, "splash", ImpactSeverityUnit.Joules, 1)
            };
            var ambience = new[]
            {
                new AmbienceDefinition(null, null, 0, 0, 0, "day", Constant),
                new AmbienceDefinition("plains", null, 6, 18, 0, "day", Constant),
                new AmbienceDefinition("plains", null, 18, 6, 0, "night", Constant),
                new AmbienceDefinition("snow", null, 0, 0, 0, "snow", Constant),
                new AmbienceDefinition("plains", "rain", 0, 0, 1, "rain", Linear)
            };

            return new AcousticCatalog(profiles, footfalls, impacts, ambience, 64);
        }

        public static AcousticRuntime CreateAudio(IAgentTraceField field, long restoredThrough = -1) =>
            new(Catalog(), field, "world", "attempt", restoredThrough);

        public static GroundContact Contact(string surface, int ordinal = 0, long tick = 1) =>
            new(new ActionEffectKey(new ActionExecutionId(Subject, 12), "step", ordinal, null),
                Origin.RegionId, ordinal == 0 ? "left" : "right", surface, Origin.Position, tick);

        public static LocomotionRead Move(string gait, float horizontalSpeed, bool supported = true, long tick = 1) =>
            new(Subject, "stance", gait, new Vector3(horizontalSpeed, 30, 0), supported, 0, tick);

        public static AcousticSourceRead Source(string occurrence, string profile, long tick,
            float magnitude = 1, AgentWorldPoint? point = null) =>
            new(occurrence, profile, point ?? Origin, Actor, magnitude, 0, tick);

        public static AcousticAmbienceRead Ambience(long tick, float hour, string weather = null,
            float intensity = 0, float blend = 0) =>
            new("valley", "plains", blend == 0 ? null : "snow", weather, Origin, blend, hour, intensity, tick);

        public static List<AgentTraceCandidate> Hear(AgentTraceField field, long tick)
        {
            var results = new List<AgentTraceCandidate>();
            field.CollectCandidates(new AgentTraceQuery(Origin, 32, StimulusChannel.Hearing, tick, 16),
                TraceQueryLane.Local, results);
            return results;
        }
    }
}
