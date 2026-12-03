using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The physical world adapter supplies contact and body coverage for PhysicalActions and effect consumers.</summary>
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
            if (protectiveEquipmentTags == null)
            {
                ProtectiveEquipmentTags = null;
                return;
            }

            var tags = new string[protectiveEquipmentTags.Count];
            for (int i = 0; i < tags.Length; i++)
                tags[i] = protectiveEquipmentTags[i];
            ProtectiveEquipmentTags = Array.AsReadOnly(tags);
        }
    }
}
