using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    internal sealed class EnvironmentContactGraph : IDisposable
    {
        private static readonly Vector3Int[] Directions = { Vector3Int.left, Vector3Int.right, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, -1), new Vector3Int(0, 0, 1) };
        private readonly EnvironmentWorldHost host;
        private readonly List<EnvironmentKey> keys = new List<EnvironmentKey>();
        private readonly List<EnvironmentSample> bodySamples = new List<EnvironmentSample>();
        private readonly List<EnvironmentBodyBinding> nearBodies = new List<EnvironmentBodyBinding>();
        private readonly Dictionary<EnvironmentKey, List<ThermalContactKey>> contactsByBody = new Dictionary<EnvironmentKey, List<ThermalContactKey>>();
        private readonly HashSet<EnvironmentKey> dirtyBodies = new HashSet<EnvironmentKey>();
        private readonly List<EnvironmentKey> orderedDirty = new List<EnvironmentKey>();
        private readonly Stack<List<ThermalContactKey>> listPool = new Stack<List<ThermalContactKey>>();
        private readonly HashSet<EnvironmentKey> awakened = new HashSet<EnvironmentKey>();
        private readonly HashSet<EnvironmentKey> pendingWake = new HashSet<EnvironmentKey>();
        private readonly HashSet<EnvironmentKey> wired = new HashSet<EnvironmentKey>();
        private readonly HashSet<EnvironmentKey> scheduled = new HashSet<EnvironmentKey>();
        private readonly List<EnvironmentKey> work = new List<EnvironmentKey>();
        private readonly HashSet<EnvironmentKey> activeGrid = new HashSet<EnvironmentKey>();
        private readonly List<EnvironmentKey> inactive = new List<EnvironmentKey>();
        private long bodyRevision = -1, topologyRevision = -1, terrainRevision = -1, generation = -1, membership = -1;
        internal EnvironmentContactGraph(EnvironmentWorldHost owner)
        { host = owner; host.Simulation.Changed += OnChanged; }
        private void OnChanged(ThermalSnapshot snapshot)
        {
            if (snapshot.Key.Kind != EnvironmentKind.Body &&
                Math.Abs(snapshot.TemperatureCelsius - host.Profile.AmbientCelsius) > host.Profile.ActivationDifference && awakened.Add(snapshot.Key))
                pendingWake.Add(snapshot.Key);
        }
        internal void Refresh()
        {
            var world = host.Simulation; var terrain = host.Terrain; var grid = host.Grid;
            if (membership == world.MembershipVersion && bodyRevision == host.Bodies.GeometryRevision &&
                terrainRevision == terrain.GeometryRevision && generation == world.Generation && pendingWake.Count == 0) return;
            bool terrainChanged = terrainRevision != terrain.GeometryRevision;
            bool refreshBodies = bodyRevision != host.Bodies.GeometryRevision || terrainChanged || generation != world.Generation;
            bool membershipChanged = membership != world.MembershipVersion || terrainChanged;
            // Capture before expansion: new neighbours created below must be wired on the next step.
            membership = world.MembershipVersion;
            bodyRevision = host.Bodies.GeometryRevision; terrainRevision = terrain.GeometryRevision; generation = world.Generation;
            if (terrainChanged) wired.Clear();
            scheduled.Clear(); work.Clear();
            if (membershipChanged)
            {
                world.CopyActiveKeys(keys);
                activeGrid.Clear();
                foreach (var key in keys) if (key.Kind != EnvironmentKind.Body)
                { activeGrid.Add(key); if (wired.Add(key) && scheduled.Add(key)) work.Add(key); }
                inactive.Clear(); foreach (var key in wired) if (!activeGrid.Contains(key)) inactive.Add(key);
                foreach (var key in inactive) wired.Remove(key);
            }
            foreach (var key in pendingWake) if (scheduled.Add(key)) work.Add(key);
            pendingWake.Clear(); work.Sort((a, b) => a.CompareTo(b));
            foreach (var key in work)
            {
                if (key.Kind == EnvironmentKind.Body || !world.TryRead(key, out var state) || !state.Active || !terrain.TrySample(key, out var current)) continue;
                bool wake = Math.Abs(state.TemperatureCelsius - host.Profile.AmbientCelsius) > host.Profile.ActivationDifference;
                foreach (var d in Directions)
                {
                    if (key.Kind == EnvironmentKind.Surface && d.y != 0) continue;
                    var next = key.Kind == EnvironmentKind.Surface ? EnvironmentKey.Surface(key.X + d.x, key.Z + d.z) : EnvironmentKey.Air(key.X + d.x, key.Y + d.y, key.Z + d.z);
                    if (!wake && (!world.TryRead(next, out var existing) || !existing.Active)) continue;
                    if (terrain.TrySample(next, out var other)) Link(current, other, grid.Spacing * grid.Spacing, grid.Spacing, false);
                }
                if (key.Kind == EnvironmentKind.Surface)
                {
                    int y = grid.Y(current.Volume.Bounds.max.y + 0.001f);
                    if (terrain.Air(key.X, y, key.Z, out var air) || terrain.Air(key.X, y + 1, key.Z, out air))
                        Link(current, air, grid.Spacing * grid.Spacing, grid.Spacing * 0.5, false);
                }
                else if (terrain.Height(current.Volume.Centre.x, current.Volume.Centre.z, out float ground) &&
                    current.Volume.Bounds.min.y <= ground + 0.02f && current.Volume.Bounds.max.y >= ground && terrain.Surface(key.X, key.Z, out var surface))
                    Link(current, surface, grid.Spacing * grid.Spacing, grid.Spacing * 0.5, false);
            }
            if (!refreshBodies) return;
            host.Bodies.ConsumeDirtyBodies(dirtyBodies);
            bool fullRebuild = terrainChanged || generation != world.Generation || topologyRevision < 0;
            topologyRevision = host.Bodies.TopologyRevision;
            if (fullRebuild)
                RebuildAllBodyContacts(world, terrain, grid);
            else if (dirtyBodies.Count > 0)
                RebuildDirtyBodyContacts(world, terrain, grid);
            dirtyBodies.Clear();
        }
        private void RebuildAllBodyContacts(ThermalWorld world, EnvironmentTerrainProvider terrain, EnvironmentGrid grid)
        {
            foreach (var pair in contactsByBody)
            {
                foreach (var contact in pair.Value) world.SetContact(contact.A, contact.B, 0);
                pair.Value.Clear();
                listPool.Push(pair.Value);
            }
            contactsByBody.Clear();
            bodySamples.Clear();
            host.Bodies.CopySamples(bodySamples);
            bodySamples.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var body in bodySamples)
                WireBodyContacts(world, terrain, grid, body, canonicalOnlyHigherKey: true);
        }
        private void RebuildDirtyBodyContacts(ThermalWorld world, EnvironmentTerrainProvider terrain, EnvironmentGrid grid)
        {
            orderedDirty.Clear();
            foreach (var key in dirtyBodies) orderedDirty.Add(key);
            orderedDirty.Sort((a, b) => a.CompareTo(b));
            foreach (var key in orderedDirty) RemoveBodyContacts(world, key);
            foreach (var key in orderedDirty)
            {
                if (!host.Bodies.TrySample(key, out var body)) continue;
                WireBodyContacts(world, terrain, grid, body, canonicalOnlyHigherKey: false);
            }
        }
        private void RemoveBodyContacts(ThermalWorld world, EnvironmentKey key)
        {
            if (!contactsByBody.TryGetValue(key, out var list)) return;
            foreach (var contact in list)
            {
                world.SetContact(contact.A, contact.B, 0);
                var partner = contact.A.Equals(key) ? contact.B : contact.A;
                if (partner.Kind == EnvironmentKind.Body && !partner.Equals(key) &&
                    contactsByBody.TryGetValue(partner, out var partnerList))
                    partnerList.Remove(contact);
            }
            list.Clear();
            listPool.Push(list);
            contactsByBody.Remove(key);
        }
        private void WireBodyContacts(ThermalWorld world, EnvironmentTerrainProvider terrain, EnvironmentGrid grid,
            EnvironmentSample body, bool canonicalOnlyHigherKey)
        {
            if (!world.TryRead(body.Key, out var state) || !state.Active) return;
            Bounds neighbourhood = body.Volume.Bounds;
            neighbourhood.Expand((float)grid.Spacing * 2);
            host.Bodies.Query(neighbourhood, nearBodies);
            foreach (var other in nearBodies)
            {
                if (other.Key.Equals(body.Key)) continue;
                if (canonicalOnlyHigherKey && other.Key.CompareTo(body.Key) <= 0) continue;
                var touch = body.Volume.Bounds;
                touch.Expand(0.04f);
                if (!touch.Intersects(other.Volume.Bounds)) continue;
                var otherSample = new EnvironmentSample(other.Key, other.Volume, other.Material);
                bool aFirst = body.Key.CompareTo(other.Key) <= 0;
                var first = aFirst ? body : otherSample;
                var second = aFirst ? otherSample : body;
                Link(first, second, Math.Min(ContactArea(body.Volume), ContactArea(other.Volume)),
                    Characteristic(body.Volume) + Characteristic(other.Volume), true);
            }
            int x0 = grid.X(neighbourhood.min.x), x1 = grid.X(neighbourhood.max.x);
            int z0 = grid.Z(neighbourhood.min.z), z1 = grid.Z(neighbourhood.max.z);
            int y0 = grid.Y(neighbourhood.min.y), y1 = grid.Y(neighbourhood.max.y);
            for (int z = z0; z <= z1; ++z) for (int x = x0; x <= x1; ++x)
            {
                if (terrain.Surface(x, z, out var surface))
                {
                    var touch = body.Volume.Bounds; touch.Expand(0.05f);
                    if (touch.Intersects(surface.Volume.Bounds))
                        Link(body, surface, Math.Min(ContactArea(body.Volume), grid.Spacing * grid.Spacing),
                            Characteristic(body.Volume), true);
                }
                for (int y = y0; y <= y1; ++y)
                {
                    if (!terrain.Air(x, y, z, out var air)) continue;
                    var shell = body.Volume.Bounds; shell.Expand((float)grid.Spacing);
                    if (shell.Intersects(air.Volume.Bounds))
                        Link(body, air, Math.Min(ContactArea(body.Volume) / 6, grid.Spacing * grid.Spacing),
                            grid.Spacing * 0.5, true);
                }
            }
        }
        private void Link(EnvironmentSample a, EnvironmentSample b, double area, double length, bool bodyContact)
        {
            if (a.Material.Conductivity <= 0 || b.Material.Conductivity <= 0) return;
            double k = 2 / (1 / a.Material.Conductivity + 1 / b.Material.Conductivity);
            host.Simulation.SetContact(a.Key, b.Key, k * area / Math.Max(0.01, length));
            if (bodyContact)
            {
                var key = new ThermalContactKey(a.Key, b.Key);
                RecordBodyContact(a.Key, key);
                if (b.Key.Kind == EnvironmentKind.Body && !b.Key.Equals(a.Key))
                    RecordBodyContact(b.Key, key);
            }
        }
        private void RecordBodyContact(EnvironmentKey owner, ThermalContactKey contact)
        {
            if (!contactsByBody.TryGetValue(owner, out var list))
                contactsByBody[owner] = list = listPool.Count > 0 ? listPool.Pop() : new List<ThermalContactKey>();
            if (!list.Contains(contact)) list.Add(contact);
        }
        private static double ContactArea(ThermalVolume volume)
        { var size = volume.Bounds.size; return Math.Min(size.x * size.y, Math.Min(size.x * size.z, size.y * size.z)); }
        private static double Characteristic(ThermalVolume volume) => Math.Max(0.01, Math.Pow(volume.CubicMetres, 1.0 / 3) * 0.5);
        public void Dispose()
        {
            host.Simulation.Changed -= OnChanged;
            awakened.Clear(); pendingWake.Clear(); wired.Clear(); scheduled.Clear(); activeGrid.Clear(); inactive.Clear();
            contactsByBody.Clear(); dirtyBodies.Clear(); orderedDirty.Clear(); listPool.Clear();
        }
    }
}
