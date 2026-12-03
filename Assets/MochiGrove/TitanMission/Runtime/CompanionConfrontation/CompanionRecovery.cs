using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public sealed class CompanionRecovery
    {
        private readonly long livingRecoveryTicks;
        private readonly IConfrontationRecoveryWorld world;
        private readonly IBetrayalConfrontation confrontation;
        private CompanionRecoverySaveSection cursor;

        public CompanionRecovery(long livingRecoveryTicks, IBetrayalConfrontation confrontation,
            IConfrontationRecoveryWorld world)
        {
            if (livingRecoveryTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(livingRecoveryTicks));
            this.livingRecoveryTicks = livingRecoveryTicks;
            this.confrontation = confrontation ?? throw new ArgumentNullException(nameof(confrontation));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public bool TryBegin(in DuelDecision decision, in AgentWorldPoint collapse)
        {
            if (!MatchesDecision(decision.DuelId, decision.CombatOutcomeId, decision.Disposition, decision.Tick) ||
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
                case DuelDisposition.Lethal:
                    if (!cursor.finishRequested)
                        cursor.finishRequested = world.TryRequestFinishingEffect(cursor.duel, tick);
                    if (cursor.finishRequested && string.IsNullOrEmpty(cursor.deathReceipt) &&
                        world.TryGetDeathReceipt(cursor.duel, tick, out var receipt) && !string.IsNullOrWhiteSpace(receipt))
                        cursor.deathReceipt = receipt;
                    if (!string.IsNullOrEmpty(cursor.deathReceipt) && !world.IsEggTerminal(tick))
                        cursor.completed = world.TryCommitBadEnding(cursor.duel, cursor.deathReceipt, tick);
                    break;
                case DuelDisposition.LeftToRecover:
                    if (!cursor.contactCut)
                        cursor.contactCut = world.TryCutContact(cursor.duel, tick);
                    if (cursor.contactCut && tick >= cursor.wake)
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
            // Legacy effects may already be committed by their owners. A4 recovery must never replay them.
            if (section?.version == 1)
            {
                cursor = null;
                return;
            }
            if (section != null && (section.version != CompanionRecoverySaveSection.CurrentVersion ||
                !MatchesDecision(section.duel, section.outcome, section.disposition, section.decided) ||
                section.decided < 0 || section.processedThrough < section.decided || section.processedThrough > checkpointTick ||
                (section.disposition == DuelDisposition.LeftToRecover &&
                 (!ValidPoint(new AgentWorldPoint(section.region, section.collapse)) ||
                  section.wake != AddTicks(section.decided, livingRecoveryTicks) ||
                  (section.completed && (!section.contactCut || section.processedThrough < section.wake)))) ||
                (section.disposition == DuelDisposition.Lethal && (section.contactCut || section.wake != section.decided)) ||
                (section.disposition != DuelDisposition.Lethal && (section.finishRequested || !string.IsNullOrEmpty(section.deathReceipt))) ||
                (!string.IsNullOrEmpty(section.deathReceipt) && !section.finishRequested) ||
                (section.disposition == DuelDisposition.Lethal && section.completed && string.IsNullOrEmpty(section.deathReceipt))))
                throw new ArgumentException("Invalid companion recovery checkpoint.", nameof(section));
            cursor = section == null ? null : Copy(section);
        }

        private bool MatchesDecision(string duelId, string outcomeId, DuelDisposition disposition, long tick) =>
            disposition != DuelDisposition.TuxedoWon && confrontation.TryGetDecision(out var committed) &&
            committed.DuelId == duelId && committed.CombatOutcomeId == outcomeId &&
            committed.Disposition == disposition && committed.Tick == tick;

        private static long AddTicks(long tick, long duration) =>
            tick > long.MaxValue - duration ? long.MaxValue : tick + duration;

        private static bool ValidPoint(in AgentWorldPoint point) => !string.IsNullOrWhiteSpace(point.RegionId) &&
            float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);

        private static CompanionRecoverySaveSection Copy(CompanionRecoverySaveSection value) => new()
        {
            version = value.version, duel = value.duel, outcome = value.outcome, region = value.region,
            deathReceipt = value.deathReceipt, disposition = value.disposition, collapse = value.collapse,
            decided = value.decided, wake = value.wake, processedThrough = value.processedThrough,
            contactCut = value.contactCut, finishRequested = value.finishRequested, completed = value.completed
        };
    }
}
