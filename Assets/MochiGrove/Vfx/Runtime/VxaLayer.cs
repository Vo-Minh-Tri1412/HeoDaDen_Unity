using UnityEngine;

namespace MochiGrove.Vfx.Runtime
{
    [DisallowMultipleComponent]
    public sealed class VxaLayer : MonoBehaviour
    {
        private static readonly int Age = Shader.PropertyToID("_Age");
        private static readonly int Visibility = Shader.PropertyToID("_Visibility");

        [SerializeField] private Renderer target;
        [SerializeField] private VxaLayerRole role;
        [SerializeField] private bool nearOnly;
        [SerializeField] private bool requiresOpaqueTexture;
        [SerializeField] private VxaSurface surfaces;
        [SerializeField] private float delay;
        [SerializeField] private float growSeconds = .35f;
        [SerializeField] private float repeat;
        [SerializeField] private Vector3 initialScale = Vector3.one;
        [SerializeField] private Vector3 rise;
        [SerializeField] private Vector3 slide;
        [SerializeField] private bool cameraFacing;
        [SerializeField] private Vector3 home;
        [SerializeField] private Quaternion rotation;
        [SerializeField] private Vector3 scale;
        private MaterialPropertyBlock properties;

        public void Author(VxaLayerRole layerRole, bool detail, float start, float grow, float pulse,
            Vector3 scaleFrom, Vector3 offset, Vector3 travel, bool billboard, VxaSurface contactSurfaces)
        {
            target = GetComponent<Renderer>();
            role = layerRole;
            nearOnly = detail;
            surfaces = contactSurfaces;
            delay = start;
            growSeconds = Mathf.Max(.03f, grow);
            repeat = pulse;
            initialScale = scaleFrom;
            rise = offset;
            slide = travel;
            cameraFacing = billboard;
            home = transform.localPosition;
            rotation = transform.localRotation;
            scale = transform.localScale;
        }

        internal void Draw(float age, float live, float remainingTrace, VxaParameters parameters,
            bool far, Camera view, bool hasOpaqueTexture)
        {
            float t = age - delay;
            if (repeat > 0f && t >= 0f)
                t %= repeat;

            float growth = Mathf.SmoothStep(0f, 1f, t / growSeconds);
            float envelope = role == VxaLayerRole.Trace ? remainingTrace : live;
            if (role == VxaLayerRole.Trace || role == VxaLayerRole.Contact)
                envelope *= (surfaces & parameters.Surface) == 0 ? 0f : 1f;
            if (role == VxaLayerRole.Warmth && parameters.WarmthRadius <= 0f)
                envelope = 0f;
            if (repeat > 0f)
                envelope *= 1f - Mathf.SmoothStep(0f, 1f, (t / repeat - .5f) * 2f);
            envelope *= Mathf.Clamp01(t * 8f);
            target.enabled = envelope > .002f && (!nearOnly || !far) && (!requiresOpaqueTexture || hasOpaqueTexture);
            if (!target.enabled)
                return;

            transform.localScale = role == VxaLayerRole.Warmth
                ? WorldDiameter(parameters.WarmthRadius)
                : Vector3.Scale(scale, Vector3.Lerp(initialScale, Vector3.one, growth));
            // Opaque materials enter and subside physically through the surface.
            if (!target.sharedMaterial.HasProperty(Visibility))
                growth *= envelope;
            transform.localPosition = home + rise * (1f - growth) + slide * growth;
            transform.localRotation = cameraFacing && view
                ? Quaternion.Inverse(transform.parent.rotation) * view.transform.rotation
                : rotation;

            properties ??= new MaterialPropertyBlock();
            properties.SetFloat(Age, t);
            properties.SetFloat(Visibility, envelope);
            target.SetPropertyBlock(properties);
        }

        private Vector3 WorldDiameter(float radius)
        {
            // Measure the parent axes after applying this quad's local rotation.
            Vector3 x = transform.parent.TransformVector(rotation * Vector3.right);
            Vector3 y = transform.parent.TransformVector(rotation * Vector3.up);
            return new Vector3(2f * radius / Mathf.Max(.001f, x.magnitude),
                2f * radius / Mathf.Max(.001f, y.magnitude), 1f);
        }

        internal void Hide() => target.enabled = false;
    }
}

