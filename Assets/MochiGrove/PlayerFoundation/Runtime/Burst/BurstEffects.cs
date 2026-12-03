using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    /// <summary>Magic's committed sight mask and moving light. World and Information reserve external capacity.</summary>
    public sealed class BurstEffects : IBodySightMask, IBurstPreparation
    {
        private readonly string lineage;
        private readonly Func<string, BurstOutcomeProfile> profiles;
        private readonly IBurstPreparation world;
        private readonly Func<BurstFlareState, (AbilityFailure Failure, IBurstReservation Lease)> prepareTrace;
        private readonly Dictionary<SubjectRef, BurstCloakState> cloaks = new();
        private readonly SortedDictionary<string, BurstFlareState> flares = new(StringComparer.Ordinal);
        private readonly List<SubjectRef> expiredCloaks = new();
        private readonly List<string> expiredFlares = new();

        // The adapter validates corridor readiness and roof collision before reserving a trace slot.
        public BurstEffects(string lineage, Func<string, BurstOutcomeProfile> profiles, IBurstPreparation world,
            Func<BurstFlareState, (AbilityFailure Failure, IBurstReservation Lease)> prepareTrace)
        {
            if (string.IsNullOrWhiteSpace(lineage)) throw new ArgumentException(nameof(lineage));
            this.lineage = lineage;
            this.profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.prepareTrace = prepareTrace ?? throw new ArgumentNullException(nameof(prepareTrace));
        }

        public event Action<SubjectRef, long> Changed;

        public bool ConcealsBody(in SubjectRef subject, long tick) =>
            cloaks.TryGetValue(subject, out var state) && state.ActiveAt(tick);

        public AbilityFailure TryPrepare(in BurstPlan plan, out IBurstReservation reservation)
        {
            reservation = null;
            if (!BurstId.Valid(plan.Execution) || plan.Tick < 0 || plan.EndTick <= plan.Tick ||
                !BurstId.Valid(plan.ProfileId) || string.IsNullOrWhiteSpace(plan.RegionId) ||
                !BurstCasting.Finite(plan.Origin))
                return AbilityFailure.InvalidRequest;
            var profile = profiles(plan.ProfileId);
            if (!profile || profile.Id != plan.ProfileId) return AbilityFailure.InvalidRequest;
            switch (profile)
            {
                case BurstCloakProfile:
                    var subject = plan.Execution.Driver;
                    long start = plan.Tick;
                    long end = plan.EndTick;
                    reservation = new BurstEffectLease(() => Conceal(subject, start, end));
                    return AbilityFailure.None;

                case BurstFlareProfile flare:
                    string traceId = TraceId(plan.Execution);
                    if (flares.ContainsKey(traceId)) return AbilityFailure.StaleHandle;
                    var state = new BurstFlareState(plan, traceId, flare.TraceKindId, flare.Height, flare.Speed,
                        flare.Range, flare.Intensity);
                    var prepared = prepareTrace(state);
                    var traceLease = prepared.Lease;
                    if (prepared.Failure != AbilityFailure.None || traceLease == null)
                    {
                        traceLease?.Dispose();
                        return prepared.Failure == AbilityFailure.None ? AbilityFailure.InvalidRequest : prepared.Failure;
                    }
                    reservation = new BurstEffectLease(() =>
                    {
                        traceLease.Activate();
                        flares.Add(traceId, state);
                    }, traceLease.Dispose, () => BurstEffectLease.CheckReadiness(traceLease));
                    return AbilityFailure.None;

                default:
                    return world.TryPrepare(plan, out reservation);
            }
        }

        public void Advance(long tick)
        {
            expiredCloaks.Clear();
            foreach (var pair in cloaks)
                if (pair.Value.EndTick <= tick) expiredCloaks.Add(pair.Key);
            expiredCloaks.Sort(CompareSubjects);
            foreach (var subject in expiredCloaks) BreakCloak(subject, tick);

            expiredFlares.Clear();
            foreach (var pair in flares)
                if (pair.Value.Plan.EndTick <= tick) expiredFlares.Add(pair.Key);
            foreach (var id in expiredFlares) flares.Remove(id);
        }

        public void BreakCloak(in SubjectRef subject, long tick)
        {
            if (cloaks.Remove(subject)) Changed?.Invoke(subject, tick);
        }

        public void CollectFlares(long tick, List<BurstFlareState> destination)
        {
            foreach (var pair in flares)
                if (pair.Value.ActiveAt(tick)) destination.Add(pair.Value);
        }

        public BurstEffectSnapshot Capture()
        {
            var ordered = new List<BurstCloakState>(cloaks.Values);
            ordered.Sort((left, right) => CompareSubjects(left.Subject, right.Subject));
            var lights = new BurstFlareState[flares.Count];
            flares.Values.CopyTo(lights, 0);
            return new BurstEffectSnapshot(ordered.ToArray(), lights);
        }

        public bool TryRestore(long tick, in BurstEffectSnapshot snapshot)
        {
            if (tick < 0 || snapshot.Version != BurstEffectSnapshot.CurrentVersion ||
                cloaks.Count != 0 || flares.Count != 0 || snapshot.Cloaks == null ||
                snapshot.Flares == null) return false;
            var subjects = new HashSet<SubjectRef>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cloak in snapshot.Cloaks)
                if (!BurstId.Valid(new ActionExecutionId(cloak.Subject, 1)) || cloak.StartTick < 0 ||
                    cloak.StartTick > tick || cloak.EndTick <= cloak.StartTick || !subjects.Add(cloak.Subject))
                    return false;
            foreach (var light in snapshot.Flares)
            {
                var plan = light.Plan;
                if (!BurstId.Valid(plan.Execution) || !BurstCasting.Finite(plan.Origin) || plan.Tick < 0 ||
                    plan.Tick > tick || plan.EndTick <= plan.Tick || light.TraceId != TraceId(plan.Execution) ||
                    light.ElapsedBeforeRestore < 0 || light.ElapsedBeforeRestore > 1200 ||
                    !ids.Add(light.TraceId) || string.IsNullOrWhiteSpace(plan.RegionId) ||
                    !BurstId.Valid(plan.ElementId) || !BurstId.Valid(plan.MethodId) || !BurstId.Valid(plan.ProfileId) ||
                    plan.RadiusMeters != 0 || !(plan.CostMana is >= 8 and <= 40) ||
                    string.IsNullOrWhiteSpace(light.TraceKindId) || !(light.Height is >= 10 and <= 120) ||
                    !(light.Speed is >= 5 and <= 80) || !(light.Range is >= 50 and <= 1000) ||
                    !(light.Intensity is > 0 and <= 1)) return false;
            }
            foreach (var cloak in snapshot.Cloaks)
                if (cloak.ActiveAt(tick)) cloaks.Add(cloak.Subject, cloak);
            foreach (var light in snapshot.Flares)
                if (light.ActiveAt(tick)) flares.Add(light.TraceId, light);
            return true;
        }

        private void Conceal(SubjectRef subject, long tick, long end)
        {
            if (cloaks.TryGetValue(subject, out var prior) && prior.ActiveAt(tick))
            {
                cloaks[subject] = new BurstCloakState(subject, prior.StartTick, Math.Max(prior.EndTick, end));
                return;
            }
            cloaks[subject] = new BurstCloakState(subject, tick, end);
            Changed?.Invoke(subject, tick);
        }

        private string TraceId(in ActionExecutionId execution)
        {
            string key = FormattableString.Invariant(
                $"{lineage.Length}:{lineage}:{execution.Driver.InstanceId.Length}:{execution.Driver.InstanceId}:{execution.Driver.Generation}:{execution.Number}:light");
            using var hash = SHA256.Create();
            return "flare/" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-", "");
        }

        private static int CompareSubjects(SubjectRef left, SubjectRef right)
        {
            int order = StringComparer.Ordinal.Compare(left.InstanceId, right.InstanceId);
            return order != 0 ? order : left.Generation.CompareTo(right.Generation);
        }
    }
}
