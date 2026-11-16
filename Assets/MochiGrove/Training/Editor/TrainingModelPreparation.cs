using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Training.Editor
{
    public static class TrainingModelPreparation
    {
        public static void ImportAndValidate()
        {
            const string source = "SourceArt/Vendor/TrainingKnight/1.0.0/model.glb";
            const string expected = "6578e04a8a4a0fae7e44e54d3e9230f0e92a33e67923588850bbc2dd631c3008";
            if (!File.Exists(source) || TrainingAssetFiles.Hash(source) != expected)
                throw new InvalidOperationException("Verified canonical knight source is missing or changed.");
            TrainingAssetFiles.EnsureFolder(Path.GetDirectoryName(TrainingAssetFiles.ModelPath));
            if (!File.Exists(TrainingAssetFiles.ModelPath)) File.Copy(source, TrainingAssetFiles.ModelPath);
            if (TrainingAssetFiles.Hash(TrainingAssetFiles.ModelPath) != expected)
                throw new InvalidOperationException("Authored model changed; do not overwrite it.");
            AssetDatabase.ImportAsset(TrainingAssetFiles.ModelPath, ImportAssetOptions.ForceSynchronousImport);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(TrainingAssetFiles.ModelPath);
            if (model == null) throw new InvalidOperationException("glTFast did not produce a model prefab.");
            var assets = AssetDatabase.LoadAllAssetsAtPath(TrainingAssetFiles.ModelPath);
            var meshes = assets.OfType<Mesh>().ToArray();
            if (meshes.Length == 0 || meshes.Any(mesh => !mesh.HasVertexAttribute(VertexAttribute.Tangent)))
                throw new InvalidOperationException("Imported model is missing meshes/tangents.");
            var clips = assets.OfType<AnimationClip>().ToArray();
            foreach (string required in new[] { "Idle", "Walk", "Run", "Attack", "Jump" })
                if (!clips.Any(clip => clip.name == required && !clip.legacy && clip.length > 0))
                    throw new InvalidOperationException("Missing usable Mecanim clip: " + required);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                var skinned = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skinned.Length == 0 || skinned[0].bones.Length < 20) throw new InvalidOperationException("Humanoid skeleton missing.");
                var bones = skinned[0].bones;
                var walk = clips.Single(clip => clip.name == "Walk");
                walk.SampleAnimation(instance, 0);
                var before = bones.Select(bone => bone.localRotation).ToArray();
                walk.SampleAnimation(instance, walk.length * 0.5f);
                float rotation = 0;
                for (int i = 0; i < bones.Length; ++i) rotation = Mathf.Max(rotation, Quaternion.Angle(before[i], bones[i].localRotation));
                if (rotation < 0.1f) throw new InvalidOperationException("Walk clip did not animate the imported skeleton.");
                TrainingAssetFiles.WriteEvidence("model-import.json", JsonUtility.ToJson(new TrainingModelReport(expected,
                    meshes.Length, bones.Length, clips.Select(clip => clip.name).ToArray(), rotation), true));
                Debug.Log("[TrainingModel] Native mesh/tangent/clip/bone sampling gate passed.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            AssetDatabase.SaveAssets();
        }
    }
}
