using System;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private OutcomeRecord outcome;

        private PlayerObjectiveView[] BuildObjectiveViews()
        {
            var stage = Session.CurrentFlowStage;
            if (stage == null) return Array.Empty<PlayerObjectiveView>();
            string title = GameStrings.Get(stage.TitleKey);
            var result = new PlayerObjectiveView[stage.Objectives.Length];
            for (int i = 0; i < result.Length; i++)
            {
                var objective = stage.Objectives[i];
                result[i] = new PlayerObjectiveView(objective.Id, title, GameStrings.Get(objective.TextKey),
                    Session.Completed(objective), objective.Optional);
            }
            return result;
        }

        private OutcomeRecord BuildOutcome()
        {
            var state = Session.Data;
            var results = new OutcomeWitness[tuning.witnesses.Length];
            int killed = 0, escaped = 0, civiliansSeen = 0, civiliansReported = 0, civiliansKilled = 0, bodies = 0;
            for (int i = 0; i < results.Length; i++)
            {
                var route = tuning.witnesses[i];
                var fact = Session.Fact(route.id);
                results[i] = new OutcomeWitness(fact.id, route.label, fact.role.ToString(), route.people, fact.seenAt,
                    fact.escapedAt, fact.arrivedAt, fact.reportedAt, fact.diedAt, fact.bodyFoundAt, fact.bodyFoundBy);
                if (route.Military)
                {
                    if (fact.diedAt >= 0) killed++;
                    if (fact.escapedAt >= 0) escaped++;
                }
                else if (route.role == WitnessRole.CivilianGroup)
                {
                    if (fact.seenAt >= 0) civiliansSeen++;
                    if (fact.reportedAt >= 0) civiliansReported++;
                    if (fact.diedAt >= 0) civiliansKilled += route.people;
                }
                else if (route.role == WitnessRole.Trusted && fact.diedAt >= 0)
                    civiliansKilled += route.people;
                if (fact.bodyFoundAt >= 0) bodies++;
            }
            return new OutcomeRecord(Array.AsReadOnly(results), killed, escaped, civiliansSeen, civiliansReported,
                civiliansKilled, bodies, state.searchCause.ToString(), state.searchSource, state.searchAt,
                state.publicCause.ToString(), state.publicSource, state.publicAt, state.recordedDeaths,
                state.recordedAt, state.recordedAt - state.campaignStarted);
        }
    }
}
