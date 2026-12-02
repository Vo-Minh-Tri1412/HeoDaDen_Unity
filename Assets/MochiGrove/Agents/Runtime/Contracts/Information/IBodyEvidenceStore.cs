namespace MochiGrove.Agents.Runtime
{
    public interface IBodyEvidenceStore
    {
        bool TryGetBody(string bodyId, out BodyEvidence body);
        bool TryCreateBody(in CasualtyFact death, in BodyEvidence body);
        bool TryUpdateBody(in BodyEvidence replacement, long expectedRevision);
    }
}
