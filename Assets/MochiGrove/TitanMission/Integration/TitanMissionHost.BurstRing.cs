using System;
using System.Collections.Generic;
using MochiGrove.Environment.Integration.Burst;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerFoundation.Runtime.Burst;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private readonly BurstRingStore burstRingStore = new(64);
        private readonly List<BurstRingRecord> burstRingRows = new();
        private readonly List<(string id, long end, GameObject root, int count)> burstRings = new();

        private (AbilityFailure, IBurstReservation) PrepareBurstRing(BurstPlan plan, BurstRingProfile profile)
        {
            string id = "burst.ring." + plan.Execution.Number;
            var spec = new BurstRingSpec(id, profile.MaterialId, plan.RegionId, plan.Origin, Vector3.up,
                plan.RadiusMeters, profile.Thickness, profile.Height, profile.MaximumArcLength, profile.MaximumSlope);
            var preparation = new BurstRingPreparation(burstRingStore, () => punchGeometryRevision);
            var status = preparation.TryPrepare(spec, .45f, plan.CostMana * profile.CubicMetresPerMana,
                SampleRingGround, CanPlaceRingArc, out var lease, out var revalidate);
            if (status != AbilityFailure.None) return (status, null);
            return (AbilityFailure.None, new BurstEffectLease(() =>
            {
                lease.Activate();
                PresentBurstRing(id, plan.Tick);
            }, lease.Dispose, revalidate));
        }

        private (bool, Vector3, Vector3) SampleRingGround(Vector3 position)
        {
            var terrain = (MissionField)field;
            if (terrain.SupportAt(position, heavy: false) != FieldReadiness.Ready ||
                !terrain.TrySurface(position, out var hit)) return default;
            return (true, new Vector3(position.x, hit.point.y, position.z), hit.normal);
        }

        private static (Vector3 Centre, Vector3 Size, Quaternion Rotation) RingArcBox(in BurstRingArc arc)
        {
            var edge = arc.End - arc.Start;
            Vector3 forward = Vector3.ProjectOnPlane(edge, Vector3.up);
            return ((arc.Start + arc.End) * .5f + Vector3.up * (arc.Height * .5f + .07f),
                new Vector3(arc.Thickness, arc.Height, edge.magnitude + arc.Thickness * .3f),
                Quaternion.LookRotation(forward, Vector3.up));
        }

        private bool CanPlaceRingArc(BurstRingArc arc)
        {
            var box = RingArcBox(arc);
            return ((MissionField)field).StreamAt(box.Centre, true) == FieldReadiness.Ready &&
                !Physics.CheckBox(box.Centre, box.Size * .49f, box.Rotation, blockers, QueryTriggerInteraction.Ignore);
        }

        private void PresentBurstRing(string id, long tick)
        {
            var root = new GameObject("Burst earth ring");
            root.transform.SetParent(transform, false);
            burstRingRows.Clear();
            burstRingStore.Collect(burstRingRows);
            int count = 0;
            foreach (var row in burstRingRows)
            {
                if (row.Spec.Id != id) continue;
                var box = RingArcBox(row.Arc);
                var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                segment.name = "Earth arc";
                segment.transform.SetParent(root.transform, false);
                segment.transform.SetPositionAndRotation(box.Centre, box.Rotation);
                segment.transform.localScale = box.Size;
                count++;
            }
            // TODO(author): temporary duration and primitive earth-wall visuals.
            burstRings.Add((id, tick + 600, root, count));
            InvalidateBurstGeometry();
        }

        private void StepBurstRings(long tick)
        {
            for (int i = burstRings.Count - 1; i >= 0; i--)
            {
                var ring = burstRings[i];
                if (tick < ring.end) continue;
                for (int arc = 0; arc < ring.count; arc++) burstRingStore.TryRemoveArc(ring.id, arc);
                ring.root.SetActive(false);
                Destroy(ring.root);
                burstRings.RemoveAt(i);
                InvalidateBurstGeometry();
            }
        }

        private void InvalidateBurstGeometry()
        {
            Physics.SyncTransforms();
            punchGeometryRevision++;
            ((MissionField)field).ObstacleChanged();
        }
    }
}
