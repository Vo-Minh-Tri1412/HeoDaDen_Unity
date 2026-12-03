using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Exact contact geometry for one rig. The caller supplies a coherent pose for the tick.</summary>
    public sealed class MeleeHitZones
    {
        private readonly (MeleeHitZone zone, Transform anchor)[] bindings;

        private MeleeHitZones((MeleeHitZone zone, Transform anchor)[] bindings) => this.bindings = bindings;

        public static bool TryBindHumanoid(Animator animator, IReadOnlyList<MeleeHitZone> zones, out MeleeHitZones result)
        {
            result = null;
            return animator && animator.avatar && animator.avatar.isValid && animator.isHuman &&
                   TryBind(zones, animator.GetBoneTransform, out result);
        }

        /// <summary>Also accepts fixed simulation anchors keyed by the same humanoid bones.</summary>
        public static bool TryBind(IReadOnlyList<MeleeHitZone> zones, Func<HumanBodyBones, Transform> resolveBone,
            out MeleeHitZones result)
        {
            result = null;
            if (zones == null || zones.Count == 0 || resolveBone == null) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var bound = new (MeleeHitZone zone, Transform anchor)[zones.Count];
            for (int i = 0; i < bound.Length; i++)
            {
                var zone = zones[i];
                if (string.IsNullOrWhiteSpace(zone.FeatureId) || !ids.Add(zone.FeatureId) ||
                    string.IsNullOrWhiteSpace(zone.PartId) || string.IsNullOrWhiteSpace(zone.SurfaceId) ||
                    zone.Bone < HumanBodyBones.Hips || zone.Bone >= HumanBodyBones.LastBone ||
                    !Finite(zone.LocalCenter) || !float.IsFinite(zone.RadiusMetres) || zone.RadiusMetres <= 0)
                    return false;

                var anchor = resolveBone(zone.Bone);
                if (!anchor) return false;
                bound[i] = (zone, anchor);
            }
            result = new MeleeHitZones(bound);
            return true;
        }

        // Sample a sphere cast against this pose. The interval filters times on the full cast, including t=0 overlaps.
        public ContactQuery CollectContacts(in SubjectRef recipient, string regionId, Vector3 start, Vector3 end,
            float radiusMetres, Vector3 incoming, ushort from, ushort to, List<ContactRead> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            Vector3 travel = end - start;
            double incomingLength = Math.Sqrt(Dot(incoming, incoming));
            if (!MeleeRules.Agent(recipient) || string.IsNullOrWhiteSpace(regionId) || from > to ||
                !Finite(start) || !Finite(end) || !Finite(travel) || !Finite(incoming) ||
                incomingLength == 0 || !MeleeRules.Nonnegative(radiusMetres))
                return ContactQuery.Indeterminate;

            incoming = new Vector3((float)(incoming.x / incomingLength), (float)(incoming.y / incomingLength),
                (float)(incoming.z / incomingLength));
            int initialCount = destination.Count;
            double travelSquared = Dot(travel, travel);
            foreach (var (zone, anchor) in bindings)
            {
                if (!anchor || !TryCollect(zone, anchor.TransformPoint(zone.LocalCenter), recipient, regionId,
                    start, travel, travelSquared, radiusMetres, incoming, from, to, destination))
                {
                    destination.RemoveRange(initialCount, destination.Count - initialCount);
                    return ContactQuery.Indeterminate;
                }
            }
            return ContactQuery.Complete;
        }

        private static bool TryCollect(in MeleeHitZone zone, Vector3 center, in SubjectRef recipient, string regionId,
            Vector3 start, Vector3 travel, double travelSquared, float radiusMetres, Vector3 incoming,
            ushort from, ushort to, List<ContactRead> destination)
        {
            Vector3 offset = start - center;
            if (!Finite(offset)) return false;

            double combinedRadius = (double)radiusMetres + zone.RadiusMetres;
            double outside = Dot(offset, offset) - combinedRadius * combinedRadius;
            double fraction = 0;
            if (outside > 0)
            {
                double approach = -Dot(offset, travel);
                double discriminant = approach * approach - travelSquared * outside;
                if (approach <= 0 || discriminant < 0) return true;
                fraction = outside / (approach + Math.Sqrt(discriminant));
                if (fraction > 1) return true;
            }

            ushort time = MeleeRules.QuantizeTime(fraction);
            if (time < from || time > to) return true;

            Vector3 normal = (offset + travel * (float)fraction).normalized;
            if (normal == Vector3.zero) normal = -incoming;
            Vector3 point = center + normal * zone.RadiusMetres;
            if (!Finite(point)) return false;

            destination.Add(new ContactRead(recipient, ContactKind.Part, time, zone.Priority, regionId,
                zone.FeatureId, zone.PartId, zone.SurfaceId, (point.x, point.y, point.z),
                (incoming.x, incoming.y, incoming.z)));
            return true;
        }

        private static double Dot(Vector3 a, Vector3 b) =>
            (double)a.x * b.x + (double)a.y * b.y + (double)a.z * b.z;

        private static bool Finite(Vector3 value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    }
}
