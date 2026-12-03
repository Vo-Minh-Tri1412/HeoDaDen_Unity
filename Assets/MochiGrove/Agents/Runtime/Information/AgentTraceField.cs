using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed class AgentTraceField : IAgentTraceField
    {
        private readonly Dictionary<string, AgentTraceDefinition> definitions = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AgentTrace> traces = new(StringComparer.Ordinal);
        private readonly Dictionary<string, long> changedAt = new(StringComparer.Ordinal);
        private readonly HashSet<string> removed = new(StringComparer.Ordinal);
        private readonly List<string> expired = new();

        /// <summary>Maintenance on the publishing side. Readers can still query any unexpired trace.</summary>
        public void RetireExpired(long tick)
        {
            foreach (var trace in traces.Values)
                if (tick >= trace.ExpiresTick) expired.Add(trace.TraceId);
            foreach (string id in expired) RetireExpired(id, tick);
            expired.Clear();
        }

        public bool IsActive(string id, long tick) => TryChange(id, tick, out _);

        /// <summary>Owner-side view used to continue emissions. Perception uses Collect.</summary>
        public void CollectActive(string regionId, long tick, List<AgentTrace> destination)
        {
            foreach (var trace in traces.Values)
                if (trace.Location.RegionId == regionId && tick >= changedAt[trace.TraceId] && tick < trace.ExpiresTick)
                    destination.Add(trace);
        }

        // Active traces have a session-bounded lifetime. Keep retired IDs as replay guards.
        public void RetireExpired(string traceId, long tick)
        {
            if (traceId == null || !traces.TryGetValue(traceId, out var trace) || tick < trace.ExpiresTick) return;
            traces.Remove(traceId);
            changedAt.Remove(traceId);
            removed.Add(traceId);
        }

        public AgentTraceField(IEnumerable<AgentTraceDefinition> definitions = null)
        {
            if (definitions == null)
                return;

            foreach (var definition in definitions)
            {
                if (definition == null || !InformationReadings.HasId(definition.Id) ||
                    !InformationReadings.HasChannels(definition.Channels) ||
                    !InformationReadings.NonNegative(definition.DefaultIntensity) ||
                    !InformationReadings.NonNegative(definition.RangeMeters) || definition.LifetimeTicks <= 0 ||
                    !this.definitions.TryAdd(definition.Id, definition))
                    throw new ArgumentException("Invalid or duplicate trace definition.", nameof(definitions));
            }
        }

        public bool TryPublishDefined(string traceId, string kindId, in AgentWorldPoint location,
            AgentId source, long tick, float cover01)
        {
            return kindId != null && definitions.TryGetValue(kindId, out var definition) &&
                TryPublish(new AgentTrace(traceId, kindId, location, source, tick, tick,
                    InformationReadings.AddTicks(tick, definition.LifetimeTicks), definition.Channels,
                    definition.DefaultIntensity, definition.RangeMeters, cover01));
        }

        public AgentTraceSnapshot CaptureSnapshot()
        {
            var ids = new List<string>(traces.Keys);
            ids.Sort(StringComparer.Ordinal);
            var records = new (AgentTrace, long)[ids.Count];
            for (var i = 0; i < ids.Count; i++)
                records[i] = (traces[ids[i]], changedAt[ids[i]]);

            var retired = new List<string>(removed);
            retired.Sort(StringComparer.Ordinal);
            return new AgentTraceSnapshot { Traces = records, RemovedTraceIds = retired.ToArray() };
        }

        public static AgentTraceField Restore(AgentTraceSnapshot snapshot,
            IEnumerable<AgentTraceDefinition> definitions = null)
        {
            if (snapshot == null || snapshot.Version != AgentTraceSnapshot.CurrentVersion ||
                snapshot.Traces == null || snapshot.RemovedTraceIds == null)
                throw new ArgumentException("Invalid trace snapshot.", nameof(snapshot));

            var field = new AgentTraceField(definitions);
            foreach (var id in snapshot.RemovedTraceIds)
            {
                if (!InformationReadings.HasId(id) || !field.removed.Add(id))
                    throw new ArgumentException("Invalid removed trace ID.", nameof(snapshot));
            }
            foreach (var record in snapshot.Traces)
            {
                var trace = record.Trace;
                if (record.ChangedTick < trace.RefreshedTick || record.ChangedTick >= trace.ExpiresTick ||
                    (trace.TraceId != null && field.traces.ContainsKey(trace.TraceId)) || !field.TryPublish(trace))
                    throw new ArgumentException("Invalid trace record.", nameof(snapshot));
                field.changedAt[trace.TraceId] = record.ChangedTick;
            }
            return field;
        }

        public void Publish(in AgentTrace trace)
        {
            TryPublish(trace);
        }

        public bool TryPublish(in AgentTrace trace) => TryPublish(trace, allowSameTickRefresh: false);

        /// <summary>Use same-tick refresh only for a single owner merging emissions of the same continued source.</summary>
        public bool TryPublish(in AgentTrace trace, bool allowSameTickRefresh)
        {
            if (!InformationReadings.HasId(trace.TraceId) || !InformationReadings.HasId(trace.KindId) ||
                !InformationReadings.HasPoint(trace.Location) || trace.CreatedTick < 0 ||
                trace.RefreshedTick < trace.CreatedTick || trace.ExpiresTick <= trace.RefreshedTick ||
                !InformationReadings.HasChannels(trace.Channels) || !InformationReadings.NonNegative(trace.Intensity) ||
                !InformationReadings.NonNegative(trace.RangeMeters) || !InformationReadings.Normalized(trace.Cover01) ||
                removed.Contains(trace.TraceId))
                return false;

            var origin = trace.CreatedTick;
            if (traces.TryGetValue(trace.TraceId, out var previous))
            {
                if (trace.RefreshedTick < previous.RefreshedTick ||
                    (trace.RefreshedTick == previous.RefreshedTick && !allowSameTickRefresh) ||
                    trace.RefreshedTick < changedAt[trace.TraceId] ||
                    !trace.Source.Equals(previous.Source) || trace.KindId != previous.KindId)
                    return false;

                origin = previous.CreatedTick;
            }

            traces[trace.TraceId] = new AgentTrace(trace.TraceId, trace.KindId, trace.Location, trace.Source,
                origin, trace.RefreshedTick, trace.ExpiresTick, trace.Channels, trace.Intensity, trace.RangeMeters,
                trace.Cover01);
            changedAt[trace.TraceId] = trace.RefreshedTick;
            return true;
        }

        public bool TrySetCover(string traceId, float cover01, long tick)
        {
            if (!InformationReadings.Normalized(cover01) || !TryChange(traceId, tick, out var trace))
                return false;

            traces[traceId] = new AgentTrace(trace.TraceId, trace.KindId, trace.Location, trace.Source,
                trace.CreatedTick, trace.RefreshedTick, trace.ExpiresTick, trace.Channels, trace.Intensity,
                trace.RangeMeters, cover01);
            changedAt[traceId] = tick;
            return true;
        }

        public bool TryRemove(string traceId, long tick)
        {
            if (!TryChange(traceId, tick, out _))
                return false;

            traces.Remove(traceId);
            changedAt.Remove(traceId);
            removed.Add(traceId);
            return true;
        }

        public void Collect(in AgentTraceQuery query, List<AgentTrace> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            if (!ValidQuery(query))
                return;

            var start = destination.Count;
            foreach (var trace in traces.Values)
            {
                if (!Matches(trace, query))
                    continue;

                var projected = new AgentTrace(trace.TraceId, trace.KindId, trace.Location, default,
                    trace.CreatedTick, trace.RefreshedTick, trace.ExpiresTick, trace.Channels & query.Channels,
                    trace.Intensity, trace.RangeMeters, trace.Cover01);
                var index = start;
                while (index < destination.Count && Compare(destination[index], trace, query) <= 0)
                    index++;

                if (index - start >= query.Limit)
                    continue;
                if (destination.Count - start == query.Limit)
                    destination.RemoveAt(destination.Count - 1);
                destination.Insert(index, projected);
            }
        }

        /// <summary>Projects a localized trace as a clue after the host qualifies local sensing.</summary>
        public bool TryObserve(string traceId, in AgentTraceQuery query, string observationId,
            AgentId observer, in AgentWorldPoint perceivedLocation, float uncertaintyMeters, float confidence01,
            out AgentEvidence evidence)
        {
            evidence = default;
            if (traceId == null || !ValidQuery(query) || !traces.TryGetValue(traceId, out var trace) ||
                !Matches(trace, query) || perceivedLocation.RegionId != trace.Location.RegionId)
                return false;

            var observation = new AgentEvidence(observationId, AgentEvidenceKind.IndirectClue, trace.KindId,
                observer, default, perceivedLocation, uncertaintyMeters, trace.Channels & query.Channels,
                confidence01, query.Tick, trace.ExpiresTick);
            if (!InformationReadings.IsObservation(observation))
                return false;

            evidence = observation;
            return true;
        }

        private bool TryChange(string id, long tick, out AgentTrace trace)
        {
            trace = default;
            return id != null && traces.TryGetValue(id, out trace) && tick >= changedAt[id] &&
                tick < trace.ExpiresTick;
        }

        private static bool ValidQuery(in AgentTraceQuery query) =>
            query.Tick >= 0 && query.Limit > 0 && InformationReadings.HasPoint(query.Center) &&
            InformationReadings.NonNegative(query.RadiusMeters) && InformationReadings.HasChannels(query.Channels);

        private bool Matches(in AgentTrace trace, in AgentTraceQuery query)
        {
            if (trace.Location.RegionId != query.Center.RegionId || query.Tick < changedAt[trace.TraceId] ||
                query.Tick >= trace.ExpiresTick || (trace.Channels & query.Channels) == 0 ||
                trace.Cover01 >= 1 || trace.Intensity <= 0)
                return false;

            var range = Math.Min(query.RadiusMeters, trace.RangeMeters * (1 - trace.Cover01));
            return (trace.Location.Position - query.Center.Position).sqrMagnitude <= range * range;
        }

        private static int Compare(in AgentTrace first, in AgentTrace second, in AgentTraceQuery query)
        {
            var firstDistance = (first.Location.Position - query.Center.Position).sqrMagnitude;
            var secondDistance = (second.Location.Position - query.Center.Position).sqrMagnitude;
            var comparison = firstDistance.CompareTo(secondDistance);
            return comparison != 0 ? comparison : StringComparer.Ordinal.Compare(first.TraceId, second.TraceId);
        }
    }
}
