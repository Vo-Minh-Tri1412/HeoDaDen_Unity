using System.Linq;
using MochiGrove.PlayerMap.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.PlayerMap.Tests.EditMode
{
    public sealed class PlayerMapAssetTests
    {
        private const string AssetPath = "Assets/MochiGrove/PlayerMap/Authoring/IslandV004Map.asset";

        [Test]
        public void IslandAssetUsesPaddedGridAndNorthUpCoordinates()
        {
            var map = AssetDatabase.LoadAssetAtPath<PlayerMapDefinition>(AssetPath);
            Assert.That(map, Is.Not.Null);
            Assert.That(map.Texture.width, Is.EqualTo(2048));
            Assert.That(map.Texture.height, Is.EqualTo(2048));
            Assert.That(map.RiverOverlay.width, Is.EqualTo(map.Texture.width));
            Assert.That(map.RiverOverlay.height, Is.EqualTo(map.Texture.height));
            Assert.That(map.WorldBounds.width, Is.EqualTo(4096d * 16000 / 4032).Within(0.002));
            Vector2 center = map.WorldToUv(Vector3.zero);
            Assert.That(center.x, Is.EqualTo(0.5f).Within(0.000001f));
            Assert.That(center.y, Is.EqualTo(0.5f).Within(0.000001f));

            Vector3 position = new Vector3(300, 123, 500);
            Vector2 uv = map.WorldToUv(position);
            Assert.That(uv.x, Is.GreaterThan(0.5f));
            Assert.That(uv.y, Is.GreaterThan(uv.x));
            Assert.That(Vector3.Distance(map.UvToWorld(uv, position.y), position), Is.LessThan(0.002f));
            Assert.That(PlayerMapDefinition.CompassYawDegrees(Vector3.forward), Is.Zero);
            Assert.That(PlayerMapDefinition.CompassYawDegrees(Vector3.right), Is.EqualTo(90f).Within(0.001f));
            Assert.That(PlayerMapDefinition.CompassYawDegrees(Vector3.back), Is.EqualTo(180f).Within(0.001f));
            Assert.That(PlayerMapDefinition.CompassYawDegrees(Vector3.left), Is.EqualTo(270f).Within(0.001f));
        }

        [Test]
        public void RegionAndWaypointUsePublicMapData()
        {
            var map = AssetDatabase.LoadAssetAtPath<PlayerMapDefinition>(AssetPath);
            Assert.That(map, Is.Not.Null);
            Assert.That(map.RegionAt(new Vector3(0, 0, 4800))?.Id, Is.EqualTo("north"));
            Assert.That(map.BiomeAt(new Vector3(0, 0, 7900)), Is.EqualTo(MapBiome.Water));
            Assert.That(map.BiomeAt(new Vector3(0, 0, 9000)), Is.EqualTo(MapBiome.OutsideMap));
            Assert.That(map.PointsOfInterest.Select(point => point.Id), Is.SupersetOf(new[]
            {
                "central_plateau", "fossil_valley", "rime_pass", "alder_run", "timberline", "light_kingdom_gate"
            }));

            var state = new PlayerMapState();
            MapPointOfInterest point = map.PointsOfInterest[0];
            Assert.That(state.IsPoiVisible(point), Is.True);
            state.SetFilterVisible(MapFilter.Landmarks, false);
            Assert.That(state.IsPoiVisible(point), Is.False);
            Assert.That(state.IsFilterVisible(MapFilter.Regions), Is.True);
            Assert.That(state.TrySetWaypoint(map, point.WorldXZ), Is.True);
            Assert.That(state.TrySetWaypoint(map, new Vector2(9000, 0)), Is.False);
            Assert.That(state.WaypointXZ, Is.EqualTo(point.WorldXZ));
            Assert.That(PlayerMapDefinition.DistanceMeters(new Vector3(0, 500, 0), new Vector2(3, 4)), Is.EqualTo(5f));

            var otherSession = new PlayerMapState();
            Assert.That(otherSession.WaypointXZ, Is.Null);
            Assert.That(otherSession.IsPoiVisible(point), Is.True);
            state.ClearWaypoint();
            Assert.That(state.WaypointXZ, Is.Null);
        }
    }
}
