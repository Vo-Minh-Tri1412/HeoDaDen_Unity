using System;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [DisallowMultipleComponent]
    public sealed class EnvironmentBody : MonoBehaviour
    {
        [SerializeField] private string localBodyGuid;
        [SerializeField] private EnvironmentalMaterialDefinition material;
        [SerializeField] private Collider geometry;
        [SerializeField] private bool persistentSceneInstance;
        [SerializeField] private double initialCelsius = 20;
        [SerializeField, Range(0, 1)] private double initialLiquidFraction;
        [SerializeField] private bool authoredBoxProxy;
        [SerializeField] private Vector3 proxyCentre;
        [SerializeField] private Vector3 proxySize = Vector3.one;
        private Matrix4x4 cachedMatrix;
        private Vector3 cachedCentre, cachedDimensions;
        private Collider cachedCollider;
        private bool cacheValid, cachedBoxProxy;
        private ThermalVolume cachedVolume;
        private Transform[] scaleHierarchy = Array.Empty<Transform>();
        private Vector3[] authoredScales = Array.Empty<Vector3>();
        private bool uniformScaleAncestors;
        public event Action<EnvironmentBody> Activated;
        public event Action<EnvironmentBody> Deactivated;
        public event Action<EnvironmentBody> Destroyed;
        public Guid LocalId => TryGetComponent<WorldObjectIdentity>(out var identity) ? identity.Id :
            Guid.TryParse(localBodyGuid, out var id) && id != Guid.Empty
                ? id : throw new InvalidOperationException("Thermal body needs an authored local instance GUID.");
        public Collider Geometry => geometry;
        public bool Persistent => persistentSceneInstance;
        public double InitialCelsius => initialCelsius;
        public double InitialLiquidFraction => initialLiquidFraction;

        internal void ConfigureSpawned(Guid id, EnvironmentalMaterialDefinition definition, CapsuleCollider shape)
        {
            localBodyGuid = id.ToString("N");
            material = definition;
            geometry = shape;
            // A surface ignition tracks a band around the bark rather than heating an entire canopy.
            authoredBoxProxy = true;
            float height = Mathf.Min(4.3f, shape.height);
            proxyCentre = shape.center + Vector3.up * ((height - shape.height) * .5f);
            proxySize = new Vector3(shape.radius * 1.9f, height, shape.radius * 1.9f);
        }

        internal void ConfigureLazy(Guid id, EnvironmentalMaterialDefinition definition, Collider shape,
            double celsius = 20, double liquidFraction = 0)
        {
            localBodyGuid = id.ToString("N");
            material = definition;
            geometry = shape;
            initialCelsius = celsius;
            initialLiquidFraction = liquidFraction;
            if (shape is CapsuleCollider capsule && capsule.height > 2.8f)
            {
                authoredBoxProxy = true;
                float height = Mathf.Min(4.3f, capsule.height);
                proxyCentre = capsule.center + Vector3.up * ((height - capsule.height) * .5f);
                proxySize = new Vector3(Mathf.Max(0.35f, capsule.radius * 1.9f), height, Mathf.Max(0.35f, capsule.radius * 1.9f));
            }
            else if (shape is MeshCollider)
            {
                authoredBoxProxy = true;
                var b = shape.bounds;
                proxyCentre = transform.InverseTransformPoint(b.center);
                var lossy = Abs(transform.lossyScale);
                proxySize = new Vector3(
                    Mathf.Clamp(b.size.x / Mathf.Max(0.01f, lossy.x), 0.25f, 16f),
                    Mathf.Clamp(b.size.y / Mathf.Max(0.01f, lossy.y), 0.25f, 16f),
                    Mathf.Clamp(b.size.z / Mathf.Max(0.01f, lossy.z), 0.25f, 16f));
            }
            else
            {
                authoredBoxProxy = false;
            }
            cacheValid = false;
        }

        public void ConfigureRuntime(Guid id, EnvironmentalMaterialDefinition definition, Collider collider,
            double celsius, double liquidFraction, Vector3 boxCenter, Vector3 boxSize)
        {
            localBodyGuid = id.ToString("N");
            material = definition;
            geometry = collider;
            initialCelsius = celsius;
            initialLiquidFraction = liquidFraction;
            authoredBoxProxy = true;
            proxyCentre = boxCenter;
            proxySize = boxSize;
            cacheValid = false;
        }
        public ThermalMixture MaterialSnapshot()
        {
            _ = LocalId;
            if (material == null || !double.IsFinite(initialCelsius) || initialCelsius < ThermalMaterial.AbsoluteZeroC ||
                !double.IsFinite(initialLiquidFraction) || initialLiquidFraction < 0 || initialLiquidFraction > 1)
                throw new InvalidOperationException("Thermal body physical definition/initial state missing or invalid.");
            return new ThermalMixture(material.Snapshot());
        }
        public ThermalVolume CaptureVolume()
        {
            if (geometry == null) throw new InvalidOperationException("Thermal body requires explicit proxy geometry.");
            Vector3 centre, dimensions;
            if (authoredBoxProxy) { centre = proxyCentre; dimensions = proxySize; }
            else if (geometry is BoxCollider box) { centre = box.center; dimensions = box.size; }
            else if (geometry is SphereCollider sphere) { centre = sphere.center; dimensions = new Vector3(sphere.radius, 0, 0); }
            else if (geometry is CapsuleCollider capsule) { centre = capsule.center; dimensions = new Vector3(capsule.radius, capsule.height, capsule.direction); }
            else if (geometry is CharacterController controller) { centre = controller.center; dimensions = new Vector3(controller.radius, controller.height, 1); }
            else return CaptureUncachedVolume();
            Matrix4x4 matrix = (authoredBoxProxy ? transform : geometry.transform).localToWorldMatrix;
            Transform pose = authoredBoxProxy ? transform : geometry.transform;
            bool sameDefinition = cacheValid && cachedCollider == geometry && cachedBoxProxy == authoredBoxProxy &&
                cachedCentre.Equals(centre) && cachedDimensions.Equals(dimensions);
            if (sameDefinition && cachedMatrix.Equals(matrix)) return cachedVolume;
            bool sameScales = SameScaleHierarchy(pose);
            cacheValid = false; var volume = CaptureUncachedVolume();
            // lossyScale is decomposed from a float rotation matrix; a rigid yaw may change its
            // last bits. Preserve the physical shape only when authored dimensions AND every local
            // scale are unchanged. Real edits and non-uniform-ancestor distortions remain visible.
            if (sameDefinition && sameScales && uniformScaleAncestors && OnlyShapeRoundoff(volume, cachedVolume))
                volume = volume.Kind == ThermalVolumeKind.Box ? ThermalVolume.Box(volume.Centre, cachedVolume.HalfSize, volume.Rotation) :
                    volume.Kind == ThermalVolumeKind.Sphere ? ThermalVolume.Sphere(volume.Centre, cachedVolume.Radius) :
                    ThermalVolume.Capsule(volume.Centre, volume.Rotation, cachedVolume.Radius, cachedVolume.HalfSegment);
            if (!sameScales) RememberScaleHierarchy(pose);
            cachedCollider = geometry; cachedBoxProxy = authoredBoxProxy; cachedMatrix = matrix; cachedCentre = centre; cachedDimensions = dimensions;
            cachedVolume = volume; cacheValid = true; return volume;
        }
        private bool SameScaleHierarchy(Transform pose)
        {
            var current = pose;
            for (int i = 0; i < scaleHierarchy.Length; ++i)
            {
                if (current == null || current != scaleHierarchy[i] || !current.localScale.Equals(authoredScales[i])) return false;
                current = current.parent;
            }
            return current == null;
        }
        private void RememberScaleHierarchy(Transform pose)
        {
            int count = 0; for (var current = pose; current != null; current = current.parent) ++count;
            scaleHierarchy = new Transform[count]; authoredScales = new Vector3[count];
            uniformScaleAncestors = true;
            for (int i = 0; i < count; ++i)
            {
                scaleHierarchy[i] = pose; authoredScales[i] = pose.localScale;
                if (i > 0 && (authoredScales[i].x != authoredScales[i].y || authoredScales[i].x != authoredScales[i].z)) uniformScaleAncestors = false;
                pose = pose.parent;
            }
        }
        private static bool OnlyShapeRoundoff(ThermalVolume a, ThermalVolume b)
        {
            double tolerance = 1e-6 * Math.Max(b.Radius, Math.Max(b.HalfSegment, Math.Max(b.HalfSize.x, Math.Max(b.HalfSize.y, b.HalfSize.z))));
            return a.Kind == b.Kind && Math.Abs((double)a.Radius - b.Radius) <= tolerance && Math.Abs((double)a.HalfSegment - b.HalfSegment) <= tolerance &&
                Math.Abs((double)a.HalfSize.x - b.HalfSize.x) <= tolerance && Math.Abs((double)a.HalfSize.y - b.HalfSize.y) <= tolerance && Math.Abs((double)a.HalfSize.z - b.HalfSize.z) <= tolerance;
        }
        private ThermalVolume CaptureUncachedVolume()
        {
            if (geometry == null) throw new InvalidOperationException("Thermal body requires explicit proxy geometry.");
            Transform pose = geometry.transform; Vector3 scale = Abs(pose.lossyScale);
            if (scale.x < 0.0001f || scale.y < 0.0001f || scale.z < 0.0001f) throw new InvalidOperationException("Thermal proxy scale is degenerate.");
            if (authoredBoxProxy) return ThermalVolume.Box(transform.TransformPoint(proxyCentre), Vector3.Scale(Abs(transform.lossyScale), proxySize) * 0.5f, transform.rotation);
            if (geometry is BoxCollider box) return ThermalVolume.Box(pose.TransformPoint(box.center), Vector3.Scale(scale, box.size) * 0.5f, pose.rotation);
            if (geometry is SphereCollider sphere) return ThermalVolume.Sphere(pose.TransformPoint(sphere.center), sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)));
            if (geometry is CharacterController controller)
            {
                float radius = controller.radius * Mathf.Max(scale.x, scale.z);
                return ThermalVolume.Capsule(pose.TransformPoint(controller.center), pose.rotation, radius, Mathf.Max(0, controller.height * scale.y * 0.5f - radius));
            }
            if (geometry is CapsuleCollider capsule)
            {
                Vector3 axis = capsule.direction == 0 ? Vector3.right : capsule.direction == 1 ? Vector3.up : Vector3.forward;
                float height = capsule.height * (capsule.direction == 0 ? scale.x : capsule.direction == 1 ? scale.y : scale.z);
                float radius = capsule.radius * (capsule.direction == 0 ? Mathf.Max(scale.y, scale.z) : capsule.direction == 1 ? Mathf.Max(scale.x, scale.z) : Mathf.Max(scale.x, scale.y));
                return ThermalVolume.Capsule(pose.TransformPoint(capsule.center), pose.rotation * Quaternion.FromToRotation(Vector3.up, axis), radius, Mathf.Max(0, height * 0.5f - radius));
            }
            throw new InvalidOperationException("Unsupported collider: author a calibrated box proxy instead of silently approximating mesh volume.");
        }
        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        private void OnEnable() => Activated?.Invoke(this);
        private void OnDisable() => Deactivated?.Invoke(this);
        private void OnDestroy() => Destroyed?.Invoke(this);
    }
}
