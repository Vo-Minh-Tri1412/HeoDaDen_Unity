using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public sealed class EggConditionSystem : IEggCondition
    {
        public const int SectionVersion = 1;
        private readonly IEggConditionWorld world;
        private readonly Func<string, EggDefinition> definition;
        private readonly Dictionary<Guid, EggConditionState> eggs = new();
        private readonly Dictionary<ActionEffectKey, EggImpactReceipt> impacts = new();

        public event Action<EggLost> Lost;

        public EggConditionSystem(IEggConditionWorld world, Func<string, EggDefinition> definition,
            IEnumerable<EggConditionState> states, IEnumerable<EggImpactReceipt> receipts = null)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
            var recipients = new HashSet<SubjectRef>();
            foreach (var state in states)
            {
                if (state.Egg == Guid.Empty || definition(state.DefinitionId)?.Id != state.DefinitionId ||
                    state.Recipient.Kind != SubjectKind.WorldObject || string.IsNullOrWhiteSpace(state.Recipient.InstanceId) ||
                    state.Recipient.Generation < 0 || !recipients.Add(state.Recipient) ||
                    state.Tick < 0 || !InUnitInterval(state.Freshness) || !InUnitInterval(state.Integrity) ||
                    !ValidLoss(state) || !ValidDecayCursor(state) || !eggs.TryAdd(state.Egg, state))
                    throw new ArgumentException("Invalid or duplicate egg state.");
            }
            if (receipts == null) return;
            foreach (var receipt in receipts)
            {
                if (!eggs.TryGetValue(receipt.Egg, out var state) || receipt.Tick < 0 || receipt.Tick > state.Tick ||
                    !ValidKey(receipt.Key, state) || !float.IsFinite(receipt.Joules) || receipt.Joules < 0 ||
                    receipt.Consumed && (receipt.Joules != 0 || state.Loss != EggLoss.Eaten || state.Tick != receipt.Tick) ||
                    !impacts.TryAdd(receipt.Key, receipt))
                    throw new ArgumentException("Invalid or duplicate egg impact receipt.");
            }
        }

        public static EggConditionSystem Restore(IEggConditionWorld world, Func<string, EggDefinition> definition,
            EggConditionSection section)
        {
            if (section?.Version != SectionVersion || section.States == null || section.Receipts == null)
                throw new ArgumentException("Unsupported or incomplete egg condition section.", nameof(section));
            return new EggConditionSystem(world, definition, section.States, section.Receipts);
        }

        public EggConditionSection Capture()
        {
            var states = new EggConditionState[eggs.Count];
            var receipts = new EggImpactReceipt[impacts.Count];
            eggs.Values.CopyTo(states, 0);
            impacts.Values.CopyTo(receipts, 0);
            Array.Sort(states, (a, b) => a.Egg.CompareTo(b.Egg));
            return new EggConditionSection(SectionVersion, states, receipts);
        }

        public bool TryRead(Guid egg, out (float fresh01, float integrity01, EggLoss loss) state)
        {
            state = default;
            if (!eggs.TryGetValue(egg, out var current)) return false;
            state = ((float)current.Freshness, (float)current.Integrity, current.Loss);
            return true;
        }

        internal bool IsLiveAt(Guid egg, long tick) => eggs.TryGetValue(egg, out var state) &&
            state.Tick == tick && state.Loss == EggLoss.None;

        public void Step(Guid egg, long throughTick)
        {
            if (!eggs.TryGetValue(egg, out var current))
                throw new InvalidOperationException("Egg is absent from the condition section.");
            if (throughTick < current.Tick || current.Loss != EggLoss.None) return;
            AdvanceThermal(ref current, throughTick);
            if (current.Freshness == 0) CommitLoss(current, EggLoss.Spoiled);
            else eggs[egg] = current;
        }

        // Before jumping the clock, find the earliest transition across the attempt's complete egg roster.
        // False means the sample is incomplete. The caller must stop at the returned known boundary.
        public bool TryPlanThermal(Guid egg, long throughTick, out long knownThrough, out long? spoilAt)
        {
            spoilAt = null;
            knownThrough = throughTick;
            if (!eggs.TryGetValue(egg, out var current) || throughTick < current.Tick)
                throw new ArgumentException("Invalid egg thermal planning request.");
            if (current.Loss != EggLoss.None) return true;
            AdvanceThermal(ref current, throughTick);
            knownThrough = current.Tick;
            if (current.Freshness == 0) spoilAt = current.Tick;
            return spoilAt.HasValue || knownThrough == throughTick;
        }

        private void AdvanceThermal(ref EggConditionState current, long throughTick)
        {
            var profile = definition(current.DefinitionId);
            while (current.Tick < throughTick)
            {
                if (!world.TrySample(current.Egg, current.Tick + 1, throughTick, out long end, out double celsius))
                    return;
                if (end <= current.Tick || end > throughTick || !double.IsFinite(celsius) || celsius < -273.15)
                    throw new InvalidOperationException("Invalid egg thermal interval.");

                double rate = profile.DecayPerSecond(celsius) / SimulationClock.TicksPerSecond;
                if (current.DecayPerTick != rate)
                {
                    current.DecayStartFreshness = current.Freshness;
                    current.DecayStartTick = current.Tick;
                    current.DecayPerTick = rate;
                }
                long ticks = end - current.DecayStartTick;
                double remaining = current.DecayStartFreshness - rate * ticks;
                if (remaining <= 0)
                {
                    double crossing = Math.Ceiling(current.DecayStartFreshness / rate);
                    current.Tick = crossing >= ticks ? end : current.DecayStartTick + Math.Max(1, (long)crossing);
                    current.Freshness = 0;
                    return;
                }

                current.Tick = end;
                current.Freshness = remaining;
            }
        }

        public bool TryImpact(Guid egg, in ActionEffectKey impact, long tick, float joules) =>
            TryApply(new EggImpactReceipt(impact, egg, tick, joules, false));

        // Call only from the owner of a committed consumption fact. Wildlife has no such producer in SD4.
        public bool ApplyCommittedConsumption(Guid egg, in ActionEffectKey receipt, long tick) =>
            TryApply(new EggImpactReceipt(receipt, egg, tick, 0, true));

        private bool TryApply(in EggImpactReceipt receipt)
        {
            if (impacts.TryGetValue(receipt.Key, out var previous)) return previous.Matches(receipt);
            if (!eggs.TryGetValue(receipt.Egg, out var current) || !ValidKey(receipt.Key, current) ||
                current.Loss != EggLoss.None || receipt.Tick < current.Tick ||
                !float.IsFinite(receipt.Joules) || receipt.Joules < 0)
                return false;

            Step(receipt.Egg, receipt.Tick);
            current = eggs[receipt.Egg];
            if (current.Tick != receipt.Tick || current.Loss != EggLoss.None) return false;

            double integrity = Math.Max(0, current.Integrity - definition(current.DefinitionId).Damage(receipt.Joules));
            current.Integrity = integrity;
            EggLoss cause = receipt.Consumed ? EggLoss.Eaten : integrity == 0 ? EggLoss.Broken : EggLoss.None;
            if (cause == EggLoss.None)
            {
                eggs[receipt.Egg] = current;
                impacts.Add(receipt.Key, receipt);
                return true;
            }
            return CommitLoss(current, cause, receipt);
        }

        private bool CommitLoss(EggConditionState state, EggLoss cause, EggImpactReceipt? receipt = null)
        {
            var fact = new EggLost(state.Egg, cause, state.Tick, checked(state.LossRevision + 1));
            if (!world.TryTombstone(fact))
                throw new InvalidOperationException("Failed to tombstone the authoritative egg entry.");
            state.Loss = cause;
            state.LossRevision = fact.Revision;
            eggs[state.Egg] = state;
            if (receipt.HasValue) impacts.Add(receipt.Value.Key, receipt.Value);
            Lost?.Invoke(fact);
            return true;
        }

        private static bool ValidKey(in ActionEffectKey key, EggConditionState state) =>
            key.Recipient is { } recipient && recipient.Equals(state.Recipient) &&
            key.Execution.Number >= 0 && key.Execution.Driver.Generation >= 0 &&
            !string.IsNullOrWhiteSpace(key.Execution.Driver.InstanceId) &&
            !string.IsNullOrWhiteSpace(key.EffectId) && key.Ordinal >= 0;

        private static bool InUnitInterval(double value) => value >= 0 && value <= 1;

        private static bool ValidDecayCursor(EggConditionState state) =>
            state.DecayStartTick >= 0 && state.DecayStartTick <= state.Tick &&
            InUnitInterval(state.DecayStartFreshness) && double.IsFinite(state.DecayPerTick) && state.DecayPerTick >= 0 &&
            state.Freshness == Math.Max(0, state.DecayStartFreshness - state.DecayPerTick *
                (state.Tick - state.DecayStartTick));

        private static bool ValidLoss(EggConditionState state) => state.Loss switch
        {
            EggLoss.None => state.LossRevision == 0 && state.Freshness > 0 && state.Integrity > 0,
            EggLoss.Spoiled => state.LossRevision == 1 && state.Freshness == 0 && state.Integrity > 0,
            EggLoss.Broken => state.LossRevision == 1 && state.Integrity == 0 && state.Freshness > 0,
            EggLoss.Eaten => state.LossRevision == 1 && state.Freshness > 0 && state.Integrity > 0,
            _ => false
        };
    }
}
