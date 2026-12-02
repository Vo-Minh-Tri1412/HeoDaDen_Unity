using MochiGrove.Shell.Runtime;
using UnityEditor;

namespace MochiGrove.Shell.Editor
{
    internal static class ShellAuthoring
    {
        [InitializeOnLoadMethod]
        private static void RegisterBindings() => MochiUnmodified.Register();
    }
}
