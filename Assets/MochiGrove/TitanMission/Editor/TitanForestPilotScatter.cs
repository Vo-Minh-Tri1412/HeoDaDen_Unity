using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Integration;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static readonly Rect Clearing = new Rect(1980, 4716, 60, 44);
        private static readonly Rect Grove = new Rect(1990, 4766, 48, 40);
        private static readonly Rect Snowbelt = new Rect(2050, 4832, 88, 64);
        private static readonly Vector2 SmallTree = new Vector2(2027, 4780);
        private static readonly Vector2 LargeTree = new Vector2(2017, 4784);
        private static readonly Vector2[][] OpenRoutes =
        {
            new[] { new Vector2(2002,4769), new Vector2(2020,4774), new Vector2(2037,4775) },
            new[] { new Vector2(2019,4796), new Vector2(2031,4796), new Vector2(2050,4794) },
            new[] { new Vector2(2110,4850), new Vector2(2090,4860), new Vector2(2070,4877), new Vector2(2052,4886) },
            new[] { new Vector2(2065,4771), new Vector2(2071.515f,4777.515f), new Vector2(2088.485f,4794.485f), new Vector2(2095,4801) }
        };

        private static void PlaceTrees(ForestPilotTerrain terrain, GameObject[] root, Vector2[][] paths,
            GameObject[] models, List<string> report)
        {
            var accepted = new List<ForestPilotTreeCandidate>
            {
                new ForestPilotTreeCandidate(ForestPilotTree.PilotStableId, "B", SmallTree, 2.75f),
                new ForestPilotTreeCandidate("v004/04_06/B-large-01", "B", LargeTree, 3.5f)
            };
            CreateTrunk(accepted[0], 0, 7.1f, .35f, true);
            CreateTrunk(accepted[1], 1, 9.3f, .58f, false);

            IEnumerable<ForestPilotTreeCandidate> candidates = File.ReadLines(ForestRoot + "/TreeCandidates.csv").Skip(1)
                .Select(line =>
                {
                    var fields = line.Split(',');
                    if (fields.Length != 9) throw new InvalidDataException("Invalid staging tree row.");
                    return (Thin: fields[2] == "Thin", Value: new ForestPilotTreeCandidate(fields[0], fields[1],
                        new Vector2(float.Parse(fields[5], Invariant), float.Parse(fields[6], Invariant)),
                        float.Parse(fields[8], Invariant)));
                }).Where(row => row.Thin || row.Value.Zone == "B").Select(row => row.Value);
            foreach (var candidate in candidates)
            {
                Vector2 p = candidate.Point;
                bool snow = candidate.Zone is not ("A" or "B");
                Vector3 bottom = terrain.Ground(p.x, p.y, out var normal);
                float pathSpace = Distance(p, paths);
                float waterSpace = terrain.WaterDistance(p);
                if (normal.y < .865f || pathSpace < 3f || waterSpace < 7 ||
                    Distance(p, OpenRoutes) < 2f ||
                    accepted.Any(other => Vector2.Distance(other.Point, p) < Mathf.Max(4, .85f * (candidate.Crown + other.Crown))))
                    continue;
                float scale = Mathf.Lerp(.84f, 1.11f, ForestPilotTerrain.Noise(p, 16, 82));
                var marker = Spawn(models[(snow ? 2 : 0) + (candidate.Id[candidate.Id.Length-1] % 2)], root[terrain.Tile(p.x)].transform,
                    candidate.Id, bottom, Angle(p), scale);
                float radius = Crown(marker);
                if (!float.IsFinite(radius) || radius <= .1f || accepted.Any(other => Vector2.Distance(other.Point, p) <
                    Mathf.Max(4, .80f * (radius + other.Crown))))
                { UnityEngine.Object.DestroyImmediate(marker); continue; }
                accepted.Add(new ForestPilotTreeCandidate(candidate.Id, candidate.Zone, p, radius));
                AddReceipt(candidate.Id, bottom, radius);
            }
            if (accepted.Count(value => value.Zone == "B") < 5 || accepted.Count(value => value.Zone != "A" && value.Zone != "B") < 3)
                throw new InvalidDataException("Pilot clearance removed too many trees. Recheck prefab extents and staging choices.");

            void CreateTrunk(ForestPilotTreeCandidate data, int prefab, float height, float radius, bool canFall)
            {
                Vector3 support = terrain.Ground(data.Point);
                var pivot = new GameObject(data.Id);
                pivot.transform.SetParent(root[terrain.Tile(data.Point.x)].transform, false);
                pivot.transform.position = support;
                var mesh = Spawn(models[prefab], pivot.transform, "Model", support, 0, height / (prefab == 0 ? 7.3f : 7.1f));
                var capsule = pivot.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = radius;
                capsule.height = height * .76f;
                capsule.center = new Vector3(0, capsule.height * .5f, 0);
                if (canFall)
                {
                    var behaviour = pivot.AddComponent<ForestPilotTree>();
                    String(behaviour, "treeId", data.Id);
                    Set(behaviour, "pivot", pivot.transform);
                    Set(behaviour, "trunk", capsule);
                    Fields(behaviour, spec => spec.FindProperty("trunkLength").floatValue = capsule.height - capsule.radius);
                    Mask(behaviour, "blockers", 1 << BlockerLayer);
                }
                float actualCrown = Crown(mesh);
                accepted[canFall ? 0 : 1] = new ForestPilotTreeCandidate(data.Id, data.Zone, data.Point, actualCrown);
                AddReceipt(data.Id, support, actualCrown);
            }

            void AddReceipt(string id, Vector3 point, float radius) => report.Add(FormattableString.Invariant(
                $"{id},{terrain.Tile(point.x)+4},6,{point.x:F4},{point.y:F4},{point.z:F4},{radius:F3},authored,0,placed"));
        }

        private static void PlaceUnderstory(ForestPilotTerrain terrain, GameObject[] root, Vector2[][] paths, GameObject[] models)
        {
            Scatter(Clearing, "A", 2.3f, .34f, false);
            Scatter(Grove, "B", 2.2f, .58f, false);
            Scatter(Snowbelt, "Snow", 2.85f, .33f, true);
            Scatter(new Rect(2059, 4765, 43, 42), "Bank", 2.25f, .24f, false);

            // Two fixed IDs reserve recognizable objects for the gameplay test. Other rocks only dress the banks.
            var cliff = new Vector2(2066.1f, 4794.8f);
            Prop(models[10], "v004/05_06/east-cliff", cliff, .88f, 37, 43, .54f);
            Prop(models[7], "v004/05_06/bridge-cairn", new Vector2(2090.607f,4796.607f), .55f, 64, 8, .11f);
            Prop(models[8], "v004/04_06/log-01", new Vector2(2011.4f, 4791.6f), 1.22f, -32);
            Prop(models[9], "v004/04_06/stump-01", new Vector2(2016.2f, 4799.5f), 1, 60);
            Prop(models[7], "v004/05_06/bank-rock-01", new Vector2(2098.8f, 4787.5f), 1.7f, 31);
            Prop(models[7], "v004/05_06/bank-rock-02", new Vector2(2067.6f, 4777.4f), 1.2f, 80);
            Prop(models[7], "v004/05_06/bank-rock-03", new Vector2(2088.8f, 4802.2f), 1.5f, 14);
            Prop(models[10], "v004/04_06/grove-rock-spine", new Vector2(1981, 4781), 1.38f, 78, 55, .81f);
            Prop(models[10], "v004/04_06/grove-rock-foot", new Vector2(1986.5f, 4780), .77f, 113, 68, .63f);
            Prop(models[10], "v004/04_06/grove-rock-back", new Vector2(1977, 4782), 1.15f, 53, 59, .82f);
            Prop(models[10], "v004/05_06/snow-rock-spine", new Vector2(2068, 4875), 1.23f, 112, 56, .95f);
            Prop(models[10], "v004/05_06/snow-rock-overlap", new Vector2(2070.8f, 4876.1f), .77f, 105, 66, .77f);
            Prop(models[7], "v004/05_06/snow-rock-foot", new Vector2(2065, 4872), 2.2f, 47, 13, .41f);
            Prop(models[8], "v004/05_06/snow-log", new Vector2(2075, 4878), 1.35f, -53, 0, .11f);
            Prop(models[10], "v004/05_06/high-slope-rock", new Vector2(2145, 4857), 1.28f, 98, 61, 1.04f);
            Prop(models[7], "v004/05_06/high-slope-aside", new Vector2(2141.7f, 4856), 2.06f, 70, 12, .39f);

            void Scatter(Rect area, string name, float spacing, float density, bool snow)
            {
                int x0 = Mathf.FloorToInt(area.xMin / spacing), z0 = Mathf.FloorToInt(area.yMin / spacing);
                int x1 = Mathf.CeilToInt(area.xMax / spacing), z1 = Mathf.CeilToInt(area.yMax / spacing);
                for (int z = z0; z < z1; z++)
                    for (int x = x0; x < x1; x++)
                    {
                        var point = new Vector2((x + ForestPilotTerrain.Hash(x,z,206)) * spacing, (z + ForestPilotTerrain.Hash(x,z,207)) * spacing);
                        if (!area.Contains(point)) continue;
                        float water = terrain.WaterDistance(point);
                        if (water < .49f || (name == "Bank" && water > 5.0f)) continue;
                        var support = terrain.Ground(point.x, point.y, out var normal);
                        terrain.Surfaces(point, out float snowSample, out float rockSample);
                        float slope = Mathf.SmoothStep(0, 1, (normal.y - .88f) / .098f);
                        float noise = ForestPilotTerrain.Noise(point, 16, 321) * .64f +
                            ForestPilotTerrain.Noise(point, 4.5f, 325) * .36f;
                        float pathsWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.12f, 3.15f, Distance(point, paths)));
                        float bankWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 3.6f, water));
                        float vegetation = (1 - .83f * snowSample) * (1 - .88f * rockSample) *
                            Mathf.Clamp01(density * (noise * 1.7f + .22f) * slope * pathsWeight * bankWeight);
                        float select = ForestPilotTerrain.Hash(x,z,209);
                        if (select > vegetation) continue;
                        bool shrub = !snow && name is ("A" or "B") && select < vegetation * .085f &&
                            Distance(point, OpenRoutes) > 2.4f && (point-SmallTree).sqrMagnitude > 7;
                        int model = shrub ? 4 : snow || ForestPilotTerrain.Hash(x,z,213) > .72f ? 6 : 5;
                        float scale = shrub ? Mathf.Lerp(.35f, .67f, ForestPilotTerrain.Hash(x,z,210)) :
                            Mathf.Lerp(.34f, .93f, ForestPilotTerrain.Hash(x,z,210));
                        Spawn(models[model], root[terrain.Tile(point.x)].transform, $"{name}_{x}_{z}", support, Angle(point), scale);
                    }
            }

            void Prop(GameObject template, string id, Vector2 at, float scale, float heading, float tilt = 0, float sink = 0)
            {
                Vector3 support = terrain.Ground(at) - Vector3.up*sink;
                var item = Spawn(template, root[terrain.Tile(at.x)].transform, id, support, heading, scale);
                item.transform.rotation *= Quaternion.Euler(0,0,tilt);
                if (template != models[10]) return;
                var bounds = BoundsOf(item.GetComponentsInChildren<Renderer>());
                var blockingVolume = new GameObject("Solid rock");
                blockingVolume.transform.SetPositionAndRotation(bounds.center - Vector3.up*.13f, Quaternion.identity);
                blockingVolume.transform.SetParent(item.transform, true);
                blockingVolume.AddComponent<BoxCollider>().size = Vector3.Scale(bounds.size, new Vector3(.68f,.91f,.68f));
            }
        }

        private static void PlaceGroveUnderstory(ForestPilotTerrain terrain, GameObject[] cells, Vector2[][] paths,
            GameObject[] models)
        {
            const float spacing = 2.85f;
            for (int z = Mathf.FloorToInt(4759/spacing); z < 4845/spacing; ++z)
                for (int x = Mathf.FloorToInt(1972/spacing); x < 2053/spacing; ++x)
                {
                    var point = new Vector2((x+ForestPilotTerrain.Hash(x,z,770))*spacing,
                        (z+ForestPilotTerrain.Hash(x,z,771))*spacing);
                    var support = terrain.Ground(point.x,point.y,out var normal);
                    float density = ForestCore(point);
                    if (density < .21f || normal.y < .87f || Clearing.Contains(point) || Distance(point, paths) < 2.6f ||
                        Distance(point, OpenRoutes) < 2.7f || (point - SmallTree).sqrMagnitude < 10 ||
                        ForestPilotTerrain.Hash(x, z, 775) > density * .91f) continue;
                    float mix = ForestPilotTerrain.Hash(x, z, 780);
                    int prototype = mix < .22f ? 0 : mix < .33f ? 1 : mix < .68f ? 2 : mix < .91f ? 3 : 4;
                    float scale = Mathf.Lerp(.68f, 1.32f, ForestPilotTerrain.Hash(x, z, 781));
                    Spawn(models[prototype], cells[terrain.Tile(point.x)].transform,
                        $"Grove understory {x},{z}", support, Angle(point), scale);
                }
        }

        private static float Distance(Vector2 point, Vector2[][] lines)
        {
            float minimum = float.PositiveInfinity;
            foreach (var line in lines) minimum = Mathf.Min(minimum, ForestPilotTerrain.Distance(point, line));
            return minimum;
        }

        private static float Angle(Vector2 point) =>
            ForestPilotTerrain.Hash(Mathf.FloorToInt(point.x * 16), Mathf.FloorToInt(point.y * 16), 242) * 360;

        private static float Crown(GameObject tree)
        {
            var a = BoundsOf(tree.GetComponentsInChildren<Renderer>());
            return Mathf.Max(a.extents.x, a.extents.z);
        }

        private static GameObject Spawn(GameObject prefab, Transform parent, string id, Vector3 bottom, float yaw, float scale)
        {
            var placement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            placement.name = id;
            placement.transform.SetPositionAndRotation(bottom, Quaternion.Euler(0,yaw,0));
            placement.transform.localScale = Vector3.one * scale;
            return placement;
        }
    }
}
