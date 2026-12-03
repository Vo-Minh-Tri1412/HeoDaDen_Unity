using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MochiGrove.Shell.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.Shell.Tests.EditMode
{
    public sealed class ShellPlaySessionTests
    {
        private const string Boot = "Assets/MochiGrove/Shell/Scenes/Boot.unity";
        private static int sessions;

        [UnityTest]
        public IEnumerator BootCanEnterPlayTwiceInOneDomain()
        {
            if (!EditorSettings.enterPlayModeOptionsEnabled ||
                !EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload))
                Assert.Ignore("This regression exercises the project's no-domain-reload Play Mode setting.");

            string root = Path.Combine(Path.GetTempPath(), "MochiGroveShellTest-" + Guid.NewGuid().ToString("N"));
            var originalScenes = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            sessions = 0;
            try
            {
                yield return new EnterPlayMode(expectDomainReload: false);
                yield return LoadBoot(root);
                var first = ShellBindings.Active;
                sessions++;
                // Unity may queue script reimports when it restores the Edit Mode scene.
                // Keep that reload deferred between the two sessions exercised here.
                EditorApplication.LockReloadAssemblies();
                yield return new ExitPlayMode();

                yield return new EnterPlayMode(expectDomainReload: false);
                Assert.That(sessions, Is.EqualTo(1));
                Assert.That(ShellBindings.Active, Is.Null);
                yield return LoadBoot(root);
                Assert.That(ShellBindings.Active, Is.Not.SameAs(first));
                Assert.That(AudioListener.volume, Is.EqualTo(1));
                EditorApplication.LockReloadAssemblies();
                yield return new ExitPlayMode();
            }
            finally
            {
                if (!EditorApplication.isPlaying && originalScenes.Length != 0 && originalScenes[0].path != "")
                    EditorSceneManager.RestoreSceneManagerSetup(originalScenes);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        private static IEnumerator LoadBoot(string root)
        {
            SceneManager.sceneLoaded += ConfigureStorage;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Boot, new LoadSceneParameters(LoadSceneMode.Single));
                double deadline = Time.realtimeSinceStartupAsDouble + 10;
                while (ShellBindings.Active == null && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(ShellBindings.Active, Is.Not.Null, "Boot did not initialize its input bindings.");
            }
            finally { SceneManager.sceneLoaded -= ConfigureStorage; }

            void ConfigureStorage(Scene scene, LoadSceneMode mode)
            {
                if (scene.path != Boot) return;
                var shell = UnityEngine.Object.FindAnyObjectByType<GameShellController>();
                Assert.That(shell, Is.Not.Null);
                typeof(GameShellController).GetProperty("StorageRootOverride", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(shell, root);
            }
        }
    }
}