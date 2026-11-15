using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class OdinAuthoringTests
    {
        private string directory;
        private WorldImportSettings settings;
        private TerrainSurfacePalette palette;
        private Material material;

        [SetUp]
        public void SetUp()
        {
            directory = "Assets/MochiGrove/World/Authoring/OdinTest_" + Guid.NewGuid().ToString("N");
            WorldAssetFiles.EnsureFolder(directory);
            settings = ScriptableObject.CreateInstance<WorldImportSettings>();
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("revision").stringValue = Path.GetFileName(directory);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var original = AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>(WorldAssetFiles.AuthoringRoot + "/SurfacePalette.asset");
            palette = ScriptableObject.CreateInstance<TerrainSurfacePalette>();
            material = new Material(original.TerrainMaterial);
            AssetDatabase.CreateAsset(material, directory + "/Terrain.mat");
            var definitions = new List<TerrainSurfaceDefinition>();
            foreach (var surface in original.Surfaces)
            {
                var layer = UnityEngine.Object.Instantiate(surface.Template);
                layer.name = surface.Id;
                AssetDatabase.CreateAsset(layer, directory + "/" + surface.Id + ".terrainlayer");
                definitions.Add(new TerrainSurfaceDefinition(surface.Id, layer));
            }
            palette.Configure(material, definitions);
            AssetDatabase.CreateAsset(palette, directory + "/Palette.asset");
        }

        [TearDown]
        public void TearDown()
        {
            if (settings != null) UnityEngine.Object.DestroyImmediate(settings);
            AssetDatabase.DeleteAsset(directory); // Exact GUID-named fixture directory created in SetUp.
        }

        [Test]
        public void SurfaceVariantAppendsNativeSerializedDataAndRejectsDuplicateIds()
        {
            int before = palette.Surfaces.Count;
            string paletteGuid = AssetDatabase.AssetPathToGUID(directory + "/Palette.asset");
            var variant = WorldSurfaceVariants.Create(settings, palette, "Meadow", "MeadowLocal");
            Assert.That(palette.Surfaces.Count, Is.EqualTo(before + 1));
            Assert.That(palette.GetSurface("MeadowLocal").Template, Is.SameAs(variant));
            Assert.That(variant.diffuseTexture, Is.SameAs(palette.GetSurface("Meadow").Template.diffuseTexture));
            Assert.That(AssetDatabase.AssetPathToGUID(directory + "/Palette.asset"), Is.EqualTo(paletteGuid));
            Assert.Throws<InvalidOperationException>(() => WorldSurfaceVariants.Create(settings, palette, "Meadow", "MeadowLocal"));
            Assert.That(palette.Surfaces.Count, Is.EqualTo(before + 1));
        }

        [Test]
        public void CellFingerprintChangesOnlyForSurfacesTheCellUses()
        {
            // Existing world assets are read only; all edited templates belong to this fixture.
            var coordinate = new Vector2Int(4, 4);
            string before = TerrainAuthoringState.Fingerprint(settings, palette, coordinate);
            var snow = palette.GetSurface("Snow").Template;
            snow.tileSize += Vector2.one;
            WorldAssetFiles.Save(snow);
            Assert.That(TerrainAuthoringState.Fingerprint(settings, palette, coordinate), Is.EqualTo(before));
            var meadow = palette.GetSurface("Meadow").Template;
            meadow.tileSize += Vector2.one;
            WorldAssetFiles.Save(meadow);
            Assert.That(TerrainAuthoringState.Fingerprint(settings, palette, coordinate), Is.Not.EqualTo(before));
        }

        [Test]
        public void ReceiptRefreshDoesNotBlessUnselectedAuthoredEdits()
        {
            string temp = Path.Combine(Path.GetTempPath(), "OdinReceipt_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                string a = Path.Combine(temp, "selected.txt").Replace('\\', '/');
                string b = Path.Combine(temp, "unselected.txt").Replace('\\', '/');
                File.WriteAllText(a, "a"); File.WriteAllText(b, "b");
                string originalB = GeneratedAssetLedger.Hash(b);
                string receipt = Path.Combine(temp, "receipt.json");
                File.WriteAllText(receipt, new JObject { ["files"] = new JArray(
                    new JObject { ["path"] = a, ["sha256"] = GeneratedAssetLedger.Hash(a) },
                    new JObject { ["path"] = b, ["sha256"] = originalB }) }.ToString());
                File.WriteAllText(a, "updated selected"); File.WriteAllText(b, "artist edit outside selection");
                GeneratedAssetLedger.RefreshFiles(receipt, temp, new[] { a });
                var result = JObject.Parse(File.ReadAllText(receipt));
                Assert.That((string)result["files"].First(item => (string)item["path"] == b)["sha256"], Is.EqualTo(originalB));
                Assert.Throws<InvalidOperationException>(() => GeneratedAssetLedger.RequireUnchanged(receipt));
                Assert.That(File.ReadAllText(b), Is.EqualTo("artist edit outside selection"));
            }
            finally { Directory.Delete(temp, true); }
        }
    }
}
