using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    internal sealed class FoodAction
    {
        internal readonly FoodRequest Request;
        internal readonly ActionEffectKey Key;
        internal readonly CutRow Row;
        internal readonly Guid Portion;
        internal readonly long AccessRevision, Deadline;
        internal FoodResult Result;
        internal FoodCommitted? Receipt;

        internal FoodAction(in FoodRequest request, CutRow row, in FoodAccess access, long deadline)
        {
            Request = request;
            Key = EffectKey(request);
            (Row, Portion, AccessRevision, Deadline, Result) =
                (row, access.FoodInstanceId, access.AccessRevision, deadline, FoodResult.Pending);
        }

        internal FoodAction(in FoodActionSave saved)
        {
            Request = saved.Request;
            Key = EffectKey(Request);
            Result = saved.Result;
            Receipt = saved.Receipt;
        }

        internal FoodActionSave Capture() => new(Request, Result == FoodResult.Pending ? FoodResult.Interrupted : Result, Receipt);

        internal static ActionEffectKey EffectKey(in FoodRequest request) =>
            new(request.Execution, $"food.{request.Verb}", 0, request.Recipient);

        internal static int Compare(FoodAction left, FoodAction right) =>
            Compare(left.Request.Execution, right.Request.Execution);

        internal static int Compare(in ActionExecutionId left, in ActionExecutionId right)
        {
            int id = StringComparer.Ordinal.Compare(left.Driver.InstanceId, right.Driver.InstanceId);
            if (id != 0) return id;
            int generation = left.Driver.Generation.CompareTo(right.Driver.Generation);
            return generation != 0 ? generation : left.Number.CompareTo(right.Number);
        }
    }
}
