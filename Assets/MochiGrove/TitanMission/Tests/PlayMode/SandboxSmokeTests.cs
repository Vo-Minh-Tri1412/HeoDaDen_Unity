using System.Collections;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    /// <summary>Loads the single build scene and runs it briefly. Any logged error or exception fails the test.</summary>
    public sealed class SandboxSmokeTests
    {
        private readonly SandboxScenarioWorld world = new();

        [UnityTearDown]
        public IEnumerator UnloadSandbox() => world.Unload();

        [UnityTest, Timeout(240000)]
        public IEnumerator BuildSceneStartsAndSimulatesWithoutErrors()
        {
            yield return world.Load();
            float until = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < until) yield return null;
            var state = ((IPlayerFoundation)world.Host).State;
            Assert.That(state, Is.Not.Null);
            Assert.That(state.Containers.Count, Is.GreaterThan(0), "body pockets must be visible");
            Assert.That(state.Containers[0].Kind, Is.EqualTo("body"));
            Assert.That(state.Health, Is.GreaterThan(0));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator DefaultPlayerRetargetsLocomotionAndActionsToTuxedo()
        {
            yield return world.Load(manual: true);
            var actor = world.Host.Actor;
            var presentation = actor.GetComponent<CharacterPresentation>();
            var animator = actor.ModelRoot.GetComponent<Animator>();
            Assert.That(animator.avatar.name, Does.Contain("Tuxedo"));
            Assert.That(animator.avatar.isValid && animator.isHuman && presentation.GraphReady, Is.True);
            Assert.That(animator.applyRootMotion, Is.False);
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.That(presentation.CastingSocket.IsChildOf(hand), Is.True);
            var backpack = actor.ModelRoot.GetComponentsInChildren<Transform>(true).Single(node => node.name == "Backpack");
            Assert.That(backpack.parent.name, Is.EqualTo("back"));
            Assert.That(backpack.gameObject.activeSelf, Is.EqualTo(((IPlayerFoundation)world.Host).State.BackpackWorn));

            var root = actor.ModelRoot.localPosition;
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            for (int i = 0; i < 60 && !actor.Motor.Grounded; i++)
                world.Advance(SimulationClock.StepSeconds);
            Assert.That(actor.Motor.Grounded, Is.True, "The actor should settle onto the loaded terrain.");
            actor.Present();
            var start = actor.ModelRoot.InverseTransformPoint(foot.position);
            actor.ProcessInput(new GameplayInputFrame(Vector2.up, Vector2.zero, false, false, false, false, false, false, false), 0);
            float stride = 0;
            for (int tick = 0; tick < 48; tick++)
            {
                world.Advance(SimulationClock.StepSeconds);
                actor.Present();
                stride = Mathf.Max(stride, Vector3.Distance(start, actor.ModelRoot.InverseTransformPoint(foot.position)));
            }
            Assert.That(stride, Is.GreaterThan(.08f), "The walk clip must drive the Humanoid foot.");
            Assert.That(Vector3.Distance(root, actor.ModelRoot.localPosition), Is.LessThan(.001f));

            actor.Present();
            actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, false, false, false, false, true, false, false), 0);
            world.Advance(SimulationClock.StepSeconds);
            actor.Present();
            Assert.That(actor.Motor.Grounded, Is.False, "The motor should leave the ground on Jump.");
            for (int i = 0; i < 120 && !actor.Motor.Grounded; i++)
            {
                world.Advance(SimulationClock.StepSeconds);
                actor.Present();
            }
            Assert.That(actor.Motor.Grounded, Is.True, "The motor should return to contact after Jump.");
            world.Advance(.2);
            actor.Present();
            Assert.That(Vector3.Distance(root, actor.ModelRoot.localPosition), Is.LessThan(.001f));

            int releases = 0;
            actor.ProjectileCommitted += (_, drawn) => { if (!drawn) releases++; };
            actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, true, true, false, false, false, false, false), 0);
            Assert.That(releases, Is.EqualTo(1), "The aimed cast should commit on input.");
            Assert.That(actor.CurrentAction, Is.EqualTo(ActionKind.Ability));
            world.Advance(.1);
            actor.Present();
            Assert.That(presentation.ActionWeight, Is.GreaterThan(0), "The tick-driven release should blend in the cast gesture.");
            Assert.That(releases, Is.EqualTo(1), "Presentation must not commit a second projectile.");
        }
    }
}
