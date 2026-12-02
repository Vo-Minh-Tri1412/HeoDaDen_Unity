using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    public sealed partial class MissionSession
    {
        private const int MaxClues = 64;
        private readonly AgentTraceField missionTraces = new();
        private readonly Dictionary<string, MissionSignal> traceRecords = new(StringComparer.Ordinal);
        private readonly List<AgentTrace> traceReadings = new(MaxClues);
        internal AgentTraceField TraceField => missionTraces;
        internal string TraceRegion => Tuning.Layout ? Tuning.Layout.ContentId : "sandbox";
        private long TraceTick => ToTraceTick(Data.clock);

        public void Signal(MissionClue kind, Vector3 position, float range, float lifetime = 0)
        {
            if (!Finite(position) || !Positive(range) || !Nonnegative(lifetime)) return;
            double expires = Data.clock + (lifetime > 0 ? lifetime : Tuning.clueLifetime);
            foreach (var existing in Data.clues)
            {
                if (existing.kind != kind || existing.covered ||
                    (existing.position - position).sqrMagnitude > range * range * .09f) continue;
                if (PublishTrace(existing, TraceTick, Math.Max(expires, existing.expires), Math.Max(range, existing.range)))
                    return;
            }
            if (Data.clues.Count >= MaxClues)
            {
                int oldest = 0;
                for (int i = 1; i < Data.clues.Count; i++)
                    if (Data.clues[i].expires < Data.clues[oldest].expires) oldest = i;
                var retiring = Data.clues[oldest];
                if (!missionTraces.TryRemove(retiring.traceId, TraceTick))
                    missionTraces.RetireExpired(retiring.traceId, TraceTick);
                traceRecords.Remove(retiring.traceId);
                Data.clues.RemoveAt(oldest);
            }
            var created = new MissionSignal { traceId = NewTraceId(), kind = kind, position = position, created = Data.clock };
            if (!PublishTrace(created, TraceTick, expires, range)) return;
            Data.clues.Add(created);
            traceRecords.Add(created.traceId, created);
        }

        internal void CollectTraces(Vector3 center, float radius, StimulusChannel channels, List<MissionSignal> destination)
        {
            traceReadings.Clear();
            missionTraces.Collect(new AgentTraceQuery(new AgentWorldPoint(TraceRegion, center), radius, channels,
                TraceTick, MaxClues), traceReadings);
            foreach (var reading in traceReadings)
                if (traceRecords.TryGetValue(reading.TraceId, out var record)) destination.Add(record);
        }

        private bool PublishTrace(MissionSignal signal, long tick, double expires, float range)
        {
            var channels = signal.kind switch
            {
                MissionClue.Sound => StimulusChannel.Hearing,
                MissionClue.Scent => StimulusChannel.Scent,
                _ => StimulusChannel.Sight
            };
            if (traceRecords.ContainsKey(signal.traceId) && signal.refreshedTick == tick &&
                signal.range >= range && signal.expires >= expires) return true;
            var trace = new AgentTrace(signal.traceId, signal.kind.ToString(), new AgentWorldPoint(TraceRegion, signal.position),
                default, ToTraceTick(signal.created), tick, Math.Max(tick + 1, (long)Math.Ceiling(expires * SimulationClock.TicksPerSecond)),
                channels, 1, range, signal.covered ? .82f : 0);
            if (!missionTraces.TryPublish(trace, allowSameTickRefresh: true)) return false;
            signal.refreshedTick = tick;
            signal.expires = expires;
            signal.range = range;
            return true;
        }

        private void RestoreMissionTraces()
        {
            foreach (var trace in Data.clues)
            {
                if (trace.expires <= Data.clock) continue;
                if (string.IsNullOrEmpty(trace.traceId)) trace.traceId = NewTraceId();
                if (!PublishTrace(trace, Math.Max(trace.refreshedTick, ToTraceTick(trace.created)), trace.expires, trace.range) ||
                    !traceRecords.TryAdd(trace.traceId, trace))
                    throw new InvalidDataException("Invalid or duplicate mission trace.");
            }
            ExpireMissionTraces();
        }

        private void ExpireMissionTraces()
        {
            for (int i = Data.clues.Count - 1; i >= 0; i--)
            {
                var trace = Data.clues[i];
                if (trace.expires > Data.clock) continue;
                missionTraces.RetireExpired(trace.traceId, (long)Math.Ceiling(Data.clock * SimulationClock.TicksPerSecond));
                traceRecords.Remove(trace.traceId);
                Data.clues.RemoveAt(i);
            }
        }

        private string NewTraceId() => "mission-trace:" + (++Data.nextTraceId).ToString(CultureInfo.InvariantCulture);
        private static long ToTraceTick(double seconds) => (long)Math.Round(seconds * SimulationClock.TicksPerSecond);
    }
}
