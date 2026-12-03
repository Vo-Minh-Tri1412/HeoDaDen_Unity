using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public sealed class AbstractEncounterResolver
    {
        private readonly string attemptId;
        private readonly long attemptSeed;
        private readonly EncounterProfile profile;
        private readonly AbstractEncounterRule rules;
        private readonly IAbstractEncounterWorld world;
        private readonly int capacity;
        private readonly Dictionary<string, EncounterEpisode> episodes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> windows = new(StringComparer.Ordinal);
        private readonly HashSet<SubjectRef> reserved = new();
        private long sequence;
        private int activeEpisodes;
        private bool processing, terminal, faulted;

        public AbstractEncounterResolver(string attemptId, long attemptSeed, EncounterProfile profile,
            IAbstractEncounterWorld world, int capacity = 8)
        {
            if (!InformationReadings.HasId(attemptId) || capacity <= 0)
                throw new ArgumentException("Invalid encounter resolver configuration.");
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            (this.attemptId, this.attemptSeed, this.capacity) = (attemptId, attemptSeed, capacity);
            rules = new AbstractEncounterRule(profile, new EncounterRandom(attemptSeed));
        }

        /// <summary>Offer all candidates for this scheduler admission in one batch.</summary>
        public IReadOnlyDictionary<string, string> Admit(IEnumerable<EncounterContactWindow> candidates, long tick)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (terminal || faulted || processing || tick < 0)
                return result;

            var ordered = candidates.Where(window => window.VerifiedOverlap && window.DueTick <= tick && tick < window.ExpiresTick)
                .OrderBy(window => window.DueTick).ThenBy(window => window, Comparer<EncounterContactWindow>.Create(CompareWindows));
            foreach (var window in ordered)
            {
                if (windows.TryGetValue(window.WindowId, out string existing))
                {
                    if (window.Participants.SequenceEqual(episodes[existing].Window.Participants))
                        result[window.WindowId] = existing;
                    continue;
                }
                if (activeEpisodes >= capacity || window.Participants.Any(reserved.Contains))
                    continue;

                sequence = checked(sequence + 1);
                string id = sequence.ToString(CultureInfo.InvariantCulture);
                episodes.Add(id, new EncounterEpisode(window, id, tick));
                windows.Add(window.WindowId, id);
                reserved.UnionWith(window.Participants);
                result.Add(window.WindowId, id);
                activeEpisodes++;
            }
            return result;
        }

        public bool TryReadNext(string encounterId, out EncounterStep step)
        {
            step = default;
            if (encounterId == null || !episodes.TryGetValue(encounterId, out var episode) || episode.Closed)
                return false;
            step = StepFor(episode, episode.NextTick);
            return true;
        }

        public EncounterStatus Advance(in EncounterStep request, long tick, out EncounterStepReceipt receipt)
        {
            receipt = null;
            if (faulted || request.AttemptId != attemptId || request.RulesRevision != profile.RulesRevision ||
                request.EncounterId == null || !episodes.TryGetValue(request.EncounterId, out var episode))
                return EncounterStatus.Rejected;
            if (episode.Receipts.TryGetValue(request.Ordinal, out var prior))
            {
                // The canonical step may have moved forward during a deferral. A request for it still reads its receipt.
                if (prior.Step.Phase != request.Phase || prior.Step.Tick < request.Tick || tick < prior.Step.Tick)
                    return EncounterStatus.Rejected;
                receipt = prior;
                return EncounterStatus.AlreadyCommitted;
            }
            if (episode.Closed || terminal)
                return EncounterStatus.Closed;
            if (processing || !request.Equals(StepFor(episode, episode.NextTick)) || tick < episode.NextTick)
                return EncounterStatus.Deferred;
            if (episode.NearOwned)
                return EncounterStatus.RequiresNear;

            if (tick >= episode.Window.ExpiresTick)
            {
                Close(episode);
                return EncounterStatus.Closed;
            }

            processing = true;
            try
            {
                return AdvanceFar(episode, tick, out receipt);
            }
            catch
            {
                // An effect owner may have failed after finalization. Recover the entire simulation boundary.
                faulted = true;
                throw;
            }
            finally
            {
                processing = false;
            }
        }

        public bool CompleteNear(string encounterId)
        {
            if (faulted || processing || encounterId == null || !episodes.TryGetValue(encounterId, out var episode) ||
                !episode.NearOwned || episode.Closed)
                return false;
            Close(episode);
            return true;
        }

        public bool ReleaseNearAtBoundary(string encounterId, long nextTick)
        {
            if (faulted || processing || terminal || encounterId == null || !episodes.TryGetValue(encounterId, out var episode) ||
                !episode.NearOwned || episode.Closed || nextTick < episode.NextTick)
                return false;
            episode.NearOwned = false;
            // Resume only on a new ordinal after the Near owner has finished the transferred action.
            MoveCursor(episode, nextTick);
            return true;
        }

        public void EndAttempt()
        {
            if (processing)
                throw new InvalidOperationException("End an attempt at a committed boundary.");
            terminal = true;
            foreach (var episode in episodes.Values)
                Close(episode);
        }

        public AbstractEncounterResolver ForkCheckpoint(IAbstractEncounterWorld restoredWorld)
        {
            if (processing || faulted)
                throw new InvalidOperationException("Checkpoint at a committed boundary.");
            var copy = new AbstractEncounterResolver(attemptId, attemptSeed, profile, restoredWorld, capacity)
            {
                sequence = sequence,
                activeEpisodes = activeEpisodes,
                terminal = terminal
            };
            foreach (var pair in episodes) copy.episodes.Add(pair.Key, pair.Value.Fork());
            foreach (var pair in windows) copy.windows.Add(pair.Key, pair.Value);
            copy.reserved.UnionWith(reserved);
            return copy;
        }

        private EncounterStatus AdvanceFar(EncounterEpisode episode, long tick, out EncounterStepReceipt receipt)
        {
            receipt = null;
            var step = StepFor(episode, tick);
            var read = world.Read(step, episode.Window.Participants, out var frame);
            if (read == EncounterStatus.RequiresNear)
                return Transfer(episode, step);
            if (read != EncounterStatus.Ready || frame == null || !frame.Step.Equals(step) ||
                !episode.Window.Participants.All(subject => frame.Actors.Any(actor => actor.Actor.Equals(subject))) ||
                frame.Actors.Count != episode.Window.Participants.Count)
                return Retry(episode, tick, read == EncounterStatus.Stale ? read : EncounterStatus.Deferred);

            var sides = frame.Actors.Select(actor => actor.SideId).Distinct(StringComparer.Ordinal)
                .OrderBy(side => side, StringComparer.Ordinal).ToArray();
            if (sides.Length > 2 || (episode.SideA != null &&
                (sides[0] != episode.SideA || sides.ElementAtOrDefault(1) != episode.SideB)))
                return Transfer(episode, step);

            episode.SideA = sides[0];
            episode.SideB = sides.ElementAtOrDefault(1);
            var status = world.TryCommit(frame, rules.Plan(frame), out var committed);
            if (status == EncounterStatus.RequiresNear)
                return Transfer(episode, step);
            if (status != EncounterStatus.Committed && status != EncounterStatus.AlreadyCommitted)
                return Retry(episode, tick, status == EncounterStatus.Stale ? status : EncounterStatus.Deferred);
            if (committed == null || !committed.Step.Equals(step))
                throw new InvalidOperationException("Effect owner returned a receipt for another encounter step.");

            episode.Receipts.Add(step.Ordinal, committed);
            receipt = committed;
            MoveCursor(episode, InformationReadings.AddTicks(tick, profile.PhaseIntervalTicks));
            return status;
        }

        private void MoveCursor(EncounterEpisode episode, long nextTick)
        {
            episode.Ordinal++;
            episode.NextTick = nextTick;
            if (episode.Phase == EncounterPhase.Approach)
                episode.Phase = EncounterPhase.Exchange;
            else if (episode.Phase == EncounterPhase.Exchange && ++episode.Exchanges >= profile.ExchangeLimit)
                episode.Phase = EncounterPhase.Settle;
            else if (episode.Phase == EncounterPhase.Settle)
                Close(episode);
        }

        private EncounterStatus Transfer(EncounterEpisode episode, in EncounterStep step)
        {
            if (world.TryTransferNear(step, episode.Window.Participants))
            {
                episode.NearOwned = true;
                episode.NextTick = step.Tick;
                return EncounterStatus.RequiresNear;
            }
            return Retry(episode, step.Tick, EncounterStatus.Deferred);
        }

        private EncounterStatus Retry(EncounterEpisode episode, long tick, EncounterStatus status)
        {
            episode.NextTick = Math.Min(episode.Window.ExpiresTick, InformationReadings.AddTicks(tick, profile.RetryTicks));
            return status;
        }

        private EncounterStep StepFor(EncounterEpisode episode, long tick) =>
            new(attemptId, episode.Id, profile.RulesRevision, episode.Ordinal, episode.Phase, tick);

        private void Close(EncounterEpisode episode)
        {
            if (episode.Closed)
                return;
            episode.Closed = true;
            activeEpisodes--;
            reserved.ExceptWith(episode.Window.Participants);
        }

        private static int CompareWindows(EncounterContactWindow first, EncounterContactWindow second)
        {
            for (int i = 0; i < Math.Min(first.Participants.Count, second.Participants.Count); i++)
            {
                int order = EncounterContactWindow.CompareSubjects(first.Participants[i], second.Participants[i]);
                if (order != 0)
                    return order;
            }
            int byCount = first.Participants.Count.CompareTo(second.Participants.Count);
            return byCount != 0 ? byCount : StringComparer.Ordinal.Compare(first.WindowId, second.WindowId);
        }
    }
}
