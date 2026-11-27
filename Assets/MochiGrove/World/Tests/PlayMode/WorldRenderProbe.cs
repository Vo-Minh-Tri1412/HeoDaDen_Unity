using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.World.Tests.PlayMode
{
    public static class WorldRenderProbe
    {
        public static void RenderAndCheck(Camera camera)
        {
            Assert.That(camera, Is.Not.Null);
            var target = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new RenderPipeline.StandardRequest { destination = target };
                Assert.That(RenderPipeline.SupportsRenderRequest(camera, request), Is.True,
                    "A supported active SRP is required for the render validation gate.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                pixels.Apply();
                int magenta = 0;
                foreach (var color in pixels.GetPixels32())
                    if (color.r > 200 && color.b > 200 && color.g < 60) ++magenta;
                Assert.That(magenta, Is.LessThan(128 * 128 / 20), "Rendered frame contains too much error-shader magenta.");
                string evidence = System.Environment.GetEnvironmentVariable("MOCHI_EVIDENCE_DIR");
                if (!string.IsNullOrEmpty(evidence))
                    File.WriteAllBytes(Path.Combine(evidence, "World-" + TestContext.CurrentContext.Test.Name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                target.Release();
                UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(target);
            }
        }
    }
}
