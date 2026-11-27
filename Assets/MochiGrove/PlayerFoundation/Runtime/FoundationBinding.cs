using System;
using MochiGrove.PlayerFoundation.Contracts;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [Serializable]
    public struct FoundationBinding
    {
        public HotbarKind kind;
        public string id;
        public FoundationBinding(HotbarKind kind, string id) { this.kind = kind; this.id = id; }
    }
}
