using System;

namespace MochiGrove.Shell.Runtime
{
    [Serializable]
    public sealed class SaveSlotSummary
    {
        public string stage;
        public float worldHour;
        public int deaths;
        public long savedUtcTicks;
    }
}
