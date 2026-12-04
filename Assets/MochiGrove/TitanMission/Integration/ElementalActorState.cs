using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class ElementalActorState : MonoBehaviour, IElementalReactive
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private EnvironmentWorldHost thermalWorld;
        private GameObject flamePrefab;
        private long localHeatSample = -1;
        private float localHeatDelta;

        [SerializeField] private ReactiveMaterialProfile materialProfile;
        [SerializeField, Min(.05f)] private float impulseScale = 1f;
        [SerializeField, Min(0f)] private float flameHeight = .5f;
        [SerializeField, Min(.1f)] private float flameScale = .65f;
        [SerializeField, Min(0f)] private float burnDamagePerSecond = 6f;

        [Header("Body temperature (placeholders unless a material profile is set)")]
        [SerializeField] private float ambientCelsius = 15f;
        [Tooltip("Fraction of the body-temperature gap closed per second (heat exchange with surroundings).")]
        [SerializeField, Range(.005f, 1f)] private float equalisePerSecond = .08f;
        [Tooltip("Ignition for creatures without a material profile (fur/clothing catching fire).")]
        [SerializeField] private float defaultIgnitionCelsius = 38f;
        [SerializeField] private float chillBelowCelsius = 5f;
        [SerializeField] private float defaultFreezeBelowCelsius = -1f;

        private float temperature = float.NaN;
        private float burnSeconds;
        private float wetSeconds;
        private float startledSeconds;
        private float burnTickTimer;
        private Vector3 pendingPush;
        private Vector3 lastStimulusPoint;
        private bool hasStimulus;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private GameObject activeFlame;
        private IDamageReceiver damageReceiver;
        private int lastVisualState = -1;
        private long burnTickCount;

        /// <summary>Body temperature in degrees C. Every thermal effect moves this one value; states are read from it.</summary>
        public float Temperature { get { EnsureTemperature(); return temperature; } }
        public float BurnSeconds => burnSeconds;
        public float WetSeconds => wetSeconds;
        public float StartledSeconds => startledSeconds;
        public bool IsBurning => burnSeconds > 0f;
        public bool IsChilled => Temperature <= chillBelowCelsius;
        public bool IsFrozen => IsWet && CanFreeze && Temperature <= FreezeBelow;
        public bool IsWet => wetSeconds > 0f;
        public bool IsAlerted => startledSeconds > 0f || burnSeconds > 0f || pendingPush.sqrMagnitude > .01f;
        public Vector3 LastStimulusPoint => hasStimulus ? lastStimulusPoint : transform.position;
        public float SpeedMultiplier => IsFrozen ? .2f : IsChilled ? .45f : IsBurning ? 1.25f : 1f;
        private bool CanBurn => !materialProfile || materialProfile.CanBurn;
        private bool CanFreeze => !materialProfile || materialProfile.CanFreeze;
        private float Ignition => materialProfile ? (float)materialProfile.IgnitionCelsius : defaultIgnitionCelsius;
        private float FreezeBelow => materialProfile ? (float)materialProfile.FreezeBelowCelsius : defaultFreezeBelowCelsius;
        private float BurnDuration => materialProfile && materialProfile.CanBurn ? materialProfile.BurnSeconds : 6f;

        internal void BindEnvironment(EnvironmentWorldHost world, GameObject flame)
        {
            ClearHeat();
            thermalWorld = world;
            localHeatSample = -1;
            flamePrefab = flame;
        }

        private bool TryAmbient(out float celsius)
        {
            celsius = ambientCelsius;
            if (!thermalWorld) return true; // Standalone elemental targets have their authored ambient value.
            if (thermalWorld.UsesLocalHeat)
            {
                long sampleIndex = thermalWorld.LocalHeatSample;
                if (localHeatSample != sampleIndex)
                {
                    localHeatSample = sampleIndex;
                    localHeatDelta = (float)thermalWorld.HeatDeltaAt(transform.position + Vector3.up * flameHeight, this);
                }
                celsius += localHeatDelta;
                return true;
            }
            if (!thermalWorld.TryReadAir(transform.position, out var sample)) return false;
            celsius = (float)sample.TemperatureCelsius;
            return float.IsFinite(celsius);
        }

        public void Configure(float massImpulseScale, float effectHeight = .5f, float effectScale = .65f, float dps = 6f)
        {
            impulseScale = Mathf.Max(.05f, massImpulseScale);
            flameHeight = Mathf.Max(0f, effectHeight);
            flameScale = Mathf.Clamp(effectScale, .2f, 3f);
            burnDamagePerSecond = Mathf.Max(0f, dps);
        }

        private void Awake() => EnsureCached();

        private void EnsureCached()
        {
            renderers ??= GetComponentsInChildren<Renderer>(true);
            block ??= new MaterialPropertyBlock();
            damageReceiver ??= GetComponent<IDamageReceiver>();
            EnsureTemperature();
        }

        private void EnsureTemperature() { if (float.IsNaN(temperature)) temperature = ambientCelsius; }

        /// <summary>Heat (+) or cold (-) delivered by any source, in degrees C of body temperature change.</summary>
        public void ApplyThermal(float deltaCelsius, Vector3 sourcePoint)
        {
            if (!float.IsFinite(deltaCelsius) || Mathf.Approximately(deltaCelsius, 0f)) return;
            EnsureTemperature();
            RecordStimulus(sourcePoint);
            // Water on the body soaks up heat before the body warms (evaporation).
            if (deltaCelsius > 0f && wetSeconds > 0f)
            {
                float absorbed = Mathf.Min(deltaCelsius, wetSeconds * 2f);
                wetSeconds = Mathf.Max(0f, wetSeconds - absorbed * .5f);
                deltaCelsius -= absorbed;
            }
            temperature += deltaCelsius;
            if (deltaCelsius < 0f) burnSeconds = 0f;
            Resolve();
            startledSeconds = Mathf.Max(startledSeconds, deltaCelsius > 0 ? BurnDuration : 4f);
            RefreshVisuals();
        }

        public void ApplyWet(float durationSeconds, Vector3 sourcePoint)
        {
            if (durationSeconds <= 0f) return;
            EnsureTemperature();
            RecordStimulus(sourcePoint);
            burnSeconds = 0f;
            if (TryAmbient(out float ambient)) temperature = Mathf.Min(temperature, ambient);
            wetSeconds = Mathf.Max(wetSeconds, durationSeconds);
            startledSeconds = Mathf.Max(startledSeconds, 4f);
            RefreshVisuals();
        }

        public void ApplyWindPush(Vector3 impulse)
        {
            impulse.y = 0f;
            if (impulse.sqrMagnitude <= .0001f) return;
            pendingPush += impulse * (.12f * impulseScale);
            pendingPush = Vector3.ClampMagnitude(pendingPush, 9f);
            RecordStimulus(transform.position - impulse.normalized * 4f);
            startledSeconds = Mathf.Max(startledSeconds, 3.5f);
        }

        public void ApplyIllumination(float lightDelta, Vector3 sourcePoint)
        {
            if (Mathf.Abs(lightDelta) < .05f) return;
            RecordStimulus(sourcePoint);
            startledSeconds = Mathf.Max(startledSeconds, 4.5f);
        }

        private void Resolve()
        {
            if (CanBurn && !IsWet && temperature >= Ignition && burnSeconds <= 0f) burnSeconds = BurnDuration;
        }

        public Vector3 ConsumeDisplacement(float dt)
        {
            if (dt <= 0f || pendingPush.sqrMagnitude <= .0001f)
            {
                pendingPush = Vector3.zero;
                return Vector3.zero;
            }
            float factor = 1f - Mathf.Exp(-7.5f * dt);
            Vector3 step = pendingPush * factor;
            pendingPush -= step;
            return step;
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            EnsureTemperature();
            if (burnSeconds > 0f)
            {
                // Burning holds the body at least at its ignition point until the fire runs out or water puts it out.
                burnSeconds = IsWet ? 0f : Mathf.Max(0f, burnSeconds - dt);
                if (burnSeconds > 0f) temperature = Mathf.Max(temperature, Ignition);
                burnTickTimer += dt;
                if (burnSeconds > 0f && burnTickTimer >= .5f)
                {
                    burnTickTimer -= .5f;
                    EnsureCached();
                    if (burnDamagePerSecond > 0f && damageReceiver != null && damageReceiver.CanReceiveHits)
                        damageReceiver.ReceiveHit(new HitRequest(1, ++burnTickCount, "element.fire.burn",
                            burnDamagePerSecond * .5f, transform.position, Vector3.up));
                }
            }
            else burnTickTimer = 0f;
            if (TryAmbient(out float ambient))
                temperature += (ambient - temperature) * (1f - Mathf.Exp(-equalisePerSecond * dt));
            if (wetSeconds > 0f) wetSeconds = Mathf.Max(0f, wetSeconds - dt * (temperature > 30f ? 3f : 1f));
            if (startledSeconds > 0f) startledSeconds = Mathf.Max(0f, startledSeconds - dt);
            Resolve();
            RefreshVisuals();
        }

        private void RecordStimulus(Vector3 sourcePoint)
        {
            lastStimulusPoint = sourcePoint;
            hasStimulus = true;
        }

        private void RefreshVisuals()
        {
            bool burning = burnSeconds > 0f;
            if (thermalWorld && (burning || lastVisualState == 1))
                thermalWorld.SetCreatureFire(this, transform.position + Vector3.up * flameHeight,
                    flameScale * transform.lossyScale.y, burning);
            if (burning && !activeFlame && flamePrefab)
            {
                activeFlame = Instantiate(flamePrefab, transform, false);
                activeFlame.transform.localPosition = Vector3.up * flameHeight;
                activeFlame.transform.localScale = Vector3.one * flameScale;
                activeFlame.SetActive(true);
                foreach (var pointLight in activeFlame.GetComponentsInChildren<Light>(true))
                    pointLight.shadows = LightShadows.None;
            }
            else if (!burning && activeFlame)
            {
                Destroy(activeFlame);
                activeFlame = null;
            }

            int visualState = burning ? 1 : IsFrozen ? 2 : IsChilled ? 3 : IsWet ? 4 : 0;
            if (visualState == lastVisualState) return;
            lastVisualState = visualState;
            EnsureCached();
            if (renderers == null || renderers.Length == 0) return;
            Color tint = Color.white;
            if (materialProfile && visualState != 0)
            {
                MatterState mapped = visualState switch
                {
                    1 => MatterState.Burning,
                    2 => MatterState.Frozen,
                    3 => MatterState.Frozen,
                    4 => MatterState.Wet,
                    _ => MatterState.Normal
                };
                if (materialProfile.TryGetVisual(mapped, out var profileVis) && profileVis.tint.a > 0.001f)
                    tint = profileVis.tint;
            }
            if (tint == Color.white && visualState != 0)
            {
                tint = visualState switch
                {
                    1 => new Color(1f, .62f, .42f, 1f),
                    2 => new Color(.55f, .86f, 1f, 1f),
                    3 => new Color(.72f, .9f, 1f, 1f),
                    4 => new Color(.68f, .76f, .9f, 1f),
                    _ => Color.white
                };
            }
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var mat = materials[i];
                    if (!mat) continue;
                    int prop = mat.HasProperty(BaseColor) ? BaseColor : mat.HasProperty(ColorProperty) ? ColorProperty : -1;
                    if (prop < 0) continue;
                    renderer.GetPropertyBlock(block, i);
                    if (visualState == 0)
                        block.Clear();
                    else
                        block.SetColor(prop, mat.GetColor(prop) * tint);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        private void ClearHeat()
        {
            if (thermalWorld) thermalWorld.SetCreatureFire(this, transform.position, 0, false);
        }

        private void OnDisable() => ClearHeat();

        private void OnDestroy()
        {
            if (activeFlame) Destroy(activeFlame);
            activeFlame = null;
        }
    }
}
