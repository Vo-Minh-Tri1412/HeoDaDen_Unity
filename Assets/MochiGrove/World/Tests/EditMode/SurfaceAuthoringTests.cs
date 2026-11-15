using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class SurfaceAuthoringTests
    {
        [Test]
        public void PaletteUpdatePreservesAuthoredWeightsAndTerrainGuid()
        {
            string directory = "Assets/MochiGrove/World/Generated/Validation_" + Guid.NewGuid().ToString("N");
            WorldAssetFiles.EnsureFolder(directory);
            var settings = ScriptableObject.CreateInstance<WorldImportSettings>();
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("generatedDirectory").stringValue = directory;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var texture = new Texture2D(2, 2);
            var material = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            var a = new TerrainLayer { name = "a", diffuseTexture = texture, tileSize = Vector2.one * 17 };
            var b = new TerrainLayer { name = "b", diffuseTexture = texture, tileSize = Vector2.one * 23 };
            AssetDatabase.CreateAsset(texture, directory + "/Texture.asset");
            AssetDatabase.CreateAsset(a, directory + "/a.terrainlayer");
            AssetDatabase.CreateAsset(b, directory + "/b.terrainlayer");
            var palette = ScriptableObject.CreateInstance<TerrainSurfacePalette>();
            palette.Configure(material, new List<TerrainSurfaceDefinition> { new TerrainSurfaceDefinition("a", a), new TerrainSurfaceDefinition("b", b) });
            var data = new TerrainData { heightmapResolution = 33, alphamapResolution = 16, size = new Vector3(128, 100, 128) };
            AssetDatabase.CreateAsset(data, directory + "/Paint.asset");
            data.terrainLayers = new[] { a, b };
            var weights = new float[16, 16, 2];
            for (int z = 0; z < 16; z++) for (int x = 0; x < 16; x++)
            { weights[z, x, 0] = (x + z + 1) / 32f; weights[z, x, 1] = 1 - weights[z, x, 0]; }
            data.SetAlphamaps(0, 0, weights);
            var before = data.GetAlphamaps(0, 0, 16, 16);
            string guid = AssetDatabase.AssetPathToGUID(directory + "/Paint.asset");
            var ground = Terrain.CreateTerrainGameObject(data);
            ground.transform.position = new Vector3(-128, 0, 128);
            var cell = ground.AddComponent<WorldCell>();
            cell.Configure(new Vector2Int(3, 4), ground.GetComponent<Terrain>(), ground.GetComponent<TerrainCollider>(), new[] { "a", "b" });
            try
            {
                TerrainPaletteUpdater.ApplyCell(settings, palette, cell);
                var after = data.GetAlphamaps(0, 0, 16, 16);
                CollectionAssert.AreEqual(before, after);
                Assert.That(AssetDatabase.AssetPathToGUID(directory + "/Paint.asset"), Is.EqualTo(guid));
                Assert.That(data.terrainLayers[0].tileOffset, Is.EqualTo(new Vector2(-128, 128)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ground);
                UnityEngine.Object.DestroyImmediate(settings); UnityEngine.Object.DestroyImmediate(palette);
                UnityEngine.Object.DestroyImmediate(material);
                AssetDatabase.DeleteAsset(directory); // Exact test-created GUID directory only.
            }
        }

        [Test]
        public void GeneratedReceiptRejectsManualChangesWithoutOverwritingThem()
        {
            string directory = Path.Combine(Path.GetTempPath(), "WorldIslandGuard_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string file = Path.Combine(directory, "authored.txt");
                File.WriteAllText(file, "original");
                string receipt = Path.Combine(directory, "receipt.json");
                File.WriteAllText(receipt, "{\"files\":[{\"path\":" + Newtonsoft.Json.JsonConvert.SerializeObject(file) + ",\"sha256\":\"" + GeneratedAssetLedger.Hash(file) + "\"}]}");
                File.WriteAllText(file, "artist edit");
                Assert.Throws<InvalidOperationException>(() => GeneratedAssetLedger.RequireUnchanged(receipt));
                Assert.That(File.ReadAllText(file), Is.EqualTo("artist edit"));
            }
            finally { Directory.Delete(directory, true); }
        }
    }
}
