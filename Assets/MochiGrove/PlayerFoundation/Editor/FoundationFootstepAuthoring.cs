using System;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static MochiGrove.PlayerFoundation.Editor.FoundationContentAuthoring;

namespace MochiGrove.PlayerFoundation.Editor
{
    public static class FoundationFootstepAuthoring
    {
        private const string ProfilePath = Content + "/KnightFootContacts.asset";

        public static void Wire()
        {
            const string path = FoundationSceneAuthoring.ScenePath;
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(path).isLoaded)
                throw new InvalidOperationException("Close the Foundation demo before wiring contact presentation.");

            PrepareKnight();
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots = scene.GetRootGameObjects();
                var host = roots.Select(root => root.GetComponent<PlayerFoundationHost>()).Single(value => value);
                var world = roots.Select(root => root.GetComponent<WorldStreamer>()).Single(value => value);
                var proof = host.GetComponent<FoundationVerification>();
                bool changed = Attach(host);
                changed |= FoundationMeadowAuthoring.Attach(world, proof);
                if (!changed) return;
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Foundation footstep VFX.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        internal static void PrepareKnight()
        {
            string path = Content + "/FoundationPlayer.prefab";
            var actor = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var pose = actor.GetComponentInChildren<CharacterPresentation>(true);
                if (!pose) throw new InvalidOperationException("Foundation rig is missing CharacterPresentation.");
                var serialized = new SerializedObject(pose);
                if (serialized.FindProperty("footContacts").objectReferenceValue) return;
                var clips = (CharacterClipSet)serialized.FindProperty("clips").objectReferenceValue;
                var bones = pose.ModelRoot.GetComponentsInChildren<Transform>(true);
                var left = bones.Single(sole => sole.name == "toe_L");
                var right = bones.Single(sole => sole.name == "toe_R");
                Fields(pose, fields =>
                {
                    Ref(fields, "footContacts", Profile(clips));
                    Ref(fields, "leftSole", left);
                    Ref(fields, "rightSole", right);
                });
                AlignKnightBoots(pose);
                pose.Validate();
                if (!PrefabUtility.SaveAsPrefabAsset(actor, path)) throw new IOException("Could not save Foundation player variant.");
            }
            finally { PrefabUtility.UnloadPrefabContents(actor); }
        }

        public static void CalibrateKnight()
        {
            const string path = Content + "/FoundationPlayer.prefab";
            var actor = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var pose = actor.GetComponentInChildren<CharacterPresentation>(true);
                var fields = new SerializedObject(pose);
                var profile = (FootContactProfile)fields.FindProperty("footContacts").objectReferenceValue;
                if (AssetDatabase.GetAssetPath(profile) != ProfilePath)
                    throw new InvalidOperationException("Expected the authored Knight contact profile.");
                Fields(profile, SetKnightSupport);
                AlignKnightBoots(pose);
                pose.Validate();
                if (!PrefabUtility.SaveAsPrefabAsset(actor, path)) throw new IOException("Could not save calibrated Knight.");
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(actor); }
        }

        private static void AlignKnightBoots(CharacterPresentation pose)
        {
            if (pose.CastingSocket.IsChildOf(pose.ModelRoot) || pose.ModelRoot == pose.transform)
                throw new InvalidOperationException("Expected a visual-only child for Knight boot calibration.");
            Vector3 offset = pose.ModelRoot.localPosition;
            offset.y = -.033f;
            pose.ModelRoot.localPosition = offset;
        }

        internal static bool Attach(PlayerFoundationHost host)
        {
            if (new SerializedObject(host).FindProperty("footstepVfx").objectReferenceValue) return false;
            var root = new GameObject("Foot Contact VFX");
            root.transform.SetParent(host.transform, false);
            var prefab = Required<GameObject>(Content + "/VFX/MeadowFootContact.prefab");
            var left = Voice(prefab, root.transform, "Left Foot");
            var right = Voice(prefab, root.transform, "Right Foot");
            var presenter = root.AddComponent<FoundationFootstepVfx>();
            Fields(presenter, fields => { Ref(fields, "left", left); Ref(fields, "right", right); });
            Fields(host, fields => Ref(fields, "footstepVfx", presenter));
            return true;
        }

        private static MeadowFootContactVfx Voice(GameObject prefab, Transform root, string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.name = name;
            if (!instance.TryGetComponent<MeadowFootContactVfx>(out var voice))
                throw new InvalidOperationException("Expected the authored Meadow foot contact prefab.");
            return voice;
        }

        private static FootContactProfile Profile(CharacterClipSet clips)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FootContactProfile>(ProfilePath);
            if (existing) return existing;
            var profile = ScriptableObject.CreateInstance<FootContactProfile>();
            // Left-first phases and stride distances measured on the canonical Knight GLB.
            Fields(profile, fields =>
            {
                Track(fields.FindProperty("walk"), clips.Walk, .72425f, .34f, .59f, .83f, .09f);
                Track(fields.FindProperty("run"), clips.Run, 1.219f, .18f, .43f, .68f, .93f);
                SetKnightSupport(fields);
            });
            AssetDatabase.CreateAsset(profile, ProfilePath);
            return profile;
        }

        private static void SetKnightSupport(SerializedObject fields)
        {
            Support(fields.FindProperty("walk"), new[] { .34f, .59f, .83f, .09f },
                new Vector3(-.06239f, -.04236f, -.00116f), new Vector3(.02387f, -.04710f, -.16047f),
                new Vector3(-.06458f, -.04193f, -.00138f), new Vector3(.06499f, -.03820f, -.02800f));
            Support(fields.FindProperty("run"), new[] { .18f, .43f, .68f, .93f },
                new Vector3(-.05867f, -.03641f, -.02361f), new Vector3(.05476f, -.04345f, -.05379f),
                new Vector3(-.05885f, -.03609f, -.02023f), new Vector3(.05726f, -.04436f, -.03913f));
        }

        private static void Support(SerializedProperty track, float[] phases, params Vector3[] support)
        {
            var markers = track.FindPropertyRelative("markers");
            if (markers.arraySize != phases.Length) throw new InvalidOperationException("Knight clip markers changed.");
            var offsets = track.FindPropertyRelative("supportOffsets");
            offsets.arraySize = support.Length;
            for (int i = 0; i < phases.Length; i++)
            {
                if (!Mathf.Approximately(markers.GetArrayElementAtIndex(i).floatValue, phases[i]))
                    throw new InvalidOperationException("Knight clip markers changed.");
                offsets.GetArrayElementAtIndex(i).vector3Value = support[i];
            }
        }

        private static void Track(SerializedProperty track, AnimationClip clip, float meters, params float[] values)
        {
            track.FindPropertyRelative("clip").objectReferenceValue = clip;
            track.FindPropertyRelative("metersPerContact").floatValue = meters;
            var markers = track.FindPropertyRelative("markers");
            markers.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) markers.GetArrayElementAtIndex(i).floatValue = values[i];
        }
    }
}
