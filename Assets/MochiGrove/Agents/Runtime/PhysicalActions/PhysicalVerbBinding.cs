using System;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class PhysicalVerbBinding
    {
        public PhysicalVerbDefinition Definition { get; }
        public string ReleaseEffectId { get; }
        public bool RequiresTargetAttachment { get; }

        public PhysicalVerbBinding(PhysicalVerbDefinition definition, string releaseEffectId,
            bool requiresTargetAttachment)
        {
            if (!definition)
                throw new ArgumentNullException(nameof(definition));
            if (string.IsNullOrWhiteSpace(definition.Id) || string.IsNullOrWhiteSpace(definition.CapabilityId) ||
                !float.IsFinite(definition.MinimumStrength) || definition.MinimumStrength < 0 ||
                !float.IsFinite(definition.TargetStrengthFactor) || definition.TargetStrengthFactor < 0 ||
                !PhysicalActionRules.IsNormalized(definition.MaximumTargetDetection01) ||
                !PhysicalActionRules.IsNormalized(definition.MaximumTargetCourage01) ||
                !PhysicalActionRules.IsAttitude(definition.MaximumTargetAttitude) ||
                definition.Stages == null || definition.Stages.Count == 0 ||
                (requiresTargetAttachment && string.IsNullOrWhiteSpace(definition.TargetSocketId)))
                throw new ArgumentException("Invalid physical verb definition.", nameof(definition));

            foreach (var stage in definition.Stages)
                if (string.IsNullOrWhiteSpace(stage.EffectId) || stage.HoldTicks < 0)
                    throw new ArgumentException("Invalid physical verb stage.", nameof(definition));

            Definition = definition;
            ReleaseEffectId = string.IsNullOrWhiteSpace(releaseEffectId) ? null : releaseEffectId;
            RequiresTargetAttachment = requiresTargetAttachment;
        }
    }
}
