using System;
using MochiGrove.TitanMission.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class ForestPilotSave
    {
        internal const int CheckpointVersion = 2;
        public int version;
        public MissionSnapshot mission;
        public ForestPilotFall[] fallen;
    }
}
