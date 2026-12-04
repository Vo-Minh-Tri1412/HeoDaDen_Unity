using UnityEngine;

namespace MochiGrove.Vfx.Runtime
{
    [DisallowMultipleComponent]
    public sealed class VxaPhenomenon : MonoBehaviour
    {
        [SerializeField] private Transform sizeRoot;
        [SerializeField] private Transform liveRoot;
        [SerializeField] private Transform details;
        [SerializeField] private Transform leaningFire;
        [SerializeField] private Light pointLight;
        [SerializeField] private ParticleSystem releaseDebris;
        [SerializeField] private ParticleSystem[] farParticles;
        [SerializeField] private bool needsFuel;
        [SerializeField, Min(.1f)] private float dissolveSeconds = 1f;
        [SerializeField, Min(0f)] private float traceSeconds = 2f;
        private VxaLayer[] layers;
        private ParticleSystem[] particles;
        private bool[] extra;
        private float[] rates;
        private float[] distances;
        private ParticleSystem.MinMaxCurve[] driftX;
        private ParticleSystem.MinMaxCurve[] driftZ;
        private bool[] emitting;
        private bool[] playing;
        private float[] delays;
        private int[] caps;
        private float initialLight;
        private float initialLightRange;
        private Quaternion originalLean;
        private VxaParameters parameters;
        private bool far;
        private bool manual;
        private bool externallyDriven;
        private bool allowLight = true;
        private bool hasOpaqueTexture = true;
        private bool active;
        private float age;
        private float releaseAge;


        public bool IsRunning => active;
        public float Elapsed => age;
        public bool IsFar => far;
        public bool PointLightActive => pointLight && pointLight.enabled;
        public float Intensity => parameters.Intensity;

        public void Author(Transform size, Transform live, Transform nearDetails, Transform tilt, Light spill,
            bool fuelDriven, float dissolve, float traces)
        {
            sizeRoot = size;
            liveRoot = live;
            details = nearDetails;
            leaningFire = tilt;
            pointLight = spill;
            needsFuel = fuelDriven;
            dissolveSeconds = dissolve;
            traceSeconds = traces;
        }

        public void AuthorReleaseDebris(ParticleSystem debris) => releaseDebris = debris;

        public void Begin(VxaParameters initial, bool farLod = false, bool manuallyStepped = false, bool externalClock = false)
        {
            Cache();
            Clear();
            age = 0f;
            active = true;
            manual = manuallyStepped;
            externallyDriven = externalClock;
            releaseAge = -1f;
            far = farLod;
            parameters = default;
            SetParameters(initial);
            Draw();
        }

        public void SetParameters(VxaParameters next)
        {
            if (parameters.Intensity == next.Intensity && parameters.Fuel == next.Fuel &&
                parameters.Surface == next.Surface && parameters.Flow == next.Flow &&
                parameters.WarmthRadius == next.WarmthRadius) return;
            parameters = next;
            Cache();
            if (leaningFire)
            {
                Vector3 lateral = Vector3.ProjectOnPlane(next.Flow, Vector3.up);
                Vector3 direction = (Vector3.up + Vector3.ClampMagnitude(lateral * .26f, 1.55f)).normalized;
                leaningFire.localRotation = Quaternion.FromToRotation(Vector3.up, direction) * originalLean;
            }
            ApplyParticleBudget();
        }

        public void SetFar(bool value)
        {
            if (far == value) return;
            far = value;
            if (active)
            {
                ApplyParticleBudget();
                Draw();
            }
        }

        public void SetRenderOptions(bool pointLightAllowed, bool opaqueTextureAvailable)
        {
            allowLight = pointLightAllowed;
            hasOpaqueTexture = opaqueTextureAvailable;
            if (pointLight && !allowLight) pointLight.enabled = false;
        }

        public void Release()
        {
            if (!active || releaseAge >= 0f)
                return;
            releaseAge = age;
            ApplyParticleBudget();
            if (!releaseDebris)
                return;
            if (manual)
                releaseDebris.Simulate(0f, false, true, false);
            else
                releaseDebris.Play(false);
            releaseDebris.Emit(Mathf.RoundToInt(Mathf.Clamp(parameters.Intensity, .30f, 2.8f) * (far ? 9f : 24f)));
        }

