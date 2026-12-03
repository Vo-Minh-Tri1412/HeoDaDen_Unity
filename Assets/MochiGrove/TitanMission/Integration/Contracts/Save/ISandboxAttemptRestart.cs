namespace MochiGrove.TitanMission.Integration
{
    /// <summary>The sandbox restart adapter owns attempt promotion for Shell's Continue and restart flow.</summary>
    public interface ISandboxAttemptRestart
    {
        bool TryRestart(string endedAttemptId, long generation, string newAttemptId);
    }
}
