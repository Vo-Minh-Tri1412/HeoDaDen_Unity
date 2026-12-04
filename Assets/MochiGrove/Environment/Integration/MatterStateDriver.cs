using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Drives physical state transitions for a bound ReactiveMatter from ThermalWorld readings and moisture.</summary>
    [DisallowMultipleComponent]
    public sealed class MatterStateDriver : MonoBehaviour
    {
        private EnvironmentWorldHost host;
        private ReactiveMatter matter;
        private EnvironmentBody body;
        private MatterStatePresenter presenter;
        private EnvironmentKey bodyKey;
        private IThermalInfluence emittedHeat;
        private Vector3 emittedPosition;
        private long emissionSeq;
        private Action<ReactiveMatter, MatterState> stateChanged;

        public MatterState State => matter ? matter.CurrentState : MatterState.Normal;

        internal void Bind(EnvironmentWorldHost environment, ReactiveMatter target, ReactiveVfxPool pool,
            Action<ReactiveMatter, MatterState> onStateChanged)
        {
            Unbind();
            host = environment;
            matter = target;
            body = target.RuntimeBody;
            stateChanged = onStateChanged;
            if (!matter || !matter.Profile || !body || !host.Bodies.TryKey(body, out bodyKey))
                throw new InvalidOperationException("MatterStateDriver requires bound ReactiveMatter, profile, and EnvironmentBody.");
            matter.Profile.Validate();
            presenter = new MatterStatePresenter(matter, pool, host.UsesFirePresentation);
            presenter.Apply(matter.CurrentState);
            host.AfterThermalSolve += Step;
        }

        internal void Unbind()
        {
            if (host != null) host.AfterThermalSolve -= Step;
            StopHeat();
            presenter?.Cleanup();
            presenter = null;
            host = null;
            stateChanged = null;
        }

        internal void ApplyWet(float amount, Vector3 contact)
        {
            if (!matter || !matter.Profile || !matter.Profile.AbsorbsWater) return;
            matter.Wetness = Mathf.Clamp01(matter.Wetness + amount);
            matter.IdleSeconds = 0f;
            if (matter.CurrentState == MatterState.Burning && matter.Wetness >= 0.45f)
            {
                host.RecordFireReaction(contact, emittedHeat is ThermalInfluence source ? source.Profile.FireIntensity : .7f);
                matter.RemainingBurnSeconds = 0f;
                StopHeat();
                Transition(MatterState.Wet);
            }
            else if (matter.CurrentState == MatterState.Normal && matter.Wetness > 0.1f)
            {
                Transition(MatterState.Wet);
            }
        }

        private void Step(double seconds)
        {
            if (!matter || !matter.Profile || !body || !body.isActiveAndEnabled) return;
            if (!host.TryReadBody(body, out var snapshot) || !snapshot.Active) return;

            matter.LastCelsius = snapshot.TemperatureCelsius;
            if (matter.Wetness > 0f)
            {
                float dryRate = 1f / Mathf.Max(0.5f, matter.Profile.WetDrySeconds);
                if (snapshot.TemperatureCelsius > 30) dryRate *= 2.5f;
                matter.Wetness = Mathf.Max(0f, matter.Wetness - (float)(dryRate * seconds));
            }

            float burnRem = matter.RemainingBurnSeconds;
            bool canIgnite = matter.Profile.CanBurn && matter.CurrentState is MatterState.Normal or MatterState.Wet;
            MatterState next = EvaluateTransition(matter.Profile, matter.CurrentState, snapshot.TemperatureCelsius,
                matter.Wetness, ref burnRem, seconds, out bool _, out bool _,
                canIgnite ? host.IgnitionTemperature(bodyKey, snapshot) : null);
            matter.RemainingBurnSeconds = burnRem;

            if (next != matter.CurrentState) Transition(next);

            var fireProfile = matter.Profile.HeatWhileBurning;
            if (!fireProfile && host.UsesLocalHeat) fireProfile = host.DefaultFireHeat;
            if (matter.CurrentState == MatterState.Burning && fireProfile)
            {
                EmitHeat(fireProfile, Math.Min(Math.Max(seconds, 0.05), Math.Max(0.05, burnRem)));
                EnvironmentWorldHost.SetFireFuel(emittedHeat, burnRem / matter.Profile.BurnSeconds);
            }
            else if (matter.CurrentState != MatterState.Burning)
                StopHeat();
        }

        public static MatterState EvaluateTransition(ReactiveMaterialProfile profile, MatterState current,
            double celsius, float wetness, ref float remainingBurnSeconds, double stepSeconds,
            out bool ignitedNow, out bool spentNow, double? ignitionCelsius = null)
        {
            ignitedNow = false;
            spentNow = false;
            if (profile == null) return current;
            if (current == MatterState.Charred || current == MatterState.Melted) return current;

            if (current == MatterState.Burning)
            {
                if (celsius <= 0 || wetness >= 0.45f)
                {
                    remainingBurnSeconds = 0f;
                    return wetness > 0.1f ? MatterState.Wet : MatterState.Normal;
                }
                remainingBurnSeconds = Mathf.Max(0f, remainingBurnSeconds - (float)stepSeconds);
                if (remainingBurnSeconds <= 0.0001f)
                {
                    spentNow = true;
                    return MatterState.Charred;
                }
                return MatterState.Burning;
            }

            if (current == MatterState.Frozen)
            {
                if (celsius >= profile.ThawAboveCelsius)
                    return wetness > 0.1f ? MatterState.Wet : MatterState.Normal;
                return MatterState.Frozen;
            }

            if (profile.CanFreeze && celsius <= profile.FreezeBelowCelsius)
                return MatterState.Frozen;

            if (profile.CanMelt && celsius >= profile.MeltAboveCelsius)
                return MatterState.Melted;

            if (profile.CanBurn && (ignitionCelsius ?? celsius) >= profile.IgnitionCelsius && wetness < 0.35f)
            {
                ignitedNow = true;
                remainingBurnSeconds = profile.BurnSeconds;
                return MatterState.Burning;
            }

            if (wetness > 0.1f && profile.AbsorbsWater) return MatterState.Wet;
            return MatterState.Normal;
        }

        private void Transition(MatterState next)
        {
            if (next == MatterState.Melted)
                host.RecordFireReaction(body.CaptureVolume().Bounds.center, .65f, snowMelt: true);
            matter.CurrentState = next;
            matter.IdleSeconds = 0f;
            presenter?.Apply(next);
            stateChanged?.Invoke(matter, next);
        }

        private void EmitHeat(ThermalSourceProfile fireProfile, double interval)
        {
            Vector3 position = matter.ContactPoint ?? (matter.EffectAnchor ? matter.EffectAnchor.position : transform.position + Vector3.up * 0.5f);
            if (emittedHeat != null && (!emittedHeat.IsActive || (position - emittedPosition).sqrMagnitude > 0.01f))
                StopHeat();
            if (emittedHeat == null)
            {
                var snap = fireProfile.Snapshot();
                if (host.UsesLocalHeat)
                {
                    var size = body.CaptureVolume().Bounds.size;
                    snap = snap.ForFireSize(Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
                }
                emittedPosition = position;
                var footprint = new Bounds(position, Vector3.one * (snap.Radius * 2f));
                if (host.Influences.TryOpen(new SourceIdentity(bodyKey.BodyId, ++emissionSeq), snap, footprint, out emittedHeat)
                    != ThermalFailure.None) return;
            }
            if (emittedHeat.Apply(new SweptInfluenceInterval(emittedPosition, emittedPosition, interval)) != ThermalFailure.None)
                StopHeat();
        }

        private void StopHeat()
        {
            emittedHeat?.Dispose();
            emittedHeat = null;
        }

        private void OnDisable() => Unbind();
    }
}
