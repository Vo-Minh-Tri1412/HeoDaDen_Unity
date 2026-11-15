using System.IO;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class WorldTestRecorder : ScriptableObject, ICallbacks
    {
        [SerializeField] private TestRunnerApi runner;
        [SerializeField] private string path;

        public static void Run(string output, TestMode mode)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var recorder = CreateInstance<WorldTestRecorder>();
            recorder.path = output;
            recorder.runner = CreateInstance<TestRunnerApi>();
            recorder.runner.RegisterCallbacks(recorder);
            recorder.runner.Execute(new ExecutionSettings(new Filter
            {
                testMode = mode,
                assemblyNames = new[] { mode == TestMode.EditMode ? "MochiGrove.World.Tests.EditMode" : "MochiGrove.World.Tests.PlayMode" }
            }));
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            TestRunnerApi.SaveResultToFile(result, path);
            runner.UnregisterCallbacks(this);
            Object.DestroyImmediate(runner);
            Object.DestroyImmediate(this);
        }

        public void RunStarted(ITestAdaptor tests) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }
    }
}
