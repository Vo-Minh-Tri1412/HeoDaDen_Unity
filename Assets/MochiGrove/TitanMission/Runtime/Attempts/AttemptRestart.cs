using System;

namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public sealed class AttemptRestart
    {
        private readonly IAttemptRestartStorage storage;

        public AttemptRestart(IAttemptRestartStorage storage) =>
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));

        public bool TryRestart(in AttemptRestartRequest request)
        {
            if (request.Generation < 0 || request.Generation == long.MaxValue ||
                string.IsNullOrWhiteSpace(request.EndedAttemptId) || string.IsNullOrWhiteSpace(request.NewAttemptId) ||
                request.EndedAttemptId == request.NewAttemptId)
                return false;

            return storage.HasRestarted(request) ||
                storage.TryReserve(request) &&
                storage.TryVerifyArchive(request) &&
                storage.TryVerifyOpening(request) &&
                storage.TryPromoteOpening(request);
        }
    }
}
