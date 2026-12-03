using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime.Contracts;

namespace MochiGrove.Audio.Runtime
{
    public sealed partial class AcousticRuntime
    {
        private readonly Dictionary<string, Dictionary<string, string>> ambienceLayers = new(StringComparer.Ordinal);
        private (string Anchor, AcousticAmbienceRead Sample, List<SoundEnded> Ended,
            List<SoundEmission> Emitted)? pendingAmbience;

        public AcousticCommit CommitAmbience(in AcousticAmbienceRead ambience)
        {
            if (!AcousticValue.Id(ambience.AnchorInstanceId) || !AcousticValue.Id(ambience.PrimaryBiomeId) ||
                !AcousticValue.OptionalId(ambience.SecondaryBiomeId) || !AcousticValue.OptionalId(ambience.WeatherId) ||
                !AcousticValue.Point(ambience.Point) || !AcousticValue.InRange(ambience.SecondaryWeight01, 1) ||
                (ambience.SecondaryBiomeId == null && ambience.SecondaryWeight01 != 0) ||
                !AcousticValue.InRange(ambience.WeatherIntensity01, 1) ||
                !AcousticValue.NonNegative(ambience.WorldHour) || ambience.WorldHour >= 24)
                return AcousticCommit.Rejected;

            string anchor = AcousticIdentity.Encode("ambience", ambience.AnchorInstanceId);
            if (TryReplay(anchor, ambience.Tick, ambience, out var prior)) return prior;
            var primary = ResolveLayer(ambience, ambience.PrimaryBiomeId, 1 - ambience.SecondaryWeight01);
            var secondary = ResolveLayer(ambience, ambience.SecondaryBiomeId, ambience.SecondaryWeight01);
            if (primary.Profile != null && primary.Profile == secondary.Profile)
            {
                primary.Intensity += secondary.Intensity;
                secondary = default;
            }
            long remainingTicks = long.MaxValue - tick;
            if (primary.Profile?.LifetimeTicks > remainingTicks || secondary.Profile?.LifetimeTicks > remainingTicks)
                return AcousticCommit.Rejected;

            // C05 accepts individual traces. If a later write fails, retry the same sample before advancing.
            var pending = pendingAmbience ?? (anchor, ambience, new List<SoundEnded>(2), new List<SoundEmission>(2));
            pendingAmbience = pending;

            if (!ambienceLayers.TryGetValue(anchor, out var layers))
                ambienceLayers.Add(anchor, layers = new Dictionary<string, string>(StringComparer.Ordinal));
            var removedProfiles = new List<string>(2);
            foreach (var layer in layers)
                if ((layer.Key != primary.Profile?.Id && layer.Key != secondary.Profile?.Id) ||
                    active[layer.Value].Emission.Trace.ExpiresTick <= tick)
                    removedProfiles.Add(layer.Key);
            removedProfiles.Sort(StringComparer.Ordinal);

            foreach (string profileId in removedProfiles)
            {
                string traceId = layers[profileId];
                if (!Remove(traceId)) return AcousticCommit.Rejected;
                layers.Remove(profileId);
                pending.Ended.Add(new SoundEnded(traceId, tick));
            }

            if (!PublishLayer(anchor, layers, primary, ambience.Point, pending.Emitted) ||
                !PublishLayer(anchor, layers, secondary, ambience.Point, pending.Emitted)) return AcousticCommit.Rejected;

            if (layers.Count == 0) ambienceLayers.Remove(anchor);
            var result = Remember(anchor, ambience, layers.Count == 0 ? AcousticCommit.Quiet : AcousticCommit.Committed);
            pendingAmbience = null;
            foreach (var ended in pending.Ended) Ended?.Invoke(ended);
            foreach (var emission in pending.Emitted) Emitted?.Invoke(emission);
            return result;
        }

        public bool TryResumeAmbience(string anchorInstanceId, string profileId, in AgentTrace restored)
        {
            if (!AcousticValue.Id(anchorInstanceId) || !catalog.TryProfile(profileId, out var profile) ||
                !profile.Background) return false;
            string anchor = AcousticIdentity.Encode("ambience", anchorInstanceId);
            if (restored.TraceId != AmbienceTraceId(anchor, profileId, restored.CreatedTick) ||
                (ambienceLayers.TryGetValue(anchor, out var layers) &&
                 (layers.Count >= 2 || layers.ContainsKey(profileId))) || !TryResume(profileId, restored))
                return false;

            if (layers == null)
                ambienceLayers.Add(anchor, layers = new Dictionary<string, string>(StringComparer.Ordinal));
            layers.Add(profileId, restored.TraceId);
            return true;
        }

        /// <summary>Releases leases after their TTL when anchors or world sources stop being simulated.</summary>
        public void RetireExpiredLoops(long atTick)
        {
            if (atTick < tick || atTick < sealedTick) throw new ArgumentOutOfRangeException(nameof(atTick));
            if (pendingAmbience.HasValue)
                throw new InvalidOperationException("Cannot retire loops during an incomplete ambience commit.");
            var expired = new List<string>();
            foreach (var entry in active)
                if (entry.Value.Emission.Trace.ExpiresTick <= atTick) expired.Add(entry.Key);
            expired.Sort(StringComparer.Ordinal);
            foreach (string id in expired)
                active.Remove(id);

            var emptyAnchors = new List<string>();
            foreach (var anchor in ambienceLayers)
            {
                var retired = new List<string>(2);
                foreach (var layer in anchor.Value)
                    if (!active.ContainsKey(layer.Value)) retired.Add(layer.Key);
                foreach (string profileId in retired)
                    anchor.Value.Remove(profileId);
                if (anchor.Value.Count == 0) emptyAnchors.Add(anchor.Key);
            }
            foreach (string anchor in emptyAnchors)
                ambienceLayers.Remove(anchor);
            foreach (string id in expired)
                Ended?.Invoke(new SoundEnded(id, atTick));
        }

        private (AcousticProfile Profile, float Intensity) ResolveLayer(in AcousticAmbienceRead sample, string biome,
            float weight)
        {
            if (weight == 0 || biome == null) return default;
            var row = catalog.Ambience(biome, sample.WeatherId, sample.WorldHour);
            if (row == null) return default;
            var profile = catalog.Profile(row.ProfileId);
            float intensity = profile.SourceIntensity(1) * row.WeatherGain.Sample(sample.WeatherIntensity01) * weight;
            return intensity > 0 ? (profile, intensity) : default;
        }

        private bool PublishLayer(string anchor, Dictionary<string, string> layers,
            (AcousticProfile Profile, float Intensity) layer, in AgentWorldPoint point, List<SoundEmission> emissions)
        {
            if (layer.Profile == null) return true;
            string profileId = layer.Profile.Id;
            if (!layers.TryGetValue(profileId, out string id))
                id = AmbienceTraceId(anchor, profileId, tick);

            if (Publish(id, layer.Profile, point, default, layer.Intensity, 0, out var emitted) != AcousticCommit.Committed)
                return false;
            layers[profileId] = id;
            if (emitted.HasValue) emissions.Add(emitted.Value);
            return true;
        }

        private string AmbienceTraceId(string anchor, string profileId, long generation) =>
            sessionScope + AcousticIdentity.Encode(anchor, profileId, AcousticIdentity.Number(generation));
    }
}
