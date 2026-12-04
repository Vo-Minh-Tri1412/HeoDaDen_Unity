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
        private AgentTraceField missionTraces = new();
        private readonly List<AgentTrace> activeTraces = new(MaxClues);
        internal AgentTraceField TraceField => missionTraces;
        internal string TraceRegion => Tuning.Layout ? Tuning.Layout.ContentId : "sandbox";
        internal long TraceTick => ToTraceTick(Data.clock);

        internal string RefreshWindSmoke(string id, Vector3 point, float range)
        {
            long tick = TraceTick;
            if (id == null || !missionTraces.IsActive(id, tick)) id = NewTraceId();
            missionTraces.TryPublish(new AgentTrace(id, nameof(MissionClue.Smoke), new AgentWorldPoint(TraceRegion, point),
                new AgentId(id), tick, tick, tick + SimulationClock.TicksPerSecond, StimulusChannel.Sight, 1, range, 0),
                allowSameTickRefresh: true);
            return id;
        }

        public void Signal(MissionClue kind, Vector3 position, float range, float lifetime = 0) =>
            Signal(kind, position, range, lifetime, default);

        internal void Signal(MissionClue kind, Vector3 position, float range, float lifetime,
            AgentId source, bool continuous = true)
        {
            if (!Finite(position) || !Positive(range) || !Nonnegative(lifetime)) return;
            long tick = TraceTick;
            long expires = Expiry(Data.clock + (lifetime > 0 ? lifetime : Tuning.clueLifetime), tick);
            string kindId = kind.ToString();
            missionTraces.RetireExpired(tick);
            activeTraces.Clear();
            missionTraces.CollectActive(TraceRegion, tick, activeTraces);
            int authoredClues = 0;
            var retiring = default(AgentTrace);
            var continuing = default(AgentTrace);
            foreach (var trace in activeTraces)
            {
                if (!Enum.TryParse<MissionClue>(trace.KindId, out _)) continue;
                authoredClues++;
                if (EarlierExpiry(trace, retiring)) retiring = trace;
                if (continuous && trace.KindId == kindId && trace.Source.Equals(source) && trace.Cover01 <= 0 &&
                    (trace.Location.Position - position).sqrMagnitude <= range * range * .09f &&
                    (continuing.TraceId == null || Older(trace, continuing)))
                    continuing = trace;
            }
            if (continuing.TraceId != null)
            {
                var update = new AgentTrace(continuing.TraceId, kindId, continuing.Location, source,
                    continuing.CreatedTick, tick, Math.Max(expires, continuing.ExpiresTick), Channels(kind),
                    1, Math.Max(range, continuing.RangeMeters), 0);
                missionTraces.TryPublish(update, allowSameTickRefresh: true);
                return;
            }
            if (authoredClues >= MaxClues) missionTraces.TryRemove(retiring.TraceId, tick);
            missionTraces.TryPublish(new AgentTrace(NewTraceId(), kindId, new AgentWorldPoint(TraceRegion, position),
                source, tick, tick, expires, Channels(kind), 1, range, 0));
        }

        private static bool EarlierExpiry(in AgentTrace first, in AgentTrace second) =>
            second.TraceId == null || first.ExpiresTick < second.ExpiresTick ||
            first.ExpiresTick == second.ExpiresTick && Older(first, second);

        private static bool Older(in AgentTrace first, in AgentTrace second) =>
            first.CreatedTick < second.CreatedTick || first.CreatedTick == second.CreatedTick &&
            StringComparer.Ordinal.Compare(first.TraceId, second.TraceId) < 0;

        private void CaptureMissionTraces(MissionSnapshot copy)
        {
            missionTraces.RetireExpired(TraceTick);
            var snapshot = missionTraces.CaptureSnapshot();
            copy.traceData = JsonUtility.ToJson(new MissionTraceCheckpoint(snapshot));
            // Compatibility projection for callers of Capture. The store writes the owner snapshot.
            foreach (var row in snapshot.Traces)
                if (Enum.TryParse<MissionClue>(row.Trace.KindId, out var kind))
                    copy.clues.Add(ProjectClue(row.Trace, kind));
        }

        private static MissionSignal ProjectClue(in AgentTrace trace, MissionClue kind) => new()
        {
            traceId = trace.TraceId,
            kind = kind,
            position = trace.Location.Position,
            created = trace.CreatedTick * SimulationClock.StepSeconds,
            expires = trace.ExpiresTick * SimulationClock.StepSeconds,
            range = trace.RangeMeters,
            covered = trace.Cover01 > 0,
            refreshedTick = trace.RefreshedTick
        };

        private void RestoreMissionTraces()
        {
            if (!string.IsNullOrEmpty(Data.traceData))
            {
                missionTraces = MissionTraceCheckpoint.Restore(Data.traceData, TraceRegion, TraceTick);
                Data.traceData = null;
                Data.clues.Clear();
                return;
            }
            foreach (var clue in Data.clues)
            {
                if (clue.expires <= Data.clock) continue;
                string id = string.IsNullOrEmpty(clue.traceId) ? NewTraceId() : clue.traceId;
                long created = ToTraceTick(clue.created);
                long refreshed = Math.Max(clue.refreshedTick, created);
                var trace = new AgentTrace(id, clue.kind.ToString(), new AgentWorldPoint(TraceRegion, clue.position),
                    default, created, refreshed, Expiry(clue.expires, refreshed), Channels(clue.kind),
                    1, clue.range, clue.covered ? .82f : 0);
                if (refreshed > TraceTick || missionTraces.IsActive(id, TraceTick) || !missionTraces.TryPublish(trace))
                    throw new InvalidDataException("Invalid or duplicate mission trace.");
            }
            Data.clues.Clear();
        }

        private static StimulusChannel Channels(MissionClue kind) => kind switch
        {
            MissionClue.Sound => StimulusChannel.Hearing,
            MissionClue.Scent => StimulusChannel.Scent,
            _ => StimulusChannel.Sight
        };

        private string NewTraceId() => "mission-trace:" + (++Data.nextTraceId).ToString("D19", CultureInfo.InvariantCulture);
        private static long ToTraceTick(double seconds) => (long)Math.Round(seconds * SimulationClock.TicksPerSecond);
        private static long Expiry(double seconds, long tick) =>
            Math.Max(tick + 1, (long)Math.Ceiling(seconds * SimulationClock.TicksPerSecond));
    }
}
