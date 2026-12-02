using System.Collections;
using System.Reflection;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    /// <summary>Loads the single build scene and runs it briefly. Any logged error or exception fails the test.</summary>
    public sealed class SandboxSmokeTests
    {
        private const string Scene = "Assets/MochiGrove/TitanMission/Content/Sandbox/TheBlueSandbox.unity";

        [UnityTest, Timeout(240000)]
        public IEnumerator BuildSceneStartsAndSimulatesWithoutErrors()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("TheBlueSandbox");
#endif
            var host = Object.FindAnyObjectByType<TitanMissionHost>();
            Assert.That(host, Is.Not.Null);
            var ready = typeof(TitanMissionHost).GetProperty("Ready", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            float deadline = Time.realtimeSinceStartup + 180;
            while (!(bool)ready.GetValue(host) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That((bool)ready.GetValue(host), Is.True, "host never became ready");
            float until = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < until) yield return null;
            var state = ((IPlayerFoundation)host).State;
            Assert.That(state, Is.Not.Null);
            Assert.That(state.Containers.Count, Is.GreaterThan(0), "body pockets must be visible");
            Assert.That(state.Containers[0].Kind, Is.EqualTo("body"));
            Assert.That(state.Health, Is.GreaterThan(0));
        }
    }
}
