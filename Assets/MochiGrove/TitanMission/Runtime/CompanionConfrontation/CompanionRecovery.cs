using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public sealed class CompanionRecovery
    {
        private readonly long livingRecoveryTicks;
        private readonly IConfrontationRecoveryWorld world;
        private CompanionRecoverySaveSection cursor;

        public CompanionRecovery(long livingRecoveryTicks, IConfrontationRecoveryWorld world)
        {
            if (livingRecoveryTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(livingRecoveryTicks));
            this.livingRecoveryTicks = livingRecoveryTicks;
            this.world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public bool TryBegin(in DuelDecision decision, in AgentWorldPoint collapse)
        {
            if (string.IsNullOrWhiteSpace(decision.DuelId) || string.IsNullOrWhiteSpace(decision.CombatOutcomeId) ||
                decision.Tick < 0 || !Enum.IsDefined(typeof(DuelDisposition), decision.Disposition) ||
                (decision.Disposition == DuelDisposition.LeftToRecover && !ValidPoint(collapse)) ||
                world.IsEggTerminal(decision.Tick))
                return false;
            if (cursor != null)
                return cursor.duel == decision.DuelId && cursor.outcome == decision.CombatOutcomeId &&
                    cursor.disposition == decision.Disposition && cursor.decided == decision.Tick;

            cursor = new CompanionRecoverySaveSection
            {
                duel = decision.DuelId, outcome = decision.CombatOutcomeId, disposition = decision.Disposition,
                decided = decision.Tick, wake = decision.Disposition == DuelDisposition.LeftToRecover
                    ? AddTicks(decision.Tick, livingRecoveryTicks) : decision.Tick, processedThrough = decision.Tick,
                region = collapse.RegionId, collapse = collapse.Position
            };
            return true;
        }

        public void Step(long tick)
        {
            if (cursor == null || cursor.completed || tick < cursor.processedThrough || world.IsEggTerminal(tick))
                return;
            cursor.processedThrough = tick;
            switch (cursor.disposition)
            {
                case DuelDisposition.TuxedoWon:
                    cursor.completed = world.TryCommitVictory(cursor.duel, tick);
                    break;
                case DuelDisposition.Lethal:
                    if (!cursor.finishRequested)
                        cursor.finishRequested = world.TryRequestFinishingEffect(cursor.duel, tick);
                    if (cursor.finishRequested && string.IsNullOrEmpty(cursor.deathReceipt) &&
                        world.TryGetDeathReceipt(cursor.duel, tick, out var receipt) && !string.IsNullOrWhiteSpace(receipt))
                        cursor.deathReceipt = receipt;
                    if (!string.IsNullOrEmpty(cursor.deathReceipt) && !world.IsEggTerminal(tick))
                        cursor.completed = world.TryContinueDeath(cursor.duel, cursor.deathReceipt, tick);
                    break;
                case DuelDisposition.LeftToRecover:
                    if (tick >= cursor.wake)
                    {
                        var collapse = new AgentWorldPoint(cursor.region, cursor.collapse);
                        if (world.ReadCollapseSupport(collapse, tick) == StepSupport.Ready && !world.IsEggTerminal(tick))
                            cursor.completed = world.TryWakeLiving(cursor.duel, collapse, tick);
                    }
                    break;
            }
        }

        public CompanionRecoverySaveSection CaptureSection() => cursor == null ? null : Copy(cursor);

        public void RestoreSection(CompanionRecoverySaveSection section, long checkpointTick)
        {
            if (section != null && (section.version != CompanionRecoverySaveSection.CurrentVersion ||
                string.IsNullOrWhiteSpace(section.duel) || string.IsNullOrWhiteSpace(section.outcome) ||
                !Enum.IsDefined(typeof(DuelDisposition), section.disposition) ||
                section.decided < 0 || section.processedThrough < section.decided || section.processedThrough > checkpointTick ||
                (section.disposition == DuelDisposition.LeftToRecover &&
                 (!ValidPoint(new AgentWorldPoint(section.region, section.collapse)) ||
                  section.wake != AddTicks(section.decided, livingRecoveryTicks) ||
                  (section.completed && section.processedThrough < section.wake))) ||
                (section.disposition != DuelDisposition.LeftToRecover && section.wake != section.decided) ||
                (section.disposition != DuelDisposition.Lethal && (section.finishRequested || !string.IsNullOrEmpty(section.deathReceipt))) ||
                (!string.IsNullOrEmpty(section.deathReceipt) && !section.finishRequested) ||
                (section.disposition == DuelDisposition.Lethal && section.completed && string.IsNullOrEmpty(section.deathReceipt))))
                throw new ArgumentException("Invalid companion recovery checkpoint.", nameof(section));
            cursor = section == null ? null : Copy(section);
        }

        private static long AddTicks(long tick, long duration) =>
            tick > long.MaxValue - duration ? long.MaxValue : tick + duration;

        private static bool ValidPoint(in AgentWorldPoint point) => !string.IsNullOrWhiteSpace(point.RegionId) &&
            float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);

        private static CompanionRecoverySaveSection Copy(CompanionRecoverySaveSection value) => new()
        {
            version = value.version, duel = value.duel, outcome = value.outcome, region = value.region,
            deathReceipt = value.deathReceipt, disposition = value.disposition, collapse = value.collapse,
            decided = value.decided, wake = value.wake, processedThrough = value.processedThrough,
            finishRequested = value.finishRequested, completed = value.completed
        };
    }
}
