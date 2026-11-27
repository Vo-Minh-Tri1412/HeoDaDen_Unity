using System;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [Serializable]
    public struct FoundationCooldown
    {
        public string id;
        public long ticks;
        public FoundationCooldown(string id, long ticks) { this.id = id; this.ticks = ticks; }
    }
}
