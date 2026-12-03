using System;
using MochiGrove.Environment.Integration;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class ReactiveMaterialMapTests
    {
        [Test]
        public void TreeIndexLookupRejectsAReorderedPrototypeOrReplacedTerrainData()
        {
            var wood = ScriptableObject.CreateInstance<ReactiveMaterialProfile>();
            var rock = ScriptableObject.CreateInstance<ReactiveMaterialProfile>();
            var forest = new TerrainData();
            var other = new TerrainData();
            var terrain = Terrain.CreateTerrainGameObject(forest);
            var tree = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var trunk = new GameObject("Nested tree variant");
                trunk.transform.SetParent(tree.transform);
                var treeMap = trunk.AddComponent<ReactiveMaterialMap>();
                treeMap.Configure(wood, Array.Empty<ReactiveRendererSlots>());
                var rockMap = stone.AddComponent<ReactiveMaterialMap>();
                rockMap.Configure(rock, Array.Empty<ReactiveRendererSlots>());
                forest.treePrototypes = new[] { new TreePrototype { prefab = tree }, new TreePrototype { prefab = stone } };

                var prototypes = terrain.AddComponent<ReactiveTerrainPrototypeMap>();
                prototypes.Configure(forest, new[] { treeMap, rockMap }, Array.Empty<ReactiveMaterialMap>());

                Assert.That(prototypes.TreeProfile(0, tree), Is.SameAs(wood));
                Assert.That(prototypes.TreeProfile(1, stone), Is.SameAs(rock));
                Assert.That(prototypes.TreeProfile(0, stone), Is.Null);
                terrain.GetComponent<Terrain>().terrainData = other;
                Assert.That(prototypes.TreeProfile(0, tree), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(terrain);
                Object.DestroyImmediate(forest);
                Object.DestroyImmediate(other);
                Object.DestroyImmediate(tree);
                Object.DestroyImmediate(stone);
                Object.DestroyImmediate(wood);
                Object.DestroyImmediate(rock);
            }
        }
    }
}
