using System.Collections.Generic;

namespace MochiGrove.PlayerMap.Runtime
{
    public interface IPlayerKnowledgeRead
    {
        long Revision { get; }
        void Collect(long tick, List<KnowledgeRead> destination);
    }
}
