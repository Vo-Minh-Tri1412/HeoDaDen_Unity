using System;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class WildlifeActor : MonoBehaviour, IDamageReceiver
    {
        [SerializeField] private string identity;
        [SerializeField] private Transform body;
        [SerializeField] private GameObject lootMarker;
        [SerializeField] private Collider hitbox;
        private MissionSession mission;
        private WildlifeSpawn spawn;
        internal WildlifeRecord Record { get; private set; }
        internal string Identity => identity;

        internal void Bind(MissionSession session)
        {
            mission = session;
            spawn = session.Expedition.Spawn(identity);
            Record = session.Expedition.Animal(identity);
            if (!body || !lootMarker || !hitbox) throw new InvalidOperationException("Invalid wildlife scene binding.");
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
    }
}
