using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;

namespace MochiGrove.Audio.Runtime
{
    /// <summary>One simulation session. The owner submits committed facts in tick and owner order.</summary>
    public sealed partial class AcousticRuntime : IAcousticEvents
    {
        private readonly AcousticCatalog catalog;
        private readonly IAgentTraceField traces;
        private readonly string sessionScope;
        private readonly Dictionary<string, (object Payload, AcousticCommit Result)> receipts = new(StringComparer.Ordinal);
        private readonly Dictionary<string, (SoundEmission Emission, string ProfileId)> active = new(StringComparer.Ordinal);
        private readonly HashSet<string> activePulses = new(StringComparer.Ordinal);
        private readonly SortedSet<(long Expiry, string Id)> pulseOrder = new(
            Comparer<(long Expiry, string Id)>.Create((a, b) => a.Expiry == b.Expiry
                ? StringComparer.Ordinal.Compare(a.Id, b.Id) : a.Expiry.CompareTo(b.Expiry)));
        private long tick = -1;
        private long sealedTick;

        public event Action<SoundEmission> Emitted;
        public event Action<SoundEnded> Ended;

        public AcousticRuntime(AcousticCatalog catalog, IAgentTraceField traces, string worldId, string attemptId,
            long restoredThroughTick = -1)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.traces = traces ?? throw new ArgumentNullException(nameof(traces));
            if (!AcousticValue.Id(worldId) || !AcousticValue.Id(attemptId) || restoredThroughTick < -1)
                throw new ArgumentException("Invalid acoustic session scope.");

            sessionScope = "sd8:" + AcousticIdentity.Encode(worldId, attemptId);
            sealedTick = restoredThroughTick;
        }

        public void SealTick(long throughTick)
        {
            if (throughTick < sealedTick || throughTick < tick)
                throw new ArgumentOutOfRangeException(nameof(throughTick));
            if (pendingAmbience.HasValue)
                throw new InvalidOperationException("Cannot seal a tick with an incomplete ambience commit.");
            sealedTick = throughTick;
            receipts.Clear();
        }

        public string TraceIdFor(string occurrenceId)
        {
            if (!AcousticValue.Id(occurrenceId)) throw new ArgumentException("Invalid occurrence ID.", nameof(occurrenceId));
            return sessionScope + AcousticIdentity.Encode("source", occurrenceId);
        }

        public AcousticCommit CommitFootfall(in GroundContact contact, in LocomotionRead locomotion,
            in AcousticLoadRead load, AgentId source)
        {
            var point = new AgentWorldPoint(contact.RegionId, contact.Position);
            if (!AcousticValue.Point(point) || !source.IsValid || !AcousticValue.Id(contact.PartId) ||
                !AcousticValue.OptionalId(contact.SurfaceId) ||
                !AcousticValue.Id(load.ContactKindId) || !AcousticValue.NonNegative(load.CarriedKg) ||
                !AcousticValue.NonNegative(load.FullLoadKg) || load.FullLoadKg == 0 ||
                !AcousticValue.InRange(load.GearGain, 2))
                return AcousticCommit.Rejected;

            string id;
            try { id = TraceIdFor(AcousticIdentity.Effect(contact.Key)); }
            catch (ArgumentException) { return AcousticCommit.Rejected; }

            var payload = (contact, locomotion, load, source);
            if (TryReplay(id, contact.Tick, payload, out var prior)) return prior;
            if (locomotion.Tick != contact.Tick) return AcousticCommit.Unavailable;
            if (!AcousticValue.Finite(locomotion.LocalVelocity) ||
                !locomotion.Subject.Equals(contact.Key.Execution.Driver)) return AcousticCommit.Rejected;
            if (!locomotion.Supported) return Remember(id, payload, AcousticCommit.Quiet);

            var row = catalog.Footfall(load.ContactKindId, contact.SurfaceId, locomotion.GaitId, locomotion.StanceId);
            if (row == null) return AcousticCommit.Rejected;
            var velocity = locomotion.LocalVelocity;
            double speed = Math.Sqrt((double)velocity.x * velocity.x + (double)velocity.z * velocity.z);
            double loadGain = Math.Min(row.MaxLoadGain,
                (double)row.LoadGain.Sample((double)load.CarriedKg / load.FullLoadKg) * load.GearGain);
            float intensity = AcousticValue.Unit(row.GaitBase * (double)row.SpeedGain.Sample(speed) *
                row.SurfaceGain * loadGain);
            return Commit(id, payload, catalog.Profile(row.ProfileId), point, source, intensity, 0);
        }

