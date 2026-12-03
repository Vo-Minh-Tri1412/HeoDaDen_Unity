namespace MochiGrove.Agents.Runtime.EggCondition
{
    public interface IEggRollWorld
    {
        // Resolve the authored roll opportunity at contact, including the current threat and safe rolling endpoint.
        bool TryPrepareRoll(in WildlifeActionRequest request, out EggMoveReceipt move);
    }
}
