using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    // Runtime geometry for world-space positions that cannot be authored ahead of time.
    internal sealed class FeedbackEffects : IDisposable
    {
        private const int Segments = 64;
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Rim = Shader.PropertyToID("_Rim");
        private readonly Camera camera;
        private readonly Material material;
        private readonly Transform root;
        private readonly MaterialPropertyBlock properties = new();
        private readonly LineRenderer burst, beam, boundary, progress;
        private readonly Mesh fillMesh = new() { name = "Titan danger area" };
        private readonly MeshRenderer fill, vignette;
        private readonly Mesh vignetteMesh;
        private readonly Vector3[] ring = new Vector3[Segments + 1];
        private readonly Vector3[] fillVertices = new Vector3[Segments + 1];
        private Vector3 center, burstPoint;
        private float burstStart = float.NegativeInfinity, burstRadius;
        private float dangerRadius;
        private float vignetteStart = float.NegativeInfinity, vignetteDuration;
        private Color vignetteColor, burstColor, drawColor;

        internal FeedbackEffects(Camera camera, Transform root, Material material)
        {
            this.camera = camera;
            this.root = root;
            this.material = material;
            burst = Line("Cast and hit pulse", .06f);
            beam = Line("Channel beam", .12f);
            boundary = Line("Strike boundary", .12f);
            progress = Line("Strike progress", .08f);
            fill = CreateMesh("Strike danger area", fillMesh, root);
            var quad = vignetteMesh = new Mesh { name = "Feedback vignette quad" };
            quad.vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) };
            quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            vignette = CreateMesh("Feedback vignette", quad, camera.transform);
        }

        internal void Burst(Vector3 point, Color color, float radius)
        {
            burstPoint = point;
            burstRadius = radius;
            burstColor = color;
            burstStart = Time.unscaledTime;
        }

        internal void Vignette(Color color, float duration)
        {
            vignetteColor = color;
            vignetteDuration = duration;
            vignetteStart = Time.unscaledTime;
        }

        internal void UpdateCasting(bool drawing, string element, Transform socket, Vector3? channelPoint)
        {
            Color color = FeedbackPalette.Element(element);
            drawColor = drawing ? new Color(color.r, color.g, color.b, .22f) : Color.clear;
            beam.enabled = channelPoint.HasValue && socket;
            if (!beam.enabled) return;
            beam.positionCount = 2;
            beam.SetPosition(0, socket.position);
            beam.SetPosition(1, channelPoint.Value);
            beam.widthMultiplier = .12f + .035f * Mathf.Sin(Time.unscaledTime * 20);
            SetTint(beam, color);
        }

        internal void Strike(Vector3 point, float radius, float fraction, bool imminent, Func<Vector3, Vector3> ground)
        {
            if (!boundary.enabled || center != point || dangerRadius != radius)
            {
                center = point;
                dangerRadius = radius;
                fillVertices[0] = ground(point);
                Circle(boundary, point, radius, ground);
                for (int i = 0; i < Segments; i++) fillVertices[i + 1] = ring[i];
                var triangles = new int[Segments * 3];
                for (int i = 0; i < Segments; i++)
                {
                    triangles[3 * i] = 0;
                    triangles[3 * i + 1] = i + 1;
                    triangles[3 * i + 2] = (i + 1) % Segments + 1;
                }
                fillMesh.Clear();
                fillMesh.vertices = fillVertices;
                fillMesh.triangles = triangles;
            }
            boundary.enabled = progress.enabled = fill.enabled = true;
            SetTint(fill, new Color(.91f, .29f, .32f, .25f));
            SetTint(boundary, new Color(.91f, .29f, .32f, .95f));
            SetTint(progress, imminent ? new Color(1, .93f, .71f) : new Color(1, .36f, .32f));
            Circle(progress, point, Mathf.Lerp(.04f, radius, fraction), ground);
        }

        internal void EndStrike()
        {
            if (boundary) boundary.enabled = false;
            if (progress) progress.enabled = false;
            if (fill) fill.enabled = false;
        }

        internal void Step()
        {
            float age = Time.unscaledTime - burstStart;
            burst.enabled = age < .35f;
            if (burst.enabled)
            {
                float t = age / .35f;
                Color tint = burstColor;
                tint.a = 1 - t;
                SetTint(burst, tint);
                Circle(burst, burstPoint, burstRadius * Mathf.Lerp(.3f, 1, t), null);
            }

            Color rim = drawColor;
            float elapsed = Time.unscaledTime - vignetteStart;
            if (elapsed < vignetteDuration && vignetteDuration > 0)
            {
                rim = vignetteColor;
                rim.a *= 1 - elapsed / vignetteDuration;
            }
            vignette.enabled = rim.a > 0;
            if (!vignette.enabled) return;
            float distance = camera.nearClipPlane + .02f;
            float height = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * distance;
            vignette.transform.localPosition = Vector3.forward * distance;
            vignette.transform.localScale = new Vector3(height * camera.aspect, height, 1);
            properties.Clear();
            properties.SetColor(Tint, rim);
            properties.SetFloat(Rim, 1);
            vignette.SetPropertyBlock(properties);
        }

        internal void Hide()
        {
            EndStrike();
            if (burst) burst.enabled = false;
            if (beam) beam.enabled = false;
            if (vignette) vignette.enabled = false;
            burstStart = vignetteStart = float.NegativeInfinity;
            drawColor = Color.clear;
        }

        private void Circle(LineRenderer line, Vector3 point, float radius, Func<Vector3, Vector3> ground)
        {
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * (2 * Mathf.PI / Segments);
                var vertex = point + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                ring[i] = ground == null ? vertex : ground(vertex);
            }
            line.positionCount = ring.Length;
            line.SetPositions(ring);
        }

        private void SetTint(Renderer renderer, Color tint)
        {
            properties.Clear();
            properties.SetColor(Tint, tint);
            renderer.SetPropertyBlock(properties);
        }

        private MeshRenderer CreateMesh(string name, Mesh mesh, Transform parent)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(parent, false);
            instance.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = instance.AddComponent<MeshRenderer>();
            Configure(renderer);
            return renderer;
        }

        private LineRenderer Line(string name, float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(root, false);
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            Configure(line);
            return line;
        }

        private void Configure(Renderer renderer)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(fillMesh);
            UnityEngine.Object.Destroy(vignetteMesh);
            if (vignette) UnityEngine.Object.Destroy(vignette.gameObject);
        }
    }
}
