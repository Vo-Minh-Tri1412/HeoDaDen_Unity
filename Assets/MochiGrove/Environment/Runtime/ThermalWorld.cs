using System;
using System.Collections.Generic;
using Unity.Profiling;

namespace MochiGrove.Environment.Runtime
{
    // World-instance state owner. No Unity scene, timeScale, physics, health or rendering ownership.
    public sealed class ThermalWorld : IDisposable
    {
        private readonly ThermalSimulationSettings settings;
        private readonly bool useLocalHeat;
        private readonly Dictionary<EnvironmentKey, ThermalNode> nodes;
        private readonly HashSet<EnvironmentRegion> regions = new HashSet<EnvironmentRegion>();
        private readonly Dictionary<EnvironmentRegion, List<ThermalNode>> regionNodes = new Dictionary<EnvironmentRegion, List<ThermalNode>>();
        private readonly Dictionary<ThermalContactKey, ThermalContact> contacts = new Dictionary<ThermalContactKey, ThermalContact>();
        private readonly List<ThermalNode> active;
        private readonly List<ThermalNode> pendingNodes;
        private readonly List<ThermalContact> orderedContacts = new List<ThermalContact>();
        private readonly ThermalSourceSlot[] sources;
        private readonly int[] sourceOrder;
        private readonly ThermalSnapshot[] outcomes;
        private readonly double[] previousEnergy;
        private readonly ThermalSolver solver;
        private bool orderDirty = true, contactsDirty = true, disposed, dispatching, pending;
        private long generation = 1, lastSolveTick;
        public long Tick { get; private set; }
        public int NodeCount => nodes.Count;
        public int ActiveNodeCount => active.Count;
        public int ActiveSourceCount { get { int count = 0; foreach (var s in sources) if (s.Active || s.Closing) ++count; return count; } }
        public int ActiveRegionCount => regions.Count;
        public long MembershipVersion { get; private set; }
        public double AcceptedExternalJoules { get; private set; }
        public double UnabsorbedJoules { get; private set; }
        public double AirBoundaryJoules { get; private set; }
        public long Generation => generation;
        public long EstimatedStateBytes => nodes.Count * 384L + contacts.Count * 192L;
        public event Action<ThermalSnapshot> Changed;
        private static readonly ProfilerMarker StabilityMarker = new ProfilerMarker("MochiGrove.Environment.Stability");
        private static readonly ProfilerMarker InputMarker = new ProfilerMarker("MochiGrove.Environment.InputCommit");
        private static readonly ProfilerMarker TransferMarker = new ProfilerMarker("MochiGrove.Environment.HeatTransfer");
        private static readonly ProfilerMarker PublishMarker = new ProfilerMarker("MochiGrove.Environment.Outcomes");

