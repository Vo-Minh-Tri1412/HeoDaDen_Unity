using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime
{
    /// <summary>One instance per attempt. Owners and the host call it on the simulation thread.</summary>
    public sealed class DialogueRuntime : IDialogue, IDialogueHistory
    {
        private readonly string attemptId;
        private readonly DialogueCatalog catalog;
        private readonly IDialogueWorld world;
        private readonly IAgentTraceField traces;
        private readonly DialogueRules rules;
        private readonly DialogueHookQueue hooks;
        private readonly DialogueHistory history = new();
        private readonly List<DialogueSession> sessions = new();
        private readonly Dictionary<ActionExecutionId, DialogueSession> byExecution = new();
        private readonly Dictionary<SubjectRef, ActionExecutionId> voices = new();
        private readonly List<PendingDialogueHook> ready = new();
        private readonly List<DialogueInput> inputs = new();
        private readonly Dictionary<SubjectRef, long> interrupted = new();
        private readonly List<SubjectRef> oldInterrupts = new();
        private readonly HashSet<string> missingDefinitions = new(StringComparer.Ordinal);
        private readonly int admissionsPerTick;
        private readonly int maxBarks;
        private int barks;
        private long tick;
        private long lastStep = -1;
        private bool fastForward;
        private bool committing;

        public event Action<DialogueLineStarted> LineStarted;
        public event Action<DialogueLineStarted> LineStopped;
        public event Action<DialogueEnded> Ended;
        public event Action<DialogueDiagnosticKind, string> Diagnostic;

        public DialogueRuntime(string attemptId, DialogueCatalog catalog, IDialogueWorld world,
            IAgentTraceField traces = null, int hookCapacity = 16, int admissionsPerTick = 4, int maxBarks = 4)
        {
            if (!DialogueCatalog.IsId(attemptId))
                throw new ArgumentException("Expected a stable attempt ID.", nameof(attemptId));
            if (hookCapacity < 1 || admissionsPerTick < 1 || maxBarks < 1)
                throw new ArgumentOutOfRangeException(nameof(hookCapacity), "Dialogue limits must be positive.");
            this.attemptId = attemptId;
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.traces = traces;
            this.admissionsPerTick = admissionsPerTick;
            this.maxBarks = maxBarks;
            rules = new DialogueRules(catalog, world);
            hooks = new DialogueHookQueue(catalog, hookCapacity);
        }

        public DialogueSubmit Raise(in DialogueHook occurrence)
        {
            if (fastForward)
            {
                Diagnostic?.Invoke(DialogueDiagnosticKind.FastForward, occurrence.HookId);
                return DialogueSubmit.Expired;
            }
            var result = hooks.Raise(occurrence, tick, out var evicted);
            if (evicted != null)
                Diagnose(DialogueDiagnosticKind.Busy, evicted.Hook);
            if (result == DialogueSubmit.Expired)
                Diagnose(DialogueDiagnosticKind.Expired, occurrence);
            else if (result == DialogueSubmit.Unbound)
                Diagnose(DialogueDiagnosticKind.Unbound, occurrence);
            else if (result == DialogueSubmit.Busy)
                Diagnose(DialogueDiagnosticKind.Busy, occurrence);
            return result;
        }

        public DialogueSubmit Submit(in DialogueInput input)
        {
            if (!byExecution.TryGetValue(input.Execution, out var session) || !session.Involves(input.Participant) ||
                session.Definition.Mode == DialogueMode.Bark || input.ViewRevision != session.Revision ||
                input.Kind is < DialogueInputKind.Accept or > DialogueInputKind.Leave ||
                (input.Kind == DialogueInputKind.Choose && !DialogueCatalog.IsId(input.ChoiceId)))
                return DialogueSubmit.Invalid;
            if (tick >= session.Deadline)
                return DialogueSubmit.Expired;
            foreach (var queued in inputs)
                if (queued.Execution.Equals(input.Execution) && queued.Participant.Equals(input.Participant) &&
                    queued.ViewRevision == input.ViewRevision && queued.Kind == input.Kind && queued.ChoiceId == input.ChoiceId)
                    return DialogueSubmit.Duplicate;
            if (inputs.Count >= 64)
                return DialogueSubmit.Busy;
            inputs.Add(input);
            return DialogueSubmit.Queued;
        }

        public void Step(long tick)
        {
            EnsureOutsideCommit(tick);
            if (lastStep == tick)
                return;
            this.tick = tick;
            lastStep = tick;
            committing = true;
            try
            {
                hooks.Prune(tick);
                history.Prune(tick);
                PruneInterrupts();
                if (fastForward)
                    return;
                hooks.ReadReady(tick, ready);
                int inputCount = inputs.Count;
                RefreshSessions();
                for (int i = 0; i < inputCount; ++i)
                    Handle(inputs[i]);
                inputs.RemoveRange(0, inputCount);
                AdmitReady();
            }
            finally
            {
                ready.Clear();
                committing = false;
            }
        }

        public void Interrupt(in SubjectRef participant, long tick)
        {
            EnsureOutsideCommit(tick);
            this.tick = tick;
            interrupted[participant] = tick;
            hooks.Interrupt(participant);
            committing = true;
            try
            {
                for (int i = 0; i < sessions.Count;)
                {
                    if (sessions[i].Involves(participant))
                        Finish(sessions[i], DialogueStop.Interrupted);
                    else
                        ++i;
                }
            }
            finally
            {
                committing = false;
            }
        }

        public void EndAll(long tick)
        {
            EnsureOutsideCommit(tick);
            this.tick = tick;
            committing = true;
            try
            {
                while (sessions.Count != 0)
                    Finish(sessions[0], DialogueStop.Interrupted);
                inputs.Clear();
                hooks.ClearPending();
            }
            finally
            {
                committing = false;
            }
        }

        public void SetFastForward(bool active, long tick)
        {
            EnsureOutsideCommit(tick);
            fastForward = active;
            if (active)
                EndAll(tick);
            else
                this.tick = tick;
        }

        public void CollectExecutions(List<ActionExecutionId> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            foreach (var session in sessions)
                destination.Add(session.Execution);
        }

        public bool TryReadView(in ActionExecutionId execution, out DialogueViewRead view,
            List<DialogueChoiceRead> choices)
        {
            view = default;
            if (!byExecution.TryGetValue(execution, out var session))
                return false;
            var phase = Phase(session);
            SubjectRef? speaker = session.Voiced?.Speaker;
            if (session.Node?.Kind == DialogueNodeKind.Line)
                speaker = session.Resolve(session.Node.Role);
            string key = phase == DialogueViewPhase.Line ? session.Node.TextKey : null;
            if (phase == DialogueViewPhase.Choices && choices != null)
            {
                var options = session.Node.Options;
                for (int i = 0; i < options.Count; ++i)
                    if ((session.Options & (1 << i)) != 0)
                        choices.Add(new DialogueChoiceRead(options[i].Id, options[i].TextKey));
            }
            view = new DialogueViewRead(execution, session.Revision, phase, speaker, session.Hook.Partner,
                key, phase == DialogueViewPhase.Choices ? session.ReasonTextKey : null, session.Deadline);
            return true;
        }

        public bool TryReadSubtitle(in ActionExecutionId execution, in SubjectRef audience, out string textKey)
        {
            textKey = null;
            if (!byExecution.TryGetValue(execution, out var session) || session.GraceDeadline.HasValue ||
                !session.Voiced.HasValue || tick >= session.VoiceEnds ||
                !DialogueHookQueue.ValidSubject(audience) || session.Voiced.Value.Speaker.Equals(audience))
                return false;

            var line = session.Invited ? session.Definition.InviteCue : session.Node;
            var speaker = session.Voiced.Value.Speaker;
            float range = Math.Min(catalog.Voice(line.VoiceProfileId).RangeMeters,
                catalog.Voice(session.Definition.AccessVoiceProfileId).RangeMeters);
            if (rules.ReadChannel(speaker, audience, range, true, tick, out _,
                requireParticipation: false) != DialogueAccess.Available)
                return false;
            textKey = line.TextKey;
            return true;
        }

        public void Capture(List<DialogueRepeatRead> destination) => history.Capture(tick, destination);

        public DialogueHistorySnapshot CaptureSnapshot()
        {
            var rows = new List<DialogueRepeatRead>();
            Capture(rows);
            return new DialogueHistorySnapshot(DialogueHistorySnapshot.CurrentVersion, attemptId, rows);
        }

        public bool TryRestoreSnapshot(DialogueHistorySnapshot snapshot, long tick) =>
            snapshot == null ? TryRestore(Array.Empty<DialogueRepeatRead>(), tick) :
            snapshot.Version == DialogueHistorySnapshot.CurrentVersion && snapshot.AttemptId == attemptId &&
                TryRestore(snapshot.Rows, tick);

        public bool TryRestore(IReadOnlyList<DialogueRepeatRead> rows, long tick)
        {
            if (committing)
                throw new InvalidOperationException("Restore must run outside a dialogue commit.");
            if (tick < 0)
                return false;
            var missing = new List<string>();
            if (!history.TryRestore(rows, tick, catalog, missing))
                return false;

            // Restore may rewind the clock. The host restores C01 and the other owners at the same boundary.
            this.tick = tick;
            lastStep = tick;
            fastForward = false;
            committing = true;
            try
            {
                while (sessions.Count != 0)
                    Finish(sessions[0], DialogueStop.Interrupted, publishEnd: false);
                inputs.Clear();
                hooks.ClearPending();
                interrupted.Clear();
                missing.Sort(StringComparer.Ordinal);
                foreach (string id in missing)
                    if (missingDefinitions.Add(id))
                        Diagnostic?.Invoke(DialogueDiagnosticKind.MissingDefinition, id);
            }
            finally
            {
                committing = false;
            }
            return true;
        }

        private void AdmitReady()
        {
            foreach (var entry in ready)
            {
                if (!hooks.Contains(entry))
                    continue;
                if (tick >= entry.Deadline || WasInterrupted(entry.Hook))
                {
                    hooks.Remove(entry);
                    Diagnose(tick >= entry.Deadline ? DialogueDiagnosticKind.Expired :
                        DialogueDiagnosticKind.Ineligible, entry.Hook);
                    entry.Candidate = null;
                    continue;
                }
                entry.Candidate = rules.Select(entry, tick);
                if (entry.Candidate != null)
                    entry.Priority = entry.Candidate.Priority;
                else
                {
                    hooks.Remove(entry);
                    Diagnose(DialogueDiagnosticKind.Ineligible, entry.Hook);
                }
            }
            ready.Sort(PendingDialogueHook.Compare);
            int attempts = 0;
            foreach (var entry in ready)
            {
                if (entry.Candidate == null || !hooks.Contains(entry))
                    continue;
                if (attempts == admissionsPerTick)
                    break;
                ++attempts;
                if (!history.CanAdmit(entry.Candidate, entry.Hook, tick))
                {
                    hooks.Remove(entry);
                    Diagnose(DialogueDiagnosticKind.RepeatBlocked, entry.Hook);
                }
                else if (TryAdmit(entry))
                    hooks.Remove(entry);
                else if (!entry.Binding.WaitWhenBusy)
                {
                    hooks.Remove(entry);
                    Diagnose(DialogueDiagnosticKind.Busy, entry.Hook);
                }
            }
        }

        private bool TryAdmit(PendingDialogueHook entry)
        {
            var definition = entry.Candidate;
            var hook = entry.Hook;
            bool bark = definition.Mode == DialogueMode.Bark;
            bool invite = !bark && entry.Binding.Opening == DialogueOpening.Invite;
            foreach (var active in sessions)
                if (active.Definition == definition && active.Hook.Initiator.InstanceId == hook.Initiator.InstanceId &&
                    active.Hook.Partner?.InstanceId == hook.Partner?.InstanceId)
                    return false;
            var first = invite ? definition.InviteCue : catalog.Node(definition.Id, definition.EntryNodeId);
            var speakingRole = first?.Kind == DialogueNodeKind.Line ? (DialogueRole?)first.Role : null;
            if ((bark && barks >= maxBarks) || (speakingRole.HasValue &&
                voices.ContainsKey(speakingRole.Value == DialogueRole.Initiator ? hook.Initiator : hook.Partner.Value)))
                return false;
            if (!world.TryIssueExecution(hook.Initiator, out var execution))
                return false;
            if (!execution.Driver.Equals(hook.Initiator) || execution.Number <= 0 || byExecution.ContainsKey(execution))
                throw new InvalidOperationException("The action gate supplied an invalid dialogue execution.");

            long deadline = invite ? entry.Deadline : SessionDeadline(definition);
            if (bark)
                deadline = DialogueCatalog.Until(tick, DialogueCatalog.Ticks(catalog.Voice(first.VoiceProfileId).DurationSeconds));
            var session = new DialogueSession(execution, hook, definition, tick, deadline, invite);
            if (!bark && !invite)
            {
                if (!world.TryAcquire(execution, hook.Initiator, hook.Partner.Value))
                    return false;
                session.Leased = true;
            }

            if (!IsEligible(session) || (speakingRole.HasValue &&
                rules.LineAccess(session, first, tick, out _) != DialogueAccess.Available))
            {
                if (session.Leased)
                    world.Release(execution);
                Diagnose(DialogueDiagnosticKind.Ineligible, hook);
                return true;
            }

            history.Admit(definition, hook, tick);
            sessions.Add(session);
            byExecution.Add(execution, session);
            if (bark)
                ++barks;
            if (!invite)
                Enter(session, first);
            else
            {
                ++session.Revision;
                if (first != null && !StartLine(session, first))
                    Finish(session, DialogueStop.Unavailable);
            }
            return true;
        }

        private void RefreshSessions()
        {
            for (int i = 0; i < sessions.Count;)
            {
                var session = sessions[i];
                Refresh(session);
                if (byExecution.ContainsKey(session.Execution))
                    ++i;
            }
        }

        private bool Refresh(DialogueSession session)
        {
            bool bark = session.Definition.Mode == DialogueMode.Bark;
            if ((!bark && tick >= session.Deadline) ||
                (session.GraceDeadline.HasValue && tick >= session.GraceDeadline.Value))
            {
                Finish(session, DialogueStop.Expired);
                return false;
            }
            if ((session.Leased && !world.Owns(session.Execution)) ||
                !rules.Matches(session.Definition.Conditions, session.Hook, tick))
            {
                Finish(session, DialogueStop.Interrupted);
                return false;
            }

            var access = rules.Access(session.Definition, session.Hook, tick);
            var line = session.Invited ?
                (session.Started && tick < session.VoiceEnds ? session.Definition.InviteCue : null) : session.Node;
            if (line?.Kind == DialogueNodeKind.Line)
                access = (DialogueAccess)Math.Max((int)access, (int)rules.LineAccess(session, line, tick, out _));
            if (access != DialogueAccess.Available)
            {
                if (access == DialogueAccess.Unavailable || session.Definition.GraceSeconds == 0 || bark)
                    Finish(session, DialogueStop.Unavailable);
                else if (!session.GraceDeadline.HasValue)
                {
                    session.GraceDeadline = DialogueCatalog.Until(tick, DialogueCatalog.Ticks(session.Definition.GraceSeconds));
                    ++session.Revision;
                    StopVoice(session);
                }
                return false;
            }

            if (session.GraceDeadline.HasValue)
            {
                session.GraceDeadline = null;
                ++session.Revision;
            }
            if (session.Voiced.HasValue && tick >= session.VoiceEnds)
                StopVoice(session);
            if (bark && tick >= session.VoiceEnds)
            {
                Finish(session, DialogueStop.Completed);
                return false;
            }
            if (session.Node?.Kind == DialogueNodeKind.Choice)
                return RefreshChoices(session);
            return true;
        }

        private void Handle(in DialogueInput input)
        {
            if (!byExecution.TryGetValue(input.Execution, out var session) || input.ViewRevision != session.Revision)
                return;
            if (input.Kind == DialogueInputKind.Leave)
            {
                Finish(session, DialogueStop.Declined);
                return;
            }
            if (!Refresh(session) || input.ViewRevision != session.Revision)
                return;

            if (session.Invited)
            {
                if (input.Kind == DialogueInputKind.Accept && session.Hook.Partner.Value.Equals(input.Participant))
                    Accept(session);
                return;
            }

            var node = session.Node;
            var controller = node.Kind == DialogueNodeKind.Choice ? session.Resolve(node.Role) :
                session.Resolve(node.Role == DialogueRole.Initiator ? DialogueRole.Partner : DialogueRole.Initiator);
            if (!controller.Equals(input.Participant))
                return;

            if (node.Kind == DialogueNodeKind.Line && input.Kind == DialogueInputKind.Advance && tick >= session.CanAdvanceAt)
                Enter(session, catalog.Node(session.Definition.Id, node.NextNodeId));
            else if (node.Kind == DialogueNodeKind.Choice && input.Kind == DialogueInputKind.Choose)
                Choose(session, input.ChoiceId);
        }

        private void Accept(DialogueSession session)
        {
            var hook = session.Hook;
            if (!world.TryAcquire(session.Execution, hook.Initiator, hook.Partner.Value))
            {
                if (session.Started || !catalog.TryGetHook(hook.HookId, out var binding) || !binding.WaitWhenBusy)
                    Finish(session, DialogueStop.Unavailable);
                return;
            }
            session.Leased = true;
            if (!IsEligible(session))
            {
                Finish(session, DialogueStop.Unavailable);
                return;
            }
            session.Invited = false;
            session.Deadline = SessionDeadline(session.Definition);
            Enter(session, catalog.Node(session.Definition.Id, session.Definition.EntryNodeId));
        }

        private void Choose(DialogueSession session, string choiceId)
        {
            var options = session.Node.Options;
            for (int i = 0; i < options.Count; ++i)
            {
                var option = options[i];
                if ((session.Options & (1 << i)) == 0 || option.Id != choiceId)
                    continue;
                if (option.CommandId == null || option.CommandId.Length == 0)
                    Enter(session, catalog.Node(session.Definition.Id, option.NextNodeId));
                else
                    Handoff(session, option);
                return;
            }
        }

        private void Handoff(DialogueSession session, DialogueChoice option)
        {
            var command = catalog.Command(option.CommandId);
            var request = new DialogueHandoff(session.Execution, session.Definition.Id, option.Id, command,
                session.Resolve(command.Sender), session.Resolve(command.Recipient), session.Resolve(command.Owner), tick);
            switch (world.TryHandoff(request, out string reasonKey))
            {
                case DialogueHandoffResult.Applied:
                case DialogueHandoffResult.AlreadyApplied:
                    Finish(session, DialogueStop.HandedOff);
                    break;
                case DialogueHandoffResult.Rejected:
                    session.ReasonTextKey = DialogueCatalog.IsId(reasonKey) ? reasonKey : null;
                    ++session.Revision;
                    Refresh(session);
                    break;
                default:
                    throw new InvalidOperationException("The owner supplied an invalid handoff result.");
            }
        }

        private void Enter(DialogueSession session, DialogueNode next)
        {
            StopVoice(session);
            session.Node = next;
            session.Options = 0;
            session.ReasonTextKey = null;
            ++session.Revision;

            if (next.Kind == DialogueNodeKind.End)
                Finish(session, DialogueStop.Completed);
            else if (next.Kind == DialogueNodeKind.Choice)
                RefreshChoices(session);
            else if (!StartLine(session, next))
                Finish(session, DialogueStop.Unavailable);
        }

        private bool RefreshChoices(DialogueSession session)
        {
            int options = rules.AvailableOptions(session, tick);
            if (options == 0)
            {
                string fallback = session.Node.FallbackNodeId;
                if (string.IsNullOrEmpty(fallback))
                    Finish(session, DialogueStop.NoEligibleChoice);
                else
                    Enter(session, catalog.Node(session.Definition.Id, fallback));
                return false;
            }
            if (session.Options != options)
            {
                session.Options = options;
                ++session.Revision;
            }
            return true;
        }

        private bool StartLine(DialogueSession session, DialogueNode line)
        {
            var speaker = session.Resolve(line.Role);
            if (voices.ContainsKey(speaker) ||
                rules.LineAccess(session, line, tick, out var access) != DialogueAccess.Available)
                return false;
            var voice = catalog.Voice(line.VoiceProfileId);
            session.CanAdvanceAt = DialogueCatalog.Until(tick, DialogueCatalog.Ticks(voice.MinReadSeconds));
            session.VoiceEnds = DialogueCatalog.Until(tick, DialogueCatalog.Ticks(voice.DurationSeconds));
            var fact = new DialogueLineStarted(session.Execution, session.Revision, speaker, voice.Id,
                access.VoicePoint, tick);
            voices.Add(speaker, session.Execution);
            session.Voiced = fact;
            bool firstLine = !session.Started;
            session.Started = true;

            if (!(firstLine && session.Hook.ExistingSpeechTrace) && voice.Trace != null)
            {
                var trace = voice.Trace;
                string id = FormattableString.Invariant(
                    $"dialogue/{attemptId.Length}:{attemptId}/{session.Execution.Driver.InstanceId.Length}:{session.Execution.Driver.InstanceId}/{session.Execution.Driver.Generation}/{session.Execution.Number}/{session.Revision}/{speaker.InstanceId.Length}:{speaker.InstanceId}/{speaker.Generation}");
                var speech = new AgentTrace(id, trace.Id, fact.Position, new AgentId(speaker.InstanceId),
                    tick, tick, DialogueCatalog.Until(tick, trace.LifetimeTicks), trace.Channels,
                    trace.DefaultIntensity, trace.RangeMeters, 0);
                if (traces == null || !traces.TryPublish(speech))
                    Diagnose(DialogueDiagnosticKind.TraceRejected, session.Hook);
            }
            LineStarted?.Invoke(fact);
            return true;
        }

        private void StopVoice(DialogueSession session)
        {
            if (!session.Voiced.HasValue)
                return;
            var fact = session.Voiced.Value;
            session.Voiced = null;
            voices.Remove(fact.Speaker);
            LineStopped?.Invoke(fact);
        }

        private void Finish(DialogueSession session, DialogueStop reason, bool publishEnd = true)
        {
            byExecution.Remove(session.Execution);
            sessions.Remove(session);
            if (session.Definition.Mode == DialogueMode.Bark)
                --barks;
            if (reason == DialogueStop.Completed || reason == DialogueStop.HandedOff)
                history.Complete(session.Definition, session.Hook, session.CooldownDeadline);
            if (session.Leased)
                world.Release(session.Execution);
            StopVoice(session);
            if (publishEnd)
                Ended?.Invoke(new DialogueEnded(session.Execution, session.Definition.Id, reason, tick));
        }

        private bool IsEligible(DialogueSession session) =>
            rules.Access(session.Definition, session.Hook, tick) == DialogueAccess.Available &&
            rules.Matches(session.Definition.Conditions, session.Hook, tick) &&
            (!session.Leased || world.Owns(session.Execution));

        private long SessionDeadline(DialogueDefinition definition) =>
            DialogueCatalog.Until(tick, DialogueCatalog.Ticks(definition.DeadlineSeconds));

        private void EnsureOutsideCommit(long nextTick)
        {
            if (committing)
                throw new InvalidOperationException("Callbacks may queue input or hooks for the next step.");
            if (nextTick < tick)
                throw new ArgumentOutOfRangeException(nameof(nextTick));
        }

        private bool WasInterrupted(in DialogueHook hook) =>
            (interrupted.TryGetValue(hook.Initiator, out long stopped) && stopped == tick) ||
            (hook.Partner.HasValue && interrupted.TryGetValue(hook.Partner.Value, out stopped) && stopped == tick);

        private void PruneInterrupts()
        {
            foreach (var pair in interrupted)
                if (pair.Value < tick)
                    oldInterrupts.Add(pair.Key);
            foreach (var subject in oldInterrupts)
                interrupted.Remove(subject);
            oldInterrupts.Clear();
        }

        private void Diagnose(DialogueDiagnosticKind kind, in DialogueHook hook) => Diagnostic?.Invoke(kind, hook.HookId);

        private static DialogueViewPhase Phase(DialogueSession session)
        {
            if (session.GraceDeadline.HasValue)
                return DialogueViewPhase.Suspended;
            if (session.Invited)
                return DialogueViewPhase.Invite;
            if (session.Definition.Mode == DialogueMode.Bark)
                return DialogueViewPhase.Bark;
            return session.Node.Kind == DialogueNodeKind.Line ? DialogueViewPhase.Line : DialogueViewPhase.Choices;
        }
    }
}
