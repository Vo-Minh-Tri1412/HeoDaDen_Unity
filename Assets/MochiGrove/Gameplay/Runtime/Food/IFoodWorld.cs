using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    /// <summary>Session adapter for the body, exact ledger entry, Environment, vitals and recipient owners.</summary>
    public interface IFoodWorld
    {
        // Validates the authoritative, current death and the registered body incarnation.
        FoodResult CheckDeath(in HarvestSource source);

        // Resolves contact, capabilities/tool, identity and holder for this exact request. The cut row is
        // present for body actions. WorldRevision is the read/write token for Commit. AccessRevision
        // tracks discontinuities (e.g. tool replacement). Unavailable input returns Stale.
        FoodResult CheckAccess(in FoodRequest request, CutRow row, long tick, out FoodAccess access);

        // Pending, Accepted, or Refused for this execution and exact portion, with live consent.
        FoodResult ReadOfferDecision(in FoodRequest request, long tick);

        // One completed tick at the actual holder, or the prepared thermal snapshot at registration or
        // restore. Ambient-only samples age food without adding dose. False means missing readiness.
        // It must never return the last temperature for a missing tick.
        bool TryReadTemperature(in SubjectRef target, long endTick, out FoodTemperature sample);

        // Runs on the session thread: atomically resolve inventory/pile fallback, exact transfer or
        // removal, temperature binding and vitals. On rejection no writer changes. Delay notifications,
        // capture and re-entry until Food has published its own state and receipt.
        FoodResult Commit(in FoodCommit commit, ReadOnlySpan<FoodOutput> outputs);
    }
}
