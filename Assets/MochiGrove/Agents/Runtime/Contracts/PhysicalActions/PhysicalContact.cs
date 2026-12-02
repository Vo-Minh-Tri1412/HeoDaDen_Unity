using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct PhysicalContact
    {
        public string ActorPartId { get; }
        public string TargetPartId { get; }
        public string TargetSocketId { get; }
        public IReadOnlyList<string> ProtectiveEquipmentTags { get; }

        public PhysicalContact(string actorPartId, string targetPartId, string targetSocketId,
            IReadOnlyList<string> protectiveEquipmentTags)
        {
            ActorPartId = actorPartId;
            TargetPartId = targetPartId;
            TargetSocketId = targetSocketId;
            ProtectiveEquipmentTags = protectiveEquipmentTags;
        }
    }
}
