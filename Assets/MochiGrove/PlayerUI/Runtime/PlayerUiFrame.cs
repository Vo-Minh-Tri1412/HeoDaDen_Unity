using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayerUiFrame : MaskableGraphic
    {
        private Color _edge;
        private Color _glow;
        private float _cut = 10;
        private bool _tab;
        private float _gloss, _focus;

        internal void Style(Color fill, Color edge, Color glow, float cut, bool tab = false, float gloss = 0, float focus = 0)
        {
            if (color == fill && _edge == edge && _glow == glow && _cut == cut && _tab == tab && _gloss == gloss && _focus == focus) return;
            color = fill;
            _edge = edge;
            _glow = glow;
            _cut = cut;
            _tab = tab;
            _gloss = gloss;
            _focus = focus;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = GetPixelAdjustedRect();
            if (r.width <= 0 || r.height <= 0) return;
            AddFill(mesh, r);
            if (_glow.a > 0)
            {
                DrawGlow(mesh, r);
            }
            AddBorder(mesh, r, 0, 1.05f, _edge, _edge);
            if (_gloss > 0) DrawGloss(mesh, r);
            if (_focus > 0)
            {
                var focus = WithAlpha(new Color32(222, 204, 255, 255), _focus * .96f);
                AddBorder(mesh, r, -3, 1.05f, focus, focus);
            }
        }

        private Vector2 Corner(Rect r, int index, float outset)
        {
            float l = r.xMin - outset, h = r.yMax + outset;
            float x = r.xMax + outset, b = r.yMin - outset;
            float c = Mathf.Clamp(_cut + outset * .38f, 0, Mathf.Min(r.width, r.height) / 2);
            if (_tab)
            {
                switch (index)
                {
                    case 0: return new Vector2(l + c, h);
                    case 1: return new Vector2(x - c, h);
                    case 2: return new Vector2(x, b);
                    default: return new Vector2(l, b);
                }
            }

            switch (index)
            {
                case 0: return new Vector2(l + c, h);
                case 1: return new Vector2(x - c, h);
                case 2: return new Vector2(x, h - c);
                case 3: return new Vector2(x, b + c);
                case 4: return new Vector2(x - c, b);
                case 5: return new Vector2(l + c, b);
                case 6: return new Vector2(l, b + c);
                default: return new Vector2(l, h - c);
            }
        }

        private void AddFill(VertexHelper mesh, Rect bounds)
        {
            int sides = _tab ? 4 : 8;
            mesh.AddVert(bounds.center, color, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                var point = Corner(bounds, i, 0);
                float ramp = Mathf.InverseLerp(bounds.yMin, bounds.yMax, point.y);
                var tint = Color.Lerp(color * new Color(.57f, .52f, .65f, 1), color * new Color(1.25f, 1.2f, 1.3f, 1), ramp);
                mesh.AddVert(point, tint, Vector2.zero);
                mesh.AddTriangle(0, i + 1, (i + 1) % sides + 1);
            }
        }

        private void DrawGlow(VertexHelper mesh, Rect bounds)
        {
            const float band = 2;
            for (int i = 5; i > 0; i--)
            {
                float outside = (5 - i) / 5f;
                float inside = (6 - i) / 5f;
                AddBorder(mesh, bounds, i * band, band,
                    WithAlpha(_glow, _glow.a * outside * outside * .23f),
                    WithAlpha(_glow, _glow.a * inside * inside * .23f));
            }
            AddBorder(mesh, bounds, 0, 3, WithAlpha(_glow, _glow.a * .20f), Color.clear);
        }

        private void DrawGloss(VertexHelper mesh, Rect bounds)
        {
            float width = Mathf.Min(bounds.width * .58f, 114);
            float x = bounds.center.x + bounds.width * .07f;
            float y = _tab ? bounds.yMin + 1 : bounds.yMax - 1;
            var white = Color.Lerp(_glow, Color.white, .78f);
            AddHighlight(mesh, x, y, width, 8, WithAlpha(_glow, _gloss * .48f));
            AddHighlight(mesh, x, y, width * .66f, 3.3f, WithAlpha(white, _gloss * .88f));
            AddHighlight(mesh, x, y, width * .19f, 1.15f, WithAlpha(Color.white, _gloss * .99f));
        }

        private static void AddHighlight(VertexHelper mesh, float x, float y, float width, float height, Color tint)
        {
            const int segments = 24;
            int start = mesh.currentVertCount;
            var center = new Vector2(x, y);
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                var direction = new Vector2(Mathf.Sin(angle) * width * .5f, Mathf.Cos(angle) * height * .5f);
                mesh.AddVert(center + direction, WithAlpha(tint, 0), Vector2.zero);
                mesh.AddTriangle(start, start + i + 1, start + (i + 1) % segments + 1);
            }
        }

        private void AddBorder(VertexHelper mesh, Rect bounds, float offset, float width, Color outer, Color inner)
        {
            if (outer.a <= 0 && inner.a <= 0) return;
            int sides = _tab ? 4 : 8;
            int start = mesh.currentVertCount;
            for (int i = 0; i < sides; i++)
            {
                mesh.AddVert(Corner(bounds, i, offset), outer, Vector2.zero);
                mesh.AddVert(Corner(bounds, i, offset - width), inner, Vector2.zero);
                int a = start + i * 2;
                int b = start + (i + 1) % sides * 2;
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(a + 1, b, b + 1);
            }
        }

        internal static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
