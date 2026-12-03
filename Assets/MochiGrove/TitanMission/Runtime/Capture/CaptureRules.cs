using MochiGrove.Agents.Runtime.Wanted;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    public static class CaptureRules
    {
        /// <summary>BB1: grounds to attempt capture. The host separately confirms physical restraint.</summary>
        public static CaptureReason Decide(in CaptureEncounter encounter)
        {
            if (encounter.Knowledge == SubjectKnowledgeLevel.K3 && encounter.IdentifiedSubject)
                return CaptureReason.ConfirmedSubject;
            if (encounter.Alert != PostAlertLevel.C3)
                return CaptureReason.None;
            if (encounter.AtCheckpoint && encounter.MatchesDescription)
                return CaptureReason.CheckpointDescription;
            if (encounter.AtCheckpoint && encounter.HasUnusualCargo)
                return CaptureReason.CheckpointCargo;
            return encounter.MatchesDescription ? CaptureReason.CommandDescription : CaptureReason.None;
        }
    }
}