        public void Clear()
        {
            Cache();
            active = false;
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                playing[i] = false;
            }
            if (releaseDebris)
                releaseDebris.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var layer in layers)
                layer.Hide();
            if (pointLight)
                pointLight.enabled = false;
        }

        public void Advance(float delta, Camera view = null)
        {
            if (!active)
                return;
            age += Mathf.Max(0f, delta);
            if (releaseAge >= 0f && age - releaseAge >= dissolveSeconds + traceSeconds)
            {
                Clear();
                return;
            }

            for (int i = 0; i < particles.Length; i++)
            {
                if (!playing[i] && releaseAge < 0f && age >= delays[i] && (!far || !extra[i]))
                    StartParticle(i);
                if (manual && playing[i] && delta > 0f)
                    particles[i].Simulate(delta, false, false, false);
            }
            if (manual && releaseDebris && releaseAge >= 0f && delta > 0f)
                releaseDebris.Simulate(delta, false, false, false);
            Draw(view);
        }

        private void Awake() => Clear();
        private void OnDisable() => Clear();

        private void LateUpdate()
        {
            if (!manual && !externallyDriven && active)
                Advance(Time.deltaTime, Camera.main);
        }

        private void Cache()
        {
            if (particles != null)
                return;
            layers = GetComponentsInChildren<VxaLayer>(true);
            particles = System.Array.FindAll(liveRoot.GetComponentsInChildren<ParticleSystem>(true), system =>
            {
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                return renderer && renderer.enabled && renderer.sharedMaterial;
            });
            extra = new bool[particles.Length];
            rates = new float[particles.Length];
            distances = new float[particles.Length];
            driftX = new ParticleSystem.MinMaxCurve[particles.Length];
            driftZ = new ParticleSystem.MinMaxCurve[particles.Length];
            emitting = new bool[particles.Length];
            playing = new bool[particles.Length];
            delays = new float[particles.Length];
            caps = new int[particles.Length];
            for (int i = 0; i < particles.Length; i++)
            {
                var system = particles[i];
                var emission = system.emission;
                var main = system.main;
                main.useUnscaledTime = true;
                var velocity = system.velocityOverLifetime;
                extra[i] = farParticles is { Length: > 0 }
                    ? System.Array.IndexOf(farParticles, system) < 0
                    : system.transform.IsChildOf(details);
                rates[i] = emission.rateOverTimeMultiplier;
                distances[i] = emission.rateOverDistanceMultiplier;
                emitting[i] = emission.enabled;
                driftX[i] = velocity.x;
                driftZ[i] = velocity.z;
                delays[i] = main.startDelay.constant;
                main.startDelay = 0f;
                caps[i] = main.maxParticles;
            }
            if (leaningFire)
                originalLean = leaningFire.localRotation;
            if (pointLight)
            {
                initialLight = pointLight.intensity;
                initialLightRange = pointLight.range;
                pointLight.shadows = LightShadows.None;
            }
            if (releaseDebris)
            {
                var main = releaseDebris.main;
                main.useUnscaledTime = true;
            }
        }

        private void ApplyParticleBudget()
        {
            float power = Mathf.Clamp(parameters.Intensity, .30f, 2.8f);
            float fuel = needsFuel ? Mathf.Clamp01(parameters.Fuel) : 1f;
            for (int i = 0; i < particles.Length; i++)
            {
                var system = particles[i];
                var emission = system.emission;
                var main = system.main;
                float rate = power * Mathf.Lerp(.34f, 1f, fuel) * (far ? .32f : 1f);
                emission.rateOverTimeMultiplier = rates[i] * rate;
                emission.rateOverDistanceMultiplier = distances[i] * rate;
                bool allowed = !far || !extra[i];
                emission.enabled = allowed && emitting[i] && releaseAge < 0f;
                main.maxParticles = far ? Mathf.Max(4, caps[i] / 3) : caps[i];
                if (!allowed && playing[i])
                {
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    playing[i] = false;
                }

                if (needsFuel && !system.transform.IsChildOf(leaningFire))
                {
                    var velocity = system.velocityOverLifetime;
                    if (velocity.enabled)
                    {
                        velocity.x = WithDrift(driftX[i], parameters.Flow.x * .40f);
                        velocity.z = WithDrift(driftZ[i], parameters.Flow.z * .40f);
                    }
                }
            }
        }

        private static ParticleSystem.MinMaxCurve WithDrift(ParticleSystem.MinMaxCurve curve, float offset)
        {
            if (curve.mode == ParticleSystemCurveMode.Constant)
                curve.constant += offset;
            else if (curve.mode == ParticleSystemCurveMode.TwoConstants)
            {
                curve.constantMin += offset;
                curve.constantMax += offset;
            }
            return curve;
        }

        private void StartParticle(int index)
        {
            playing[index] = true;
            var system = particles[index];
            if (manual)
                system.Simulate(0f, false, true, false);
            else
                system.Play(false);
        }

        private void Draw(Camera view = null)
        {
            float after = releaseAge < 0f ? 0f : age - releaseAge;
            float body = 1f - Mathf.SmoothStep(0f, 1f, after / dissolveSeconds);
            float trace = 1f - Mathf.SmoothStep(0f, 1f, (after - dissolveSeconds) / Mathf.Max(.01f, traceSeconds));
            float scale = Mathf.Sqrt(Mathf.Clamp(parameters.Intensity, .30f, 2.8f));
            float growth = needsFuel ? Mathf.Lerp(.5f, 1f, Mathf.Clamp01(age / .45f)) : 1f;
            float size = scale * growth;
            if (sizeRoot.localScale.x != size) sizeRoot.localScale = Vector3.one * size;
            foreach (var layer in layers)
                layer.Draw(age, body, trace, parameters, far, view, hasOpaqueTexture);
            if (!pointLight)
                return;

            pointLight.enabled = allowLight && !far && body > .005f && age > 0f;
            pointLight.intensity = initialLight * body * Mathf.Clamp(parameters.Intensity, .38f, 2f)
                * (needsFuel ? .84f + .12f * Mathf.Sin(age * 14f) + .08f * Mathf.Sin(age * 23f) : 1f);
            if (needsFuel)
                pointLight.range = initialLightRange * scale;
        }
    }
}



