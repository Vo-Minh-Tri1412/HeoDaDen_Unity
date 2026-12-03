using MochiGrove.Gameplay.Runtime.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI.Tutorial
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialDashedGuide : MaskableGraphic
    {
        // TODO(author): set dash, gap, width and tint in the tutorial overlay prefab.
        [SerializeField, Min(1)] private float dashLength;
        [SerializeField, Min(1)] private float gapLength;
        [SerializeField, Min(1)] private float thickness;
        private TutorialTraceGuide guide;

        public void Show(TutorialTraceGuide value)
        {
            if (guide == value)
                return;
            guide = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (guide == null)
                return;

            var rect = GetPixelAdjustedRect();
            float dash = Mathf.Max(1, dashLength);
            float cycle = dash + Mathf.Max(1, gapLength);
            float halfWidth = Mathf.Max(1, thickness) / 2;
            float phase = 0;
            Vector2 from = rect.min + Vector2.Scale(rect.size, guide.Points[0]);
            for (int i = 1; i < guide.Points.Count; i++)
            {
                Vector2 to = rect.min + Vector2.Scale(rect.size, guide.Points[i]);
                float length = Vector2.Distance(from, to);
                if (length > 0)
                {
                    Vector2 direction = (to - from) / length;
                    Vector2 normal = new Vector2(-direction.y, direction.x) * halfWidth;
                    // Preserve the dash cadence through a bend and stay within uGUI's mesh limit.
                    for (float start = -phase; start < length; start += cycle)
                    {
                        float end = Mathf.Min(length, start + dash);
                        if (end <= 0)
                            continue;
                        if (mesh.currentVertCount >= 64000)
                            return;
                        AddDash(mesh, from + direction * Mathf.Max(0, start), from + direction * end, normal);
                    }
                    phase = (phase + length) % cycle;
                }
                from = to;
            }
        }

        private void AddDash(VertexHelper mesh, Vector2 from, Vector2 to, Vector2 normal)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(from - normal, color, Vector2.zero);
            mesh.AddVert(from + normal, color, Vector2.zero);
            mesh.AddVert(to + normal, color, Vector2.zero);
            mesh.AddVert(to - normal, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
