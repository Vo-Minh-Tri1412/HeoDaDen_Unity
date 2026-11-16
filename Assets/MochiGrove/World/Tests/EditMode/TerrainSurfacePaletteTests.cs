using System;
using System.Collections.Generic;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class TerrainSurfacePaletteTests
    {
        [Test]
        public void DeclaredTerrainContractDoesNotRequireAnActiveRenderLoop()
        {
            string previousPipeline = Shader.globalRenderPipeline;
            var material = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            var texture = new Texture2D(2, 2);
            var layer = new TerrainLayer { diffuseTexture = texture, tileSize = Vector2.one };
            var palette = ScriptableObject.CreateInstance<TerrainSurfacePalette>();
            try
            {
                Shader.globalRenderPipeline = string.Empty;
                Assert.That(material.shader.isSupported, Is.True);
                Assert.DoesNotThrow(() => palette.Configure(material,
                    new List<TerrainSurfaceDefinition> { new TerrainSurfaceDefinition("cold-editor", layer) }));
            }
            finally
            {
                Shader.globalRenderPipeline = previousPipeline;
                UnityEngine.Object.DestroyImmediate(palette);
                UnityEngine.Object.DestroyImmediate(layer);
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(material);
            }
        }

        [TestCase("Universal Render Pipeline/Terrain/Lit", true)]
        [TestCase("Universal Render Pipeline/Lit", false)]
        public void MaterialMustUseTerrainContract(string shaderName, bool supported)
        {
            var shader = Shader.Find(shaderName);
            Assert.That(shader, Is.Not.Null, "The project render-pipeline dependency is missing.");
            var material = new Material(shader);
            var texture = new Texture2D(2, 2);
            var layer = new TerrainLayer { diffuseTexture = texture, tileSize = Vector2.one };
            var palette = ScriptableObject.CreateInstance<TerrainSurfacePalette>();
            try
            {
                var surfaces = new List<TerrainSurfaceDefinition> { new TerrainSurfaceDefinition("test", layer) };
                if (supported) Assert.DoesNotThrow(() => palette.Configure(material, surfaces));
                else Assert.Throws<InvalidOperationException>(() => palette.Configure(material, surfaces));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(palette);
                UnityEngine.Object.DestroyImmediate(layer);
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(material);
            }
        }
    }
}
