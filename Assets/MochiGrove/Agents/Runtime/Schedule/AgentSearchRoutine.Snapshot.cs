using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentSearchRoutine
    {
        public SearchRoutineSnapshot CaptureSnapshot()
        {
            var instanceRows = incidents.Values.Select(incident => new SearchIncidentSnapshot(incident.Id,
                incident.OpenedTick, incident.ExpiresTick,
                incident.Interested.OrderBy(row => row.Key.Value, StringComparer.Ordinal)
                    .Select(row => (row.Key, row.Value)).ToArray(),
                incident.Checked.Values.OrderBy(row => row.Claim.Site.SiteId, StringComparer.Ordinal).ToArray())).ToArray();
            var claimRows = active.Values.OrderBy(claim => claim.Actor.Value, StringComparer.Ordinal).ToArray();
            var admissions = accepted.OrderBy(row => row.Actor.Value, StringComparer.Ordinal)
                .ThenBy(row => row.EventId, StringComparer.Ordinal).ToArray();
            return new SearchRoutineSnapshot(SearchRoutineSnapshot.CurrentVersion, lastStep, lastInput, nextToken,
                instanceRows, claimRows, admissions);
        }

        // Restore the base AgentRoutine first so claim tokens can be checked before committing this section.
        public bool TryRestore(SearchRoutineSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Version != SearchRoutineSnapshot.CurrentVersion ||
                snapshot.LastStep < -1 || snapshot.LastInput < -1 || snapshot.NextToken < 0 ||
                lastStep != -1 || lastInput != -1 || incidents.Count != 0 || active.Count != 0)
                return false;

            long checkpoint = Math.Max(snapshot.LastStep, snapshot.LastInput);
            var restoredIncidents = new SortedDictionary<string, SearchIncident>(StringComparer.Ordinal);
            foreach (var row in snapshot.Incidents)
            {
                if (!AppraisalReadings.IsId(row.Id) || row.OpenedTick < 0 || row.OpenedTick > checkpoint ||
                    row.ExpiresTick <= row.OpenedTick || row.Interested == null || row.Checked == null)
                    return false;
                var incident = new SearchIncident(row.Id, row.OpenedTick, row.ExpiresTick);
                if (!restoredIncidents.TryAdd(row.Id, incident)) return false;
                foreach (var (actor, focus) in row.Interested)
                    if (!actor.IsValid || !ValidFocus(focus, checkpoint) || !incident.Interested.TryAdd(actor, focus))
                        return false;
                foreach (var result in row.Checked)
                    if (!ValidClaim(result.Claim, incident, snapshot.NextToken) ||
                        result.CheckedTick < result.Claim.StartedTick || result.CheckedTick >= result.Claim.ExpiresTick ||
                        result.CheckedTick > snapshot.LastStep ||
                        (result.Result != SearchInspection.Empty && result.Result != SearchInspection.EvidenceFound) ||
                        !incident.Checked.TryAdd(result.Claim.Site.SiteId, result))
                        return false;
            }

            var restoredClaims = new Dictionary<AgentId, SearchClaim>();
            var occupied = new HashSet<(string Incident, string Site)>();
            var tokens = new HashSet<string>(StringComparer.Ordinal);
            foreach (var claim in snapshot.Claims)
                if (claim.IncidentId == null || !restoredIncidents.TryGetValue(claim.IncidentId, out var incident) ||
                    !ValidClaim(claim, incident, snapshot.NextToken) || claim.StartedTick > snapshot.LastStep ||
                    claim.ExpiresTick <= snapshot.LastStep || !incident.Interested.ContainsKey(claim.Actor) ||
                    incident.Checked.ContainsKey(claim.Site.SiteId) ||
                    !routine.OwnsInterruption(claim.Actor, claim.ResumeToken) || !tokens.Add(claim.ResumeToken) ||
                    !occupied.Add((claim.IncidentId, claim.Site.SiteId)) || !restoredClaims.TryAdd(claim.Actor, claim))
                    return false;

            var restoredAccepted = new HashSet<(AgentId, string)>();
            foreach (var (actor, eventId) in snapshot.Accepted)
                if (!actor.IsValid || !AppraisalReadings.IsId(eventId) || !restoredAccepted.Add((actor, eventId)))
                    return false;

            incidents = restoredIncidents;
            active = restoredClaims;
            accepted = restoredAccepted;
            lastStep = snapshot.LastStep;
            lastInput = snapshot.LastInput;
            nextToken = snapshot.NextToken;
            return true;
        }

        private static bool ValidFocus(in SearchFocus focus, long checkpoint) =>
            AppraisalReadings.IsWorldPoint(focus.Center) && AppraisalReadings.IsId(focus.EvidenceId) &&
            float.IsFinite(focus.UncertaintyMeters) && focus.UncertaintyMeters >= 0 &&
            AppraisalReadings.Is01(focus.Confidence) && focus.EvidenceTick >= 0 && focus.EvidenceTick <= checkpoint;

        private static bool ValidClaim(in SearchClaim claim, SearchIncident incident, long nextToken) =>
            claim.Actor.IsValid && claim.IncidentId == incident.Id &&
            claim.ResumeToken != null && claim.ResumeToken.StartsWith("search/", StringComparison.Ordinal) &&
            long.TryParse(claim.ResumeToken.AsSpan(7), NumberStyles.None, CultureInfo.InvariantCulture, out long number) &&
            number > 0 && number <= nextToken && (claim.PostId == null || AppraisalReadings.IsId(claim.PostId)) &&
            AppraisalReadings.IsId(claim.Site.SiteId) && AppraisalReadings.IsId(claim.Site.SectorId) &&
            AppraisalReadings.IsWorldPoint(claim.Site.Position) &&
            claim.StartedTick >= incident.OpenedTick && claim.ExpiresTick > claim.StartedTick &&
            claim.ExpiresTick <= incident.ExpiresTick;
    }
}
