using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayerUiMenuBackdrop : MaskableGraphic
    {
        private const int Divisions = 28;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = GetPixelAdjustedRect();
            for (int y = 0; y <= Divisions; y++)
            for (int x = 0; x <= Divisions; x++)
            {
                var uv = new Vector2((float)x / Divisions, (float)y / Divisions);
                var point = bounds.min + Vector2.Scale(bounds.size, uv);
                float violet = Wash(uv, .67f, .81f, .49f, .34f);
                float pink = Wash(uv, .26f, .18f, .41f, .26f);
                float cool = Wash(uv, .88f, .12f, .32f, .29f);
                var shade = new Color32((byte)(13 + 19 * violet + 20 * pink),
                    (byte)(9 + 11 * violet + 6 * pink + 4 * cool),
                    (byte)(19 + 24 * violet + 14 * pink + 14 * cool), 255);
                mesh.AddVert(point, shade, uv);
                if (x == 0 || y == 0) continue;
                int index = y * (Divisions + 1) + x;
                mesh.AddTriangle(index - Divisions - 2, index - 1, index);
                mesh.AddTriangle(index - Divisions - 2, index, index - Divisions - 1);
            }
        }

        private static float Wash(Vector2 uv, float x, float y, float width, float height)
        {
            var delta = new Vector2((uv.x - x) / width, (uv.y - y) / height);
            return Mathf.Exp(-2 * delta.sqrMagnitude);
        }
    }
}
