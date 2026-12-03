using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    internal static class BurstId
    {
        internal static bool Valid(string value) => !string.IsNullOrWhiteSpace(value) && !value.Contains('.');

        internal static bool Valid(in ActionExecutionId execution) => execution.Number > 0 &&
            execution.Driver.Kind == SubjectKind.Agent && execution.Driver.Generation >= 0 &&
            !string.IsNullOrWhiteSpace(execution.Driver.InstanceId);
    }
}
