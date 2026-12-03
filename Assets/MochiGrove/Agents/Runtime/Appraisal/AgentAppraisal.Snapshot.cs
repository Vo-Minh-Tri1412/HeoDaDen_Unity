using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentAppraisal
    {
        public StealthAppraisalSnapshot CaptureStealthSnapshot(long tick)
        {
            var episodeRows = episodes.OrderBy(row => row.Key.Observer.Value, StringComparer.Ordinal)
                .ThenBy(row => row.Key.TrackId, StringComparer.Ordinal)
                .Select(row => new AppraisalEpisodeSnapshot(row.Key.Observer, row.Key.TrackId,
                    row.Value.Profile.Archetype.ContentId, row.Value.LastTick, row.Value.BasisExpires, row.Value.Rules))
                .ToArray();
            var accepted = authenticated.OrderBy(row => row.Key.Recipient.Value, StringComparer.Ordinal)
                .ThenBy(row => row.Key.ObservationId, StringComparer.Ordinal)
                .Select(row => (row.Key.Recipient, row.Value.Evidence, row.Value.KnownTick)).ToArray();
            var stored = new List<EncounterMemoryRecord>();
            memory.CollectRecords(stored);
            return new StealthAppraisalSnapshot(StealthAppraisalSnapshot.CurrentVersion, tick, episodeRows, accepted, stored);
        }

        public bool TryRestoreStealth(StealthAppraisalSnapshot snapshot)
        {
            if (episodePolicy == null || snapshot == null || snapshot.Version != StealthAppraisalSnapshot.CurrentVersion ||
                snapshot.Tick < 0 || tracks.Count != 0 || episodes.Count != 0 || authenticated.Count != 0)
                return false;
            var prior = new List<EncounterMemoryRecord>();
            memory.CollectRecords(prior);
            if (prior.Count != 0) return false;

            var restored = new Dictionary<(AgentId, string), AppraisalEpisode>();
            foreach (var row in snapshot.Episodes)
            {
                if (!row.Observer.IsValid || !AppraisalReadings.IsId(row.TrackId) ||
                    !TryGetProfile(row.ProfileId, out var profile) || row.LastTick < 0 ||
                    row.LastTick > snapshot.Tick || row.BasisExpires < 0 || row.Rules == null ||
                    row.Rules.Count != bindings[profile].RuleCount)
                    return false;
                var rules = row.Rules.ToArray();
                for (int i = 0; i < rules.Length; i++)
                {
                    var rule = rules[i];
                    if (rule.Steps < -(int)AgentAttitude.Hostile || rule.Steps > (int)AgentAttitude.Hostile ||
                        rule.ExpiresTick < 0 || rule.NextRepeatTick < 0 ||
                        rule.OccurrenceId != null && !AppraisalReadings.IsId(rule.OccurrenceId))
                        return false;
                    bool heardOrReported = row.TrackId.StartsWith("clue/", StringComparison.Ordinal);
                    rules[i] = new AppraisalRuleEpisode(rule.Matched, rule.Steps, rule.ExpiresTick,
                        heardOrReported ? 0 : Math.Max(rule.NextRepeatTick, snapshot.Tick), rule.OccurrenceId);
                }
                var episode = new AppraisalEpisode(profile, rules.Length);
                episode.Restore(row.LastTick, row.TrackId.StartsWith("clue/", StringComparison.Ordinal)
                    ? row.BasisExpires : Math.Min(row.BasisExpires, snapshot.Tick), rules);
                if (!restored.TryAdd((row.Observer, row.TrackId), episode)) return false;
            }

            var accepted = new Dictionary<(AgentId, string), (AgentEvidence, long)>();
            foreach (var (recipient, evidence, knownTick) in snapshot.Accepted)
                if (!recipient.IsValid || !ValidEvidence(evidence) || knownTick < evidence.ObservedTick ||
                    knownTick > snapshot.Tick || knownTick >= evidence.ExpiresTick ||
                    !accepted.TryAdd((recipient, evidence.ObservationId), (evidence, knownTick)))
                    return false;

            var checkedMemory = new EncounterMemory();
            foreach (var row in snapshot.Encounters)
                if (row.KnownSinceTick > snapshot.Tick || !RestoreEncounter(checkedMemory, row))
                    return false;
            foreach (var row in snapshot.Encounters) RestoreEncounter(memory, row);
            episodes = restored;
            authenticated = accepted;
            oldestSampleTick = snapshot.Tick;
            return true;
        }

        private static bool RestoreEncounter(EncounterMemory writer, in EncounterMemoryRecord row) =>
            row.Receipt is ReportReceipt receipt
                ? row.Holder.Equals(receipt.Delivery.Recipient) &&
                    receipt.Delivery.Report.Encounter is AgentEncounter encounter &&
                    encounter.EncounterId == row.Encounter.EncounterId && writer.AcceptReport(receipt)
                : row.Holder.Equals(row.Encounter.Observer) && writer.RecordFirsthand(row.Encounter);
    }
}
