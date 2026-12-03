using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    public sealed class DefenderSurpriseRead : ISurpriseRead
    {
        private readonly IAgentPerception perception;
        private readonly AgentAppraisal appraisal;
        private readonly ISearchRoutine search;
        private readonly Func<SubjectRef, AgentId> resolveActor;
        private readonly Func<AgentId, long, AgentAttitude> areaAlert;
        private readonly AgentAttitude searchAttitude;

        public DefenderSurpriseRead(IAgentPerception perception, AgentAppraisal appraisal, ISearchRoutine search,
            Func<SubjectRef, AgentId> resolveActor, Func<AgentId, long, AgentAttitude> areaAlert,
            AgentAttitude searchAttitude)
        {
            this.perception = perception ?? throw new ArgumentNullException(nameof(perception));
            this.appraisal = appraisal ?? throw new ArgumentNullException(nameof(appraisal));
            this.search = search ?? throw new ArgumentNullException(nameof(search));
            this.resolveActor = resolveActor ?? throw new ArgumentNullException(nameof(resolveActor));
            this.areaAlert = areaAlert ?? throw new ArgumentNullException(nameof(areaAlert));
            if (searchAttitude <= AgentAttitude.Normal || searchAttitude > AgentAttitude.Hostile)
                throw new ArgumentOutOfRangeException(nameof(searchAttitude));
            this.searchAttitude = searchAttitude;
        }

        public bool TryReadDefenderWindow(in SubjectRef defender, in SubjectRef initiator, long tick,
            out SightReading sight, out AgentAttitude attitude)
        {
            attitude = AgentAttitude.Normal;
            var actor = resolveActor(defender);
            if (!perception.TryReadSight(defender, initiator, tick, out sight) || !actor.IsValid ||
                sight.Status == SightStatus.Unknown || sight.Detail != AgentDetail.Near ||
                sight.SampleTick > tick || tick >= sight.ExpiresTick)
                return false;

            attitude = Max(areaAlert(actor, tick), appraisal.ReadAlert(actor, tick));
            if (appraisal.TryReadDisposition(actor, sight.TrackId, tick, out var remembered))
                attitude = Max(attitude, remembered);
            if (search.TryGetSearchFocus(actor, tick, out _, out _)) attitude = Max(attitude, searchAttitude);
            return true;
        }

        private static AgentAttitude Max(AgentAttitude left, AgentAttitude right) => left > right ? left : right;
    }
}
