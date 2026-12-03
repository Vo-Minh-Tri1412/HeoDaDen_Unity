namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public interface IAttemptRestartStorage
    {
        // All operations use the same slot lease. Reads prefer the terminal or a committed restart receipt.
        bool HasRestarted(in AttemptRestartRequest request);
        bool TryReserve(in AttemptRestartRequest request);
        bool TryVerifyArchive(in AttemptRestartRequest request);
        bool TryVerifyOpening(in AttemptRestartRequest request);
        bool TryPromoteOpening(in AttemptRestartRequest request);
    }
}
