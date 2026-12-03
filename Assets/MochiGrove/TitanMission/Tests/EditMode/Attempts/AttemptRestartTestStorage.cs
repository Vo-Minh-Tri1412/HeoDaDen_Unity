using MochiGrove.TitanMission.Runtime.Attempts;

namespace MochiGrove.TitanMission.Tests.EditMode.Attempts
{
    internal sealed class AttemptRestartTestStorage : IAttemptRestartStorage
    {
        internal int FailAt, ArchiveCount, OpeningCount;
        internal bool Promoted;
        private string reservedId;

        public bool HasRestarted(in AttemptRestartRequest request) =>
            Promoted && request.NewAttemptId == reservedId && SameGeneration(request);

        public bool TryReserve(in AttemptRestartRequest request)
        {
            if (FailAt == 1 || Promoted || !SameGeneration(request) ||
                reservedId != null && reservedId != request.NewAttemptId) return false;
            reservedId = request.NewAttemptId;
            return true;
        }

        public bool TryVerifyArchive(in AttemptRestartRequest request)
        {
            if (FailAt == 2) return false;
            ArchiveCount = 1;
            return true;
        }

        public bool TryVerifyOpening(in AttemptRestartRequest request)
        {
            if (FailAt == 3) return false;
            OpeningCount = 1;
            return true;
        }

        public bool TryPromoteOpening(in AttemptRestartRequest request)
        {
            if (FailAt == 4 || ArchiveCount != 1 || OpeningCount != 1) return false;
            Promoted = true;
            return FailAt != 5; // Simulates a lost response after the durable pointer advance.
        }

        private static bool SameGeneration(in AttemptRestartRequest request) =>
            request.EndedAttemptId == "old.attempt" && request.Generation == 2;
    }
}
