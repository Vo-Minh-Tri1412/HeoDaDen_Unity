using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct AppraisalContext
    {
        public string RelationId { get; }
        public string TemperamentId { get; }
        public IReadOnlyList<string> MemoryTags { get; }
        public IReadOnlyList<string> PlaceTags { get; }
        public float WorldHour { get; }

        public AppraisalContext(string relationId, string temperamentId, IReadOnlyList<string> memoryTags,
            IReadOnlyList<string> placeTags, float worldHour)
        {
            RelationId = relationId;
            TemperamentId = temperamentId;
            MemoryTags = memoryTags;
            PlaceTags = placeTags;
            WorldHour = worldHour;
        }
    }
}
