using System;
using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime
{
    internal sealed class DialogueHookQueue
    {
        private readonly DialogueCatalog catalog;
        private readonly int capacity;
        private readonly Dictionary<(string Source, SubjectRef Initiator, string Occurrence), PendingDialogueHook> seen = new();
        private readonly List<(string Source, SubjectRef Initiator, string Occurrence)> expired = new();
        private readonly List<PendingDialogueHook> waiting = new();
        private long nextExpiry = long.MaxValue;

        internal DialogueHookQueue(DialogueCatalog catalog, int capacity)
        {
            this.catalog = catalog;
            this.capacity = capacity;
        }

        internal DialogueSubmit Raise(in DialogueHook hook, long tick, out PendingDialogueHook evicted)
        {
            evicted = null;
            if (!DialogueCatalog.IsId(hook.SourceKindId) || !DialogueCatalog.IsId(hook.OccurrenceId) ||
                !DialogueCatalog.IsId(hook.HookId) || !ValidSubject(hook.Initiator) || hook.RaisedTick < 0 ||
                hook.ExpiresTick <= hook.RaisedTick || (hook.Partner.HasValue &&
                    (!ValidSubject(hook.Partner.Value) || hook.Partner.Value.InstanceId == hook.Initiator.InstanceId)))
                return DialogueSubmit.Invalid;
            var key = (hook.SourceKindId, hook.Initiator, hook.OccurrenceId);
            if (seen.TryGetValue(key, out var previous) && tick < previous.Deadline)
                return previous.Matches(hook) ? DialogueSubmit.Duplicate : DialogueSubmit.Invalid;
            if (!catalog.TryGetHook(hook.HookId, out var binding) || !Accepts(binding, hook))
                return DialogueSubmit.Unbound;

            var entry = new PendingDialogueHook(hook, binding);
            if (tick >= entry.Deadline)
                return DialogueSubmit.Expired;
            entry.Priority = catalog.Variants(hook.HookId)[0].Priority;
            if (waiting.Count >= capacity)
            {
                foreach (var candidate in waiting)
                    if (candidate.Binding.Decorative && (evicted == null || PendingDialogueHook.Compare(candidate, evicted) > 0))
                        evicted = candidate;
                if (evicted == null || (binding.Decorative && PendingDialogueHook.Compare(entry, evicted) >= 0))
                {
                    evicted = null;
                    return DialogueSubmit.Busy;
                }
                waiting.Remove(evicted);
            }
            seen[key] = entry;
            waiting.Add(entry);
            nextExpiry = Math.Min(nextExpiry, entry.Deadline);
            return DialogueSubmit.Queued;
        }

        internal void ReadReady(long tick, List<PendingDialogueHook> destination)
        {
            destination.Clear();
            foreach (var entry in waiting)
                if (entry.Hook.RaisedTick <= tick)
                    destination.Add(entry);
        }

        internal void Remove(PendingDialogueHook entry) => waiting.Remove(entry);
        internal bool Contains(PendingDialogueHook entry) => waiting.Contains(entry);
        internal void ClearPending() => waiting.Clear();

        internal void Interrupt(in SubjectRef subject)
        {
            for (int i = waiting.Count - 1; i >= 0; --i)
            {
                var hook = waiting[i].Hook;
                if (hook.Initiator.Equals(subject) || (hook.Partner.HasValue && hook.Partner.Value.Equals(subject)))
                    waiting.RemoveAt(i);
            }
        }

        internal void Prune(long tick)
        {
            if (tick < nextExpiry)
                return;
            nextExpiry = long.MaxValue;
            foreach (var pair in seen)
            {
                if (tick >= pair.Value.Deadline)
                    expired.Add(pair.Key);
                else
                    nextExpiry = Math.Min(nextExpiry, pair.Value.Deadline);
            }
            foreach (var key in expired)
                seen.Remove(key);
            expired.Clear();
        }

        internal static bool ValidSubject(in SubjectRef subject) => subject.Kind == SubjectKind.Agent &&
            subject.Generation >= 0 && DialogueCatalog.IsId(subject.InstanceId);

        private static bool Accepts(DialogueHookDefinition binding, in DialogueHook hook)
        {
            if ((binding.PartnerMode == DialoguePartnerMode.Paired) != hook.Partner.HasValue)
                return false;
            var sources = binding.SourceKindIds;
            for (int i = 0; i < sources.Count; ++i)
                if (sources[i] == hook.SourceKindId)
                    return true;
            return false;
        }
    }
}
