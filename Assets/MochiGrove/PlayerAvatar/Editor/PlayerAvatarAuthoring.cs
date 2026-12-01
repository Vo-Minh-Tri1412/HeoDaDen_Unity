using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MochiGrove.PlayerAvatar.Editor
{
    public static class PlayerAvatarAuthoring
    {
        public const string Output = "Assets/MochiGrove/PlayerAvatar/Authoring";
        private const string LitShader = "Universal Render Pipeline/Lit";

        [MenuItem("MochiGrove/Player Avatar/Build Foundation Visual Assets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Output))
                AssetDatabase.CreateFolder("Assets/MochiGrove/PlayerAvatar", "Authoring");

            var shader = Shader.Find(LitShader);
            if (!shader)
                throw new InvalidOperationException($"Missing {LitShader} shader for avatar materials.");

            var wool = MakeMaterial("Wool", shader, new Color(.22f, .065f, .33f), 0f, .2f);
            wool.SetFloat("_Cull", (float)CullMode.Off);
            var trim = MakeMaterial("RoseGold", shader, new Color(.88f, .47f, .32f), .52f, .36f);
            var band = MakeMaterial("DarkLining", shader, new Color(.10f, .047f, .16f), 0f, .26f);
            var stone = MakeMaterial("PodiumStone", shader, new Color(.10f, .072f, .17f), .25f, .48f);
            var steel = MakeMaterial("BladeSteel", shader, new Color(.51f, .72f, .84f), .46f, .45f);
            var light = MakeMaterial("PodiumInlay", shader, new Color(.8f, .13f, .48f), .2f, .56f);
            light.EnableKeyword("_EMISSION");
            light.SetColor("_EmissionColor", new Color(.64f, .08f, .38f));
            EditorUtility.SetDirty(light);
            EditorUtility.SetDirty(wool);

            Save("FieldCoat", root =>
            {
                Part(root, "Mantle", Cape(), wool, Vector3.zero);
                Part(root, "ShoulderClasp", Loft("ShoulderClasp", 4,
                    new Vector3(0f, -.037f, 0f), new Vector3(.043f, 0f, .022f),
                    new Vector3(0f, .037f, 0f)), trim, new Vector3(0f, .035f, .184f));
                Part(root, "LeftShoulder", Loft("LeftShoulder", 10,
                    new Vector3(.108f, -.005f, .141f), new Vector3(.111f, .035f, .145f),
                    new Vector3(0f, .105f, 0f)), wool, new Vector3(-.185f, 0f, -.058f));
                Part(root, "RightShoulder", Loft("RightShoulder", 10,
                    new Vector3(.108f, -.005f, .141f), new Vector3(.111f, .035f, .145f),
                    new Vector3(0f, .105f, 0f)), wool, new Vector3(.185f, 0f, -.058f));
            });

            Save("WoolCap", root =>
            {
                var center = new Vector3(0f, 0f, .023f);
                Part(root, "Crown", Loft("Crown", 12,
                    new Vector3(.125f, .11f, .148f), new Vector3(.136f, .166f, .148f),
                    new Vector3(.105f, .206f, .12f), new Vector3(0f, .242f, 0f)), wool, center);
                Part(root, "Fold", Loft("Fold", 12,
                    new Vector3(.131f, .105f, .151f), new Vector3(.142f, .131f, .156f),
                    new Vector3(.135f, .158f, .157f)), band, center);
            });

            Save("TrainingBlade", root =>
            {
                root.transform.SetLocalPositionAndRotation(new Vector3(0f, .063f, 0f), Quaternion.Euler(90f, 0f, 0f));
                Part(root, "Grip", Cylinder("Grip", .028f, .16f, 10), band, Vector3.zero);
                Part(root, "Pommel", Cylinder("Pommel", .033f, .033f, 8), trim, Vector3.down * .093f);
                Part(root, "Guard", Loft("Guard", 4,
                    new Vector3(.115f, -.018f, .03f), new Vector3(.135f, .002f, .035f),
                    new Vector3(.108f, .022f, .028f), new Vector3(0f, .023f, 0f)), trim, Vector3.up * .087f);
                Part(root, "Blade", Loft("Blade", 4,
                    new Vector3(.061f, 0f, .017f), new Vector3(.063f, .1f, .017f),
                    new Vector3(.034f, .565f, .012f), new Vector3(0f, .68f, 0f)), steel, Vector3.up * .107f);
            });

            Save("PreviewPodium", root =>
            {
                Part(root, "Base", Cylinder("Base", .58f, .095f, 32), stone, Vector3.down * .055f);
                Part(root, "Inlay", Cylinder("Inlay", .575f, .014f, 32), light, Vector3.down * .031f);
                Part(root, "Top", Cylinder("Top", .542f, .032f, 32), stone, Vector3.down * .018f);
            });
            AssetDatabase.SaveAssets();
        }

        private static Mesh Cape()
        {
            const int columns = 12;
            var widths = new[] { .245f, .288f, .337f, .372f, .385f };
            var depths = new[] { -.135f, -.204f, -.278f, -.354f, -.415f };
            var heights = new[] { .096f, -.11f, -.365f, -.615f, -.786f };
            var vertices = new Vector3[heights.Length * (columns + 1)];
            var triangles = new int[(heights.Length - 1) * columns * 6];
            int next = 0;
            for (int row = 0; row < heights.Length; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    float side = column * 2f / columns - 1f;
                    float fold = Mathf.Cos(side * Mathf.PI * 3f) * .023f * (1f + row * .16f);
                    float taper = row == heights.Length - 1 ? side * side * .13f : 0f;
                    int index = row * (columns + 1) + column;
                    vertices[index] = new Vector3(
                        side * widths[row], heights[row] + taper, depths[row] + side * side * .062f + fold);
                    if (row != 0 && column != 0)
                    {
                        int above = index - columns - 1;
                        triangles[next++] = above;
                        triangles[next++] = index - 1;
                        triangles[next++] = above - 1;
                        triangles[next++] = above;
                        triangles[next++] = index;
                        triangles[next++] = index - 1;
                    }
                }
            }
            return MeshFrom("Mantle", vertices, triangles);
        }

        private static Mesh Cylinder(string name, float radius, float height, int sides) => Loft(name, sides,
            new Vector3(0f, -height / 2f, 0f), new Vector3(radius, -height / 2f, radius),
            new Vector3(radius, height / 2f, radius), new Vector3(0f, height / 2f, 0f));

        // Every row holds its two radii (X/Z) and its elevation (Y).
        private static Mesh Loft(string name, int sides, params Vector3[] rows)
        {
            var vertices = new Vector3[rows.Length * sides];
            var triangles = new int[(rows.Length - 1) * sides * 6];
            int next = 0;
            for (int row = 0; row < rows.Length; row++)
            {
                for (int side = 0; side < sides; side++)
                {
                    float angle = Mathf.PI * 2f * side / sides;
                    int index = row * sides + side;
                    vertices[index] = new Vector3(Mathf.Cos(angle) * rows[row].x, rows[row].y,
                        Mathf.Sin(angle) * rows[row].z);
                    if (row == 0)
                        continue;

                    int neighbor = row * sides + (side + 1) % sides;
                    triangles[next++] = index - sides;
                    triangles[next++] = index;
                    triangles[next++] = neighbor - sides;
                    triangles[next++] = neighbor - sides;
                    triangles[next++] = index;
                    triangles[next++] = neighbor;
                }
            }
            return MeshFrom(name, vertices, triangles);
        }

        private static Mesh MeshFrom(string name, Vector3[] vertices, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material MakeMaterial(string name, Shader shader, Color color, float metallic, float smoothness)
        {
            var path = $"{Output}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Part(GameObject root, string name, Mesh mesh, Material material, Vector3 position)
        {
            var path = $"{Output}/{root.name}_{name}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved)
            {
                EditorUtility.CopySerialized(mesh, saved);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            else
            {
                saved = mesh;
                AssetDatabase.CreateAsset(saved, path);
            }

            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            child.transform.localPosition = position;
            child.AddComponent<MeshFilter>().sharedMesh = saved;
            child.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void Save(string name, Action<GameObject> populate)
        {
            var previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(name);
                SceneManager.MoveGameObjectToScene(root, previewScene);
                populate(root);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Output}/{name}.prefab", out bool success);
                if (!success)
                    throw new InvalidOperationException($"Unable to save the {name} avatar prefab.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
    }
}
