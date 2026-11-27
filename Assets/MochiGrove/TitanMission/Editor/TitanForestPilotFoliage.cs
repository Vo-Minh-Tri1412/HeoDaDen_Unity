using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static readonly Vector2[] BroadleafGroves =
        {
            new(1904, 4694), new(1952, 4720), new(1916, 4808), new(1975, 4836),
            new(2000, 4790), new(2041, 4786), new(2060, 4679), new(2148, 4656),
            new(2131, 4735), new(2208, 4775), new(2246, 4814), new(2275, 4714),
            new(1856, 4735), new(1863, 4838), new(1927, 4871), new(1883, 4606)
        };

        private static readonly Vector2[] PineGroves =
        {
            new(1962, 4912), new(1925, 4954), new(2007, 4952), new(2050, 4880),
            new(2082, 4894), new(2139, 4881), new(2173, 4865), new(2164, 4930),
            new(2093, 4965), new(2026, 5016), new(2238, 4913), new(2200, 4984)
        };

        private static readonly Vector2[] ForestCoreCenters =
        {
            new(1988,4777), new(2009,4776), new(1993,4791), new(1987,4812),
            new(2006,4804), new(2010,4825), new(2033,4809), new(2046,4788),
            new(2029,4769), new(1978,4799)
        };

        private static float ForestCore(Vector2 point)
        {
            float coverage = Cluster(point, ForestCoreCenters, new Vector2(22,19));
            return coverage * Mathf.Lerp(.78f,1.06f,ForestPilotTerrain.Noise(point, 11, 714));
        }

        private static void PaintLandscapeFoliage(ForestPilotTerrain landscape, IslandDefinition island,
            Vector2[][] paths, GameObject[] treePrefabs, Vector2[] protectedPoints, List<string> placement, List<Object> shared)
        {
            var grass = BakeDetailGrass("Meadow grass", new Color(.30f,.50f,.18f), .47f);
            var frost = BakeDetailGrass("Rime grass", new Color(.55f,.64f,.70f), .33f);
            var shade = BakeDetailGrass("Forest grass", new Color(.14f,.28f,.13f), .43f);
            shared.AddRange(new[] { grass, frost, shade });
            var trees = new List<TreeInstance>[] { new(), new() };
            var allTrees = new List<(Vector2 Point, float Radius)>();
            foreach (string row in placement.Skip(1))
            {
                var columns = row.Split(',');
                allTrees.Add((new Vector2(float.Parse(columns[3], Invariant), float.Parse(columns[5], Invariant)),
                    float.Parse(columns[6], Invariant)));
            }

            var modelBounds = treePrefabs.Select(prefab => BoundsOf(prefab.GetComponent<LODGroup>().GetLODs()[0].renderers)).ToArray();
            if (modelBounds.Any(bounds => bounds.size.y < 1f))
                throw new InvalidDataException("At least one forest prototype has no usable canopy bounds.");

            // Fill canopy centers first. The overview grid has a lower acceptance rate and a wider gap.
            ScatterCanopy(new Rect(1958,4755,104,97), 3.25f, true, 235);
            ScatterCanopy(new Rect(1795,4550,540,510), 6.25f, false, 870);

            void ScatterCanopy(Rect area, float spacing, bool core, int limit)
            {
                int placed = 0;
                for (int j = Mathf.FloorToInt(area.yMin / spacing); j < area.yMax / spacing && placed < limit; ++j)
                    for (int i = Mathf.FloorToInt(area.xMin / spacing); i < area.xMax / spacing && placed < limit; ++i)
                    {
                        int salt = core ? 245 : 0;
                        var point = new Vector2((i + ForestPilotTerrain.Hash(i,j,611+salt))*spacing,
                            (j + ForestPilotTerrain.Hash(i,j,612+salt))*spacing);
                        if (!area.Contains(point)) continue;
                        float heart = ForestCore(point);
                        if ((core && heart < .24f) || (!core && heart > .36f)) continue;
                        var support = landscape.Ground(point.x,point.y,out var normal);
                        if (normal.y < .855f || landscape.WaterDistance(point) < 7 || Distance(point,paths) < 3.75f ||
                            Distance(point,OpenRoutes) < 3.1f ||
                            protectedPoints.Any(pin => (pin-point).sqrMagnitude < (core ? 23 : 77))) continue;
                        if (Rise(point,new Vector2(2013,4748),new Vector2(43,32)) > .40f) continue;
                        if (core && (Clearing.Contains(point) ||
                            (point - new Vector2(2003.3f,4772.2f)).sqrMagnitude < 12.25f ||
                            (point - new Vector2(2001f,4795f)).sqrMagnitude < 6.25f)) continue;

                        float snow = SnowCover(point,normal.y);
                        float pine = Cluster(point,PineGroves,new Vector2(41,34))*Smooth(snow,.21f,.67f);
                        float broad = Cluster(point,BroadleafGroves,new Vector2(38,31))*(1-Smooth(snow,.26f,.8f));
                        float coverage = core ? Mathf.Lerp(.59f,.97f,heart) :
                            Mathf.Max(pine,broad)*Mathf.Lerp(.35f,1.22f,ForestPilotTerrain.Noise(point,23,622));
                        if (ForestPilotTerrain.Hash(i,j,624+salt)>coverage) continue;
                        float lineage = ForestPilotTerrain.Hash(i,j,631+salt);
                        float lineagePatch = .66f*lineage + .34f*ForestPilotTerrain.Noise(point,24,751);
                        int prototype = !core && pine > broad
                            ? (lineage < .5f ? 2 : 3)
                            : lineagePatch < .21f ? 4
                            : lineagePatch < .43f ? 5
                            : lineagePatch < .62f ? 0
                            : lineagePatch < .78f ? 1 : 6;

                        float size = ForestPilotTerrain.Hash(i,j,628+salt);
                        float width = Mathf.Lerp(core ? .98f : .73f, core ? 1.44f : 1.37f, size);
                        if (core && prototype == 6) width *= .85f;
                        float height = Mathf.Lerp(.78f,1.26f,size) *
                            Mathf.Lerp(.92f,1.05f,ForestPilotTerrain.Hash(i,j,633+salt));
                        float radius = Mathf.Max(modelBounds[prototype].extents.x,modelBounds[prototype].extents.z)*width;
                        float gap = core ? .45f : .82f;
                        if (allTrees.Any(other => Vector2.Distance(other.Point,point) <
                            Mathf.Max(core ? 2.75f : 4.1f,gap*(other.Radius + radius)))) continue;

                        int tile = landscape.Tile(point.x);
                        var origin = island.CellOrigin(ForestTileCoordinates[tile]);
                        var dimensions = landscape.Data(tile).size;
                        trees[tile].Add(new TreeInstance
                        {
                            position = new Vector3((support.x-origin.x)/dimensions.x,
                                (support.y-origin.y)/dimensions.y,(support.z-origin.z)/dimensions.z),
                            rotation = ForestPilotTerrain.Hash(i,j,630+salt)*Mathf.PI*2,
                            prototypeIndex = prototype,
                            widthScale = width,
                            heightScale = height,
                            color = Color.white,
                            lightmapColor = Color.white
                        });
                        placed++;
                        allTrees.Add((point,radius));
                        placement.Add(FormattableString.Invariant(
                            $"{(core ? "core" : "terrain")}-{i}-{j},{tile+4},6,{point.x:F4},{support.y:F4},{point.y:F4},{radius:F3},{treePrefabs[prototype].name},{modelBounds[prototype].size.y*height:F3},{(core ? "core" : "fringe")}"));
                    }
            }

            string receipt = System.Environment.GetEnvironmentVariable("MOCHI_FOREST_VEGETATION_RECEIPT");
            var lines = new List<string> { "tile,native_tree_count,grass_instances,rime_instances,shade_grass_instances,detail_resolution" };
            for (int tile = 0; tile < 2; ++tile)
            {
                var data = landscape.Data(tile);
                data.treePrototypes = treePrefabs.Select(prefab => new TreePrototype { prefab = prefab, bendFactor = 0 }).ToArray();
                data.SetTreeInstances(trees[tile].ToArray(), true);
                data.RefreshPrototypes();

                const int resolution = 1024;
                data.SetDetailResolution(resolution, 16);
                data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                var green = Detail(grass, 271104);
                var rime = Detail(frost, 271115);
                if (!green.Validate(out var errors)) throw new InvalidDataException("Grass detail: " + errors);
                if (!rime.Validate(out errors)) throw new InvalidDataException("Rime detail: " + errors);
                var shadeGrass = Detail(shade, 271126);
                if (!shadeGrass.Validate(out errors)) throw new InvalidDataException("Forest detail: " + errors);
                data.detailPrototypes = new[] { green, rime, shadeGrass };
                var greens = new int[resolution,resolution];
                var rimes = new int[resolution,resolution];
                var shades = new int[resolution,resolution];
                int greenCount = 0, rimeCount = 0, shadeCount = 0;
                var from = Xz(island.CellOrigin(ForestTileCoordinates[tile]));
                float sample = data.size.x / resolution;
                int minX = Mathf.Max(0, Mathf.FloorToInt((1800-from.x)/sample));
                int maxX = Mathf.Min(resolution, Mathf.CeilToInt((2340-from.x)/sample));
                int minZ = Mathf.Max(0, Mathf.FloorToInt((4560-from.y)/sample));
                int maxZ = Mathf.Min(resolution, Mathf.CeilToInt((5040-from.y)/sample));
                for (int z = minZ; z < maxZ; ++z)
                    for (int x = minX; x < maxX; ++x)
                    {
                        var point = from + new Vector2((x+.5f)*sample, (z+.5f)*sample);
                        float water = Smooth(landscape.WaterDistance(point), 1.8f, 6.0f);
                        if (water <= 0) continue;
                        var normal = data.GetInterpolatedNormal((x+.5f)/resolution, (z+.5f)/resolution);
                        float slope = Smooth(normal.y, .87f, .970f);
                        if (slope <= 0) continue;
                        float path = Smooth(Distance(point, paths), 1.25f, 4.25f);
                        if (path <= 0) continue;
                        float rich = ForestPilotTerrain.Noise(point, 16, 641) * .62f +
                            ForestPilotTerrain.Noise(point, 4.5f, 642) * .38f;
                        float cover = HeightEnvelope(point) * path * water * slope *
                            Mathf.Lerp(.18f,1.15f,Smooth(rich, .22f,.66f));
                        float snow = SnowCover(point, normal.y);
                        float frostLine = snow + (ForestPilotTerrain.Noise(point, 11, 646)-.5f)*.13f;
                        int common = Mathf.RoundToInt(cover * 44 * (1 - Smooth(frostLine,.32f,.70f)));
                        int frosted = Mathf.RoundToInt(cover * 24 * Smooth(frostLine,.36f,.83f) *
                            Mathf.Lerp(.44f, 1.0f, ForestPilotTerrain.Noise(point,31,643)));
                        int shaded = Mathf.RoundToInt(common * Smooth(ForestCore(point), .12f, .78f));
                        greens[z,x] = common - shaded;
                        rimes[z,x] = frosted;
                        shades[z,x] = shaded;
                        greenCount += common - shaded;
                        rimeCount += frosted;
                        shadeCount += shaded;
                    }
                data.SetDetailLayer(0, 0, 0, greens);
                data.SetDetailLayer(0, 0, 1, rimes);
                data.SetDetailLayer(0, 0, 2, shades);
                EditorUtility.SetDirty(data);
                lines.Add(FormattableString.Invariant($"{tile+4:00}_06,{trees[tile].Count},{greenCount},{rimeCount},{shadeCount},{resolution}"));
            }
            int coreStems = placement.Count(row => row.EndsWith(",core",StringComparison.Ordinal));
            if (coreStems < 60 || trees.Sum(group => group.Count) < 220)
                throw new InvalidDataException($"Canopy output is below the pilot density: {coreStems} core stems.");
            if (!string.IsNullOrEmpty(receipt)) File.WriteAllLines(receipt, lines);
        }

        private static float Cluster(Vector2 point, Vector2[] centers, Vector2 radius)
        {
            float result = 0;
            foreach (var center in centers) result = Mathf.Max(result, Rise(point, center, radius));
            return result;
        }

        private static DetailPrototype Detail(GameObject blade, int seed) => new DetailPrototype
        {
            prototype = blade,
            usePrototypeMesh = true,
            useInstancing = true,
            renderMode = DetailRenderMode.VertexLit,
            noiseSeed = seed,
            minHeight = .56f,
            maxHeight = 1.18f,
            minWidth = .75f,
            maxWidth = 1.3f,
            alignToGround = .17f,
            positionJitter = .92f,
            noiseSpread = .12f,
            healthyColor = Color.white,
            dryColor = Color.white
        };

        private static GameObject BakeDetailGrass(string name, Color tint, float height)
        {
            string path = $"{ForestArt}/{name}.prefab";
            string meshPath = $"{ForestArt}/{name}.asset";
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var uv = new List<Vector2>();
            var normals = new List<Vector3>();
            const int blades = 6;
            for (int blade = 0; blade < blades; ++blade)
            {
                float yaw = blade * 137.508f * Mathf.Deg2Rad;
                var length = Vector3.Lerp(Vector3.up, new Vector3(Mathf.Cos(yaw),1.8f,Mathf.Sin(yaw)).normalized, .78f);
                var lean = length * (height * Mathf.Lerp(.49f,.94f, ForestPilotTerrain.Hash(blade, 0, 651)));
                var sideways = new Vector3(-Mathf.Sin(yaw),0,Mathf.Cos(yaw)) *
                    Mathf.Lerp(.010f,.029f, ForestPilotTerrain.Hash(blade, 1, 652));
                var origin = new Vector3(Mathf.Cos(yaw),-.055f,Mathf.Sin(yaw)) * .19f;
                int first = vertices.Count;
                vertices.Add(origin-sideways);
                vertices.Add(origin+sideways);
                Vector3 mid = origin + lean*.65f + Vector3.up*(height*.12f);
                vertices.Add(mid-sideways*.56f);
                vertices.Add(mid+sideways*.50f);
                vertices.Add(origin+lean);
                indices.AddRange(new[] { first,first+1,first+2, first+1,first+3,first+2, first+2,first+3,first+4 });
                float palette = ForestPilotTerrain.Hash(blade, 2, 664);
                uv.AddRange(new[] { new Vector2(palette,0), new Vector2(palette,0), new Vector2(palette,.62f),
                    new Vector2(palette,.62f), new Vector2(palette,1) });
                var facing = new Vector3(Mathf.Cos(yaw)*.35f,.92f,Mathf.Sin(yaw)*.35f).normalized;
                for (int vertex = 0; vertex < 5; ++vertex) normals.Add(facing);
            }
            var fresh = new Mesh { name = name };
            fresh.SetVertices(vertices);
            fresh.SetTriangles(indices,0);
            fresh.SetUVs(0,uv);
            fresh.SetNormals(normals);
            fresh.RecalculateBounds();
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh) { EditorUtility.CopySerialized(fresh,mesh); Object.DestroyImmediate(fresh); }
            else { mesh = fresh; AssetDatabase.CreateAsset(mesh,meshPath); }

            string materialPath = $"{ForestArt}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(material,materialPath);
            }
            material.enableInstancing = true;
            material.SetFloat("_Cull", 0);
            material.SetTexture("_BaseMap", DetailPalette(name,tint));
            material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_Smoothness", .14f);
            EditorUtility.SetDirty(material);
            var prototype = new GameObject(name);
            try
            {
                prototype.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = prototype.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return PrefabUtility.SaveAsPrefabAsset(prototype,path);
            }
            finally { Object.DestroyImmediate(prototype); }
        }

        private static Texture2D DetailPalette(string name, Color tint)
        {
            string path = $"{ForestArt}/{name} tones.asset";
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            const int size = 16;
            if (!palette)
            {
                palette = new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                { name = name + " tones", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                AssetDatabase.CreateAsset(palette,path);
            }
            var gradient = new Color[size*size];
            for (int y = 0; y < size; ++y)
                for (int x = 0; x < size; ++x)
                {
                    float season = 1 - Mathf.Abs(x / (size-1f) - .55f);
                    Color root = Color.Lerp(tint * .59f,tint * .81f, season);
                    Color tip = Color.Lerp(tint,Color.Lerp(tint, new Color(.81f,.83f,.57f), .34f), season*.7f);
                    var shade = Color.Lerp(root,tip,Mathf.SmoothStep(0,1,(float)y/(size-1)));
                    gradient[y*size+x] = new Color(shade.r,shade.g,shade.b,1);
                }
            palette.SetPixels(gradient);
            palette.Apply(true,false);
            EditorUtility.SetDirty(palette);
            return palette;
        }
    }
}
