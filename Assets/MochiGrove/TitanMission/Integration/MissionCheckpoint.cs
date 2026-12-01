using System;
using MochiGrove.Environment.Integration;
using MochiGrove.TitanMission.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class MissionCheckpoint
    {
        internal const int CurrentVersion = 1;
        public int version;
        public MissionSnapshot mission;
        public WorldObjectChange[] worldObjects;
    }
}
