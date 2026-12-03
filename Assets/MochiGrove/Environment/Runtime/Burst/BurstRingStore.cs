using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Environment.Runtime.Burst
{
    /// <summary>Environment's durable arc records. The revision drives collision, cover and support projection.</summary>
    public sealed class BurstRingStore
    {
        private readonly int maxLiveArcs;
        private readonly SortedDictionary<string, BurstRingRecord[]> rings = new(StringComparer.Ordinal);
        private readonly HashSet<string> reservedIds = new(StringComparer.Ordinal);
        private int liveArcs, reservedArcs;

        public BurstRingStore(int maxLiveArcs)
        {
            if (maxLiveArcs <= 0) throw new ArgumentOutOfRangeException(nameof(maxLiveArcs));
            this.maxLiveArcs = maxLiveArcs;
        }

        public long Revision { get; private set; }
        public event Action<long> Changed;

        public bool TryReserve(in BurstRingSpec spec, BurstRingArc[] arcs, out BurstRingLease lease)
        {
            lease = null;
            if (!BurstRingGeometry.Valid(spec) || arcs == null || arcs.Length != BurstRingGeometry.Count(spec) ||
                rings.ContainsKey(spec.Id) || reservedIds.Contains(spec.Id) ||
                arcs.Length > maxLiveArcs - liveArcs - reservedArcs || Revision == long.MaxValue)
                return false;
            for (int i = 0; i < arcs.Length; i++)
                if (!ValidArc(spec, arcs[i], i, arcs.Length) || arcs[i].End != arcs[(i + 1) % arcs.Length].Start)
                    return false;

            reservedIds.Add(spec.Id);
            reservedArcs += arcs.Length;
            lease = new BurstRingLease(this, spec, (BurstRingArc[])arcs.Clone());
            return true;
        }

        internal void Commit(in BurstRingSpec spec, BurstRingArc[] arcs)
        {
            if (!reservedIds.Contains(spec.Id) || Revision == long.MaxValue)
                throw new InvalidOperationException("Stale environment ring lease.");
            long revision = Revision + 1;
            var rows = new BurstRingRecord[arcs.Length];
            for (int i = 0; i < arcs.Length; i++)
                rows[i] = new BurstRingRecord(spec, arcs[i], revision, false);
            rings.Add(spec.Id, rows);
            Return(spec.Id, arcs.Length);
            liveArcs += arcs.Length;
            Revision = revision;
            Changed?.Invoke(Revision);
        }

        internal void Return(string id, int count)
        {
            if (reservedIds.Remove(id)) reservedArcs -= count;
        }

        public bool TryRemoveArc(string id, int index)
        {
            if (string.IsNullOrEmpty(id) || !rings.TryGetValue(id, out var rows) || index < 0 ||
                index >= rows.Length || rows[index].Removed || Revision == long.MaxValue) return false;
            var prior = rows[index];
            rows[index] = new BurstRingRecord(prior.Spec, prior.Arc, ++Revision, true);
            liveArcs--;
            Changed?.Invoke(Revision);
            return true;
        }

        public void Collect(List<BurstRingRecord> destination)
        {
            foreach (var ring in rings.Values) destination.AddRange(ring);
        }

        public BurstRingSnapshot Capture()
        {
            var rows = new List<BurstRingRecord>();
            Collect(rows);
            return new BurstRingSnapshot(Revision, rows.ToArray());
        }

        public bool TryRestore(in BurstRingSnapshot snapshot, Func<string, string, bool> canResolveWorld)
        {
            if (snapshot.Version != BurstRingSnapshot.CurrentVersion || rings.Count != 0 ||
                reservedArcs != 0 || snapshot.Records == null || snapshot.Revision < 0)
                return false;
            var staged = new SortedDictionary<string, BurstRingRecord[]>(StringComparer.Ordinal);
            int live = 0;
            foreach (var row in snapshot.Records)
            {
                var spec = row.Spec;
                if (!BurstRingGeometry.Valid(spec) || row.Revision <= 0 || row.Revision > snapshot.Revision ||
                    !canResolveWorld(spec.RegionId, spec.MaterialId)) return false;
                int count = BurstRingGeometry.Count(spec);
                int index = row.Arc.Index;
                if (index < 0 || index >= count || !ValidArc(spec, row.Arc, index, count)) return false;
                if (!staged.TryGetValue(spec.Id, out var ring))
                    staged.Add(spec.Id, ring = new BurstRingRecord[count]);
                if (ring.Length != count || ring[index].Revision != 0) return false;
                ring[index] = row;
                if (!row.Removed && ++live > maxLiveArcs) return false;
            }
            foreach (var rows in staged.Values)
                for (int i = 0; i < rows.Length; i++)
                    if (rows[i].Revision == 0 || !rows[i].Spec.Equals(rows[0].Spec) ||
                        rows[i].Arc.End != rows[(i + 1) % rows.Length].Arc.Start) return false;

            foreach (var pair in staged) rings.Add(pair.Key, pair.Value);
            liveArcs = live;
            Revision = snapshot.Revision;
            return true;
        }

        private static bool ValidArc(in BurstRingSpec spec, in BurstRingArc arc, int index, int count) =>
            arc.Index == index && arc.Count == count && arc.Centre == spec.Centre &&
            arc.Radius == spec.Radius && arc.Height == spec.Height && arc.Thickness == spec.Thickness &&
            arc.Up == spec.Up.normalized && ThermalVolume.Finite(arc.Start) && ThermalVolume.Finite(arc.End) &&
            ThermalVolume.Finite(arc.StartRadial) && ThermalVolume.Finite(arc.EndRadial) &&
            Mathf.Abs(arc.StartRadial.sqrMagnitude - 1) < 0.001f &&
            Mathf.Abs(arc.EndRadial.sqrMagnitude - 1) < 0.001f;
    }
}
