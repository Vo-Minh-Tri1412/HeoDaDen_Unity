namespace MochiGrove.TitanMission.Runtime.Capture
{
    /// <summary>Reads Companion knowledge and affinity without starting or resolving an action.</summary>
    public interface ICaptureCompanionDecision
    {
        CaptureIntervention Decide(in CaptureState state);
    }
}
