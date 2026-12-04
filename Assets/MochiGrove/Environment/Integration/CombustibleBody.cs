using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [DisallowMultipleComponent, RequireComponent(typeof(EnvironmentBody))]
    public sealed class CombustibleBody : MonoBehaviour
    {
        [SerializeField] private CombustibleMaterial material;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject firePrefab;
        [SerializeField] private Transform fireAnchor;
        private EnvironmentWorldHost host;
        private EnvironmentBody body;
        private GameObject flame;
        private Vector3? firePoint;
        private EnvironmentKey heatKey;
        private IThermalInfluence heat;
        private Vector3 heatPosition;
        private long emission;
        private bool frostedVisual;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        public double SecondsRemaining { get; private set; }
        public bool IsBurning => SecondsRemaining > 0;
        public bool IsSpent { get; private set; }
        public event Action<CombustibleBody> Ignited;

        internal void ConfigureSpawned(CombustibleMaterial fuel, GameObject effect, Transform anchor)
        {
            material = fuel;
            visualRoot = transform;
            firePrefab = effect;
            fireAnchor = anchor;
        }

        internal void RememberHeatContact(Vector3 point, Vector3 normal)
        {
            if (!body || IsSpent || IsBurning) return;
            float clearance = body.Geometry is CapsuleCollider capsule ? Mathf.Max(.3f, capsule.radius * .8f) : .15f;
            firePoint = transform.InverseTransformPoint(point + normal * clearance);
        }

        public void Quench()
        {
            if (!IsBurning) return;
            SecondsRemaining = 0;
            StopHeat();
            ReturnOrDestroyFlame();
        }

        internal void QuenchByWater(Vector3 contact)
        {
            if (!IsBurning) return;
            host?.RecordFireReaction(contact, heat is ThermalInfluence source ? source.Profile.FireIntensity : .7f);
            Quench();
        }

        internal void Bind(EnvironmentWorldHost environment)
        {
            if (host == environment) return;
            if (!material || !visualRoot || !firePrefab || !fireAnchor)
                throw new InvalidOperationException("Combustible bodies require a fuel profile, visual and fire effect: " + name);
            material.Validate();
            body = GetComponent<EnvironmentBody>();
            if (!environment.Bodies.TryKey(body, out heatKey))
                throw new InvalidOperationException("Register the thermal body before binding combustion.");
            Unsubscribe();
            host = environment;
            if (isActiveAndEnabled) Subscribe();
        }

        internal void Restore(bool spent, double remaining)
        {
            if (!double.IsFinite(remaining) || remaining < 0 || remaining > material.BurnSeconds || spent && remaining > 0)
                throw new ArgumentException("Invalid combustion state on " + name);
            if (spent) FinishBurn();
            else SecondsRemaining = remaining;
            if (IsBurning && isActiveAndEnabled) ShowFlame();
        }

        private void Subscribe() { if (host != null && !IsSpent) host.AfterThermalSolve += Step; }
        private void Unsubscribe() { if (host != null) host.AfterThermalSolve -= Step; }
        private void OnEnable()
        {
            Subscribe();
            if (IsBurning) ShowFlame();
        }
        private void OnDisable()
        {
            Unsubscribe();
            StopHeat();
        }

        private void Step(double seconds)
        {
            if (IsSpent || !body.isActiveAndEnabled) return;
            if (IsBurning)
            {
                if (!host.TryReadBody(body, out var burningState) || !burningState.Active) return;
                if (burningState.TemperatureCelsius <= 0)
                {
                    Quench();
                    return;
                }
                double interval = Math.Min(SecondsRemaining, seconds);
                var fireProfile = material.HeatWhileBurning;
                if (!fireProfile && host.UsesLocalHeat) fireProfile = host.DefaultFireHeat;
                if (fireProfile) EmitHeat(fireProfile, interval);
                SecondsRemaining -= interval;
                EnvironmentWorldHost.SetFireFuel(heat, (float)(SecondsRemaining / material.BurnSeconds));
                if (SecondsRemaining <= .000001) FinishBurn();
            }
            else if (host.TryReadBody(body, out var sample) && sample.Active)
            {
                if (sample.TemperatureCelsius <= -1.0 && !frostedVisual)
                {
                    frostedVisual = true;
                    ApplyTint(new Color(.76f, .88f, 1f, 1f), clear: false);
                }
                else if (frostedVisual && sample.TemperatureCelsius >= 2.0)
                {
                    frostedVisual = false;
                    ApplyTint(Color.white, clear: true);
                }
                if (!frostedVisual && host.IgnitionTemperature(heatKey, sample) >= material.IgnitionCelsius)
                {
                    SecondsRemaining = material.BurnSeconds;
                    ShowFlame();
                    Ignited?.Invoke(this);
                }
            }
        }

        private void EmitHeat(ThermalSourceProfile fireProfile, double seconds)
        {
            Vector3 position = HeatPosition();
            if (heat != null && (!heat.IsActive || (position - heatPosition).sqrMagnitude > .0064f)) StopHeat();
            if (heat == null)
            {
                var profile = fireProfile.Snapshot();
                if (host.UsesLocalHeat)
                {
                    var size = body.CaptureVolume().Bounds.size;
                    profile = profile.ForFireSize(Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
                }
                heatPosition = position;
                var footprint = new Bounds(position, Vector3.one * profile.Radius * 2);
                if (host.Influences.TryOpen(new SourceIdentity(heatKey.BodyId, ++emission), profile, footprint, out heat)
                    != ThermalFailure.None) return;
            }
            if (heat.Apply(new SweptInfluenceInterval(heatPosition, heatPosition, seconds)) == ThermalFailure.None)
                return;
            StopHeat();
        }

        private Vector3 HeatPosition()
        {
            if (firePoint.HasValue) return transform.TransformPoint(firePoint.Value);
            var geometry = body.Geometry;
            var bounds = body.CaptureVolume().Bounds;
            if (bounds.size.y <= 1.2f)
                return new Vector3(bounds.center.x, bounds.max.y + .15f, bounds.center.z);
            var direction = transform.forward;
            Vector3 root = fireAnchor.position;
            float reach = bounds.extents.magnitude + 1;
            var ray = new Ray(root + direction * reach, -direction);
            return geometry.Raycast(ray, out var contact, reach * 2) ? contact.point + contact.normal * .2f : root;
        }

        private void StopHeat()
        {
            heat?.Dispose();
            heat = null;
        }

        private void ShowFlame()
        {
            if (flame || host && host.UsesFirePresentation) return;
            if (host != null && host.VfxPool != null)
            {
                Vector3 pos = firePoint.HasValue ? transform.TransformPoint(firePoint.Value) : fireAnchor.position;
                flame = host.VfxPool.Rent(firePrefab, fireAnchor, pos, Quaternion.identity, fireAnchor.localScale, 0f);
                return;
            }
            flame = Instantiate(firePrefab, fireAnchor, false);
            if (firePoint.HasValue) flame.transform.position = transform.TransformPoint(firePoint.Value);
        }

        private void ReturnOrDestroyFlame()
        {
            if (!flame) return;
            if (host != null && host.VfxPool != null)
            {
                host.VfxPool.Return(flame);
                flame = null;
                return;
            }
            flame.SetActive(false);
            Destroy(flame);
            flame = null;
        }

        private void ApplyTint(Color multiplier, bool clear)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var slot = materials[i];
                    if (!slot) continue;
                    int property = slot.HasProperty(BaseColor) ? BaseColor : ColorProperty;
                    if (!slot.HasProperty(property)) continue;
                    renderer.GetPropertyBlock(block, i);
                    if (clear) block.Clear();
                    else block.SetColor(property, slot.GetColor(property) * multiplier);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        private void FinishBurn()
        {
            SecondsRemaining = 0;
            IsSpent = true;
            frostedVisual = false;
            Unsubscribe();
            StopHeat();
            ReturnOrDestroyFlame();
            if (material.Consumed)
            {
                visualRoot.gameObject.SetActive(false);
                if (body.Geometry.isTrigger) body.Geometry.enabled = false;
                body.enabled = false;
                return;
            }
            ApplyTint(material.CharTint, clear: false);
        }
    }
}
