using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;

namespace MochiGrove.Environment.Editor.Validation
{
    public sealed class EnvironmentTestCallbacks : IErrorCallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }
        public void RunFinished(ITestResultAdaptor result)
        {
            string path = SessionState.GetString(EnvironmentTestGate.PathKey, "");
            if (string.IsNullOrEmpty(path)) return;
            TestRunnerApi.SaveResultToFile(result, Path.Combine(path, "results.xml"));
            File.WriteAllText(Path.Combine(path, "finished.json"), "{\"passed\":" + result.PassCount + ",\"failed\":" + result.FailCount + ",\"skipped\":" + result.SkipCount + "}");
            SessionState.SetBool(EnvironmentTestGate.ActiveKey, false);
        }
        public void OnError(string message)
        {
            string path = SessionState.GetString(EnvironmentTestGate.PathKey, "");
            if (!string.IsNullOrEmpty(path)) File.WriteAllText(Path.Combine(path, "error.txt"), message);
            SessionState.SetBool(EnvironmentTestGate.ActiveKey, false);
        }
    }
}
