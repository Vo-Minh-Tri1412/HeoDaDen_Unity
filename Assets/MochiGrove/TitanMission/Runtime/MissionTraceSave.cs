using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    internal struct MissionTraceSave
    {
        public string id, kind, region, source;
        public Vector3 position;
        public long created, refreshed, expires, changed;
        public StimulusChannel channels;
        public float intensity, range, cover;

        internal MissionTraceSave((AgentTrace Trace, long ChangedTick) row)
        {
            var trace = row.Trace;
            id = trace.TraceId;
            kind = trace.KindId;
            region = trace.Location.RegionId;
            source = trace.Source.Value;
            position = trace.Location.Position;
            created = trace.CreatedTick;
            refreshed = trace.RefreshedTick;
            expires = trace.ExpiresTick;
            changed = row.ChangedTick;
            channels = trace.Channels;
            intensity = trace.Intensity;
            range = trace.RangeMeters;
            cover = trace.Cover01;
        }

        internal (AgentTrace Trace, long ChangedTick) ToRecord() =>
            (new AgentTrace(id, kind, new AgentWorldPoint(region, position),
                string.IsNullOrEmpty(source) ? default : new AgentId(source),
                created, refreshed, expires, channels, intensity, range, cover), changed);
    }
}
