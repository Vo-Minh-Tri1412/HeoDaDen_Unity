using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    [Serializable]
    public struct CaptureState
    {
        [SerializeField] internal AgentId subject;
        [SerializeField] internal long captureId;
        [SerializeField] internal CapturePhase phase;
        [SerializeField] internal CaptureReason reason;
        [SerializeField] internal CaptureRoute route;
        [SerializeField] internal float progressMeters;
        [SerializeField] internal string wantedPostId;
        [SerializeField] internal CaptureIntervention intervention;
        [SerializeField] internal bool interventionResolved;

        public AgentId Subject => subject;
        public long CaptureId => captureId;
        public CapturePhase Phase => phase;
        public CaptureReason Reason => reason;
        public CaptureRoute Route => route;
        public float ProgressMeters => progressMeters;
        public string WantedPostId => wantedPostId;
        public bool IsNearWanted => !string.IsNullOrEmpty(wantedPostId);
        public CaptureIntervention Intervention => intervention;
        public bool InterventionResolved => interventionResolved;
        public bool InterventionPending => phase == CapturePhase.Transport &&
            intervention != CaptureIntervention.None && !interventionResolved;
        public bool CompanionWoundedAndDeparted => interventionResolved && intervention == CaptureIntervention.Rescue;
    }
}
