using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IWildlifeWorld
    {
        private const string BirdTrace = "circling-birds";
        private static readonly string[] TitanThreat = { "the-blue" };
        private static readonly string[] EggOpportunity = { "loose-egg" };
        private static readonly string[] BodyOpportunity = { "body" };
        private static readonly AgentId BirdFlock = new("scavenger-flock");
        [SerializeField] private WildlifeProfile scavengerBirdProfile;
        private readonly List<WildlifeOpportunity> wildlifeObservations = new();
        private readonly Dictionary<AgentId, AgentRecord> wildlifeRecords = new();
        private readonly List<AgentTrace> birdReadings = new();
        private WildlifeBehaviour wildlifeBehaviour;
        private Func<WildlifeActor, bool> stepWildlife;
        private WildlifeActor currentWildlife;
        private AgentRecord wildlifeObserver;
        private AgentRecord birdRecord;
        private Vector3 birdCircleCenter;
        private Transform[] birdSilhouettes;
        private Material birdMaterial;
        private long lastBirdCircleTick = -1;

        private void ValidateWildlifeCheckpoint(MissionSession candidate, AgentMissionCheckpoint checkpoint)
        {
            if (checkpoint?.wildlife == null) return;
            var ids = new HashSet<AgentId>();
            foreach (var record in checkpoint.wildlife)
            {
                if (record == null || !record.Id.IsValid || !ids.Add(record.Id) ||
                    record.regionId != candidate.TraceRegion || !field.Contains(record.position))
                    throw new InvalidDataException("Invalid saved wildlife identity or placement.");
                var profile = record.Id.Equals(BirdFlock) ? scavengerBirdProfile :
                    Array.Find(wildlife, animal => animal && animal.Identity == record.Id.Value)?.BehaviourProfile;
                if (!profile || !profile.Archetype || profile.Archetype.ContentId != record.ArchetypeId)
                    throw new InvalidDataException("Saved wildlife requires a different archetype binding.");
            }
        }

        private void BindAgentWildlife()
        {
            stepWildlife = StepWildlifeBehaviour;
            wildlifeBehaviour = new WildlifeBehaviour(this, Session.TraceField, new[] { BirdTrace, "herd-alarm" });
            foreach (var animal in wildlife)
                if (animal.BehaviourProfile)
                    BindWildlifeRecord(new AgentId(animal.Identity), animal.BehaviourProfile, animal.Record.position);
            if (scavengerBirdProfile)
                birdRecord = BindWildlifeRecord(BirdFlock, scavengerBirdProfile, tuning.sandboxNest);
        }

        private AgentRecord BindWildlifeRecord(AgentId id, WildlifeProfile profile, Vector3 position)
        {
            var saved = agentCheckpoint?.wildlife;
            var record = saved == null ? null : Array.Find(saved, item => item.Id.Equals(id));
            record ??= new AgentRecord(id, profile.Archetype.ContentId) { position = position };
            record.regionId = Session.TraceRegion;
            wildlifeRecords.Add(id, record);
            return record;
        }

        private bool StepWildlifeBehaviour(WildlifeActor animal)
        {
            if (!animal.BehaviourProfile) return false;
            currentWildlife = animal;
            wildlifeObserver = wildlifeRecords[new AgentId(animal.Identity)];
            wildlifeObserver.position = animal.Record.position;
            wildlifeObservations.Clear();
            float sense = animal.Spawn.species.fearRange * ((MissionField)field).Visibility * Mathf.Sqrt(2.4f);
            var profile = animal.BehaviourProfile;
            if (!ReadTitanThreat(wildlifeObserver, sense))
            {
                if (AcceptsOpportunity(profile, EggOpportunity[0]) && Session.Data.sandbox.EggOnGround &&
                    Senses(wildlifeObserver.position, Session.Data.sandbox.eggPosition, animal.Spawn.species.foodSense))
                    AddWildlifeObservation("egg", EggOpportunity, Session.Data.sandbox.eggPosition, StimulusChannel.Scent);
                if (AcceptsOpportunity(profile, BodyOpportunity[0]) &&
                    FindWildlifeBody(wildlifeObserver.position, animal.Spawn.species.foodSense, out var body))
                    AddWildlifeObservation(body.BodyId, BodyOpportunity, body.Location.Position, StimulusChannel.Scent);
            }
            wildlifeBehaviour.Step(new WildlifeReadings(wildlifeObserver, default, null, wildlifeObservations), profile, AgentTick);
            return wildlifeObservations.Count != 0;
        }

        private static bool AcceptsOpportunity(WildlifeProfile profile, string tag)
        {
            foreach (var intent in profile.Intents)
                if (intent.RequiredPerceivedTags.Count == 1 && intent.RequiredPerceivedTags[0] == tag)
                    foreach (var capability in profile.Archetype.Capabilities)
                        if (capability == intent.RequiredCapabilityId) return true;
            return false;
        }

        private void StepScavengerBirds()
        {
            if (birdRecord == null || !Session.IsField) return;
            currentWildlife = null;
            wildlifeObserver = birdRecord;
            wildlifeObservations.Clear();
            if (!ReadTitanThreat(birdRecord, 30) && FindWildlifeBody(birdRecord.position, 250, out var body))
                AddWildlifeObservation(body.BodyId, BodyOpportunity, body.Location.Position, StimulusChannel.Sight);
            wildlifeBehaviour.Step(new WildlifeReadings(birdRecord, default, null, wildlifeObservations), scavengerBirdProfile, AgentTick);
            PresentBirds(lastBirdCircleTick >= 0 && AgentTick - lastBirdCircleTick < 6);
        }

        private string DiscoverCirclingBirds(MissionWitnessView witness)
        {
            if (information == null || !information.CanFindMoreEvidence(witness.Identity)) return null;
            birdReadings.Clear();
            Session.TraceField.Collect(new AgentTraceQuery(AgentPoint(witness.transform.position), 85,
                StimulusChannel.Sight, AgentTick, 64), birdReadings);
            foreach (var trace in birdReadings)
            {
                if (trace.KindId != BirdTrace || !witness.CanSeeBirds(trace.Location.Position)) continue;
                if (!FindWildlifeBody(trace.Location.Position - Vector3.up * 8, 2, out var body)) continue;
                if (information.DiscoverBody(body, witness.Identity, body.Location.Position))
                    return body.BodyId;
            }
            return null;
        }

        private bool ReadTitanThreat(AgentRecord record, float range)
        {
            Vector3 titanPosition = Session.Data.titan;
            if (Session.Data.titanHp <= 0 || !Senses(record.position, titanPosition + Vector3.up * 2, range)) return false;
            AddWildlifeObservation("titan", TitanThreat, titanPosition, StimulusChannel.Sight);
            return true;
        }

        private bool Senses(Vector3 from, Vector3 to, float range)
        {
            var offset = to - from;
            offset.y = 0;
            return offset.sqrMagnitude < range * range &&
                ((MissionField)field).IsUnoccluded(from + Vector3.up * .45f, to + Vector3.up * .2f, blockers);
        }

        private bool FindWildlifeBody(Vector3 origin, float range, out BodyEvidence nearest)
        {
            nearest = default;
            if (information == null) return false;
            float best = range * range;
            foreach (var witness in witnesses)
            {
                if (!information.Bodies.TryGetBody(SandboxInformation.BodyId(witness.Identity), out var body) ||
                    body.Disposition != BodyDisposition.AtRest || body.MaterialStateId == "scavenged") continue;
                float distance = (body.Location.Position - origin).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = body;
            }
            return nearest.BodyId != null;
        }

        private void AddWildlifeObservation(string target, string[] tags, Vector3 position, StimulusChannel channel)
        {
            long tick = AgentTick;
            wildlifeObservations.Add(new WildlifeOpportunity(target, new AgentEvidence("wildlife:" + target,
                AgentEvidenceKind.IndirectClue, tags[0], wildlifeObserver.Id, default, AgentPoint(position),
                1, channel, 1, tick, tick + 1), tags));
        }

        bool IWildlifeWorld.CanExecute(in WildlifeActionRequest request)
        {
            if (!request.Actor.Equals(wildlifeObserver.Id)) return false;
            foreach (var observation in wildlifeObservations)
                if (observation.InteractionRef == request.InteractionRef) return true;
            return false;
        }

        bool IWildlifeWorld.TryCommit(in WildlifeActionRequest request, out AgentWorldPoint effect)
        {
            var from = wildlifeObserver.position;
            effect = AgentPoint(from);
            const float elapsed = (float)(3 * SimulationClock.StepSeconds);
            if (request.WorldEffectId == "flee")
            {
                var direction = Vector3.ProjectOnPlane(from - Session.Data.titan, Vector3.up).normalized;
                if (direction == Vector3.zero) direction = Vector3.forward;
                if (currentWildlife)
                    currentWildlife.ApplyWildlifeIntent(WildlifeObjective.Flee, from + direction * 4, field, elapsed, blockers);
                else wildlifeObserver.position += direction * 2;
                effect = AgentPoint(currentWildlife ? currentWildlife.Record.position : wildlifeObserver.position);
                return true;
            }
            if (request.WorldEffectId == "roll-egg")
            {
                if (!Session.Data.sandbox.EggOnGround) return false;
                Vector3 eggPosition = Session.Data.sandbox.eggPosition;
                if ((eggPosition - from).sqrMagnitude > 1)
                    currentWildlife.ApplyWildlifeIntent(WildlifeObjective.Forage, eggPosition, field, elapsed, blockers);
                else
                {
                    var direction = Vector3.ProjectOnPlane(eggPosition - from, Vector3.up).normalized;
                    if (direction == Vector3.zero) direction = currentWildlife.transform.forward;
                    if (!field.TryNavigationStep(eggPosition, eggPosition + direction * .45f, false, .22f, blockers, out var ground))
                        return false;
                    Session.Data.sandbox.eggPosition = ground;
                    effect = AgentPoint(ground);
                }
                return true;
            }
            if (!information.Bodies.TryGetBody(request.InteractionRef, out var body) || body.Disposition != BodyDisposition.AtRest)
                return false;
            if (request.WorldEffectId == "circle")
            {
                birdCircleCenter = body.Location.Position;
                birdRecord.position = birdCircleCenter + Vector3.up * 8;
                lastBirdCircleTick = request.Tick;
                effect = AgentPoint(birdRecord.position);
                return true;
            }
            if (request.WorldEffectId != "feed") return false;
            if ((body.Location.Position - from).sqrMagnitude <= 1)
                return MoveBody(body, false, body.Location.Position, "scavenged");
            currentWildlife.ApplyWildlifeIntent(WildlifeObjective.Forage, body.Location.Position, field, elapsed, blockers);
            return true;
        }

        private void PresentBirds(bool circle)
        {
            if (circle && birdSilhouettes == null) CreateBirdSilhouettes();
            if (birdSilhouettes == null) return;
            for (int i = 0; i < birdSilhouettes.Length; i++)
            {
                var bird = birdSilhouettes[i];
                if (bird.gameObject.activeSelf != circle) bird.gameObject.SetActive(circle);
                if (!circle) continue;
                float phase = (float)(Session.Data.clock * .95) + i * (2 * Mathf.PI / birdSilhouettes.Length);
                float x = Mathf.Cos(phase), z = Mathf.Sin(phase);
                bird.SetPositionAndRotation(birdCircleCenter + new Vector3(x * 4.5f, 8 + i * .4f, z * 4.5f),
                    Quaternion.LookRotation(new Vector3(-z, 0, x)));
            }
        }

        private void CreateBirdSilhouettes()
        {
            birdMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(.035f, .029f, .04f) };
            birdSilhouettes = new Transform[3];
            for (int i = 0; i < birdSilhouettes.Length; i++)
            {
                var outline = new GameObject("Scavenger silhouette").AddComponent<LineRenderer>();
                outline.transform.SetParent(transform, false);
                outline.useWorldSpace = false;
                outline.sharedMaterial = birdMaterial;
                outline.widthMultiplier = .12f;
                outline.positionCount = 3;
                outline.SetPosition(0, new Vector3(-.66f, .19f, -.22f));
                outline.SetPosition(1, new Vector3(0, 0, .17f));
                outline.SetPosition(2, new Vector3(.66f, .19f, -.22f));
                birdSilhouettes[i] = outline.transform;
            }
        }
    }
}
