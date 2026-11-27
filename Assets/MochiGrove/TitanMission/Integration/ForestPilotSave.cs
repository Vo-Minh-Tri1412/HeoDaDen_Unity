using System;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class ForestPilotSave
    {
        public int version = 1;
        public ForestPilotFall[] fallen = Array.Empty<ForestPilotFall>();
    }
}
