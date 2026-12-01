using System;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class WildlifeActor : MonoBehaviour, IDamageReceiver
    {
        private static readonly Predicate<MissionSignal> FoodScent = signal => signal.kind == MissionClue.Scent;
        private static readonly Predicate<MissionSignal> WarningSound = signal => signal.kind == MissionClue.Sound;
        [SerializeField] private string identity;
        [SerializeField] private Transform body;
        [SerializeField] private GameObject lootMarker;
        [SerializeField] private Collider hitbox;
        private MissionSession mission;
        private WildlifeSpawn spawn;
        private FieldNavigator navigator;
        private double nextInterest;
        private float hunger = .65f;
        private MissionSignal sensedFood;
        private MissionSignal sensedSound;
        private ElementalActorState elemental;
        internal WildlifeObjective Objective { get; private set; }
        internal WildlifeRecord Record { get; private set; }
        internal string Identity => identity;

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

        internal void Step(Vector3 player, float dt, LayerMask groundMask)
        {
            if (!CanReceiveHits) return;
            Vector3 titan = mission.Data.titan;
            var profile = spawn.species;
            Vector3 here = Record.position;
            Vector3 next = here;
            Vector3 egg = default;
            bool hasEgg = !mission.Tuning.sandbox && mission.TryEggPosition(out egg);
            Vector3 towardPlayer = Flat(here - player);
            Vector3 towardTitan = Flat(here - titan);
            bool threatened = towardTitan.sqrMagnitude < profile.fearRange * profile.fearRange * 2.4f;
            if (threatened || towardPlayer.sqrMagnitude < profile.fearRange * profile.fearRange)
                next += (threatened ? towardTitan : towardPlayer).normalized * (profile.speed * dt);
            else if (hasEgg)
            {
                float scentRange = profile.foodSense * mission.Expedition.Scent;
                if (Flat(egg - spawn.origin).sqrMagnitude <= profile.forageRadius * profile.forageRadius &&
                    Flat(egg - here).sqrMagnitude <= scentRange * scentRange)
                {
                    if (Flat(egg - here).sqrMagnitude < .7f)
                    {
                        mission.EatEgg(false);
                        return;
                    }
                    next = Vector3.MoveTowards(here, egg, profile.speed * dt);
                }
            }

            if (Flat(next - spawn.origin).sqrMagnitude > profile.forageRadius * profile.forageRadius) return;
            Vector3 movement = Flat(next - here);
            if (movement.sqrMagnitude < .000001f) return;
            if (Physics.Raycast(here + Vector3.up * .4f, movement.normalized, movement.magnitude + .2f, groundMask) ||
                !Physics.Raycast(next + Vector3.up * .8f, Vector3.down, out var ground, 1.2f, groundMask)) return;
            Record.position = ground.point;
            transform.SetPositionAndRotation(Record.position, Quaternion.LookRotation(movement));
        }

        private static Vector3 Flat(Vector3 point) { point.y = 0; return point; }

        internal void StepSandbox(TitanSandbox sandbox, TitanV004Field field, Vector3 player, float dt, LayerMask blockers)
        {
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
            double now = mission.Data.clock;
            var profile = spawn.species;
            Vector3 here = Record.position;
            Vector3 playerOffset = Flat(here - player);
            Vector3 titanOffset = Flat(here - mission.Data.titan);
            Vector3 eyes = here + Vector3.up * .45f;
            float fearRange = profile.fearRange * field.Visibility;
            bool nearTitan = mission.Data.titanHp > 0 && titanOffset.sqrMagnitude < fearRange * fearRange * 2.4f &&
                !Physics.Linecast(eyes, mission.Data.titan + Vector3.up * 2, blockers, QueryTriggerInteraction.Ignore);
            bool nearPlayer = playerOffset.sqrMagnitude < fearRange * fearRange &&
                !Physics.Linecast(eyes, player + Vector3.up, blockers, QueryTriggerInteraction.Ignore);
            hunger = Mathf.Min(1, hunger + dt * .025f);
            navigator ??= new FieldNavigator(field, blockers, false, .22f);
            if (now >= nextInterest)
            {
                nextInterest = now + .35;
                sensedFood = hunger >= .4f ? FieldStimulus.Strongest(mission, field, eyes, blockers, FoodScent) : null;
                sensedSound = FieldStimulus.Strongest(mission, field, eyes, blockers, WarningSound);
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
            if (Flat(target - here).sqrMagnitude <= .22f) return;
            Vector3 fromHome = Flat(target - spawn.origin);
            if (fromHome.sqrMagnitude > profile.forageRadius * profile.forageRadius)
                target = spawn.origin + Vector3.ClampMagnitude(fromHome, profile.forageRadius);
            float pace = elemental != null ? elemental.SpeedMultiplier : 1f;
            if (!navigator.Advance(here, target, now, profile.speed * pace * dt, out var ground)) return;
            Vector3 motion = Flat(ground - here);
            if (motion.sqrMagnitude <= .000001f) return;
            Record.position = ground;
            transform.SetPositionAndRotation(ground, Quaternion.LookRotation(motion));
        }
    }
}
