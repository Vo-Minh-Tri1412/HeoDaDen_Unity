using System;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The body system projects an equipment ledger entry for melee, PhysicalActions, and equipment readers.</summary>
    public readonly struct BodyCoverageRead
    {
        public readonly Guid EntryId;
        public readonly string CoverageId;
        public readonly int Layer;
        public BodyCoverageRead(Guid entryId, string coverageId, int layer) =>
            (EntryId, CoverageId, Layer) = (entryId, coverageId, layer);
    }
}
