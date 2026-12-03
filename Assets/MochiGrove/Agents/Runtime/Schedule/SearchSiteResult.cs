namespace MochiGrove.Agents.Runtime
{
    public readonly struct SearchSiteResult
    {
        public readonly SearchClaim Claim;
        public readonly SearchInspection Result;
        public readonly long CheckedTick;

        public SearchSiteResult(in SearchClaim claim, SearchInspection result, long checkedTick) =>
            (Claim, Result, CheckedTick) = (claim, result, checkedTick);
    }
}
