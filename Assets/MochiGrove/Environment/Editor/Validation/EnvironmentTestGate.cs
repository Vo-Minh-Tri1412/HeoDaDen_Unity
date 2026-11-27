using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace MochiGrove.Environment.Editor.Validation
{
    [InitializeOnLoad]
    public static class EnvironmentTestGate
    {
        internal const string PathKey = "MochiGrove.Environment.Tests.Output";
        internal const string ActiveKey = "MochiGrove.Environment.Tests.Active";
        private static TestRunnerApi api;
        private static EnvironmentTestCallbacks callbacks;
        static EnvironmentTestGate()
        {
            if (SessionState.GetBool(ActiveKey, false)) EditorApplication.delayCall += Register;
        }
        private static void Register()
        {
            if (api != null) return;
            api = ScriptableObject.CreateInstance<TestRunnerApi>(); callbacks = new EnvironmentTestCallbacks(); api.RegisterCallbacks(callbacks);
        }
        public static void Run(string platform, string namePattern, string externalOutput)
        {
            if (SessionState.GetBool(ActiveKey, false) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Wait for current tests/compilation/Play Mode before launching a gate.");
            if (!Path.IsPathRooted(externalOutput) || Directory.Exists(externalOutput) ||
                Path.GetFullPath(externalOutput).StartsWith(Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("A new evidence directory outside Assets is required.");
            var mode = (TestMode)Enum.Parse(typeof(TestMode), platform, true);
            Directory.CreateDirectory(externalOutput); Register();
            SessionState.SetString(PathKey, externalOutput); SessionState.SetBool(ActiveKey, true);
            File.WriteAllText(Path.Combine(externalOutput, "request.json"), "{\"mode\":\"" + mode + "\",\"pattern\":\"" + namePattern.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}");
            api.Execute(new ExecutionSettings(new Filter { testMode = mode, groupNames = new[] { namePattern } }));
        }
    }
}
