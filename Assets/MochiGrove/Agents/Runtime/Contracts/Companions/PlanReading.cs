namespace MochiGrove.Agents.Runtime.Contracts.Companions
{
    /// <summary>The session world adapter supplies knowledge and capability readings for Companion.</summary>
    public readonly struct PlanReading
    {
        public readonly bool Communicating, KnownRoute, MissionConflict, SurvivalUrgent, Capable;
        public readonly float Threat01, Mana, CastCost, Reserve;
        public readonly int GuardContacts;
        public readonly bool GuardCountComplete;
        public PlanReading(bool communicating, bool knownRoute, bool missionConflict, bool survivalUrgent,
            bool capable, float threat01, float mana, float castCost, float reserve, int guardContacts,
            bool guardCountComplete)
        {
            Communicating = communicating; KnownRoute = knownRoute; MissionConflict = missionConflict;
            SurvivalUrgent = survivalUrgent; Capable = capable; Threat01 = threat01; Mana = mana;
            CastCost = castCost; Reserve = reserve; GuardContacts = guardContacts;
            GuardCountComplete = guardCountComplete;
        }
    }
}
