using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class WildlifeActor : MonoBehaviour, IDamageReceiver
    {
        internal static readonly ProfilerMarker StepMarker = new("MochiGrove.TitanMission.Wildlife.Step");
        internal static readonly ProfilerMarker ScanMarker = new("MochiGrove.TitanMission.Wildlife.Scan");
        private static readonly Predicate<MissionSignal> FoodScent = signal => signal.kind == MissionClue.Scent;
        private static readonly Predicate<MissionSignal> WarningSound = signal => signal.kind == MissionClue.Sound;
        [SerializeField] private string identity;
        [SerializeField] private Transform body;
        [SerializeField] private GameObject lootMarker;
        [SerializeField] private Collider hitbox;
        [SerializeField] private WildlifeProfile behaviourProfile;
        private MissionSession mission;
        private WildlifeSpawn spawn;
        private MissionNavigation navigator;
        private double nextInterest;
        private float hunger = .65f;
        private MissionSignal sensedFood;
        private MissionSignal sensedSound;
        private readonly List<MissionSignal> sampledClues = new();
        private ElementalActorState elemental;
        internal WildlifeObjective Objective { get; private set; }
        internal WildlifeRecord Record { get; private set; }
        internal string Identity => identity;
        internal WildlifeProfile BehaviourProfile => behaviourProfile;
        internal WildlifeSpawn Spawn => spawn;

        internal void Bind(MissionSession session)
        {
            mission = session;
            spawn = session.Expedition.Spawn(identity);
            Record = session.Expedition.Animal(identity);
            if (!body || !lootMarker || !hitbox) throw new InvalidOperationException("Invalid wildlife scene binding.");
            if (!TryGetComponent(out elemental)) elemental = gameObject.AddComponent<ElementalActorState>();
            elemental.Configure(1f, .45f, .5f, 6f);
            ApplyView();
        }

        public bool CanReceiveHits => isActiveAndEnabled && mission != null && mission.IsField && Record.health > 0;

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return default;
            float applied = mission.Expedition.Hit(identity, request.Damage, mission.Data.clock);
            ApplyView();
            return new DamageResult(applied, Record.health);
        }

        internal void ApplyView()
        {
            if (Record == null) return;
            transform.position = Record.position;
            bool alive = Record.health > 0;
            hitbox.enabled = alive;
            body.localRotation = alive ? Quaternion.identity : Quaternion.Euler(0, 0, 72);
            lootMarker.SetActive(!alive && Record.remaining.Length != 0);
        }

        private static Vector3 Flat(Vector3 point) { point.y = 0; return point; }

        internal void StepSandbox(TitanSandbox sandbox, MissionField field, Vector3 player, float dt, LayerMask blockers,
            Func<WildlifeActor, bool> stepBehaviour)
        {
            using var stepSample = StepMarker.Auto();
            if (!CanReceiveHits) return;
            elemental?.Step(dt);
            if (!CanReceiveHits) return;
            Vector3 push = elemental != null ? elemental.ConsumeDisplacement(dt) : Vector3.zero;
            if (push.sqrMagnitude > .0001f &&
                field.TryNavigationStep(Record.position, Record.position + push, false, .22f, blockers, out var pushed))
            {
                Record.position = pushed;
                transform.position = pushed;
            }
            if (stepBehaviour(this)) return;
            double now = mission.Data.clock;
            var profile = spawn.species;
            Vector3 here = Record.position;
            Vector3 playerOffset = Flat(here - player);
            Vector3 titanOffset = Flat(here - mission.Data.titan);
            Vector3 eyes = here + Vector3.up * .45f;
            float fearRange = profile.fearRange * field.Visibility;
            bool nearTitan = mission.Data.titanHp > 0 && titanOffset.sqrMagnitude < fearRange * fearRange * 2.4f &&
                field.IsUnoccluded(eyes, mission.Data.titan + Vector3.up * 2, blockers);
            bool nearPlayer = playerOffset.sqrMagnitude < fearRange * fearRange &&
                field.IsUnoccluded(eyes, player + Vector3.up, blockers);
            hunger = Mathf.Min(1, hunger + dt * .025f);
            navigator ??= field.CreateNavigation(blockers, false, .22f);
            if (now >= nextInterest)
            {
                using var scanSample = ScanMarker.Auto();
                nextInterest = now + .35;
                sensedFood = hunger >= .4f ? FieldStimulus.Strongest(mission, field, eyes, blockers, FoodScent, sampledClues) : null;
                sensedSound = FieldStimulus.Strongest(mission, field, eyes, blockers, WarningSound, sampledClues);
            }

            Vector3 target = spawn.origin;
            bool elementalAlert = elemental != null && elemental.IsAlerted;
            if (nearTitan || nearPlayer || elementalAlert || sensedSound != null && sensedSound.expires > now)
            {
                Objective = WildlifeObjective.Flee;
                Vector3 away = nearTitan ? titanOffset : nearPlayer ? playerOffset :
                    elementalAlert ? Flat(here - elemental.LastStimulusPoint) : Flat(here - sensedSound.position);
                if (away.sqrMagnitude < .001f) away = transform.forward;
                target = here + away.normalized * 4;
            }
            else
            {
                if (sensedFood != null && sensedFood.expires > now && hunger >= .4f &&
                    Flat(sensedFood.position - here).sqrMagnitude <= profile.foodSense * profile.foodSense &&
                    Flat(sensedFood.position - spawn.origin).sqrMagnitude <= profile.forageRadius * profile.forageRadius)
                {
                    Objective = WildlifeObjective.Forage;
                    target = sensedFood.position;
                    if (Flat(here - target).sqrMagnitude <= .45f)
                    {
                        if (sandbox.TryAnimalEat(here)) hunger = 0;
                        sensedFood = null;
                        return;
                    }
                }
                else Objective = WildlifeObjective.StayNearHome;
            }
            ApplyWildlifeIntent(Objective, target, field, dt, blockers, respectHabitat: true);
        }

        internal void ApplyWildlifeIntent(WildlifeObjective objective, Vector3 target, MissionField field,
            float dt, LayerMask blockers, bool respectHabitat = false)
        {
            Objective = objective;
            var here = Record.position;
            if (Flat(target - here).sqrMagnitude <= .22f) return;
            Vector3 fromHome = Flat(target - spawn.origin);
            if (respectHabitat && fromHome.sqrMagnitude > spawn.species.forageRadius * spawn.species.forageRadius)
                target = spawn.origin + Vector3.ClampMagnitude(fromHome, spawn.species.forageRadius);
            float pace = elemental != null ? elemental.SpeedMultiplier : 1f;
            navigator ??= field.CreateNavigation(blockers, false, .22f);
            if (!navigator.Advance(here, target, mission.Data.clock, spawn.species.speed * pace * dt, out var ground)) return;
            Vector3 motion = Flat(ground - here);
            if (motion.sqrMagnitude <= .000001f) return;
            Record.position = ground;
            transform.SetPositionAndRotation(ground, Quaternion.LookRotation(motion));
        }
    }
}
