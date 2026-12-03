using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>PhysicalActions authoring owns verb definitions consumed by admission and presentation.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Physical Verb")]
    public sealed class PhysicalVerbDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string capabilityId;
        [SerializeField] private string actorPartId;
        [SerializeField] private string targetPartId;
        [SerializeField] private string targetSocketId;
        [SerializeField] private bool requiresTargetAttachment;
        [SerializeField] private bool requiresFreshSurprise;
        [SerializeField] private string[] blockingEquipmentTags = Array.Empty<string>();
        [SerializeField, Min(0)] private float minimumStrength;
        [SerializeField, Min(0)] private float targetStrengthFactor;
        [SerializeField] private AgentAttitude maximumTargetAttitude = AgentAttitude.Hostile;
        [SerializeField, Range(0, 1)] private float maximumTargetDetection01 = 1;
        [SerializeField, Range(0, 1)] private float maximumTargetCourage01 = 1;
        [SerializeField] private string wakeEffectId;
        [SerializeField] private PhysicalVerbStage[] stages = Array.Empty<PhysicalVerbStage>();

        public string Id => id;
        public string CapabilityId => capabilityId;
        public string ActorPartId => actorPartId;
        public string TargetPartId => targetPartId;
        public string TargetSocketId => targetSocketId;
        public bool RequiresTargetAttachment => requiresTargetAttachment;
        public bool RequiresFreshSurprise => requiresFreshSurprise;
        public IReadOnlyList<string> BlockingEquipmentTags => blockingEquipmentTags;
        public float MinimumStrength => minimumStrength;
        public float TargetStrengthFactor => targetStrengthFactor;
        public AgentAttitude MaximumTargetAttitude => maximumTargetAttitude;
        public float MaximumTargetDetection01 => maximumTargetDetection01;
        public float MaximumTargetCourage01 => maximumTargetCourage01;
        public string WakeEffectId => wakeEffectId;
        public IReadOnlyList<PhysicalVerbStage> Stages => stages;
    }
}