        public ThermalWorld(ThermalSimulationSettings configuration, long initialTick = 0, bool useLocalHeat = false)
        {
            if (configuration.MaximumSources < 1 || initialTick < 0) throw new ArgumentException("Valid thermal settings and host tick required.");
            this.useLocalHeat = useLocalHeat;
            settings = configuration; Tick = lastSolveTick = initialTick;
            nodes = new Dictionary<EnvironmentKey, ThermalNode>(); active = new List<ThermalNode>(configuration.MaximumActiveNodes);
            pendingNodes = new List<ThermalNode>(configuration.MaximumActiveNodes);
            outcomes = useLocalHeat ? Array.Empty<ThermalSnapshot>() : new ThermalSnapshot[configuration.MaximumActiveNodes];
            previousEnergy = useLocalHeat ? Array.Empty<double>() : new double[configuration.MaximumActiveNodes];
            if (!useLocalHeat) solver = new ThermalSolver(configuration.MaximumActiveNodes);
            sources = useLocalHeat ? Array.Empty<ThermalSourceSlot>() : new ThermalSourceSlot[configuration.MaximumSources];
            sourceOrder = new int[sources.Length];
            for (int i = 0; i < sources.Length; ++i) sources[i] = new ThermalSourceSlot();
        }
        public bool RegionActive(EnvironmentRegion region) => !disposed && regions.Contains(region);
        public void AttachRegion(EnvironmentRegion region)
        {
            RequireAlive(); if (regions.Contains(region)) return;
            int count = 0;
            if (regionNodes.TryGetValue(region, out var members)) foreach (var node in members) if (!node.Destroyed && node.Bound) ++count;
            if (active.Count + count > settings.MaximumActiveNodes) throw new InvalidOperationException("Active thermal node capacity exceeded; region remains suspended.");
            regions.Add(region);
            if (members != null) foreach (var node in members) if (!node.Destroyed && node.Bound) { node.Active = true; active.Add(node); }
            orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        public void DetachRegion(EnvironmentRegion region)
        {
            RequireAlive(); if (!regions.Contains(region)) return;
            Flush(); regions.Remove(region);
            for (int i = active.Count - 1; i >= 0; --i)
                if (active[i].Region.Equals(region)) { active[i].Active = false; active.RemoveAt(i); }
            orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        public ThermalFailure Register(EnvironmentKey key, EnvironmentRegion region, ThermalMixture material, double volume, double initialCelsius, double initialFraction = 0)
        {
            RequireAlive();
            if (material == null || !ThermalMaterial.Positive(volume) || !ThermalMaterial.Finite(initialCelsius) || initialCelsius < ThermalMaterial.AbsoluteZeroC ||
                !ThermalMaterial.Finite(initialFraction) || initialFraction < 0 || initialFraction > 1) return ThermalFailure.InvalidInput;
            if (nodes.TryGetValue(key, out var existing))
            {
                if (existing.Destroyed) return ThermalFailure.Destroyed;
                if (existing.Material.Signature != material.Signature || Math.Abs(existing.Volume - volume) > volume * 1e-8)
                    throw new InvalidOperationException("Cached thermal material/volume revision mismatch. Explicit Reset World/migration required.");
                if (!existing.Region.Equals(region)) MoveRegion(existing, region);
                SetBound(key, true);
                return ThermalFailure.None;
            }
            bool enabled = regions.Contains(region);
            if (nodes.Count >= settings.MaximumStoredNodes || (enabled && active.Count >= settings.MaximumActiveNodes)) return ThermalFailure.Capacity;
            double energy = useLocalHeat ? 0 : material.EnergyDensity(initialCelsius, initialFraction) * volume;
            if (!ThermalMaterial.Finite(energy) || !ThermalMaterial.Positive(volume * material.MinimumCapacity)) return ThermalFailure.InvalidInput;
            var node = new ThermalNode { Key = key, Region = region, Material = material, Volume = volume, Energy = energy, BaselineEnergy = energy, BaselineDensity = energy / volume, Temperature = initialCelsius,
                Active = enabled, Bound = true, Generation = generation, Pending = useLocalHeat ? Array.Empty<double>() : new double[sources.Length] };
            if (useLocalHeat)
            {
                node.StartingCelsius = initialCelsius;
                node.LiquidFraction = node.StartingLiquidFraction = material.LiquidFractionAt(initialCelsius, initialFraction);
            }
            nodes.Add(key, node);
            if (!regionNodes.TryGetValue(region, out var members)) regionNodes.Add(region, members = new List<ThermalNode>());
            members.Add(node); if (enabled) active.Add(node); orderDirty = true; ++MembershipVersion;
            return ThermalFailure.None;
        }
        private void MoveRegion(ThermalNode node, EnvironmentRegion region)
        {
            bool enabled = regions.Contains(region) && node.Bound;
            if (enabled && !node.Active && active.Count >= settings.MaximumActiveNodes) throw new InvalidOperationException("Dynamic thermal target region has no capacity.");
            regionNodes[node.Region].Remove(node);
            if (!regionNodes.TryGetValue(region, out var members)) regionNodes.Add(region, members = new List<ThermalNode>());
            members.Add(node); node.Region = region;
            if (enabled && !node.Active) active.Add(node); else if (!enabled && node.Active) active.Remove(node);
            node.Active = enabled; orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        public void DestroyBody(EnvironmentKey key)
        {
            RequireAlive(); if (!nodes.TryGetValue(key, out var node) || node.Destroyed) return;
            Flush(); node.Destroyed = true; node.Active = false; ++node.Generation; active.Remove(node); orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        public void SetBound(EnvironmentKey key, bool bound)
        {
            RequireAlive(); if (!nodes.TryGetValue(key, out var node) || node.Destroyed || node.Bound == bound) return;
            bool enabled = bound && regions.Contains(node.Region);
            if (enabled && active.Count >= settings.MaximumActiveNodes) throw new InvalidOperationException("Thermal binding capacity exceeded.");
            if (!bound) Flush();
            node.Bound = bound;
            if (enabled && !node.Active) active.Add(node); else if (!enabled && node.Active) active.Remove(node);
            node.Active = enabled; orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        public void RemoveTransient(EnvironmentKey key)
        {
            RequireAlive(); if (!nodes.TryGetValue(key, out var node)) return;
            Flush(); active.Remove(node); regionNodes[node.Region].Remove(node); nodes.Remove(key);
            var remove = new List<ThermalContactKey>();
            foreach (var pair in contacts) if (pair.Key.A.Equals(key) || pair.Key.B.Equals(key)) remove.Add(pair.Key);
            foreach (var contact in remove) contacts.Remove(contact);
            node.Active = false; node.Destroyed = true; ++node.Generation; orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        // Open-air reservoir approximation for displaced gas; no mass/energy is hidden in solids.
        public void ResizeAir(EnvironmentKey key, double cubicMetres, double incomingCelsius)
        {
            RequireAlive();
            if (key.Kind != EnvironmentKind.Air || !nodes.TryGetValue(key, out var node) || !double.IsFinite(cubicMetres) || cubicMetres < 0)
                throw new ArgumentException("Only registered air may change represented free volume.");
            if (Math.Abs(node.Volume - cubicMetres) < 1e-10) return;
            double incomingDensity = node.Material.EnergyDensity(incomingCelsius);
            Flush(); double previous = node.Energy;
            if (node.Volume > 0) node.Temperature = node.Material.Temperature(node.Energy / node.Volume, out _);
            if (cubicMetres < node.Volume) node.Energy *= cubicMetres / node.Volume;
            else node.Energy += (cubicMetres - node.Volume) * incomingDensity;
            node.Volume = cubicMetres; node.BaselineEnergy = node.BaselineDensity * cubicMetres;
            AirBoundaryJoules += node.Energy - previous; solver?.Invalidate(); SetBound(key, cubicMetres > 0);
        }
        public bool TryRead(EnvironmentKey key, out ThermalSnapshot snapshot)
        {
            snapshot = default; if (disposed || !nodes.TryGetValue(key, out var node)) return false;
            snapshot = node.Snapshot(useLocalHeat); return true;
        }
        public int CopyActiveKeys(List<EnvironmentKey> destination)
        { RequireAlive(); if (destination == null) throw new ArgumentNullException(nameof(destination)); Order(); destination.Clear(); foreach (var node in active) destination.Add(node.Key); return destination.Count; }
        public ThermalFailure TryOpenSource(SourceIdentity identity, out ThermalSourceLease lease)
        {
            lease = null; if (disposed) return ThermalFailure.StaleLease;
            if (dispatching) return ThermalFailure.Reentrant;
            if (!identity.IsValid) return ThermalFailure.InvalidInput;
            foreach (var source in sources) if ((source.Active || source.Closing) && source.Identity.Equals(identity)) return ThermalFailure.DuplicateCommand;
            for (int i = 0; i < sources.Length; ++i)
            {
                var source = sources[i]; if (source.Active || source.Closing) continue;
                source.Identity = identity; source.LastCommand = 0; source.Active = true; ++source.Generation;
                lease = new ThermalSourceLease(this, i, source.Generation, identity); return ThermalFailure.None;
            }
            return ThermalFailure.Capacity;
        }
        internal bool Owns(ThermalSourceLease lease) => !disposed && ReferenceEquals(lease?.Owner, this) &&
            sources[lease.Index].Generation == lease.Generation && sources[lease.Index].Active;
        public ThermalFailure Deposit(ThermalSourceLease lease, EnvironmentKey key, double joules, long command)
        {
            if (!Owns(lease)) return ThermalFailure.StaleLease;
            if (dispatching) return ThermalFailure.Reentrant;
            if (useLocalHeat) return ThermalFailure.InvalidInput;
            if (!ThermalMaterial.Finite(joules) || command <= 0) return ThermalFailure.InvalidInput;
            var source = sources[lease.Index]; if (command <= source.LastCommand) return ThermalFailure.DuplicateCommand;
            source.LastCommand = command; // A suspended target is consumed, never replayed as reload catch-up.
            if (!nodes.TryGetValue(key, out var node)) return ThermalFailure.UnknownTarget;
            if (node.Destroyed) return ThermalFailure.Destroyed;
            if (!node.Active) return ThermalFailure.Suspended;
            double next = node.Pending[lease.Index] + joules; if (!ThermalMaterial.Finite(next)) return ThermalFailure.InvalidInput;
            double prospective = node.Energy;
            for (int i = 0; i < sources.Length; ++i) prospective += i == lease.Index ? next : node.Pending[i];
            if (!ThermalMaterial.Finite(prospective)) return ThermalFailure.InvalidInput;
            node.Pending[lease.Index] = next;
            if (!node.HasPending) { node.HasPending = true; pendingNodes.Add(node); }
            pending = true; return ThermalFailure.None;
        }
        internal void Close(ThermalSourceLease lease)
        {
            if (!Owns(lease)) return;
            var source = sources[lease.Index]; source.Active = false; source.Closing = true;
            if (source.LastCommand == 0) { source.Closing = false; ++source.Generation; }
            // Close is gathered with other sources until end-of-host-tick Step/Flush, preserving simultaneity.
        }
        public void SetContact(EnvironmentKey a, EnvironmentKey b, double wattsPerKelvin)
        {
            RequireAlive(); if (!ThermalMaterial.Finite(wattsPerKelvin) || wattsPerKelvin < 0) throw new ArgumentOutOfRangeException(nameof(wattsPerKelvin));
            var key = new ThermalContactKey(a, b);
            if (wattsPerKelvin == 0) { if (contacts.Remove(key)) contactsDirty = true; return; }
            if (!nodes.TryGetValue(key.A, out var first) || !nodes.TryGetValue(key.B, out var second)) throw new ArgumentException("Contact requires registered matter.");
            if (contacts.TryGetValue(key, out var previous) && previous.Conductance == wattsPerKelvin) return;
            if (!contacts.ContainsKey(key) && contacts.Count >= settings.MaximumActiveNodes * 8)
                throw new InvalidOperationException("Thermal contact capacity reached; no recipients were silently skipped.");
            contacts[key] = new ThermalContact(key, first, second, wattsPerKelvin); contactsDirty = true;
        }
        // Reuse body identity, saved phase decoding and snapshot readers in the local model.
        public void SetApproximateTemperature(EnvironmentKey key, double celsius, double delta)
        {
            if (!useLocalHeat) throw new InvalidOperationException("A local temperature requires the local heat model.");
            if (!nodes.TryGetValue(key, out var node) || !node.Active) return;
            node.LocalDeltaCelsius = delta;
            if (Math.Abs(node.Temperature - celsius) < .00001) return;
            node.LiquidFraction = node.Material.LiquidFractionAt(celsius, celsius > node.Temperature ? 0 : 1);
            node.Temperature = celsius;
        }

        public void Step(long hostTick)
        {
            RequireAlive(); if (hostTick < Tick) throw new ArgumentException("Host tick cannot move backwards.");
            if (useLocalHeat) { Tick = hostTick; return; }
            while (Tick < hostTick)
            {
                ++Tick; bool closing = false; foreach (var source in sources) closing |= source.Closing;
                if (Tick - lastSolveTick >= settings.SolveEveryTicks) Solve(); else if (closing) Flush();
            }
        }
        private void Order()
        {
            if (orderDirty || contactsDirty) solver?.Invalidate();
            if (orderDirty) { active.Sort((a, b) => a.Key.CompareTo(b.Key)); orderDirty = false; }
            if (contactsDirty)
            {
                orderedContacts.Clear(); foreach (var pair in contacts) orderedContacts.Add(pair.Value);
                orderedContacts.Sort((a, b) => a.Key.CompareTo(b.Key)); contactsDirty = false;
            }
        }
        private void Solve()
        {
            Order(); double seconds = (Tick - lastSolveTick) * settings.StepSeconds;
            int steps; using (StabilityMarker.Auto()) steps = solver.RequiredSubsteps(active, orderedContacts, seconds, settings.MaximumSubsteps);
            using (InputMarker.Auto()) { Capture(); ApplyPending(); }
            using (TransferMarker.Auto()) solver.Advance(active, seconds, steps);
            lastSolveTick = Tick; using (PublishMarker.Auto()) Publish(); ReleaseClosing();
        }
        public void Flush()
        {
            RequireAlive(); if (dispatching) return;
            if (pending) { Order(); Capture(); ApplyPending(); Publish(); } ReleaseClosing();
        }
        private void Capture() { for (int i = 0; i < active.Count; ++i) previousEnergy[i] = active[i].Energy; }
        private void ApplyPending()
        {
            for (int i = 0; i < sources.Length; ++i) sourceOrder[i] = i;
            // Sources are few; insertion sort avoids comparer allocations and fixes reduction order.
            for (int i = 1; i < sourceOrder.Length; ++i)
            { int value = sourceOrder[i], j = i - 1; while (j >= 0 && sources[sourceOrder[j]].Identity.CompareTo(sources[value].Identity) > 0) { sourceOrder[j + 1] = sourceOrder[j]; --j; } sourceOrder[j + 1] = value; }
            pendingNodes.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var node in pendingNodes)
            {
                double amount = 0; foreach (int source in sourceOrder) { amount += node.Pending[source]; node.Pending[source] = 0; }
                node.HasPending = false;
                if (amount == 0) continue;
                double minimum = node.Material.EnergyDensity(ThermalMaterial.AbsoluteZeroC) * node.Volume;
                double actual = Math.Max(minimum, node.Energy + amount) - node.Energy;
                node.Energy += actual; AcceptedExternalJoules += actual; UnabsorbedJoules += amount - actual;
            }
            pendingNodes.Clear(); pending = false;
        }
        private void Publish()
        {
            int count = 0;
            for (int i = 0; i < active.Count; ++i) if (active[i].Energy != previousEnergy[i]) outcomes[count++] = active[i].Snapshot();
            long epoch = generation; dispatching = true;
            try
            {
                for (int i = 0; i < count && !disposed && generation == epoch; ++i)
                { var snapshot = outcomes[i]; if (nodes.TryGetValue(snapshot.Key, out var live) && live.Active && !live.Destroyed && live.Generation == snapshot.Generation) Changed?.Invoke(snapshot); }
            }
            finally { dispatching = false; }
        }
        private void ReleaseClosing() { foreach (var source in sources) if (source.Closing) { source.Closing = false; ++source.Generation; } }
        public void ResetWorld()
        {
            RequireAlive();
            int restored = 0; foreach (var pair in nodes) if (pair.Value.Bound && regions.Contains(pair.Value.Region)) ++restored;
            if (restored > settings.MaximumActiveNodes) throw new InvalidOperationException("Reset would exceed active thermal capacity; existing state retained.");
            ++generation; pending = false; AcceptedExternalJoules = UnabsorbedJoules = AirBoundaryJoules = 0; lastSolveTick = Tick;
            foreach (var source in sources) { source.Active = source.Closing = false; ++source.Generation; }
            foreach (var pair in nodes)
            {
                var node = pair.Value;
                node.Energy = node.BaselineEnergy;
                Array.Clear(node.Pending, 0, node.Pending.Length);
                node.HasPending = node.Destroyed = false;
                node.Generation = generation;
                if (!useLocalHeat) continue;
                node.Temperature = node.StartingCelsius;
                node.LiquidFraction = node.StartingLiquidFraction;
                node.LocalDeltaCelsius = 0;
            }
            pendingNodes.Clear();
            active.Clear(); foreach (var pair in nodes) { var node = pair.Value; node.Active = node.Bound && regions.Contains(node.Region); if (node.Active) active.Add(node); }
            orderDirty = contactsDirty = true; ++MembershipVersion;
        }
        private void RequireAlive() { if (disposed) throw new ObjectDisposedException(nameof(ThermalWorld)); }
        public void Dispose()
        {
            if (disposed) return; disposed = true; ++generation; Changed = null;
            foreach (var source in sources) { source.Active = source.Closing = false; ++source.Generation; }
            active.Clear(); pendingNodes.Clear(); nodes.Clear(); contacts.Clear(); orderedContacts.Clear(); regionNodes.Clear(); regions.Clear();
        }
    }
}
