using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxCasualtyRouteTests
    {
        private const string SquadId = "fixture-route-guard-";
        private const string PatrolId = "fixture-route-patrol";
        private readonly SandboxScenarioWorld world = new();
        private readonly List<ScriptableObject> definitions = new();

        [UnityTearDown]
        public IEnumerator Unload()
        {
            yield return world.Unload();
            foreach (var definition in definitions) Object.Destroy(definition);
            definitions.Clear();
        }

        [UnityTest]
        public IEnumerator TenWorldCasualtiesAndAMissedCheckInKeepTheSearchOrderAfterReload()
        {
            world.ConfigureHost = AddTestSquad;
            yield return world.Load(manual: true);
            var information = ProduceCasualties(10);
            world.Advance(81);
            Assert.That(world.Mission.SearchActive, Is.False);
            var due = information.Capture().orders.Single();
            Assert.That(due.triggered, Is.LessThan(due.decided));
            Assert.That(due.deployed, Is.GreaterThan(world.Host.AgentTick));
            yield return world.Reload();

            var restored = world.Host.AgentInformation.Capture().orders.Single();
            Assert.That(restored.id, Is.EqualTo(due.id));
            Assert.That(restored.position, Is.EqualTo(due.position));
            Assert.That(restored.deployed, Is.EqualTo(due.deployed));
            world.Advance((due.deployed - world.Host.AgentTick + 1) * SimulationClock.StepSeconds);
            Assert.That(world.Mission.Data.searchCause, Is.EqualTo(MissionCause.MassCasualties));
            Assert.That(world.Mission.Data.searchDeploymentTick, Is.EqualTo(due.deployed));
            Assert.That(world.Host.AgentInformation.Capture().searchEvents, Is.Empty);
        }

        [UnityTest]
        public IEnumerator NineWorldCasualtiesAndAMissedCheckInDoNotOrderSearch()
        {
            world.ConfigureHost = AddTestSquad;
            yield return world.Load(manual: true);
            var information = ProduceCasualties(9);
            world.Advance(81);

            var snapshot = information.Capture();
            Assert.That(snapshot.missedCheckIns.Any(checkIn =>
                checkIn.actor.StartsWith(SquadId, System.StringComparison.Ordinal) && checkIn.routine == PatrolId), Is.True);
            Assert.That(snapshot.orders, Is.Empty);
            Assert.That(world.Mission.SearchActive, Is.False);
        }

        private SandboxInformation ProduceCasualties(int count)
        {
            world.Advance(.05);
            world.PlaceTitan(world.Mission.Tuning.sandboxNest);
            var squad = world.Host.Witnesses.Where(witness =>
                witness.Identity.StartsWith(SquadId, System.StringComparison.Ordinal)).ToArray();
            Assert.That(squad, Has.Length.EqualTo(10));
            Vector3 casualtySite = world.Witness("guard-route").Route.post;
            var casualties = squad.Take(count).ToArray();
            foreach (var witness in casualties)
            {
                witness.transform.position = world.Ground(casualtySite) + Vector3.up * .86f;
                var receiver = witness.GetComponentInChildren<MissionCombatTarget>();
                Assert.That(receiver, Is.Not.Null);
                var hit = new HitRequest(42, 1, "fixture.strike", witness.Route.health, witness.transform.position, Vector3.forward);
                Assert.That(receiver.ReceiveHit(hit).RemainingHealth, Is.Zero);
                Assert.That(world.Mission.Fact(witness.Identity).diedAt, Is.GreaterThanOrEqualTo(0));
            }
            var information = world.Host.AgentInformation;
            information.ScanDeaths();
            foreach (var witness in casualties)
            {
                Assert.That(information.Bodies.TryGetBody(SandboxInformation.BodyId(witness.Identity), out var body), Is.True);
                // Remove discoverability for this case so that the actual routine's missed check-in supplies the trigger.
                Assert.That(information.Bodies.TryUpdateBody(new BodyEvidence(body.BodyId, body.Deceased, body.Location,
                    body.Rotation, body.MassKg, "burned", body.LootContainerId, BodyDisposition.Destroyed, default, null,
                    body.Revision + 1), body.Revision), Is.True);
            }
            Assert.That(information.Capture().deaths.Count(row =>
                row.deceased.StartsWith(SquadId, System.StringComparison.Ordinal)), Is.EqualTo(count));
            return information;
        }

        private void AddTestSquad(TitanMissionHost host)
        {
            var tuningField = Field(typeof(TitanMissionHost), "tuning");
            var policyField = Field(typeof(TitanMissionHost), "searchPolicy");
            var tuning = Object.Instantiate((MissionTuning)tuningField.GetValue(host));
            var layout = Object.Instantiate(tuning.Layout);
            var patrol = Object.Instantiate((AgentRoutineDefinition)Field(typeof(TitanMissionHost), "patrolRoutine").GetValue(host));
            var policy = Object.Instantiate((SearchPolicy)policyField.GetValue(host));
            definitions.Add(tuning);
            definitions.Add(layout);
            definitions.Add(patrol);
            definitions.Add(policy);
            Field(typeof(AgentRoutineDefinition), "id").SetValue(patrol, PatrolId);
            Field(typeof(SearchPolicy), "deploymentDelayTicks").SetValue(policy, 240);
            policyField.SetValue(host, policy);
            var views = host.Witnesses.ToList();
            var routes = tuning.witnesses.ToList();
            var original = views.Single(view => view.Identity == "guard-route");
            string template = JsonUtility.ToJson(routes.Single(route => route.id == original.Identity));
            for (int i = 0; i < 10; i++)
            {
                string id = SquadId + i;
                var view = Object.Instantiate(original, original.transform.parent);
                view.name = id;
                Field(typeof(MissionWitnessView), "witnessId").SetValue(view, id);
                foreach (var damage in view.GetComponentsInChildren<MissionCombatTarget>(true))
                    Field(typeof(MissionCombatTarget), "witnessId").SetValue(damage, id);
                var route = JsonUtility.FromJson<WitnessSchedule>(template);
                route.id = id;
                route.routine = patrol;
                routes.Add(route);
                views.Add(view);
            }
            Field(typeof(MissionLayout), "witnessRoutes").SetValue(layout, routes.ToArray());
            Field(typeof(MissionTuning), "layout").SetValue(tuning, layout);
            tuningField.SetValue(host, tuning);
            Field(typeof(TitanMissionHost), "witnesses").SetValue(host, views.ToArray());
        }

        private static FieldInfo Field(System.Type type, string name) =>
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    }
}
