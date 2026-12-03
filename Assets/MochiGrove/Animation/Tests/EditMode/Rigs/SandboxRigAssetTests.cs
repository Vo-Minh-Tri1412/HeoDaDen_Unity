using MochiGrove.Animation.Integration.Rigs;
using MochiGrove.Animation.Runtime.Timeline;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Animation.Tests.EditMode.Rigs
{
    public sealed class SandboxRigAssetTests
    {
        [Test]
        public void PublishedProfileUsesHumanoidClipsAndMasksOutLegsAndRoot()
        {
            var profile = AssetDatabase.LoadAssetAtPath<CharacterActionProfile>(
                "Assets/MochiGrove/Animation/Content/SandboxHumanoidActions.asset");
            Assert.That(profile, Is.Not.Null);
            var mask = profile.CastMask;
            Assert.That(mask, Is.Not.Null);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Root), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), Is.True);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm), Is.True);
            var clips = profile.Clips;
            foreach (var clip in new[] { clips.Idle, clips.Walk, clips.Run, clips.Sprint, clips.Jump,
                         clips.Fall, clips.Land, clips.Melee, clips.Cast, clips.Dodge })
            {
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.humanMotion, Is.True, clip.name);
            }
            Assert.DoesNotThrow(() => profile.CreateTimeline("unarmed-light",
                new[] { new AnimationRigIdentity("test", "biped", "humanoid") }));
        }
    }
}
