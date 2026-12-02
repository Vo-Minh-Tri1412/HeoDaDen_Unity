using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayerUiGlyph : MaskableGraphic
    {
        internal enum Shape { Ring, Diamond, Arrow, Orbit, Disc, Capsule, SoftLight }
        private Shape _shape;

        internal static PlayerUiGlyph Create(Transform parent, string name, float x, float y,
            float w, float h, Shape shape, Color tint)
        {
            var glyph = PlayerUiLayout.Rect(parent, name, x, y, w, h).gameObject.AddComponent<PlayerUiGlyph>();
            glyph.raycastTarget = false;
            glyph._shape = shape;
            glyph.color = tint;
            return glyph;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            if (_shape == Shape.Ring || _shape == Shape.Orbit)
            {
                AddRing(mesh, rect, .46f, 1.5f, color);
                AddRing(mesh, rect, .48f, 1, PlayerUiFrame.WithAlpha(color, color.a * .37f));
                AddRing(mesh, rect, .42f, 1, PlayerUiFrame.WithAlpha(color, color.a * .38f));
                return;
            }

            if (_shape == Shape.Disc || _shape == Shape.Capsule)
            {
                var radius = (_shape == Shape.Capsule ? Vector2.one * rect.height : rect.size) / 2;
                float shoulder = _shape == Shape.Capsule ? Mathf.Max(0, rect.width / 2 - radius.x) : 0;
                mesh.AddVert(rect.center, color, Vector2.zero);
                for (int i = 0; i < 64; i++)
                {
                    float angle = (i + .5f) * Mathf.PI * 2 / 64;
                    float xDirection = Mathf.Sin(angle);
                    var edge = Vector2.Scale(new Vector2(xDirection, Mathf.Cos(angle)), radius);
                    edge.x += Mathf.Sign(xDirection) * shoulder;
                    mesh.AddVert(rect.center + edge, color, Vector2.zero);
                    mesh.AddTriangle(0, i + 1, (i + 1) % 64 + 1);
                }
                return;
            }

            if (_shape == Shape.SoftLight)
            {
                AddSoftLight(mesh, rect);
                return;
            }

            var center = rect.center;
            float x = rect.width * .5f, y = rect.height * .5f;
            if (_shape == Shape.Arrow)
            {
                mesh.AddVert(center + Vector2.up * y, color, Vector2.zero);
                mesh.AddVert(center + new Vector2(x, -y), color, Vector2.zero);
                mesh.AddVert(center + new Vector2(0, -y * .45f), color, Vector2.zero);
                mesh.AddVert(center + new Vector2(-x, -y), color, Vector2.zero);
                mesh.AddTriangle(0, 1, 2);
                mesh.AddTriangle(0, 2, 3);
                return;
            }

            mesh.AddVert(center + new Vector2(0, y), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(x, 0), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(0, -y), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(-x, 0), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }

        private void AddSoftLight(VertexHelper mesh, Rect rect)
        {
            const int steps = 40;
            const int bands = 8;
            mesh.AddVert(rect.center, color, Vector2.zero);
            for (int band = 1; band <= bands; band++)
            {
                float radius = (float)band / bands;
                var tint = PlayerUiFrame.WithAlpha(color, color.a * (1 - radius) * (1 - radius));
                for (int i = 0; i < steps; i++)
                {
                    float angle = i * Mathf.PI * 2 / steps;
                    var unit = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    mesh.AddVert(rect.center + Vector2.Scale(unit, rect.size * (.5f * radius)), tint, Vector2.zero);
                    int outer = 1 + (band - 1) * steps;
                    int next = (i + 1) % steps;
                    if (band == 1) mesh.AddTriangle(0, outer + i, outer + next);
                    else
                    {
                        mesh.AddTriangle(outer - steps + i, outer + i, outer + next);
                        mesh.AddTriangle(outer - steps + i, outer + next, outer - steps + next);
                    }
                }
            }
        }

        private static void AddRing(VertexHelper mesh, Rect rect, float radius, float line, Color tint)
        {
            const int steps = 72;
            var start = mesh.currentVertCount;
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Mathf.PI * 2 / steps;
                var radial = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                var edge = Vector2.Scale(radial, rect.size * radius);
                mesh.AddVert(rect.center + edge, tint, Vector2.zero);
                mesh.AddVert(rect.center + edge - radial * line, tint, Vector2.zero);
                int a = start + 2 * i, b = start + 2 * ((i + 1) % steps);
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
