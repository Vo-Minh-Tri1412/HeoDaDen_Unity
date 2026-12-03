using System;
using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanV004Field : MonoBehaviour
    {
        [SerializeField] private WorldStreamer world;
        [SerializeField] private Transform bootFocus, snowStart, plainExit;
        [SerializeField] private BoxCollider iceDeck;
        [SerializeField] private Transform channel;
        [SerializeField] private MeshCollider localGround;
        [SerializeField] private CorridorPresentation[] landscapes = Array.Empty<CorridorPresentation>();
        [SerializeField] private Vector2 axisBoundsX, axisBoundsZ;
        private MissionLayout layout;
        [SerializeField, Range(1, 70)] private float titanSlopeLimit = 34;
        [SerializeField, Range(0, 100)] private float snowExposure = 64;
        [SerializeField, Range(0, 100)] private float plainExposure = 12;
        private SandboxIceCrossing thermalCrossing;
        private EnvironmentWorldHost environment;
        internal float Visibility { get; set; } = 1;
        internal float VisibilityAt(Vector3 position) => Visibility * (environment ? environment.VisibilityMultiplier(position) : 1);
        internal void BindEnvironment(EnvironmentWorldHost host) => environment = host;
        internal bool HasThermalCrossing => thermalCrossing != null;
        internal bool HasChannel => channel;
        private TerrainRouteGraph routes;
        internal int RouteRevision { get; private set; }
        internal Func<Vector3, Vector3, float, bool> PropObstructs { get; set; }
        internal WorldStreamer World => world;
        internal string Slot => "TitanMission-v004-01";
        internal bool Settled => world && world.IsSettled;
        internal string Error
        {
            get
            {
                if (world.LastError != null) return world.LastError;
                foreach (var landscape in landscapes)
                    if (landscape && landscape.LastError != null) return landscape.LastError;
                return null;
            }
        }
        internal bool UsesIslandRoute => landscapes.Length > 0;
        internal IReadOnlyList<CorridorPresentation> Landscapes => landscapes;
        internal Vector3? PlacementSurface(Vector3 point) =>
            !InWetChannel(point) && TrySurface(point, out var hit) ? hit.point : null;
        internal Vector3 Heading => plainExit.position - snowStart.position;

        private readonly List<WorldCellNotification> tunedCells = new();

        internal void BindLayout(MissionLayout value) => layout = value;

        internal void Begin(Vector3 location)
        {
            if (!world || !bootFocus || !snowStart || !plainExit || (iceDeck != null) != (channel != null) ||
                (!layout && (axisBoundsX.x >= axisBoundsX.y || axisBoundsZ.x >= axisBoundsZ.y)) ||
                !Contains(location) || world.enabled)
                throw new InvalidOperationException("Invalid mission field binding at startup.");
            bootFocus.position = location;
            world.SetFocus(bootFocus);
            if (!world.UsesResidentCell) world.CellReady += TuneLoadedTerrain;
            world.enabled = true;
            if (world.UsesResidentCell) return;
            tunedCells.Clear();
            world.CopyReadyCells(tunedCells);
            foreach (var notice in tunedCells) TuneLoadedTerrain(notice);
            tunedCells.Clear();
        }

        private void OnDisable()
        {
            if (world) world.CellReady -= TuneLoadedTerrain;
        }

        private static void TuneLoadedTerrain(WorldCellNotification notice)
        {
            if (!notice.Cell) return;
            foreach (var terrain in notice.Cell.GetComponentsInChildren<Terrain>(true))
            {
                terrain.heightmapPixelError = 8f;
                terrain.basemapDistance = 350f;
                terrain.detailObjectDistance = 120f;
                terrain.treeDistance = 450f;
                terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        internal void ConfigureRoutes(IReadOnlyList<Vector3> anchors)
        {
            if (routes != null) throw new InvalidOperationException("Field routes already configured.");
            routes = new TerrainRouteGraph(anchors);
            world.CellReady += RouteTopologyChanged;
            world.CellUnloading += RouteTopologyChanged;
            RouteRevision++;
        }

        private void RouteTopologyChanged(WorldCellNotification notice) => RouteRevision++;
        internal void ObstacleChanged() => RouteRevision++;

        internal Vector3? DryGroundForFall(Vector3 point) =>
            AllowsPlayer(point) && !InWetChannel(point) && TrySurface(point, out var hit) ? hit.point : null;

        internal bool FindRoute(Vector3 origin, Vector3 goal, Func<Vector3, Vector3, bool> canTraverse, List<Vector3> result)
        {
            if (routes != null) return routes.TryFind(origin, goal, canTraverse, result);
            result.Clear();
            if (!canTraverse(origin, goal)) return false;
            result.Add(goal);
            return true;
        }

        internal bool Contains(Vector3 point) => UsesIslandRoute ? world.Definition.TryGetCell(point, out _) : WithinMission(point);

        internal bool WithinMission(Vector3 point) => layout ? layout.Contains(point) :
            point.x >= axisBoundsX.x && point.x <= axisBoundsX.y &&
            point.z >= axisBoundsZ.x && point.z <= axisBoundsZ.y;

        internal bool IsLoadedAt(Vector3 point)
        {
            if (!world.IsReadyAt(point)) return false;
            foreach (var landscape in landscapes)
                if (!landscape || !landscape.ReadyAt(point)) return false;
            return true;
        }

        internal bool AllowsPlayer(Vector3 point) => Contains(point) && IsLoadedAt(point) &&
            (!InChannel(point) || SupportsCrossing(point, false));
        internal bool AllowsTitan(Vector3 point) => WithinMission(point) && IsLoadedAt(point) &&
            (!InChannel(point) || SupportsCrossing(point, true));
        internal bool InWetChannel(Vector3 point) => InChannel(point);
        internal bool TryTerrainGround(Vector3 point, out RaycastHit hit) => world.TryGetGround(point, out hit);
        internal bool IsOverRoadOrTrail(Vector3 ground)
        {
            for (int i = 0; i < landscapes.Length; i++)
            {
                if (landscapes[i] && landscapes[i].IsOverExcludedSurface(ground))
                    return true;
            }
            return false;
        }

        internal Vector3 RiverBank(int side)
        {
            return channel.TransformPoint(new Vector3(0, 0, side * .5f)) + channel.forward * (side * 1.5f);
        }

        internal bool TryColdStroke(Vector3 caster, Vector3 forward, out Vector3 start, out Vector3 end)
        {
            start = end = default;
            if (!HasThermalCrossing || InChannel(caster)) return false;
            int side = channel.InverseTransformPoint(caster).z < 0 ? -1 : 1;
            Vector3 towards = channel.forward * -side;
            forward.y = 0;
            Vector3 bankOffset = caster - RiverBank(side);
            bankOffset.y = 0;
            if (bankOffset.sqrMagnitude > 36 || Vector3.Dot(forward.normalized, towards) < .85f || !HasFootSupport(caster)) return false;
            Vector3 lift = Vector3.up * .77f;
            start = channel.TransformPoint(new Vector3(0, 0, side * .5f)) + lift;
            end = channel.TransformPoint(new Vector3(0, 0, -side * .5f)) + lift;
            for (int i = 0; i <= 12; i++)
                if (!world.IsReadyAt(Vector3.Lerp(start, end, i / 12f))) return false;
            return true;
        }

        internal void BindThermalCrossing(EnvironmentWorldHost environment, ThermalSupportTile prefab,
            Vector2Int subdivisions, float titanSupport)
        {
            if (HasThermalCrossing) throw new InvalidOperationException("Thermal crossing already bound.");
            thermalCrossing = new SandboxIceCrossing(environment, iceDeck, prefab, subdivisions.x, subdivisions.y, titanSupport);
            iceDeck.gameObject.SetActive(false);
        }

        internal void StepThermalCrossing()
        {
            if (thermalCrossing?.Step() == true) RouteRevision++;
        }

        internal void CloseThermalCrossing()
        {
            thermalCrossing?.Dispose();
            thermalCrossing = null;
            if (routes != null)
            {
                world.CellReady -= RouteTopologyChanged;
                world.CellUnloading -= RouteTopologyChanged;
                routes = null;
            }
            PropObstructs = null;
        }

        private bool SupportsCrossing(Vector3 point, bool titan) =>
            thermalCrossing?.Supports(point, titan) ?? OnDeck(point);

        private bool InChannel(Vector3 point)
        {
            if (!channel) return false;
            var local = channel.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < .5f && Mathf.Abs(local.z) < .5f;
        }

        private bool OnDeck(Vector3 point)
        {
            if (!iceDeck || !iceDeck.enabled || !iceDeck.gameObject.activeInHierarchy) return false;
            var local = iceDeck.transform.InverseTransformPoint(point) - iceDeck.center;
            return Mathf.Abs(local.x) <= iceDeck.size.x * .5f + .03f &&
                Mathf.Abs(local.z) <= iceDeck.size.z * .5f + .03f;
        }

        internal bool TrySurface(Vector3 point, out RaycastHit hit)
        {
            if (thermalCrossing != null)
            {
                if (thermalCrossing.TrySurface(point, out hit)) return true;
            }
            else if (OnDeck(point))
            {
                var origin = new Vector3(point.x, iceDeck.bounds.max.y + 2, point.z);
                if (iceDeck.Raycast(new Ray(origin, Vector3.down), out hit, 4)) return true;
            }
            if (!world.TryGetGround(point, out hit)) return false;
            Vector3 terrain = hit.point;
            foreach (var landscape in landscapes)
                if (landscape && landscape.TryGroundAbove(terrain, out var ground) && ground.point.y > hit.point.y)
                    hit = ground;
            if (!localGround || !localGround.enabled || !localGround.gameObject.activeInHierarchy) return true;

            var bounds = localGround.bounds;
            if (point.x < bounds.min.x || point.x > bounds.max.x || point.z < bounds.min.z || point.z > bounds.max.z)
                return true;
            var ray = new Ray(new Vector3(point.x, bounds.max.y + 1f, point.z), Vector3.down);
            if (localGround.Raycast(ray, out var localHit, bounds.size.y + 2f) && localHit.point.y > hit.point.y)
                hit = localHit;
            return true;
        }

        // CharacterController can briefly clear isGrounded when crossing a TerrainCollider contact.
        // The placement gate needs the distance to actual support at the actor's feet.
        internal bool HasFootSupport(Vector3 feet) => TrySurface(feet, out var support) &&
            Mathf.Abs(feet.y - support.point.y) <= .28f;

        internal bool TryTitanStep(Vector3 origin, Vector3 destination, out Vector3 grounded)
        {
            grounded = destination;
            if (!AllowsTitan(destination) || !TrySurface(destination, out var surface)) return false;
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
                if (!AllowsTitan(point) || !TrySurface(point, out var support) ||
                    Vector3.Angle(support.normal, Vector3.up) > titanSlopeLimit) return false;
            }
            return true;
        }

        internal bool CanNavigate(Vector3 origin, Vector3 target, bool heavy, float radius, LayerMask blockers)
        {
            if (!Allows(origin, heavy) || !Allows(target, heavy) || !TrySurface(origin, out var ground)) return false;
            Vector3 previous = ground.point;
            Vector3 flat = target - origin;
            flat.y = 0;
            if (flat.sqrMagnitude > 150 * 150) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(flat.magnitude / .9f));
            for (int i = 1; i <= steps; i++)
            {
                Vector3 point = origin + flat * ((float)i / steps);
                if (!TryNavigationStep(previous, point, heavy, radius, blockers, out var next)) return false;
                previous = next;
            }
            return true;
        }

        internal bool TryNavigationStep(Vector3 origin, Vector3 point, bool heavy, float radius, LayerMask blockers,
            out Vector3 grounded)
        {
            grounded = origin;
            if (!Allows(point, heavy) || !TrySurface(point, out var support) ||
                Vector3.Angle(Vector3.up, support.normal) > (heavy ? titanSlopeLimit : 47) ||
                Mathf.Abs(support.point.y - origin.y) > .9f) return false;
            Vector3 offset = Vector3.up * (radius + .24f);
            Vector3 start = origin + offset;
            Vector3 finish = support.point + offset;
            Vector3 travel = finish - start;
            if (Physics.CheckSphere(finish, radius, blockers, QueryTriggerInteraction.Ignore) ||
                travel.sqrMagnitude > .0001f && Physics.SphereCast(start, radius, travel.normalized,
                    out _, travel.magnitude, blockers, QueryTriggerInteraction.Ignore) ||
                PropObstructs?.Invoke(start, finish, radius) == true)
                return false;
            grounded = support.point;
            return true;
        }

        private bool Allows(Vector3 point, bool heavy) => heavy ? AllowsTitan(point) : AllowsPlayer(point);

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
