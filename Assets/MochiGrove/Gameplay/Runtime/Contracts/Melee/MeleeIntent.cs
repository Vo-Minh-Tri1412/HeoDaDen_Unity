using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>The requesting input or Agent decision producer supplies an intent and assigned execution to Melee.</summary>
    public readonly struct MeleeIntent
    {
        public readonly ActionExecutionId Execution;
        public SubjectRef Driver => Execution.Driver;
        public readonly long RequestSequence;
        public readonly long Tick;
        public readonly MeleeIntentKind Kind;
        public readonly string DefinitionId;
        public readonly (float facingYaw, float stepX, float stepZ) Control;
        public readonly SubjectRef? TargetHint;
        public MeleeIntent(ActionExecutionId execution, long requestSequence, long tick, MeleeIntentKind kind,
            string definitionId, (float facingYaw, float stepX, float stepZ) control, SubjectRef? targetHint) =>
            (Execution, RequestSequence, Tick, Kind, DefinitionId, Control, TargetHint) =
            (execution, requestSequence, tick, kind, definitionId, control, targetHint);
    }
}
