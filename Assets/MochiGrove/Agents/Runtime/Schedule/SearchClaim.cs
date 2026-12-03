namespace MochiGrove.Agents.Runtime
{
    public readonly struct SearchClaim
    {
        public readonly AgentId Actor;
        public readonly string IncidentId, ResumeToken, PostId;
        public readonly SearchSite Site;
        public readonly long StartedTick, ExpiresTick;

        public SearchClaim(AgentId actor, string incidentId, string resumeToken, string postId, in SearchSite site,
            long startedTick, long expiresTick)
        {
            (Actor, IncidentId, ResumeToken, PostId, Site, StartedTick, ExpiresTick) =
                (actor, incidentId, resumeToken, postId, site, startedTick, expiresTick);
        }
    }
}
