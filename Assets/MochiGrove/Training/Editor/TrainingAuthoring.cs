using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace MochiGrove.Training.Editor
{
    public static class TrainingAuthoring
    {
        public static void Reference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new InvalidOperationException("Missing serialized contract: " + field);
            property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
        }
        public static GameObject Node(string name, Transform parent, Vector3 position)
        {
            var node = new GameObject(name); if (parent != null) node.transform.SetParent(parent, false);
            node.transform.localPosition = position; return node;
        }
        public static GameObject Primitive(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool collision)
        {
            var node = GameObject.CreatePrimitive(type); node.name = name; node.transform.SetParent(parent, false);
            node.transform.localPosition = position; node.transform.localScale = scale;
            node.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>());
            return node;
        }
        public static GameObject Prefab(string path, Func<GameObject> create)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            if (File.Exists(path)) throw new IOException("Preserve the incompatible asset at " + path);
            TrainingAssetFiles.EnsureFolder(Path.GetDirectoryName(path));
            var root = create();
            try { return PrefabUtility.SaveAsPrefabAsset(root, path) ?? throw new IOException("Prefab save failed."); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        public static Material Material(string name, Color colour, bool unlit = false)
        {
            return TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/Materials/" + name + ".mat", () =>
            {
                var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("Required URP shader missing.");
                var material = new Material(shader) { name = name };
                material.SetColor("_BaseColor", colour);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
                return material;
            });
        }
    }
}
