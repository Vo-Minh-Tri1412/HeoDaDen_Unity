using System;
using System.IO;
using System.Linq;
using MochiGrove.PlayerEnvironment.Runtime;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static MochiGrove.PlayerFoundation.Editor.FoundationContentAuthoring;

namespace MochiGrove.PlayerFoundation.Editor
{
    public static class FoundationMeadowAuthoring
    {
        private const string PresetPath = "Assets/MochiGrove/PlayerEnvironment/Authoring/MeadowSurface.asset";

        public static void Wire()
        {
            const string path = FoundationSceneAuthoring.ScenePath;
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(path).isLoaded)
                throw new InvalidOperationException("Close the Foundation demo before attaching the Meadow surface.");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var world = roots.Select(root => root.GetComponent<WorldStreamer>()).Single(component => component);
                var proof = roots.Select(root => root.GetComponent<FoundationVerification>()).Single(component => component);
                if (Attach(world, proof) && !EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save the Foundation Meadow surface binding.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        internal static bool Attach(WorldStreamer world, FoundationVerification proof)
        {
            if (world.GetComponent<MeadowSurfaceOverride>()) return false;
            var preset = Required<MeadowSurfacePreset>(PresetPath);
            var surface = world.gameObject.AddComponent<MeadowSurfaceOverride>();
            Fields(surface, fields => { Ref(fields, "streamer", world); Ref(fields, "preset", preset); });
            Fields(proof, fields => Ref(fields, "meadowSurface", surface));
            return true;
        }
    }
}
