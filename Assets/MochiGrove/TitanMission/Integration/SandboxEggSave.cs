using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxEggSave
    {
        public long tick;
        public double freshness, integrity;
        public EggLoss loss;
    }
}
