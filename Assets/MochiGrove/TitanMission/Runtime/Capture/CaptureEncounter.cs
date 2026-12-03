using MochiGrove.Agents.Runtime.Wanted;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    /// <summary>A soldier's encounter and the physical result from the host.</summary>
    public readonly struct CaptureEncounter
    {
        public PostAlertLevel Alert { get; }
        public SubjectKnowledgeLevel Knowledge { get; }
        public bool AtCheckpoint { get; }
        public bool MatchesDescription { get; }
        public bool HasUnusualCargo { get; }
        public bool IdentifiedSubject { get; }
        public bool Restrained { get; }

        public CaptureEncounter(PostAlertLevel alert, SubjectKnowledgeLevel knowledge, bool atCheckpoint,
            bool matchesDescription, bool hasUnusualCargo, bool identifiedSubject, bool restrained)
        {
            Alert = alert;
            Knowledge = knowledge;
            AtCheckpoint = atCheckpoint;
            MatchesDescription = matchesDescription;
            HasUnusualCargo = hasUnusualCargo;
            IdentifiedSubject = identifiedSubject;
            Restrained = restrained;
        }
    }
}
