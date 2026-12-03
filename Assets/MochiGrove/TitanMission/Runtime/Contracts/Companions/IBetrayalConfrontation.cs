using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;
using MochiGrove.TitanMission.Runtime.Betrayal;

namespace MochiGrove.TitanMission.Runtime
{
    public interface IBetrayalConfrontation
    {
        bool RichManOnly { get; }
        bool IsCompanionDowned { get; }
        DownedCompanionOutcome DownedOutcome { get; }
        bool TryDiscover(in ReceivedClaimEvidence evidence);
        bool TryDiscover(in ClaimExposure exposure);
        bool TryOpenBetrayal(string meetingFactId, long tick, out string duelId);
        bool TryInterrupt(string duelId, long tick);
        bool TryResolve(string duelId, in Incapacitated outcome, long tick, out DuelDecision decision);
        bool TryGetDecision(out DuelDecision decision);
        bool CanPersuadeDowned(long tick);
        bool TryResolveDowned(string duelId, DownedCompanionOutcome outcome, string factId, long tick);
        event Action<DuelDecision> Decided;
    }
}
