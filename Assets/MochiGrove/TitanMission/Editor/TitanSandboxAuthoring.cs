using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.World.Editor;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string Root = "Assets/MochiGrove/TitanMission";
        private const string Content = Root + "/Content";
        private const string SandboxContent = Content + "/Sandbox";
        private const string SandboxScene = SandboxContent + "/TheBlueSandbox.unity";
        private const string IslandAssets = "Assets/MochiGrove/World/Generated/v004";
        private const string ThermalAssets = "Assets/MochiGrove/Environment/Authoring/";
        private const int BlockerLayer = 0;
        private const int ActorLayer = 2;

        [MenuItem("MochiGrove/The Blue/Open v004 Sandbox")]
        public static void OpenSandbox()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SandboxScene);
        }

        public static void BuildSandboxWindows()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_TITAN_PLAYER_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("Set an absolute MOCHI_TITAN_PLAYER_OUTPUT.");
            WorldPlayerBuild.BuildScene(output, SandboxScene, "HeoDaDenTheBlueSandbox.exe");
        }

        private static Vector3 GroundAt(IslandDefinition island, Vector2 point)
        {
            var ground = new Vector3(point.x, 0, point.y);
            if (!island.TryGetCell(ground, out var cell)) throw new InvalidDataException("Outside v004: " + point);
            var terrain = Required<TerrainData>($"{IslandAssets}/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset");
            var basePoint = island.CellOrigin(cell);
            ground.y = basePoint.y + terrain.GetInterpolatedHeight((point.x - basePoint.x) / (float)island.CellSize,
                (point.y - basePoint.z) / (float)island.CellSize);
            return ground;
        }

        private static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.position = position;
            return node;
        }

        private static GameObject Primitive(Transform parent, string name, PrimitiveType primitive, Vector3 point, Vector3 size, Material mat, bool collision)
        {
            var node = GameObject.CreatePrimitive(primitive);
            node.name = name;
            node.transform.SetParent(parent, false);
            node.transform.position = point;
            node.transform.localScale = size;
            node.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collision) Object.DestroyImmediate(node.GetComponent<Collider>());
            return node;
        }

        private static void Set(Object target, string field, Object value) => Fields(target, s => s.FindProperty(field).objectReferenceValue = value);
        private static void String(Object target, string field, string value) => Fields(target, s => s.FindProperty(field).stringValue = value);
        private static void Mask(Object target, string field, int mask) => Fields(target, s => s.FindProperty(field).intValue = mask);
        private static void Array<T>(Object obj, string field, IReadOnlyList<T> values) where T : Object => Fields(obj, s =>
        {
            var array = s.FindProperty(field);
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; ++i) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
        private static void Fields(Object obj, Action<SerializedObject> change)
        {
            var serialized = new SerializedObject(obj);
            change(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static T Required<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) is T asset && asset ? asset : throw new InvalidOperationException("Missing asset " + path);
    }
}
