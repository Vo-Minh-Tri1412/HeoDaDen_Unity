using System;

namespace MochiGrove.Agents.Runtime.Companions.Exposure
{
    [Serializable]
    public sealed class ExposureSaveSection
    {
        public const int Version = 1;
        public int schemaVersion;
        public string attemptId, companionId, partnerId;
        public int companionGeneration, partnerGeneration;
        public ExposureIncidentSave[] incidents;
    }
}
