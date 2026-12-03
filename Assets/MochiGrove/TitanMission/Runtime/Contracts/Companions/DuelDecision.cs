namespace MochiGrove.TitanMission.Runtime
{
    /// <summary>MissionFlow commits the disposition and affinity snapshot for recovery, save, and presentation.</summary>
    public readonly struct DuelDecision
    {
        public readonly string DuelId, CombatOutcomeId;
        public readonly DuelDisposition Disposition;
        public readonly int AffinityAtDecision;
        public readonly long Tick;
        public DuelDecision(string duelId, string combatOutcomeId, DuelDisposition disposition,
            int affinityAtDecision, long tick)
        {
            DuelId = duelId;
            CombatOutcomeId = combatOutcomeId;
            Disposition = disposition;
            AffinityAtDecision = affinityAtDecision;
            Tick = tick;
        }
    }
}
