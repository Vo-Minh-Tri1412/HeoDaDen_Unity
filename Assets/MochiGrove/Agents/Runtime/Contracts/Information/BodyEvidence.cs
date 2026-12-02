using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct BodyEvidence
    {
        public string BodyId { get; }
        public AgentId Deceased { get; }
        public AgentWorldPoint Location { get; }
        public Quaternion Rotation { get; }
        public float MassKg { get; }
        public string MaterialStateId { get; }
        public string LootContainerId { get; }
        public BodyDisposition Disposition { get; }
        public AgentId Carrier { get; }
        public string CarrierSocketId { get; }
        public long Revision { get; }

        public BodyEvidence(string bodyId, AgentId deceased, AgentWorldPoint location, Quaternion rotation,
            float massKg, string materialStateId, string lootContainerId, BodyDisposition disposition,
            AgentId carrier, string carrierSocketId, long revision)
        {
            BodyId = bodyId;
            Deceased = deceased;
            Location = location;
            Rotation = rotation;
            MassKg = massKg;
            MaterialStateId = materialStateId;
            LootContainerId = lootContainerId;
            Disposition = disposition;
            Carrier = carrier;
            CarrierSocketId = carrierSocketId;
            Revision = revision;
        }
    }
}
