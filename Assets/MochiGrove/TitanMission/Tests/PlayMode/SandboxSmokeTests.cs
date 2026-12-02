using System.Collections;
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
    }
}
