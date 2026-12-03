using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodRequest
    {
        public readonly ActionExecutionId Execution;
        public readonly FoodVerb Verb;
        public readonly SubjectRef Target;
        public readonly SubjectRef? Recipient;
        public readonly Guid EntryId, ToolEntryId;
        public readonly long Tick;

        public FoodRequest(ActionExecutionId execution, FoodVerb verb, SubjectRef target,
            SubjectRef? recipient, Guid entryId, Guid toolEntryId, long tick) =>
            (Execution, Verb, Target, Recipient, EntryId, ToolEntryId, Tick) =
            (execution, verb, target, recipient, entryId, toolEntryId, tick);

        internal bool Matches(in FoodRequest other) =>
            Execution.Equals(other.Execution) && Verb == other.Verb && Target.Equals(other.Target) &&
            Nullable.Equals(Recipient, other.Recipient) && EntryId == other.EntryId &&
            ToolEntryId == other.ToolEntryId && Tick == other.Tick;
    }
}
