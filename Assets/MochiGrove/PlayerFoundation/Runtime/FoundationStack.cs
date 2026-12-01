using System;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [Serializable]
    public struct FoundationStack
    {
        public string id;
        public int quantity;
        public FoundationStack(string id, int quantity) { this.id = id; this.quantity = quantity; }
    }
}
