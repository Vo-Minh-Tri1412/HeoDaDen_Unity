using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
namespace MochiGrove.Training.Editor
{
    public static class TrainingAudioSetup
    {
        public static void PrepareCandidates()
        {
            var mixer = Mixer();
            var profile = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/AudioPalette.asset", () =>
            {
                var value = ScriptableObject.CreateInstance<TrainingAudioProfile>();
                TrainingAuthoring.Reference(value, "footstep", Clip("footstep00.ogg", false));
                TrainingAuthoring.Reference(value, "woodImpact", Clip("impactWood_heavy_000.ogg", false));
                TrainingAuthoring.Reference(value, "music", Clip("a_place_i_call_home.ogg", true));
                TrainingAuthoring.Reference(value, "sfxGroup", mixer.FindMatchingGroups("SFX").Single());
                TrainingAuthoring.Reference(value, "musicGroup", mixer.FindMatchingGroups("Music").Single());
                return value; // approvedForRuntime intentionally remains false until listening review.
            });
            var scene = EditorSceneManager.OpenScene(TrainingAssetFiles.ScenePath, OpenSceneMode.Single);
            var entry = scene.GetRootGameObjects().Select(root => root.GetComponent<TrainingEntry>()).Single(item => item != null);
            var serialized = new SerializedObject(entry);
            if (serialized.FindProperty("audioPresenter").objectReferenceValue == null)
            {
                var root = TrainingAuthoring.Node("TrainingAudio", entry.transform, Vector3.zero);
                var presenter = root.AddComponent<TrainingAudioPresenter>();
                TrainingAuthoring.Reference(presenter, "profile", profile);
                TrainingAuthoring.Reference(presenter, "music", Source(root.transform, "Music", false));
                TrainingAuthoring.Reference(presenter, "footsteps", Source(root.transform, "Footsteps", true));
                TrainingAuthoring.Reference(presenter, "impacts", Source(root.transform, "Impacts", true));
                TrainingAuthoring.Reference(entry, "audioPresenter", presenter);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the audio binding.");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[TrainingAudio] CC0 candidates imported, SFX/Music mixer groups prepared. Runtime approval remains disabled; listening review is pending.");
        }
        private static AudioSource Source(Transform parent, string name, bool spatial)
        {
            var audio = TrainingAuthoring.Node(name, parent, Vector3.zero).AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = spatial ? 1 : 0; audio.minDistance = 1; audio.maxDistance = 30; return audio;
        }
        private static AudioClip Clip(string name, bool music)
        {
            string source = "SourceArt/TrainingSources/" + name, target = TrainingAssetFiles.Root + "/Art/Audio/" + name;
            TrainingAssetFiles.EnsureFolder(Path.GetDirectoryName(target));
            if (!File.Exists(target)) File.Copy(source, target);
            if (TrainingAssetFiles.Hash(source) != TrainingAssetFiles.Hash(target)) throw new InvalidOperationException("Audio source changed: " + name);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(target);
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = 0.85f;
            importer.defaultSampleSettings = settings; importer.forceToMono = !music; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(target);
        }
        private static AudioMixer Mixer()
        {
            string path = TrainingAssetFiles.Authoring + "/TrainingAudio.mixer";
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (existing != null)
            {
                if (existing.FindMatchingGroups("Music").Length != 1 || existing.FindMatchingGroups("SFX").Length != 1)
                    throw new InvalidOperationException("Preserve the authored mixer; Music and SFX groups are required.");
                return existing;
            }
            // Unity's own mixer asset factory is Editor-internal. Pin/check exact native methods instead of writing mixer YAML.
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType("UnityEditor.Audio.AudioMixerController", false)).FirstOrDefault(value => value != null)
                ?? throw new InvalidOperationException("Unity Editor audio asset factory unavailable.");
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic;
            var create = type.GetMethod("CreateMixerControllerAtPath", flags | BindingFlags.Static, null, new[] { typeof(string) }, null)
                ?? throw new InvalidOperationException("Mixer factory signature changed.");
            var mixer = (AudioMixer)create.Invoke(null, new object[] { path });
            var master = type.GetProperty("masterGroup", flags | BindingFlags.Instance)?.GetValue(mixer)
                ?? throw new InvalidOperationException("Mixer master group API unavailable.");
            var newGroup = type.GetMethod("CreateNewGroup", flags | BindingFlags.Instance, null, new[] { typeof(string), typeof(bool) }, null);
            var attach = type.GetMethods(flags | BindingFlags.Instance).Single(method => method.Name == "AddChildToParent" && method.GetParameters().Length == 2);
            if (newGroup == null) throw new InvalidOperationException("Mixer group factory unavailable.");
            foreach (string name in new[] { "Music", "SFX" }) attach.Invoke(mixer, new[] { newGroup.Invoke(mixer, new object[] { name, false }), master });
            EditorUtility.SetDirty(mixer); AssetDatabase.SaveAssets(); return mixer;
        }
    }
}
