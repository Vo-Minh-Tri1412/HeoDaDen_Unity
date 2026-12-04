using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        internal const string SandboxNoise = "sandbox.noise";
        private const string AmbientNoise = "sandbox.ambient-noise";
        internal static readonly ProfilerMarker AcousticMarker = new("MochiGrove.Sandbox.Acoustics");
        private AcousticRuntime acoustics;
        private SandboxAcousticPath soundPath;
        private long soundSequence, nextSoundMaintenance, nextAmbienceSample, lastContactTick = -1;
        private int soundContactOrdinal;
        private string activeAmbience;
        private bool ambienceCommitted;
        private readonly Dictionary<string, (string Occurrence, Vector3 Point)> acousticLoops = new();
        private readonly List<AgentTrace> restoredAcousticLoops = new();
        private int activeFireSequence = -1;
        private const string CampfireCue = "magic.campfire_loop";
        internal bool HasSystemicAudio => acoustics != null;
        private long ambienceGeneration;
        private float distanceToNextHoof = 1.1f;

        private void BindSandboxAcoustics()
        {
            var cues = new List<(string Id, float Range)>();
            feedbackAudio?.CollectSpatialCues(cues);
            var profiles = new List<AcousticProfile>();
            var footfalls = new List<FootfallDefinition>();
            var impacts = new List<ImpactDefinition>();
            var pulse = new AcousticCurve((0, 0), (1, 1));
            var speed = new AcousticCurve((0, 0), (1.4f, .58f), (6, 1));
            var load = new AcousticCurve((0, 1), (1, 1.4f));
            // TODO(author): surface gains, load, audibility and fallback impact material.
            var materials = new Dictionary<string, float>(StringComparer.Ordinal)
            {
                ["snow"] = .68f, ["grass"] = .75f, ["dirt"] = .85f, ["stone"] = 1.1f,
                ["wood"] = 1.2f, ["ice"] = 1.05f, ["water"] = 1.3f, ["flesh"] = .8f
            };
            foreach (var (cue, range) in cues)
            {
                long refresh = cue is "magic.draw_loop" or "magic.channel_loop" or CampfireCue ? 20 : 0;
                profiles.Add(new AcousticProfile(cue, SandboxNoise, cue, range, 90, 1, 1, pulse, refresh));
                if (refresh != 0) continue;
                foreach (var material in materials)
                    impacts.Add(new ImpactDefinition(cue, "striker", material.Key, false, cue,
                        ImpactSeverityUnit.ImpactPoints, material.Value));
                const string stepPrefix = "move.footstep.";
                if (!cue.StartsWith(stepPrefix, StringComparison.Ordinal)) continue;
                string surface = cue.Substring(stepPrefix.Length);
                if (!materials.TryGetValue(surface, out float surfaceGain)) continue;
                foreach (var (gait, gain) in new[] { ("walk", .66f), ("run", .87f), ("sprint", 1f) })
                {
                    footfalls.Add(new FootfallDefinition("foot", surface, gait, null,
                        0, cue, gain, surfaceGain, speed, load, 1.5f));
                    footfalls.Add(new FootfallDefinition("foot", surface, gait, "crouch-sneak",
                        0, cue, gain * .42f, surfaceGain, speed, load, 1.5f));
                    footfalls.Add(new FootfallDefinition("hoof", surface, gait, null,
                        0, cue, Mathf.Min(1, gain + .15f), surfaceGain, speed, load, 1.5f));
                }
            }
            foreach (var cue in new[] { "amb.snow_wind", "amb.plains_night", "amb.plains_day" })
                profiles.Add(new AcousticProfile(cue, AmbientNoise, cue, 48, 180, .2f, 1, pulse, 60, background: true));
            var catalog = new AcousticCatalog(profiles, footfalls, impacts, Array.Empty<AmbienceDefinition>(), 256);
            soundPath = new SandboxAcousticPath((MissionField)field, blockers);
            acoustics = new AcousticRuntime(catalog, Session.TraceField, Session.TraceRegion, attemptId, AgentTick);
            acoustics.Emitted += PresentAcousticPulse;
            if (Session.Data.sandbox.fireUntil > Session.Data.clock)
            {
                activeFireSequence = Session.Data.sandbox.fireSequence;
                string occurrence = FireOccurrence(activeFireSequence);
                string traceId = acoustics.TraceIdFor(occurrence);
                Session.TraceField.CollectActive(Session.TraceRegion, AgentTick, restoredAcousticLoops);
                foreach (var trace in restoredAcousticLoops)
                    if (trace.TraceId == traceId)
                    {
                        acoustics.TryResumeSource(occurrence, CampfireCue, trace);
                        break;
                    }
                restoredAcousticLoops.Clear();
                acousticLoops[CampfireCue] = (occurrence, Session.Data.sandbox.firePosition);
            }
            soundSequence = 0;
        }

        private void RouteSpatialCue(CombatFeedbackEvent feedback, string cue)
        {
            if (feedback.Kind == FeedbackKind.Footstep || acoustics == null) return;
            using var sample = AcousticMarker.Auto();
            Vector3 point = feedback.Point == default ? actor.transform.position : feedback.Point;
            float intensity = Mathf.Clamp01(feedback.Intensity);
            if (feedback.Kind is FeedbackKind.Impact or FeedbackKind.DamageDealt or FeedbackKind.DamageTaken or FeedbackKind.Land)
            {
                string material = feedback.Kind is FeedbackKind.DamageTaken or FeedbackKind.DamageDealt ? "flesh" :
                    feedback.Collider && TrySurfaceCue(feedback.Collider.sharedMaterial ? feedback.Collider.sharedMaterial.name :
                        feedback.Collider.name, out var found) ? found : "stone";
                CommitWorldImpact(cue, point, material, intensity);
            }
            else
            {
                AgentId source = feedback.Kind is FeedbackKind.TitanFootstep or FeedbackKind.TitanSlam or
                    FeedbackKind.TitanWindup or FeedbackKind.TitanMiss ? new AgentId(titanSubject.InstanceId) : PlayerAgentId;
                acoustics.CommitSource(new AcousticSourceRead(NextSound(), cue, AgentPoint(point),
                    source, intensity, 0, AgentTick));
            }
        }

        internal void CommitWorldImpact(string cue, Vector3 point, string material, float magnitude, AgentId source = default)
        {
            if (acoustics == null) return;
            using var sample = AcousticMarker.Auto();
            if (!Array.Exists(FootstepSurfaces, surface => surface == material) && material != "flesh") material = "stone";
            acoustics.CommitImpact(new AcousticImpact(NextSound(), cue, "striker", material,
                AgentPoint(point), source, magnitude, AgentTick));
        }

        private string NextSound() => FormattableString.Invariant($"sandbox:{AgentTick}:{++soundSequence}");

        private void CommitAuthoredFootfall(GroundContact committed)
        {
            if (acoustics == null || !playerLocomotion.TryRead(TravellerSubject, committed.Tick, out var locomotion)) return;
            using var sample = AcousticMarker.Auto();
            long tick = AgentTick;
            var contact = new GroundContact(committed.Key, committed.RegionId,
                committed.PartId, committed.SurfaceId, committed.Position, tick);
            var gait = new LocomotionRead(locomotion.Subject, locomotion.StanceId, locomotion.GaitId,
                locomotion.LocalVelocity, locomotion.Supported, locomotion.GaitPhase01, tick);
            acoustics.CommitFootfall(contact, gait, new AcousticLoadRead("foot", inventory.Bag.CarriedMass, 40, 1),
                PlayerAgentId);
        }

        private void CommitPlayerFootfall(FootContact contact, string surface)
        {
            if (acoustics == null) return;
            long tick = AgentTick;
            Vector3 velocity = actor.Motor.LocalVelocity;
            var gait = new LocomotionRead(TravellerSubject, sneaking ? "crouch-sneak" : CarriesAgent ? "carry" : "stand",
                GaitForSpeed(velocity.magnitude), velocity, actor.Motor.Grounded, 0, tick);
            CommitSandboxFootfall(gait, contact.Side == FootSide.Left ? "left-foot" : "right-foot",
                surface, contact.Position, "foot", inventory.Bag.CarriedMass, 40);
        }

        private void CommitHorseFootfall()
        {
            if (acoustics == null || !horse || horseSpeed < .1f) return;
            distanceToNextHoof -= horseSpeed * (float)SimulationClock.StepSeconds;
            if (distanceToNextHoof > 0 || !((MissionField)field).TrySurface(horse.position, out var support)) return;
            distanceToNextHoof += horseSpeed >= 5 ? 1.1f : .75f;
            var gait = new LocomotionRead(HorseSubject, "stand", GaitForSpeed(horseSpeed),
                Vector3.forward * horseSpeed, true, 0, AgentTick);
            string surface = FootstepSurface(support.collider, support.point);
            float cargo = supplies.Ledger.CarriedMass(ExpeditionSupplies.HorseHolder) +
                (Mounted ? 65 + inventory.Bag.CarriedMass : 0);
            CommitSandboxFootfall(gait, "hoof", surface, support.point, "hoof", cargo, 150);
        }

        private static string GaitForSpeed(float speed) => speed >= 5 ? "sprint" : speed >= 3 ? "run" : "walk";

        private void CommitSandboxFootfall(in LocomotionRead gait, string part, string surface, Vector3 point,
            string contactKind, float carried, float fullLoad)
        {
            using var sample = AcousticMarker.Auto();
            long tick = AgentTick;
            if (lastContactTick != tick)
            {
                lastContactTick = tick;
                soundContactOrdinal = 0;
            }
            var key = new ActionEffectKey(new ActionExecutionId(gait.Subject, tick), "footfall", ++soundContactOrdinal, null);
            var contact = new GroundContact(key, Session.TraceRegion, part, surface, point, tick);
            acoustics.CommitFootfall(contact, gait, new AcousticLoadRead(contactKind, carried, fullLoad, 1),
                new AgentId(gait.Subject.InstanceId));
        }

        private void PresentAcousticPulse(SoundEmission emission)
        {
            if (featureLab && emission.Trace.KindId == SandboxNoise)
            {
                labSound = emission.Trace;
                labSoundCue = emission.CueStackId;
            }
            if (!emission.Sustained) PresentAcousticEmission(emission);
        }

        private void PresentAcousticEmission(SoundEmission emission)
        {
            if (!feedbackAudio || emission.Trace.KindId == AmbientNoise) return;
            var trace = emission.Trace;
            if (AcousticHearing.TrySample(trace, AgentPoint(view.Camera.transform.position), AgentTick, soundPath,
                    out _, out float transmission))
            {
                float volume = trace.Intensity * transmission;
                float range = trace.RangeMeters * (1 - trace.Cover01);
                if (emission.Sustained)
                    feedbackAudio.SetSpatialLoop(emission.CueStackId, trace.Location.Position, volume, range, true);
                else feedbackAudio.PlaySpatialCue(emission.CueStackId, trace.Location.Position, volume, range);
            }
        }

        private bool SampleAcousticTrace(AgentTrace trace, AgentWorldPoint ear, long tick, out AgentWorldPoint estimate,
            out float uncertainty, out float channelGain)
        {
            using var sample = AcousticMarker.Auto();
            estimate = trace.Location;
            uncertainty = 0;
            if (!AcousticHearing.TrySample(trace, ear, tick, soundPath, out float strength, out channelGain) || strength <= 0)
                return false;
            // Perception applies the listener’s authored uncertainty once.
            uncertainty = .8f;
            return true;
        }

        private void RouteSpatialLoop(string cue, Vector3 point, bool playing)
        {
            if (!playing)
            {
                if (acousticLoops.Remove(cue, out var previous)) acoustics.StopSource(previous.Occurrence, AgentTick);
                feedbackAudio?.SetSpatialLoop(cue, default, 0, 0, false);
                return;
            }

            if (acousticLoops.ContainsKey(cue)) return;
            var source = (NextSound(), point);
            acousticLoops.Add(cue, source);
            RefreshSpatialLoop(cue, source);
        }

        private void RefreshSpatialLoop(string cue, (string Occurrence, Vector3 Point) source)
        {
            Vector3 point = cue == "magic.draw_loop" || source.Point == default ? actor.transform.position : source.Point;
            float intensity = cue == CampfireCue ? .5f : .75f;
            if (acoustics.CommitSource(new AcousticSourceRead(source.Occurrence, cue, AgentPoint(point),
                cue == CampfireCue ? default : PlayerAgentId, intensity, 0, AgentTick)) is AcousticCommit.Committed or AcousticCommit.AlreadyCommitted &&
                acoustics.TryReadActiveLoop(acoustics.TraceIdFor(source.Occurrence), AgentTick, out var loop))
                PresentAcousticEmission(loop);
        }

        private static string FireOccurrence(int sequence) => FormattableString.Invariant($"campfire:{sequence}");

        private void StepSpatialLoops()
        {
            if (acoustics == null) return;
            var fire = Session.Data.sandbox;
            int sequence = fire.fireUntil > Session.Data.clock ? fire.fireSequence : -1;
            if (sequence != activeFireSequence)
            {
                RouteSpatialLoop(CampfireCue, default, false);
                activeFireSequence = sequence;
                if (sequence >= 0) acousticLoops.Add(CampfireCue, (FireOccurrence(sequence), fire.firePosition));
            }
            if (acousticLoops.Count == 0 || AgentTick % 20 != 0) return;
            using var sample = AcousticMarker.Auto();
            foreach (var loop in acousticLoops) RefreshSpatialLoop(loop.Key, loop.Value);
        }

        private void MaintainAcoustics()
        {
            if (acoustics == null || AgentTick < nextSoundMaintenance) return;
            using var sample = AcousticMarker.Auto();
            long tick = AgentTick;
            nextSoundMaintenance = tick + SimulationClock.TicksPerSecond;
            acoustics.RetireExpiredLoops(tick);
            Session.TraceField.RetireExpired(tick);
        }

        private void PresentAmbientAcoustics(Vector3 player, float hour, bool pursuing)
        {
            if (acoustics == null) return;
            bool snow = field.Progress(player) < .5f;
            bool night = hour < 6 || hour >= 19;
            string cue = snow ? "amb.snow_wind" : night ? "amb.plains_night" : "amb.plains_day";
            if (cue != activeAmbience || AgentTick >= nextAmbienceSample)
            {
                using var sample = AcousticMarker.Auto();
                if (cue != activeAmbience)
                {
                    if (activeAmbience != null) acoustics.StopSource("ambience:" + ambienceGeneration, AgentTick);
                    ambienceGeneration = AgentTick;
                    activeAmbience = cue;
                }
                nextAmbienceSample = AgentTick + SimulationClock.TicksPerSecond;
                ambienceCommitted = acoustics.CommitSource(new AcousticSourceRead("ambience:" + ambienceGeneration, cue,
                    AgentPoint(player), default, sandbox.IsFoggy ? .8f : 1, 0, AgentTick)) is
                    AcousticCommit.Committed or AcousticCommit.AlreadyCommitted;
            }
            feedbackAudio?.SetArea(snow, night, pursuing, ambienceCommitted);
        }
    }
}
