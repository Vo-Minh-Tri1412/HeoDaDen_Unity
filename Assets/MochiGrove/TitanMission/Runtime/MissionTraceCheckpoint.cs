using System;
using System.IO;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    internal sealed class MissionTraceCheckpoint
    {
        public int version;
        public MissionTraceSave[] active;
        public string[] removed;

        internal MissionTraceCheckpoint(AgentTraceSnapshot snapshot)
        {
            version = snapshot.Version;
            active = Array.ConvertAll(snapshot.Traces, row => new MissionTraceSave(row));
            removed = snapshot.RemovedTraceIds;
        }

        internal static AgentTraceField Restore(string json, string region, long tick)
        {
            try
            {
                var data = JsonUtility.FromJson<MissionTraceCheckpoint>(json);
                if (data?.version > AgentTraceSnapshot.CurrentVersion)
                    throw new NotSupportedException("Unsupported trace checkpoint version.");
                if (data == null || data.active == null ||
                    Array.Exists(data.active, value => value.region != region || value.changed > tick))
                    throw new InvalidDataException("Invalid trace checkpoint region or clock.");
                return AgentTraceField.Restore(new AgentTraceSnapshot
                {
                    Version = data.version,
                    Traces = Array.ConvertAll(data.active, row => row.ToRecord()),
                    RemovedTraceIds = data.removed
                });
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("Invalid trace checkpoint.", error);
            }
        }
    }
}
