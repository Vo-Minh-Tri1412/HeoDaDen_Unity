using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public sealed class TerrainAlbedoSampler : IDisposable
    {
        private readonly Dictionary<Texture2D, Texture2D> copies = new Dictionary<Texture2D, Texture2D>();

        public Color Sample(TerrainLayer layer, float localX, float localZ)
        {
            var source = layer.diffuseTexture;
            if (source == null) throw new InvalidOperationException("Terrain layer has no albedo: " + layer.name);
            if (!copies.TryGetValue(source, out var copy))
            {
                var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var previous = RenderTexture.active;
                try
                {
                    Graphics.Blit(source, target);
                    RenderTexture.active = target;
                    copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true)
                    { wrapMode = source.wrapMode, filterMode = FilterMode.Bilinear };
                    copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                    copy.Apply(false, false);
                    copies.Add(source, copy);
                }
                finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); }
            }
            Color colour = copy.GetPixelBilinear((localX + layer.tileOffset.x) / layer.tileSize.x,
                (localZ + layer.tileOffset.y) / layer.tileSize.y);
            Vector4 minimum = layer.diffuseRemapMin, scale = layer.diffuseRemapMax - minimum;
            return new Color(colour.r * scale.x + minimum.x, colour.g * scale.y + minimum.y,
                colour.b * scale.z + minimum.z, 1);
        }

        public void Dispose()
        {
            foreach (var copy in copies.Values) UnityEngine.Object.DestroyImmediate(copy);
            copies.Clear();
        }
    }
}
