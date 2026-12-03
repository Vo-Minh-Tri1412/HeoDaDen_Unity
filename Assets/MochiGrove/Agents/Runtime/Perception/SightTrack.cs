using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class SightTrack
    {
        internal string Id { get; }
        internal long Tick { get; private set; }
        internal long SampleTick { get; private set; }
        internal long ExpiresTick { get; private set; }
        internal long LostTick { get; private set; }
        internal double Detection { get; private set; }
        internal long DwellTicks { get; private set; }
        internal SightMeasurement Measurement { get; private set; }
        internal AgentDetail Detail { get; private set; }
        internal AgentWorldPoint? LastSeen { get; private set; }
        internal float LastUncertaintyMeters { get; private set; }
        internal bool Attentive { get; private set; }
        internal bool PublishedSight { get; set; }
        internal bool PublishedIdentity { get; set; }
        internal SightEvidenceProfile Evidence { get; private set; }
        internal AgentId Observer { get; }
        internal IReadOnlyList<PerceivedSignal> Signals { get; set; } = Array.Empty<PerceivedSignal>();
        internal IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();

        internal SightTrack(string id, AgentId observer, long tick)
        {
            Id = id;
            Observer = observer;
            Tick = SampleTick = ExpiresTick = LostTick = tick;
        }

        internal SightTrack(in PerceptionTrackSnapshot row)
        {
            Id = row.TrackId;
            Observer = row.ObserverId;
            Tick = SampleTick = ExpiresTick = row.Tick;
            LostTick = row.LostTick >= 0 ? row.LostTick : row.Tick;
            Detection = row.Detection;
            LastSeen = row.LastSeen;
            LastUncertaintyMeters = row.UncertaintyMeters;
            Attentive = row.Attentive;
            PublishedSight = row.PublishedSight;
            PublishedIdentity = row.PublishedIdentity;
        }

        internal SightStatus StatusAt(long tick) =>
            SampleTick <= tick && tick < ExpiresTick ? Measurement.Status : SightStatus.Unknown;

        internal double DetectionAt(long tick, PerceptionProfile profile)
        {
            long positiveTicks = Measurement.Status == SightStatus.Visible
                ? Math.Max(0, Math.Min(tick, ExpiresTick) - Tick) : 0;
            double rise = profile.RisePerSecond * (double)Measurement.Quality * positiveTicks * SimulationClock.StepSeconds;
            double decay = profile.DecayPerSecond * (double)(tick - Tick - positiveTicks) * SimulationClock.StepSeconds;
            return Math.Max(0, Math.Min(1, Detection + rise) - decay);
        }

        internal void Advance(long tick, PerceptionProfile profile, List<AgentEvidence> pending)
        {
            if (tick <= Tick) return;
            if (Measurement.Status == SightStatus.Visible)
            {
                long visibleUntil = Math.Min(tick, ExpiresTick);
                if (visibleUntil > Tick)
                {
                    ObserveThrough(visibleUntil, profile, pending);
                    if (QualifiesForDwell(profile)) DwellTicks += visibleUntil - Tick;
                    if (DetectionAt(visibleUntil, profile) >= profile.EnterAttention) Attentive = true;
                }

                if (tick >= ExpiresTick)
                {
                    LostTick = ExpiresTick;
                    if (tick > ExpiresTick) DwellTicks = 0;
                }
            }

            Detection = DetectionAt(tick, profile);
            Attentive = Attentive ? Detection >= profile.ExitAttention : Detection >= profile.EnterAttention;
            Tick = tick;
        }

        internal void Apply(long tick, long expiresTick, in SightMeasurement measurement, AgentDetail detail,
            in AgentWorldPoint point, in SightEvidenceProfile evidence, PerceptionProfile profile)
        {
            bool continuous = Measurement.Status == SightStatus.Visible &&
                (LostTick < 0 || tick == ExpiresTick);
            if (!continuous || !QualifiesForDwell(profile) ||
                !Evidence.RecognizableSubject.Equals(evidence.RecognizableSubject))
                DwellTicks = 0;
            SampleTick = tick;
            ExpiresTick = expiresTick;
            Measurement = measurement;
            Detail = detail;
            Evidence = evidence;
            if (!QualifiesForDwell(profile)) DwellTicks = 0;
            if (measurement.Status == SightStatus.Visible)
            {
                LastSeen = point;
                LastUncertaintyMeters = evidence.UncertaintyMeters;
                LostTick = -1;
            }
            else if (continuous)
            {
                LostTick = tick;
            }
        }

        internal void Invalidate(long tick, List<AgentEvidence> pending)
        {
            // A commit at this tick closes same-tick evidence that has not reached the publication phase.
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var fact = pending[i];
                if (fact.ObservedTick != tick || fact.Channel != StimulusChannel.Sight ||
                    !fact.ObservationId.StartsWith(Id, StringComparison.Ordinal) ||
                    fact.ObservationId.Length <= Id.Length || fact.ObservationId[Id.Length] != ':')
                    continue;
                if (fact.Kind == AgentEvidenceKind.ConfirmedSighting) PublishedIdentity = false;
                else if (fact.Kind == AgentEvidenceKind.UnidentifiedSight) PublishedSight = false;
                pending.RemoveAt(i);
            }
            ExpiresTick = tick;
            Measurement = default;
            if (LostTick < 0) LostTick = tick;
            DwellTicks = 0;
            ClearProjection();
        }

        internal void ClearProjection()
        {
            Signals = Array.Empty<PerceivedSignal>();
            Tags = Array.Empty<string>();
        }

        internal bool CanRetire(long tick, PerceptionProfile profile) =>
            LostTick >= 0 && tick - LostTick >= profile.ContinuityTicks && Detection <= 0;

        internal bool Recognizes(PerceptionProfile profile) =>
            QualifiesForDwell(profile) && DwellTicks >= RequiredDwell(profile);

        internal void ObserveThrough(long tick, PerceptionProfile profile, List<AgentEvidence> pending)
        {
            if (Detail != AgentDetail.Near || !AppraisalReadings.IsId(Evidence.EvidenceTypeId) ||
                LastSeen is not AgentWorldPoint point)
                return;

            double gainPerTick = profile.RisePerSecond * (double)Measurement.Quality * SimulationClock.StepSeconds;
            double threshold = Math.Max(profile.EnterAttention, Evidence.MinimumDetection);
            long sightDelay = gainPerTick > 0
                ? DelayToThreshold(threshold - Detection, gainPerTick) : long.MaxValue;
            if (!PublishedSight && Measurement.PrimaryQuality >= Evidence.MinimumPrimaryQuality &&
                sightDelay <= tick - Tick)
            {
                long observedTick = Tick + sightDelay;
                var fact = CreateFact(AgentEvidenceKind.UnidentifiedSight, default, point, observedTick,
                    profile, DetectionAt(observedTick, profile));
                pending.Add(fact);
                PublishedSight = true;
            }

            if (!PublishedIdentity && QualifiesForDwell(profile))
            {
                long identityDelay = Math.Max(0, RequiredDwell(profile) - DwellTicks);
                if (identityDelay <= tick - Tick)
                {
                    long observedTick = Tick + identityDelay;
                    pending.Add(CreateFact(AgentEvidenceKind.ConfirmedSighting, Evidence.RecognizableSubject,
                        point, observedTick, profile, Measurement.PrimaryQuality));
                    PublishedIdentity = true;
                }
            }
        }

        private bool QualifiesForDwell(PerceptionProfile profile) => Detail == AgentDetail.Near &&
            Measurement.PrimaryQuality > 0 && Measurement.PrimaryQuality >= profile.RecognitionQuality &&
            Evidence.RecognizableSubject.IsValid;

        private static long RequiredDwell(PerceptionProfile profile)
        {
            // Convert through float precision so authored values such as 0.2 s resolve to 12 ticks.
            float ticks = (float)((double)profile.Senses.identificationSeconds * SimulationClock.TicksPerSecond);
            return DelayToThreshold(ticks, 1);
        }

        private static long DelayToThreshold(double remaining, double perTick)
        {
            double delay = Math.Ceiling(remaining / perTick - 1e-7);
            return delay >= long.MaxValue ? long.MaxValue : Math.Max(0, (long)delay);
        }

        private AgentEvidence CreateFact(AgentEvidenceKind kind, AgentId subject, in AgentWorldPoint point,
            long tick, PerceptionProfile profile, double confidence) =>
            new(Id + ":" + kind, kind, Evidence.EvidenceTypeId, Observer, subject, point,
                Evidence.UncertaintyMeters, StimulusChannel.Sight, (float)confidence, tick,
                tick + Math.Min(profile.EvidenceLifetimeTicks, long.MaxValue - tick));
    }
}
