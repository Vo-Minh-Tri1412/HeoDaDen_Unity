using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Schedule assigns qualified searchers without revealing a subject's live position.</summary>
    public sealed partial class AgentSearchRoutine : ISearchRoutine
    {
        private readonly AgentRoutine routine;
        private readonly IRoutineWorld travel;
        private readonly ISearchWorld world;
        private readonly SearchRoutineProfile profile;
        private SortedDictionary<string, SearchIncident> incidents = new(StringComparer.Ordinal);
        private Dictionary<AgentId, SearchClaim> active = new();
        private HashSet<(AgentId Actor, string EventId)> accepted = new();
        private readonly List<SearchSite> sites = new();
        private readonly List<SearchClaim> walking = new();
        private readonly HashSet<AgentId> released = new();
        private readonly List<(SearchIncident Incident, AgentId Actor)> exhausted = new();
        private long lastStep = -1;
        private long lastInput = -1;
        private long nextToken;

        public AgentSearchRoutine(AgentRoutine routine, IRoutineWorld travel, ISearchWorld world, SearchRoutineProfile profile)
        {
            this.routine = routine ?? throw new ArgumentNullException(nameof(routine));
            this.travel = travel ?? throw new ArgumentNullException(nameof(travel));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        public event Action<SearchSiteResult> SiteChecked;

        public bool TryInvestigate(AgentId actor, in AgentEvidence evidence, long tick) =>
            TryInvestigateIncident(actor, evidence.ObservationId, evidence, tick);

        public bool TryInvestigateIncident(AgentId actor, string incidentId, in AgentEvidence evidence, long tick)
        {
            if (!ValidInput(actor, incidentId, tick) || !AgentAppraisal.ValidEvidence(evidence)) return false;
            var input = (actor, "clue/" + evidence.ObservationId);
            if (accepted.Contains(input)) return true;
            if (tick < evidence.ObservedTick || tick >= evidence.ExpiresTick || evidence.Confidence01 < profile.MinimumConfidence ||
                !world.HasEvidence(actor, evidence, tick))
                return false;
            var focus = new SearchFocus(evidence.Location, evidence.UncertaintyMeters, evidence.Confidence01,
                evidence.ObservedTick, evidence.ObservationId);
            return Admit(incidentId, input, focus, tick);
        }

        public bool TryApplyOrder(AgentId actor, in SearchOrder order, long tick)
        {
            if (!ValidInput(actor, order.IncidentId, tick) || !AppraisalReadings.IsId(order.OrderId) ||
                !AppraisalReadings.IsWorldPoint(order.BelievedArea) || !float.IsFinite(order.UncertaintyMeters) ||
                order.UncertaintyMeters < 0 || order.TriggerTick < 0 || order.DecisionTick < order.TriggerTick ||
                order.DeployTick < order.DecisionTick || tick < order.DeployTick)
                return false;
            var input = (actor, "order/" + order.OrderId);
            if (accepted.Contains(input)) return true;
            if (!world.HasOrder(actor, order, tick)) return false;
            var focus = new SearchFocus(order.BelievedArea, order.UncertaintyMeters, 1, order.TriggerTick, order.OrderId);
            return Admit(order.IncidentId, input, focus, tick);
        }

        public bool TryGetSearchFocus(AgentId actor, long tick, out AgentWorldPoint center, out float uncertaintyMeters)
        {
            center = default;
            uncertaintyMeters = 0;
            if (!active.TryGetValue(actor, out var claim) || tick < claim.StartedTick || tick >= claim.ExpiresTick ||
                !routine.OwnsInterruption(actor, claim.ResumeToken) ||
                !incidents[claim.IncidentId].Interested.TryGetValue(actor, out var focus) || tick < focus.EvidenceTick)
                return false;
            center = focus.Center;
            uncertaintyMeters = focus.Radius(tick, profile);
            return true;
        }

        public bool TryGetClaim(AgentId actor, long tick, out SearchClaim claim) =>
            active.TryGetValue(actor, out claim) && claim.StartedTick <= tick && tick < claim.ExpiresTick &&
            routine.OwnsInterruption(actor, claim.ResumeToken);

        // Call after Advance of the base schedules. Catch-up supplies the same deadline boundaries.
        public void Step(long tick)
        {
            if (tick <= lastStep || tick < lastInput) return;
            lastStep = tick;
            released.Clear();
            walking.Clear();
            walking.AddRange(active.Values);
            walking.Sort(CompareDeparture);
            for (int i = walking.Count - 1; i >= 0; i--)
            {
                var claim = walking[i];
                if (claim.PostId != null && RemainingPostStaff(claim.PostId, tick) < profile.MinimumPostStaff)
                    Release(claim);
            }
            walking.Sort((left, right) => CompareActor(left.Actor, right.Actor));
            foreach (var claim in walking)
                if (active.TryGetValue(claim.Actor, out var current) && current.ResumeToken == claim.ResumeToken)
                    AdvanceClaim(claim, tick);

            foreach (var incident in incidents.Values)
            {
                if (tick >= incident.ExpiresTick) continue;
                int count = 0;
                foreach (var claim in active.Values)
                    if (claim.IncidentId == incident.Id) count++;
                while (count < profile.MaxSearchers && TryAssignOne(incident, tick))
                    count++;
            }

            foreach (var (incident, actor) in exhausted) incident.Interested.Remove(actor);
            exhausted.Clear();
        }

        public bool InterruptSearch(AgentId actor)
        {
            bool interrupted = active.TryGetValue(actor, out var claim);
            if (interrupted) Release(claim);
            foreach (var incident in incidents.Values)
                interrupted |= incident.Interested.Remove(actor);
            return interrupted;
        }

        private bool Admit(string incidentId, (AgentId Actor, string EventId) input, in SearchFocus focus, long tick)
        {
            if (!incidents.TryGetValue(incidentId, out var incident))
            {
                long expires = tick + Math.Min(profile.DurationTicks, long.MaxValue - tick);
                if (expires <= tick) return false;
                incident = new SearchIncident(incidentId, tick, expires);
                incidents.Add(incidentId, incident);
            }
            if (tick >= incident.ExpiresTick) return false;
            if (!incident.Interested.TryGetValue(input.Actor, out var previous) || focus.IsNewerThan(previous))
                incident.Interested[input.Actor] = focus;
            accepted.Add(input);
            lastInput = tick;
            return true;
        }

        private bool ValidInput(AgentId actor, string incidentId, long tick) =>
            tick >= 0 && tick >= Math.Max(lastStep, lastInput) && actor.IsValid && AppraisalReadings.IsId(incidentId);

        private void AdvanceClaim(in SearchClaim claim, long tick)
        {
            var incident = incidents[claim.IncidentId];
            if (tick >= claim.ExpiresTick || !routine.OwnsInterruption(claim.Actor, claim.ResumeToken) ||
                !world.TryReadSearcher(claim.Actor, tick, out string post) || post != claim.PostId ||
                !incident.Interested.TryGetValue(claim.Actor, out var focus) ||
                !Inside(claim.Site, focus, tick))
            {
                Release(claim);
                return;
            }

            var status = travel.TravelTo(claim.Actor, claim.Site.Position, tick);
            if (status == RoutineTravelStatus.Blocked)
            {
                Release(claim);
                return;
            }
            if (status != RoutineTravelStatus.Arrived) return;

            travel.Look(claim.Actor, claim.Site.LookDirection);
            var reading = world.Inspect(claim.Actor, claim.Site, tick);
            if (reading == SearchInspection.Unknown) return;
            var outcome = new SearchSiteResult(claim, reading, tick);
            incident.Checked.Add(claim.Site.SiteId, outcome);
            Release(claim);
            SiteChecked?.Invoke(outcome);
        }

        private bool TryAssignOne(SearchIncident incident, long tick)
        {
            AgentId best = default;
            SearchSite target = default;
            string bestPost = null;
            float bestSeconds = float.PositiveInfinity;
            foreach (var (actor, focus) in incident.Interested)
            {
                if (active.ContainsKey(actor) || released.Contains(actor) || !routine.CanInterrupt(actor) ||
                    !world.TryReadSearcher(actor, tick, out string post) || !CanLeavePost(post, tick) ||
                    !TryFindSite(incident, actor, focus, tick, out var site, out float seconds))
                    continue;
                if (!best.IsValid || seconds < bestSeconds || seconds == bestSeconds && CompareActor(actor, best) < 0)
                    (best, target, bestPost, bestSeconds) = (actor, site, post, seconds);
            }

            if (!best.IsValid) return false;
            string token = FormattableString.Invariant($"search/{checked(++nextToken)}");
            if (!routine.TryInterrupt(best, token)) return false;

            long expires = tick + Math.Min(profile.ClaimTicks, incident.ExpiresTick - tick);
            active.Add(best, new SearchClaim(best, incident.Id, token, bestPost, target, tick, expires));
            return true;
        }

        private bool TryFindSite(SearchIncident incident, AgentId actor, in SearchFocus focus, long tick,
            out SearchSite target, out float seconds)
        {
            target = default;
            seconds = float.PositiveInfinity;
            sites.Clear();
            if (!world.CollectSites(focus.Center, focus.Radius(tick, profile), tick, sites)) return false;

            bool hasUnchecked = false;
            int bestSectorLoad = int.MaxValue;
            foreach (var site in sites)
            {
                if (!AppraisalReadings.IsId(site.SiteId) || !Inside(site, focus, tick) ||
                    incident.Checked.ContainsKey(site.SiteId))
                    continue;
                int sectorLoad = SectorLoad(incident, site, out bool claimed);
                if (sectorLoad >= profile.SitesPerSector && !claimed) continue;
                hasUnchecked = true;
                if (claimed || sectorLoad > bestSectorLoad || !world.TryReadTravel(actor, site, tick, out float eta) ||
                    !float.IsFinite(eta) || eta < 0)
                    continue;
                if (sectorLoad < bestSectorLoad || eta < seconds ||
                    eta == seconds && StringComparer.Ordinal.Compare(site.SiteId, target.SiteId) < 0)
                    (target, seconds, bestSectorLoad) = (site, eta, sectorLoad);
            }
            if (sites.Count > 0 && !hasUnchecked) exhausted.Add((incident, actor));
            return target.SiteId != null;
        }

        private int SectorLoad(SearchIncident incident, in SearchSite site, out bool claimed)
        {
            claimed = false;
            int count = 0;
            foreach (var result in incident.Checked.Values)
                if (result.Claim.Site.SectorId == site.SectorId) count++;
            foreach (var claim in active.Values)
            {
                if (claim.IncidentId != incident.Id) continue;
                if (claim.Site.SiteId == site.SiteId) claimed = true;
                if (claim.Site.SectorId == site.SectorId) count++;
            }
            return count;
        }

        private bool CanLeavePost(string post, long tick)
        {
            if (post == null) return true;
            if (!AppraisalReadings.IsId(post)) return false;
            return RemainingPostStaff(post, tick) > profile.MinimumPostStaff;
        }

        private int RemainingPostStaff(string post, long tick)
        {
            int remaining = world.CountPostStaff(post, tick);
            foreach (var claim in active.Values)
                if (claim.PostId == post) remaining--;
            return remaining;
        }

        private bool Inside(in SearchSite site, in SearchFocus focus, long tick)
        {
            if (site.Position.RegionId != focus.Center.RegionId) return false;
            double radius = focus.Radius(tick, profile);
            return (site.Position.Position - focus.Center.Position).sqrMagnitude <= radius * radius;
        }

        private void Release(in SearchClaim claim)
        {
            active.Remove(claim.Actor);
            released.Add(claim.Actor);
            if (routine.OwnsInterruption(claim.Actor, claim.ResumeToken))
            {
                travel.StopTravel(claim.Actor);
                routine.TryResume(claim.Actor, claim.ResumeToken);
            }
        }

        private static int CompareActor(AgentId left, AgentId right) =>
            StringComparer.Ordinal.Compare(left.Value, right.Value);

        private static int CompareDeparture(SearchClaim left, SearchClaim right)
        {
            int start = left.StartedTick.CompareTo(right.StartedTick);
            return start != 0 ? start : CompareActor(left.Actor, right.Actor);
        }
    }
}
