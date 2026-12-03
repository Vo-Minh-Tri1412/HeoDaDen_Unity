using System.Linq;
using MochiGrove.Gameplay.Runtime.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class TuxedoRigTests
    {
        private const string AssetRoot = "Assets/MochiGrove/PlayerAvatar/Tuxedo/";

        [Test]
        public void ImportedBindPoseUsesForwardAxisAndHorizontalArms()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot + "Model/Tuxedo.fbx");
            var animator = model.GetComponentInChildren<Animator>();
            Assert.That(animator.avatar.isValid && animator.avatar.isHuman, Is.True);
            AssertForward(model.transform);
            AssertHorizontalArm(animator.transform, "Left", -1);
            AssertHorizontalArm(animator.transform, "Right", 1);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StockHumanoidClipFacesPlayerForward(bool melee)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot + "TuxedoPlayer.prefab");
            var clips = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(AssetRoot + "Animations/TuxedoClips.asset");
            var instance = Object.Instantiate(prefab);
            var graph = PlayableGraph.Create();
            try
            {
                var animator = instance.GetComponentInChildren<Animator>();
                animator.applyRootMotion = false;
                var clip = melee ? clips.Melee : clips.Walk;
                var motion = AnimationClipPlayable.Create(graph, clip);
                AnimationPlayableOutput.Create(graph, "Rig test", animator).SetSourcePlayable(motion);
                graph.Play();
                motion.SetTime(clip.length * .15f);
                graph.Evaluate(0);
                AssertForward(instance.transform);
                Assert.That(Vector3.Dot(instance.transform.forward, animator.transform.forward), Is.GreaterThan(.999f));
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(instance);
            }
        }

        private static void AssertForward(Transform root)
        {
            var hierarchy = root.GetComponentsInChildren<Transform>();
            Vector3 chest = hierarchy.Single(t => t.name == "chest").position;
            Vector3 back = hierarchy.Single(t => t.name == "back").position;
            Assert.That(Vector3.Dot(root.forward, chest - back), Is.GreaterThan(.1f));
        }

        private static void AssertHorizontalArm(Transform root, string prefix, float side)
        {
            var transforms = root.GetComponentsInChildren<Transform>();
            var shoulder = transforms.Single(t => t.name == prefix + "Arm");
            var elbow = transforms.Single(t => t.name == prefix + "ForeArm");
            Vector3 arm = (elbow.position - shoulder.position).normalized;
            Assert.That(Vector3.Dot(root.right * side, arm), Is.GreaterThan(.999f));
        }
    }
}