        public AcousticCommit CommitImpact(in AcousticImpact impact)
        {
            if (!AcousticValue.Id(impact.OccurrenceId) || !AcousticValue.Point(impact.Point) ||
                !AcousticValue.NonNegative(impact.Severity)) return AcousticCommit.Rejected;
            string id = TraceIdFor(impact.OccurrenceId);
            if (TryReplay(id, impact.Tick, impact, out var prior)) return prior;
            if (!catalog.TryImpact(impact.ImpactProfileId, impact.FirstMaterialId, impact.SecondMaterialId, out var row))
                return AcousticCommit.Rejected;

            var profile = catalog.Profile(row.ProfileId);
            float intensity = AcousticValue.Unit(profile.SourceIntensity(impact.Severity) * (double)row.MaterialGain);
            return Commit(id, impact, profile, impact.Point, impact.Source, intensity, 0);
        }

        public AcousticCommit CommitSource(in AcousticSourceRead source) =>
            CommitSource(source, source, canEmit: true);

        /// <summary>Body provides vocal capability at the committed call tick.</summary>
        public AcousticCommit CommitCall(in AcousticSourceRead source, bool canVocalize)
        {
            if (!source.Source.IsValid || !catalog.TryProfile(source.ProfileId, out var profile) || profile.Sustained)
                return AcousticCommit.Rejected;
            return CommitSource(source, (source, canVocalize), canVocalize);
        }

        private AcousticCommit CommitSource(in AcousticSourceRead source, object payload, bool canEmit)
        {
            if (!AcousticValue.Id(source.OccurrenceId) || !AcousticValue.Point(source.Point) ||
                !AcousticValue.NonNegative(source.Magnitude) || !AcousticValue.InRange(source.IntrinsicCover01, 1))
                return AcousticCommit.Rejected;
            string id = TraceIdFor(source.OccurrenceId);
            if (TryReplay(id, source.Tick, payload, out var prior)) return prior;
            if (!catalog.TryProfile(source.ProfileId, out var profile)) return AcousticCommit.Rejected;
            if (!canEmit) return Remember(id, payload, AcousticCommit.Quiet);
            return Commit(id, payload, profile, source.Point, source.Source,
                profile.SourceIntensity(source.Magnitude), source.IntrinsicCover01);
        }

        public AcousticCommit StopSource(string occurrenceId, long stopTick)
        {
            if (!AcousticValue.Id(occurrenceId)) return AcousticCommit.Rejected;
            string id = TraceIdFor(occurrenceId);
            string receiptId = AcousticIdentity.Encode("stop", id);
            if (TryReplay(receiptId, stopTick, occurrenceId, out var prior)) return prior;
            if (!active.ContainsKey(id)) return AcousticCommit.Rejected;
            if (!Remove(id)) return AcousticCommit.Rejected;
            Remember(receiptId, occurrenceId, AcousticCommit.Committed);
            Ended?.Invoke(new SoundEnded(id, tick));
            return AcousticCommit.Committed;
        }

        /// <summary>Resume a loop after its owner and C05 restore the same active trace. No pulse is replayed.</summary>
        public bool TryResumeSource(string occurrenceId, string profileId, in AgentTrace restored)
        {
            return AcousticValue.Id(occurrenceId) && restored.TraceId == TraceIdFor(occurrenceId) &&
                TryResume(profileId, restored);
        }

        /// <summary>Read a live loop for presenter rebind, including after checkpoint restore.</summary>
        public bool TryReadActiveLoop(string traceId, long atTick, out SoundEmission emission)
        {
            emission = default;
            if (pendingAmbience.HasValue || traceId == null || !active.TryGetValue(traceId, out var lease) ||
                atTick < lease.Emission.Trace.RefreshedTick || atTick >= lease.Emission.Trace.ExpiresTick)
                return false;
            emission = lease.Emission;
            return true;
        }

