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
        private static GameObject sharedFlamePrefab;

        [SerializeField] private ReactiveMaterialProfile materialProfile;
        [SerializeField, Min(.05f)] private float impulseScale = 1f;
        [SerializeField, Min(0f)] private float flameHeight = .5f;
        [SerializeField, Min(.1f)] private float flameScale = .65f;
        [SerializeField, Min(0f)] private float burnDamagePerSecond = 6f;

        private float burnSeconds;
        private float chillSeconds;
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

        public float BurnSeconds => burnSeconds;
        public float ChillSeconds => chillSeconds;
        public float WetSeconds => wetSeconds;
        public float StartledSeconds => startledSeconds;
        public bool IsBurning => burnSeconds > 0f;
        public bool IsFrozen => chillSeconds > 0f && wetSeconds > 0f;
        public bool IsChilled => chillSeconds > 0f;
        public bool IsWet => wetSeconds > 0f;
        public bool IsAlerted => startledSeconds > 0f || burnSeconds > 0f || pendingPush.sqrMagnitude > .01f;
        public Vector3 LastStimulusPoint => hasStimulus ? lastStimulusPoint : transform.position;
        public float SpeedMultiplier => IsFrozen ? .2f : IsChilled ? .45f : IsBurning ? 1.25f : 1f;

        internal static void RegisterFlamePrefab(GameObject prefab) => sharedFlamePrefab = prefab;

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
        }

        public void ApplyThermal(float deltaCelsius, Vector3 sourcePoint)
        {
            if (Mathf.Approximately(deltaCelsius, 0f)) return;
            RecordStimulus(sourcePoint);
            if (deltaCelsius > 0f)
            {
                if (wetSeconds > 0f)
                {
                    wetSeconds = Mathf.Max(0f, wetSeconds - deltaCelsius * .18f);
                    if (wetSeconds > 0f)
                    {
                        chillSeconds = Mathf.Max(0f, chillSeconds - deltaCelsius * .12f);
                        RefreshVisuals();
                        return;
                    }
                }
                chillSeconds = Mathf.Max(0f, chillSeconds - deltaCelsius * .15f);
                float burnDur = materialProfile && materialProfile.CanBurn ? materialProfile.BurnSeconds : 6f;
                if (deltaCelsius >= 5f && (!materialProfile || materialProfile.CanBurn))
                {
                    burnSeconds = Mathf.Max(burnSeconds, burnDur);
                    startledSeconds = Mathf.Max(startledSeconds, burnDur);
                }
            }
            else
            {
                burnSeconds = 0f;
                if (!materialProfile || materialProfile.CanFreeze)
                    chillSeconds = Mathf.Max(chillSeconds, wetSeconds > 0f ? 8f : 6f);
                startledSeconds = Mathf.Max(startledSeconds, 4f);
            }
            RefreshVisuals();
        }

        public void ApplyWet(float durationSeconds, Vector3 sourcePoint)
        {
            if (durationSeconds <= 0f) return;
            RecordStimulus(sourcePoint);
            burnSeconds = 0f;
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
            if (burnSeconds > 0f)
            {
                burnSeconds = Mathf.Max(0f, burnSeconds - dt);
                burnTickTimer += dt;
                if (burnTickTimer >= .5f)
                {
                    burnTickTimer -= .5f;
                    EnsureCached();
                    if (burnDamagePerSecond > 0f && damageReceiver != null && damageReceiver.CanReceiveHits)
                        damageReceiver.ReceiveHit(new HitRequest(1, ++burnTickCount, "element.fire.burn",
                            burnDamagePerSecond * .5f, transform.position, Vector3.up));
                }
            }
            else burnTickTimer = 0f;

            if (chillSeconds > 0f) chillSeconds = Mathf.Max(0f, chillSeconds - dt);
            if (wetSeconds > 0f) wetSeconds = Mathf.Max(0f, wetSeconds - dt);
            if (startledSeconds > 0f) startledSeconds = Mathf.Max(0f, startledSeconds - dt);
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
            if (burning && !activeFlame && sharedFlamePrefab)
            {
                activeFlame = Instantiate(sharedFlamePrefab, transform, false);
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

        private void OnDestroy()
        {
            if (activeFlame) Destroy(activeFlame);
            activeFlame = null;
        }
    }
}
