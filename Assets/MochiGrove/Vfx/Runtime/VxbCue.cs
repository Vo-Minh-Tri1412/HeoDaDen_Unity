using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Vfx.Runtime
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class VxbCue : MonoBehaviour
    {
        private static readonly int Visibility = Shader.PropertyToID("_Visibility");
        [SerializeField] private Transform projectile;
        [SerializeField] private Vector3 apex;
        [SerializeField, Min(.1f)] private float flightSeconds = 1f;
        [SerializeField] private ParticleSystem[] windDriven;
        [SerializeField] private Material ownerOutline;
        private VxaPhenomenon[] phenomena;
        private Vector2[] windX;
        private Vector2[] windZ;
        private Renderer[] ownerRenderers;
        private Camera ownerCamera;
        private MaterialPropertyBlock outlineProperties;
        private float flightScale;
        private bool manual;
        private bool running;
        private float age;
        private float releaseAt;
        private float releasedAt;
        private float outlineDuration;

        public Material OutlineMaterial => ownerOutline;
        public bool IsRunning => running;

        public void Author(ParticleSystem[] wind = null, Transform flare = null, Vector3 flightApex = default,
            float flightTime = 1f, Material outline = null)
        {
            windDriven = wind;
            projectile = flare;
            apex = flightApex;
            flightSeconds = flightTime;
            ownerOutline = outline;
        }

        public void Begin(VxaParameters initial, bool far = false, float sustainSeconds = float.PositiveInfinity,
            bool manuallyStepped = false)
        {
            Cache();
            manual = manuallyStepped;
            running = true;
            age = 0f;
            releasedAt = -1f;
            releaseAt = Mathf.Max(0f, sustainSeconds);
            outlineDuration = Mathf.Max(.01f, releaseAt);
            if (projectile)
                projectile.localPosition = Vector3.zero;
            foreach (var phenomenon in phenomena)
                phenomenon.Begin(initial, far, manuallyStepped: true);
            SetParameters(initial);
            SetOutlineVisibility(0f);
        }

        public void SetParameters(VxaParameters next)
        {
            Cache();
            flightScale = Mathf.Sqrt(Mathf.Clamp(next.Intensity, .3f, 2.8f));
            foreach (var phenomenon in phenomena)
                phenomenon.SetParameters(next);
            for (int i = 0; i < windDriven.Length; i++)
            {
                var motion = windDriven[i].velocityOverLifetime;
                Vector3 wind = windDriven[i].transform.InverseTransformDirection(transform.TransformDirection(next.Flow));
                motion.x = WindRange(windX[i], wind.x);
                motion.z = WindRange(windZ[i], wind.z);
            }
        }

        private static ParticleSystem.MinMaxCurve WindRange(Vector2 baseline, float wind)
        {
            float first = baseline.x + wind * .68f;
            float second = baseline.y + wind * .92f;
            return new ParticleSystem.MinMaxCurve(Mathf.Min(first, second), Mathf.Max(first, second));
        }

        public void SetFar(bool far)
        {
            Cache();
            foreach (var phenomenon in phenomena)
                phenomenon.SetFar(far);
        }

        public void Release()
        {
            if (!running || releasedAt >= 0f)
                return;
            releasedAt = age;
            foreach (var phenomenon in phenomena)
                phenomenon.Release();
        }

        public void Advance(float delta, Camera view = null)
        {
            if (!running)
                return;
            delta = Mathf.Max(0f, delta);
            age += delta;
            if (projectile)
            {
                float t = age / flightSeconds;
                float height = t < 1f ? 1f - (1f - t) * (1f - t) : Mathf.Max(0f, 1f - .33f * (t - 1f) * (t - 1f));
                projectile.localPosition = (apex * height + Vector3.right * Mathf.Min(t, 3f) * .18f) * flightScale;
            }
            foreach (var phenomenon in phenomena)
                phenomenon.Advance(delta, view);
            if (age >= releaseAt)
                Release();
            if (ownerOutline)
            {
                float alive = releasedAt < 0f
                    ? Mathf.Lerp(.83f, .27f, Mathf.SmoothStep(0f, 1f, (age / outlineDuration - .55f) / .45f))
                    : .27f * (1f - Mathf.Clamp01((age - releasedAt) / .45f));
                SetOutlineVisibility(Mathf.Min(age * 6f, alive));
                if (releasedAt >= 0f && age - releasedAt >= .45f)
                    running = false;
                return;
            }

            if (releasedAt >= 0f && !System.Array.Exists(phenomena, effect => effect.IsRunning))
                running = false;
        }

        // The supplied renderers are dedicated overlays using OutlineMaterial, with the actor's geometry and pose.
        public void BindOwnerView(Camera camera, Renderer[] overlays)
        {
            SetOutlineVisibility(0f);
            ownerCamera = camera;
            ownerRenderers = overlays;
            SetOutlineVisibility(0f);
        }

        private void Cache()
        {
            if (phenomena != null)
                return;

            phenomena = GetComponentsInChildren<VxaPhenomenon>(true);
            windDriven ??= System.Array.Empty<ParticleSystem>();
            windX = new Vector2[windDriven.Length];
            windZ = new Vector2[windDriven.Length];
            for (int i = 0; i < windDriven.Length; i++)
            {
                var velocity = windDriven[i].velocityOverLifetime;
                windX[i] = new Vector2(velocity.x.constantMin, velocity.x.constantMax);
                windZ[i] = new Vector2(velocity.z.constantMin, velocity.z.constantMax);
            }
        }

        private void SetOutlineVisibility(float visibility)
        {
            if (ownerRenderers == null)
                return;
            outlineProperties ??= new MaterialPropertyBlock();
            foreach (var renderer in ownerRenderers)
            {
                if (!renderer)
                    continue;
                renderer.forceRenderingOff = true;
                renderer.GetPropertyBlock(outlineProperties);
                outlineProperties.SetFloat(Visibility, visibility);
                renderer.SetPropertyBlock(outlineProperties);
            }
        }

        private void ShowForOwner(ScriptableRenderContext context, Camera view) => MaskOutline(view != ownerCamera);
        private void HideAfterView(ScriptableRenderContext context, Camera view) => MaskOutline(true);

        private void MaskOutline(bool hidden)
        {
            if (ownerRenderers == null)
                return;
            foreach (var renderer in ownerRenderers)
                if (renderer)
                    renderer.forceRenderingOff = hidden;
        }

        private void OnEnable()
        {
            if (!ownerOutline)
                return;
            RenderPipelineManager.beginCameraRendering += ShowForOwner;
            RenderPipelineManager.endCameraRendering += HideAfterView;
        }

        private void OnDisable()
        {
            running = false;
            if (phenomena != null)
                foreach (var phenomenon in phenomena)
                    phenomenon.Clear();
            if (!ownerOutline)
                return;
            MaskOutline(true);
            RenderPipelineManager.beginCameraRendering -= ShowForOwner;
            RenderPipelineManager.endCameraRendering -= HideAfterView;
        }

        private void LateUpdate()
        {
            if (Application.isPlaying && !manual)
                Advance(Time.deltaTime, Camera.main);
        }
    }
}
