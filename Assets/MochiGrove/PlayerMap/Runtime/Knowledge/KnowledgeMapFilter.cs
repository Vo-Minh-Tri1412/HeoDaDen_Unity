using System.Collections.Generic;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    public sealed class KnowledgeMapFilter
    {
        private readonly HashSet<MapAffiliation> hiddenAffiliations = new();
        private readonly HashSet<KnowledgeSource> hiddenSources = new();

        public bool ShowTraces { get; set; } = true;
        public bool ShowPackets { get; set; } = true;
        public string Search { get; set; }

        public void SetAffiliationVisible(MapAffiliation affiliation, bool visible)
        {
            if (visible) hiddenAffiliations.Remove(affiliation);
            else hiddenAffiliations.Add(affiliation);
        }

        public void SetSourceVisible(KnowledgeSource source, bool visible)
        {
            if (visible) hiddenSources.Remove(source);
            else hiddenSources.Add(source);
        }

        public bool Includes(MapAffiliation affiliation, KnowledgeSource source) =>
            !hiddenAffiliations.Contains(affiliation) && !hiddenSources.Contains(source);
    }
}
