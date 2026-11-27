using System;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanV004Field : MonoBehaviour
    {
        [SerializeField] private WorldStreamer world;
        [SerializeField] private Transform bootFocus, snowStart, plainExit;
        [SerializeField] private BoxCollider iceDeck;
        [SerializeField] private Transform channel;
        [SerializeField] private Vector2 axisBoundsX, axisBoundsZ;
        [SerializeField, Range(1, 70)] private float titanSlopeLimit = 34;
        [SerializeField, Range(0, 100)] private float snowExposure = 64;
        [SerializeField, Range(0, 100)] private float plainExposure = 12;
        internal WorldStreamer World => world;
        internal string Slot => "TitanMission-v004-01";
        internal bool Settled => world && world.IsSettled;
        internal string Error => world.LastError;
        internal Vector3 Heading => plainExit.position - snowStart.position;

        internal void Begin(Vector3 location)
        {
            if (!world || !bootFocus || !snowStart || !plainExit || !iceDeck || !channel ||
                axisBoundsX.x >= axisBoundsX.y || axisBoundsZ.x >= axisBoundsZ.y ||
                !Contains(location) || world.enabled)
                throw new InvalidOperationException("Invalid v004 field binding at startup.");
            bootFocus.position = location;
            world.SetFocus(bootFocus);
            world.enabled = true;
        }

        internal bool Contains(Vector3 point) => point.x >= axisBoundsX.x && point.x <= axisBoundsX.y &&
            point.z >= axisBoundsZ.x && point.z <= axisBoundsZ.y;

        internal bool AllowsPlayer(Vector3 point) => Contains(point) && world.IsReadyAt(point) &&
            (!InChannel(point) || OnDeck(point));
        internal bool InWetChannel(Vector3 point) => InChannel(point);

        private bool InChannel(Vector3 point)
        {
            var local = channel.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < .5f && Mathf.Abs(local.z) < .5f;
        }

        private bool OnDeck(Vector3 point)
        {
            if (!iceDeck.enabled || !iceDeck.gameObject.activeInHierarchy) return false;
            var local = iceDeck.transform.InverseTransformPoint(point) - iceDeck.center;
            return Mathf.Abs(local.x) <= iceDeck.size.x * .5f + .03f &&
                Mathf.Abs(local.z) <= iceDeck.size.z * .5f + .03f;
        }

        internal bool TrySurface(Vector3 point, out RaycastHit hit)
        {
            if (OnDeck(point))
            {
                var origin = new Vector3(point.x, iceDeck.bounds.max.y + 2, point.z);
                if (iceDeck.Raycast(new Ray(origin, Vector3.down), out hit, 4)) return true;
            }
            return world.TryGetGround(point, out hit);
        }

        // CharacterController can briefly clear isGrounded when crossing a TerrainCollider contact.
        // The placement gate needs the distance to actual support at the actor's feet.
        internal bool HasFootSupport(Vector3 feet) => TrySurface(feet, out var support) &&
            Mathf.Abs(feet.y - support.point.y) <= .28f;

        internal bool TryTitanStep(Vector3 origin, Vector3 destination, out Vector3 grounded)
        {
            grounded = destination;
            if (!Contains(destination) || (InChannel(destination) && !OnDeck(destination)) ||
                !TrySurface(destination, out var surface)) return false;
            grounded.y = surface.point.y;
            float slope = Vector3.Angle(Vector3.up, surface.normal);
            float delta = Mathf.Abs(grounded.y - origin.y);
            return slope <= titanSlopeLimit && delta < .65f;
        }

        internal bool CanTraverse(Vector3 origin, Vector3 target)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(origin.x, origin.z),
                new Vector2(target.x, target.z)) / 1.8f));
            for (int i = 1; i <= count; i++)
            {
                Vector3 point = Vector3.Lerp(origin, target, (float)i / count);
                if (!AllowsPlayer(point) || !TrySurface(point, out var support) ||
                    Vector3.Angle(support.normal, Vector3.up) > titanSlopeLimit) return false;
            }
            return true;
        }

        internal float Progress(Vector3 point)
        {
            Vector3 distance = plainExit.position - snowStart.position;
            Vector3 offset = point - snowStart.position;
            distance.y = offset.y = 0;
            return Mathf.Clamp01(Vector3.Dot(offset, distance) / Mathf.Max(1, distance.sqrMagnitude));
        }

        internal float Exposure(Vector3 point) => Mathf.Lerp(snowExposure, plainExposure, Progress(point));
    }
}
