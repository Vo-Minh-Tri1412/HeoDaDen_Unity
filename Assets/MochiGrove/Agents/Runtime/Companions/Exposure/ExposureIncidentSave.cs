using System;

namespace MochiGrove.Agents.Runtime.Companions.Exposure
{
    [Serializable]
    public struct ExposureIncidentSave
    {
        public string incidentId;
        public ExposureStage stage;
        public bool careless;
        public long captureId;
        public ExposureCaptureResponse captureResponse;
    }
}
