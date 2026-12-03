using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public sealed class AttemptEggLedger
    {
        public const int SectionVersion = 1;
        private readonly HashSet<Guid> roster = new();
        private readonly Dictionary<Guid, EggLost> losses = new();
        private long lastLossTick = -1;

        public string AttemptId { get; }
        public long Generation { get; }
        public int ViableCount => roster.Count - losses.Count;
        public AttemptTerminal? Terminal { get; private set; }
        public event Action<AttemptTerminal> Ended;

        // Restore receives the layout's full roster and the committed loss journal in phase order.
        public AttemptEggLedger(string attemptId, long generation, IEnumerable<Guid> eggIds,
            IEnumerable<EggLost> savedLosses = null, AttemptTerminal? savedTerminal = null)
        {
            if (string.IsNullOrWhiteSpace(attemptId) || generation < 0)
                throw new ArgumentException("Invalid attempt identity.");
            AttemptId = attemptId;
            Generation = generation;
            foreach (var egg in eggIds)
                if (egg == Guid.Empty || !roster.Add(egg)) throw new ArgumentException("Invalid egg roster.");
            if (roster.Count == 0) throw new ArgumentException("Attempt requires its full egg roster.");

            if (savedLosses != null)
            {
                foreach (var loss in savedLosses)
                    if (!ValidLoss(loss) || !losses.TryAdd(loss.Egg, loss))
                        throw new ArgumentException("Invalid or duplicate committed egg loss.");
                    else
                        Record(loss);
            }
            if (Terminal.HasValue != savedTerminal.HasValue ||
                savedTerminal is { } terminal && (!Matches(terminal.AttemptId, terminal.Generation) ||
                    !SameLoss(terminal.LastLoss, Terminal.Value.LastLoss)))
                throw new ArgumentException("Attempt terminal disagrees with the committed loss journal.");
        }

        public EggLost[] CaptureLosses()
        {
            var snapshot = new EggLost[losses.Count];
            losses.Values.CopyTo(snapshot, 0);
            Array.Sort(snapshot, (left, right) => left.Tick != right.Tick ? left.Tick.CompareTo(right.Tick) :
                left.Egg.CompareTo(right.Egg));
            // Preserve which committed loss actually closed the attempt, even for same-tick losses.
            if (Terminal is { } terminal)
            {
                int last = Array.FindIndex(snapshot, row => row.Egg == terminal.LastLoss.Egg);
                Array.Copy(snapshot, last + 1, snapshot, last, snapshot.Length - last - 1);
                snapshot[^1] = terminal.LastLoss;
            }
            return snapshot;
        }

        public bool ApplyLoss(string attemptId, long generation, in EggLost loss)
        {
            if (!Matches(attemptId, generation)) return false;
            if (losses.TryGetValue(loss.Egg, out var previous)) return SameLoss(previous, loss);
            if (Terminal.HasValue || !ValidLoss(loss)) return false;

            losses.Add(loss.Egg, loss);
            Record(loss);
            if (Terminal is { } terminal) Ended?.Invoke(terminal);
            return true;
        }

        public bool PermitsMissionAdvance(string attemptId, long generation) =>
            Matches(attemptId, generation) && !Terminal.HasValue;

        private void Record(in EggLost loss)
        {
            lastLossTick = loss.Tick;
            if (ViableCount == 0) Terminal = new AttemptTerminal(AttemptId, Generation, loss);
        }

        private bool ValidLoss(in EggLost loss) =>
            roster.Contains(loss.Egg) && loss.Tick >= 0 && loss.Tick >= lastLossTick && loss.Revision == 1 &&
            loss.Cause is EggLoss.Broken or EggLoss.Spoiled or EggLoss.Eaten;

        private bool Matches(string attemptId, long generation) => AttemptId == attemptId && Generation == generation;

        private static bool SameLoss(in EggLost a, in EggLost b) =>
            a.Egg == b.Egg && a.Cause == b.Cause && a.Tick == b.Tick && a.Revision == b.Revision;
    }
}
