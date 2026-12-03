namespace MochiGrove.PlayerMap.Runtime
{
    public interface IPlayerKnowledgeWriter
    {
        KnowledgeRecordResult Record(in KnowledgeEntry entry, long commitTick);
    }
}
