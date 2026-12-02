namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalActorCondition
    {
        public bool IsDead { get; }
        public long? WakeTick { get; }
        public bool IsBound { get; }
        public bool IsGagged { get; }
        public bool IsFleeing { get; }
        public AgentId Carrier { get; }
        public string CarrierSocketId { get; }

        public PhysicalActorCondition(bool isDead, long? wakeTick, bool isBound, bool isGagged, bool isFleeing,
            AgentId carrier, string carrierSocketId)
        {
            IsDead = isDead;
            WakeTick = wakeTick;
            IsBound = isBound;
            IsGagged = isGagged;
            IsFleeing = isFleeing;
            Carrier = carrier;
            CarrierSocketId = carrierSocketId;
        }
    }
}
