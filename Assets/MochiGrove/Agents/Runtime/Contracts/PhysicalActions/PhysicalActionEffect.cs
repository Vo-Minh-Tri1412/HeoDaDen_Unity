namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalActionEffect
    {
        public PhysicalActionRequest Request { get; }
        public string EffectId { get; }
        public int StageIndex { get; }
        public PhysicalContact Contact { get; }
        public long CommitTick { get; }

        public PhysicalActionEffect(PhysicalActionRequest request, string effectId, int stageIndex,
            PhysicalContact contact, long commitTick)
        {
            Request = request;
            EffectId = effectId;
            StageIndex = stageIndex;
            Contact = contact;
            CommitTick = commitTick;
        }
    }
}
