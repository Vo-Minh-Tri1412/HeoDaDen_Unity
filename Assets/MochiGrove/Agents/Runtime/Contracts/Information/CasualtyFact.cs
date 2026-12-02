namespace MochiGrove.Agents.Runtime
{
    public readonly struct CasualtyFact
    {
        public string DeathId { get; }
        public AgentId Deceased { get; }
        public string UnitId { get; }
        public string EncounterAreaId { get; }
        public string BodyId { get; }
        public AgentWorldPoint Location { get; }
        public long DeathTick { get; }

        public CasualtyFact(string deathId, AgentId deceased, string unitId, string encounterAreaId, string bodyId,
            AgentWorldPoint location, long deathTick)
        {
            DeathId = deathId;
            Deceased = deceased;
            UnitId = unitId;
            EncounterAreaId = encounterAreaId;
            BodyId = bodyId;
            Location = location;
            DeathTick = deathTick;
        }
    }
}
