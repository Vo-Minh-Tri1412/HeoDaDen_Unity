using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime.Letters;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    public sealed class CompanionLetters
    {
        private readonly string attemptId;
        private readonly SubjectRef author, recipient;
        private readonly LetterStorylet[] catalog;
        private readonly int lifetimeTicks;
        private readonly ILetterSnapshotCapture capture;
        private readonly Dictionary<string, JournalFact> journal = new(StringComparer.Ordinal);
        private readonly HashSet<string> recordedFacts = new(StringComparer.Ordinal);
        private readonly Dictionary<(string FactId, string ProfileId), string> captures = new();
        private readonly Dictionary<int, int> capturedPerDay = new();
        private readonly Dictionary<int, (LetterDay Day, JournalFact[] Entries)> sealedDays = new();
        private readonly Dictionary<int, CompanionContentFact> closed = new();
        private readonly Dictionary<string, CompanionContentFact> letters = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> lastPackaged = new(StringComparer.Ordinal);

        public event Action<CompanionContentFact> Committed;

        public CompanionLetters(string attemptId, SubjectRef author, SubjectRef recipient, IEnumerable<LetterStorylet> catalog,
            int lifetimeTicks, ILetterSnapshotCapture capture = null)
        {
            if (!InformationReadings.HasId(attemptId) || author.Kind != SubjectKind.Agent || recipient.Kind != SubjectKind.Agent ||
                !InformationReadings.HasId(author.InstanceId) || !InformationReadings.HasId(recipient.InstanceId) ||
                author.Generation < 0 || recipient.Generation < 0 || author.Equals(recipient) || lifetimeTicks <= 0)
                throw new ArgumentException("Invalid companion correspondence configuration.");

            this.catalog = catalog?.ToArray() ?? throw new ArgumentNullException(nameof(catalog));
            if (this.catalog.Any(item => item == null) ||
                this.catalog.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != this.catalog.Length)
                throw new ArgumentException("Duplicate or missing storylet.");

            (this.attemptId, this.author, this.recipient, this.lifetimeTicks, this.capture) =
                (attemptId, author, recipient, lifetimeTicks, capture);
        }

        /// <summary>Only call for authorized, committed facts. Never supply world knowledge that the author lacks.</summary>
        public LetterWriteResult Record(in JournalFact fact, long tick)
        {
            if (fact.AttemptId != attemptId || !author.Equals(fact.Author) || !InformationReadings.HasId(fact.SourceFactId) ||
                !InformationReadings.HasId(fact.EventKindId) || fact.OccurredTick < 0 || fact.KnownTick < fact.OccurredTick ||
                fact.KnownTick > tick || (fact.Point is AgentWorldPoint point && !InformationReadings.HasPoint(point)) ||
                (fact.Observation is AgentEvidence observation &&
                    (!InformationReadings.IsObservation(observation) || observation.ObservedTick != fact.OccurredTick)))
                return LetterWriteResult.Rejected;

            if (recordedFacts.Contains(fact.SourceFactId))
                return LetterWriteResult.AlreadyApplied;
            foreach (var sealedDay in sealedDays.Values)
                if (fact.KnownTick < sealedDay.Day.EndTick)
                    return LetterWriteResult.Rejected;
            if (fact.KnownTick < closedThroughTick)
                return LetterWriteResult.Rejected;

            journal.Add(fact.SourceFactId, fact);
            recordedFacts.Add(fact.SourceFactId);
            return LetterWriteResult.Accepted;
        }

        private int lastClosedDay = -1;
        private long closedThroughTick;

        public bool RequestCapture(string factId, string eventKindId, string approvedProfileId, int eventDay, long tick)
        {
            if (capture == null || eventDay < 0 || !InformationReadings.HasId(factId) ||
                !InformationReadings.HasId(approvedProfileId) || !journal.TryGetValue(factId, out var fact) ||
                fact.EventKindId != eventKindId || fact.OccurredTick != tick || fact.KnownTick != tick ||
                fact.Point is not AgentWorldPoint point)
                return false;

            var key = (factId, approvedProfileId);
            if (captures.ContainsKey(key))
                return true;
            capturedPerDay.TryGetValue(eventDay, out int count);
            if (count >= 4)
                return false;
            string captureId = FormattableString.Invariant(
                $"{attemptId.Length}:{attemptId}:{author.InstanceId.Length}:{author.InstanceId}:{author.Generation}:{factId.Length}:{factId}:{approvedProfileId}");
            capturedPerDay[eventDay] = count + 1;
            if (!capture.Request(new LetterCaptureRequest(attemptId, captureId, factId, approvedProfileId, author, point, tick)))
                return false;
            captures.Add(key, captureId);
            return true;
        }

        public LetterWriteResult CloseDay(in LetterDay context, long tick, bool ableToWrite,
            out CompanionContentFact content, IEnumerable<AgentEvidence> eligibleTactical = null)
        {
            content = null;
            if (closed.TryGetValue(context.Day, out content))
                return LetterWriteResult.AlreadyApplied;
            if (context.Day < 0 || context.StartTick < closedThroughTick || context.EndTick <= context.StartTick ||
                context.ComposeBeforeTick <= context.EndTick || context.Affinity < 0 || context.Affinity > 100 ||
                context.HealthPercent < 0 || context.HealthPercent > 100 || context.Day <= lastClosedDay)
                return LetterWriteResult.Rejected;
            if (tick < context.EndTick)
                return LetterWriteResult.Deferred;

            if (!sealedDays.TryGetValue(context.Day, out var pending))
            {
                long start = context.StartTick;
                long end = context.EndTick;
                pending = (context, journal.Values.Where(entry => entry.KnownTick >= start && entry.KnownTick < end)
                    .OrderByDescending(entry => entry.KnownTick).ThenBy(entry => entry.SourceFactId, StringComparer.Ordinal).ToArray());
                sealedDays.Add(context.Day, pending);
            }

            // Keep the first boundary readings even when the author is temporarily unable to write.
            int closingDay = context.Day;
            if (sealedDays.Keys.Any(day => day < closingDay))
                return LetterWriteResult.Deferred;
            if (tick < pending.Day.ComposeBeforeTick)
            {
                if (!ableToWrite)
                    return LetterWriteResult.Deferred;
                content = Select(pending.Day, pending.Entries, tick, eligibleTactical);
            }

            sealedDays.Remove(context.Day);
            closed.Add(context.Day, content);
            lastClosedDay = context.Day;
            closedThroughTick = pending.Day.EndTick;
            foreach (var entry in pending.Entries)
                journal.Remove(entry.SourceFactId);
            foreach (var key in captures.Keys.Where(key => !journal.ContainsKey(key.FactId)).ToArray())
                captures.Remove(key);
            capturedPerDay.Remove(context.Day);
            if (content != null)
            {
                letters.Add(content.Payload.Message.MessageId, content);
                lastPackaged[content.StoryletId] = context.Day;
                Committed?.Invoke(content);
            }
            return LetterWriteResult.Accepted;
        }

        public bool TryReadContent(in OrbMessageRef message, out CompanionContentFact content)
        {
            if (message.MessageId != null && letters.TryGetValue(message.MessageId, out content) &&
                message.Equals(content.Payload.Message))
                return true;
            content = null;
            return false;
        }

        /// <summary>A detached in-memory checkpoint. C00 serializes its own owner fields and binds capture storage.</summary>
        public CompanionLetters ForkCheckpoint(ILetterSnapshotCapture restoredCapture)
        {
            var copy = new CompanionLetters(attemptId, author, recipient, catalog, lifetimeTicks, restoredCapture)
            {
                lastClosedDay = lastClosedDay,
                closedThroughTick = closedThroughTick
            };
            foreach (var pair in journal) copy.journal.Add(pair.Key, pair.Value);
            copy.recordedFacts.UnionWith(recordedFacts);
            foreach (var pair in captures) copy.captures.Add(pair.Key, pair.Value);
            foreach (var pair in capturedPerDay) copy.capturedPerDay.Add(pair.Key, pair.Value);
            foreach (var pair in sealedDays) copy.sealedDays.Add(pair.Key, pair.Value);
            foreach (var pair in closed) copy.closed.Add(pair.Key, pair.Value);
            foreach (var pair in letters) copy.letters.Add(pair.Key, pair.Value);
            foreach (var pair in lastPackaged) copy.lastPackaged.Add(pair.Key, pair.Value);
            return copy;
        }

        private CompanionContentFact Select(in LetterDay day, JournalFact[] entries, long tick,
            IEnumerable<AgentEvidence> tactical)
        {
            LetterStorylet best = null;
            JournalFact? binding = null;
            List<LetterAttachment> attachments = null;
            int specificity = -1;
            foreach (var storylet in catalog)
            {
                if (lastPackaged.TryGetValue(storylet.Id, out int last) &&
                    (storylet.Once || day.Day - last <= storylet.CooldownDays))
                    continue;
                if (best != null && storylet.Priority < best.Priority)
                    continue;

                foreach (var group in storylet.ConditionGroups.DefaultIfEmpty(Array.Empty<LetterCondition>()))
                {
                    if (best != null && storylet.Priority == best.Priority &&
                        (group.Count < specificity || (group.Count == specificity &&
                            StringComparer.Ordinal.Compare(storylet.Id, best.Id) > 0)))
                        continue;
                    bool entryRequired = group.Any(condition => condition.UsesEntry);
                    IEnumerable<JournalFact?> candidates = entryRequired
                        ? entries.Select(entry => (JournalFact?)entry)
                        : entries.Select(entry => (JournalFact?)entry).Append(null);
                    var context = day;
                    foreach (var candidate in candidates)
                    {
                        if (!group.All(condition => condition.Passes(context, candidate, entries)))
                            continue;
                        if (!TryFreezeMedia(storylet, candidate, out var media))
                            break;
                        if (best == storylet && group.Count == specificity && !EarlierBinding(candidate, binding))
                            break;
                        best = storylet;
                        specificity = group.Count;
                        binding = candidate;
                        attachments = media;
                        break;
                    }
                }
            }
            if (best == null)
                return null;

            var claims = new List<LetterMapClaim>();
            foreach (var claim in best.Claims)
            {
                if (claim.AuthoredClaim != null)
                    claims.Add(claim.AuthoredClaim);
                else if (binding?.Observation is AgentEvidence observation)
                    claims.Add(LetterMapClaim.FromObservation(claim.Id, claim.LabelKey, observation));
            }

            string id = FormattableString.Invariant(
                $"{author.InstanceId.Length}:{author.InstanceId}:{author.Generation}:{recipient.InstanceId.Length}:{recipient.InstanceId}:{recipient.Generation}:{day.Day}");
            var message = new OrbMessageRef(attemptId, id, author, recipient, OrbPurpose.Letter, best.Revision);
            var payload = new OrbPayload(message, tick, InformationReadings.AddTicks(tick, lifetimeTicks), claims,
                tactical?.Where(evidence => evidence.ObservedTick <= tick && evidence.ExpiresTick > tick));
            return new CompanionContentFact(payload, binding?.SourceFactId, best, day.Day, attachments);
        }

        private static bool EarlierBinding(JournalFact? candidate, JournalFact? current) =>
            candidate.HasValue && (!current.HasValue || candidate.Value.KnownTick > current.Value.KnownTick ||
                (candidate.Value.KnownTick == current.Value.KnownTick &&
                 StringComparer.Ordinal.Compare(candidate.Value.SourceFactId, current.Value.SourceFactId) < 0));

        private bool TryFreezeMedia(LetterStorylet storylet, JournalFact? entry, out List<LetterAttachment> media)
        {
            media = new List<LetterAttachment>(storylet.Media.Count);
            foreach (var slot in storylet.Media)
            {
                var item = slot.Attachment;
                if (item.Kind != LetterMediaKind.LiveSnapshot)
                    media.Add(item);
                else if (entry.HasValue && captures.TryGetValue((entry.Value.SourceFactId, item.MediaId), out string captureId) &&
                    capture != null && capture.IsReady(captureId))
                    media.Add(new LetterAttachment(item.SlotId, item.Kind, captureId, item.CaptionKey));
                else if (InformationReadings.HasId(slot.FallbackImageId))
                    media.Add(new LetterAttachment(item.SlotId, LetterMediaKind.AuthoredImage, slot.FallbackImageId, item.CaptionKey));
                else if (slot.Required)
                    return false;
            }
            return true;
        }
    }
}
