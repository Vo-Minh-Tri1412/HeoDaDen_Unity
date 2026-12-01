using System;
using System.Collections.Generic;

namespace MochiGrove.Environment.Runtime
{
    // Dense, world-owned solve workspace. Node identity, state and lifecycle stay unchanged.
    internal sealed class ThermalSolver
    {
        private readonly double[] temperatures, delta, energy, volume, capacity, conductance;
        private readonly ThermalMixture[] materials;
        private readonly List<SolverContact> contacts = new List<SolverContact>();
        private bool valid;
        private double maximumRate;
        internal ThermalSolver(int maximumNodes)
        {
            temperatures = new double[maximumNodes]; delta = new double[maximumNodes]; energy = new double[maximumNodes];
            volume = new double[maximumNodes]; capacity = new double[maximumNodes]; conductance = new double[maximumNodes]; materials = new ThermalMixture[maximumNodes];
        }
        internal void Invalidate() => valid = false;
        private void Prepare(List<ThermalNode> nodes, List<ThermalContact> edges)
        {
            int count = nodes.Count; contacts.Clear(); Array.Clear(conductance, 0, count);
            for (int i = 0; i < count; ++i)
            {
                var node = nodes[i]; node.SolverIndex = i; volume[i] = node.Volume; materials[i] = node.Material;
                capacity[i] = node.Volume * node.Material.MinimumCapacity;
            }
            foreach (var edge in edges)
            {
                if (!edge.Active) continue;
                int a = edge.A.SolverIndex, b = edge.B.SolverIndex;
                contacts.Add(new SolverContact(a, b, edge.Conductance)); conductance[a] += edge.Conductance; conductance[b] += edge.Conductance;
            }
            maximumRate = 0;
            for (int i = 0; i < count; ++i) maximumRate = Math.Max(maximumRate, conductance[i] / capacity[i]);
            valid = true;
        }
        internal int RequiredSubsteps(List<ThermalNode> nodes, List<ThermalContact> edges, double seconds, int maximum)
        {
            if (!valid) Prepare(nodes, edges);
            double ratio = seconds * maximumRate;
            if (!ThermalMaterial.Finite(ratio) || ratio > maximum * 0.25)
                throw new InvalidOperationException("Thermal conductance exceeds the configured stable substep budget. State retained.");
            return Math.Max(1, (int)Math.Ceiling(ratio / 0.25));
        }
        internal void Advance(List<ThermalNode> nodes, double seconds, int steps)
        {
            int count = nodes.Count; double dt = seconds / steps;
            for (int i = 0; i < count; ++i) energy[i] = nodes[i].Energy;
            for (int substep = 0; substep < steps; ++substep)
            {
                Array.Clear(delta, 0, count);
                for (int i = 0; i < count; ++i)
                    temperatures[i] = materials[i].HasTransition ? materials[i].Temperature(energy[i] / volume[i], out _) : energy[i] / capacity[i];
                for (int i = 0; i < contacts.Count; ++i)
                {
                    var contact = contacts[i]; double transfer = contact.Conductance * (temperatures[contact.A] - temperatures[contact.B]) * dt;
                    delta[contact.A] -= transfer; delta[contact.B] += transfer;
                }
                for (int i = 0; i < count; ++i) energy[i] += delta[i];
            }
            for (int i = 0; i < count; ++i) nodes[i].Energy = energy[i];
        }
    }
}