        private bool TryResume(string profileId, in AgentTrace restored)
        {
            if (tick != -1 || !catalog.TryProfile(profileId, out var profile) || !profile.Sustained ||
                restored.KindId != profile.TraceKindId || restored.Channels != StimulusChannel.Hearing ||
                restored.RefreshedTick > sealedTick || restored.ExpiresTick <= sealedTick)
                return false;
            return active.TryAdd(restored.TraceId, (new SoundEmission(restored, profile.CueStackId, true), profile.Id));
        }

        private AcousticCommit Commit(string id, object payload, AcousticProfile profile, in AgentWorldPoint point,
            AgentId source, float intensity, float cover)
        {
            var result = Publish(id, profile, point, source, intensity, cover, out var emitted);
            bool ended = result == AcousticCommit.Quiet && active.ContainsKey(id);
            if (ended && !Remove(id)) return AcousticCommit.Rejected;
            if (result is AcousticCommit.Committed or AcousticCommit.Quiet)
                Remember(id, payload, result);
            if (ended) Ended?.Invoke(new SoundEnded(id, tick));
            if (emitted.HasValue) Emitted?.Invoke(emitted.Value);
            return result;
        }

        private AcousticCommit Publish(string id, AcousticProfile profile, in AgentWorldPoint point,
            AgentId source, float intensity, float cover, out SoundEmission? emitted)
        {
            emitted = null;
            if (activePulses.Contains(id)) return AcousticCommit.Rejected;
            bool continued = active.TryGetValue(id, out var lease);
            var previous = lease.Emission.Trace;
            if (continued && (lease.ProfileId != profile.Id || !source.Equals(previous.Source)))
                return AcousticCommit.Rejected;
            if (intensity == 0) return AcousticCommit.Quiet;

            if (continued && tick >= previous.ExpiresTick) return AcousticCommit.Rejected;
            if (continued && tick - previous.RefreshedTick < profile.RefreshTicks &&
                previous.Location.Equals(point) && previous.Intensity == intensity && previous.Cover01 == cover)
                return AcousticCommit.Committed;
            if (profile.LifetimeTicks > long.MaxValue - tick) return AcousticCommit.Rejected;

            var trace = new AgentTrace(id, profile.TraceKindId, point, source,
                continued ? previous.CreatedTick : tick, tick, tick + profile.LifetimeTicks,
                StimulusChannel.Hearing, intensity, profile.RangeMeters, cover);
            if (!traces.TryPublish(trace)) return AcousticCommit.Rejected;

            var emission = new SoundEmission(trace, profile.CueStackId, profile.Sustained);
            if (profile.Sustained)
                active[id] = (emission, profile.Id);
            else
            {
                activePulses.Add(id);
                pulseOrder.Add((trace.ExpiresTick, id));
            }
            emitted = emission;
            return AcousticCommit.Committed;
        }

        private bool Remove(string id)
        {
            var previous = active[id].Emission.Trace;
            if (tick < previous.ExpiresTick && !traces.TryRemove(id, tick)) return false;
            active.Remove(id);
            return true;
        }

        private bool TryReplay(string id, long sampleTick, object payload, out AcousticCommit result)
        {
            result = AcousticCommit.Rejected;
            if (pendingAmbience is { } pending &&
                (id != pending.Anchor || !Equals(payload, pending.Sample))) return true;
            if (sampleTick <= sealedTick || sampleTick < tick) return true;
            if (sampleTick > tick)
            {
                tick = sampleTick;
                receipts.Clear();
                while (pulseOrder.Count > 0 && pulseOrder.Min.Expiry <= tick)
                {
                    var expired = pulseOrder.Min;
                    activePulses.Remove(expired.Id);
                    pulseOrder.Remove(expired);
                }
            }
            if (!receipts.TryGetValue(id, out var prior)) return false;
            if (Equals(prior.Payload, payload))
                result = prior.Result == AcousticCommit.Quiet ? AcousticCommit.Quiet : AcousticCommit.AlreadyCommitted;
            return true;
        }

        private AcousticCommit Remember(string id, object payload, AcousticCommit result)
        {
            receipts.Add(id, (payload, result));
            return result;
        }
    }
}
