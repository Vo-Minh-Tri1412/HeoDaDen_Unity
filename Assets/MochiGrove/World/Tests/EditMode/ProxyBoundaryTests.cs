using MochiGrove.World.Editor;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class ProxyBoundaryTests
    {
        [Test]
        public void CoarseProxyPreservesEveryHighResolutionBoundaryHeight()
        {
            var data = new TerrainData { heightmapResolution = 33, size = new Vector3(128, 100, 128) };
            var heights = new float[33, 33];
            for (int z = 0; z < 33; z++) for (int x = 0; x < 33; x++) heights[z, x] = ((x * 7 + z * 11) % 29) / 32f;
            data.SetHeights(0, 0, heights);
            var mesh = TerrainProxyMesh.Build(data, 9, 20);
            try
            {
                var vertices = mesh.vertices;
                for (int sample = 0; sample <= 32; sample++)
                    foreach (var edge in new[] { new Vector2(sample, 0), new Vector2(sample, 32), new Vector2(0, sample), new Vector2(32, sample) })
                    {
                        var expected = new Vector3(edge.x * 4, data.GetHeight((int)edge.x, (int)edge.y), edge.y * 4);
                        bool found = false;
                        foreach (var vertex in vertices) if ((vertex - expected).sqrMagnitude < 1e-6f) { found = true; break; }
                        Assert.That(found, Is.True, "Missing fine boundary sample: " + edge);
                    }
            }
            finally { Object.DestroyImmediate(mesh); Object.DestroyImmediate(data); }
        }
    }
}
