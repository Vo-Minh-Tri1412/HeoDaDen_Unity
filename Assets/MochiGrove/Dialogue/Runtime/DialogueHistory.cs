using System;
using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;

namespace MochiGrove.Dialogue.Runtime
{
    internal sealed class DialogueHistory
    {
        private Dictionary<(string Dialogue, string Speaker, string Listener), DialogueRepeatRead> rows = new();
        private readonly List<(string Dialogue, string Speaker, string Listener)> expired = new();
        private long nextExpiry = long.MaxValue;

        internal bool CanAdmit(DialogueDefinition definition, in DialogueHook hook, long tick) =>
            !rows.TryGetValue(Key(definition, hook), out var row) ||
            (tick >= row.NextEligibleTick && (!definition.Once || !row.CompletedOnce));

        internal void Admit(DialogueDefinition definition, in DialogueHook hook, long tick)
        {
            var key = Key(definition, hook);
            rows.TryGetValue(key, out var previous);
            long deadline = DialogueCatalog.Until(tick, DialogueCatalog.Ticks(definition.CooldownSeconds));
            if (deadline == tick && !previous.CompletedOnce)
                return;
            rows[key] = new DialogueRepeatRead(key.Dialogue, key.Speaker, key.Listener, deadline, previous.CompletedOnce);
            if (!previous.CompletedOnce)
                nextExpiry = Math.Min(nextExpiry, deadline);
        }

        internal void Complete(DialogueDefinition definition, in DialogueHook hook, long admissionDeadline)
        {
            if (!definition.Once)
                return;
            var key = Key(definition, hook);
            rows.TryGetValue(key, out var previous);
            rows[key] = new DialogueRepeatRead(key.Dialogue, key.Speaker, key.Listener,
                Math.Max(previous.NextEligibleTick, admissionDeadline), true);
        }

        internal void Prune(long tick)
        {
            if (tick < nextExpiry)
                return;
            nextExpiry = long.MaxValue;
            foreach (var pair in rows)
            {
                if (pair.Value.CompletedOnce)
                    continue;
                if (tick >= pair.Value.NextEligibleTick)
                    expired.Add(pair.Key);
                else
                    nextExpiry = Math.Min(nextExpiry, pair.Value.NextEligibleTick);
            }
            foreach (var key in expired)
                rows.Remove(key);
            expired.Clear();
        }

        internal void Capture(long tick, List<DialogueRepeatRead> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            int start = destination.Count;
            foreach (var row in rows.Values)
                if (row.CompletedOnce || tick < row.NextEligibleTick)
                    destination.Add(row);
            destination.Sort(start, destination.Count - start, Comparer<DialogueRepeatRead>.Create(Compare));
        }

        internal bool TryRestore(IReadOnlyList<DialogueRepeatRead> source, long tick, DialogueCatalog catalog,
            List<string> missing)
        {
            if (source == null)
                return false;
            var prepared = new Dictionary<(string, string, string), DialogueRepeatRead>();
            var seen = new HashSet<(string, string, string)>();
            long preparedExpiry = long.MaxValue;
            foreach (var row in source)
            {
                if (!DialogueCatalog.IsId(row.DialogueId) || !DialogueCatalog.IsId(row.SpeakerAgentId) ||
                    (row.ListenerAgentId != null && (!DialogueCatalog.IsId(row.ListenerAgentId) ||
                    row.ListenerAgentId == row.SpeakerAgentId)) || row.NextEligibleTick < 0)
                    return false;
                bool found = catalog.TryResolveHistoryId(row.DialogueId, out string id);
                var key = (id, row.SpeakerAgentId, row.ListenerAgentId);
                if (!seen.Add(key))
                    return false;
                if (!found)
                {
                    missing.Add(id);
                    continue;
                }
                if (row.CompletedOnce || tick < row.NextEligibleTick)
                {
                    prepared.Add(key, new DialogueRepeatRead(id, row.SpeakerAgentId, row.ListenerAgentId,
                        row.NextEligibleTick, row.CompletedOnce));
                    if (!row.CompletedOnce)
                        preparedExpiry = Math.Min(preparedExpiry, row.NextEligibleTick);
                }
            }
            rows = prepared;
            nextExpiry = preparedExpiry;
            return true;
        }

        private static (string Dialogue, string Speaker, string Listener) Key(DialogueDefinition definition,
            in DialogueHook hook) => (definition.Id, hook.Initiator.InstanceId, hook.Partner?.InstanceId);

        private static int Compare(DialogueRepeatRead left, DialogueRepeatRead right)
        {
            int id = string.CompareOrdinal(left.DialogueId, right.DialogueId);
            if (id != 0)
                return id;
            int speaker = string.CompareOrdinal(left.SpeakerAgentId, right.SpeakerAgentId);
            return speaker != 0 ? speaker : string.CompareOrdinal(left.ListenerAgentId, right.ListenerAgentId);
        }
    }
}
