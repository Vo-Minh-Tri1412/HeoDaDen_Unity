using System;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using static MochiGrove.PlayerFoundation.Editor.FoundationContentAuthoring;

namespace MochiGrove.PlayerFoundation.Editor
{
    public static class FoundationAudioAuthoring
    {
        private const string ClipFolder = "Assets/MochiGrove/PlayerAudio/Clips/";
        private const string MixerPath = "Assets/MochiGrove/Training/Authoring/TrainingAudio.mixer";
        private const string ProfilePath = Content + "/FoundationSfx.asset";

        public static void Wire()
        {
            const string path = FoundationSceneAuthoring.ScenePath;
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(path).isLoaded)
                throw new InvalidOperationException("Close the Foundation demo before wiring its SFX.");

            var profile = PrepareProfile();
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var host = scene.GetRootGameObjects().Select(root => root.GetComponent<PlayerFoundationHost>())
                    .Single(component => component);
                if (!Attach(host, profile)) return;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Foundation SFX wiring.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        internal static FoundationAudioProfile PrepareProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<FoundationAudioProfile>(ProfilePath);
            if (existing) return existing;

            var mixer = Required<AudioMixer>(MixerPath);
            var profile = ScriptableObject.CreateInstance<FoundationAudioProfile>();
            Fields(profile, fields =>
            {
                Ref(fields, "sfxGroup", mixer.FindMatchingGroups("SFX").Single(group => group.name == "SFX"));
                Ref(fields, "footstep", Clip("footstep"));
                Ref(fields, "iceCast", Clip("ice-cast"));
                Ref(fields, "iceImpact", Clip("ice-impact"));
                Ref(fields, "eat", Clip("eat"));
                Ref(fields, "drink", Clip("drink"));
                Ref(fields, "equip", Clip("equip"));
                Ref(fields, "menuOpen", Clip("menu-open"));
                Ref(fields, "menuClose", Clip("menu-close"));
                Ref(fields, "confirm", Clip("confirm"));
            });
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            return profile;
        }

        public static void PrepareBundledClips()
        {
            string[] keys = { "footstep", "ice-cast", "ice-impact", "eat", "drink", "equip", "menu-open", "menu-close", "confirm" };
            foreach (string key in keys) Clip(key);
        }

        internal static bool Attach(PlayerFoundationHost host, FoundationAudioProfile profile)
        {
            if (new SerializedObject(host).FindProperty("audioPresenter").objectReferenceValue) return false;
            var root = new GameObject("Foundation SFX");
            root.transform.SetParent(host.transform, false);
            var presenter = root.AddComponent<FoundationAudioPresenter>();
            const int worldVoiceCount = 8;
            var world = new AudioSource[worldVoiceCount];
            for (int i = 0; i < world.Length; i++)
                world[i] = Source(root.transform, "World SFX " + (i + 1), true);
            var ui = Source(root.transform, "UI SFX", false);
            Fields(presenter, fields =>
            {
                Ref(fields, "profile", profile);
                Ref(fields, "ui", ui);
                Objects(fields.FindProperty("worldVoices"), world);
            });
            Fields(host, fields => Ref(fields, "audioPresenter", presenter));
            return true;
        }

        private static AudioSource Source(Transform parent, string name, bool spatial)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1 : 0;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3;
            source.maxDistance = 26;
            return source;
        }

        private static AudioClip Clip(string key)
        {
            string path = ClipFolder + key + ".wav";
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                throw new InvalidOperationException("Expected Unity AudioImporter at " + path);
            var settings = importer.defaultSampleSettings;
            if (!settings.preloadAudioData || settings.loadType != AudioClipLoadType.DecompressOnLoad ||
                settings.compressionFormat != AudioCompressionFormat.PCM || importer.loadInBackground)
            {
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = false;
                importer.SaveAndReimport();
            }
            return Required<AudioClip>(path);
        }
    }
}
