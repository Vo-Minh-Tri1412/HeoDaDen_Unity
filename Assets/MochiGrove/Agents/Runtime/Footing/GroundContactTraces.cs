using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;

namespace MochiGrove.Agents.Runtime.Footing
{
    public sealed class GroundContactTraces
    {
        private readonly StealthTraceEmitter emitter;

        public GroundContactTraces(StealthTraceEmitter emitter) =>
            this.emitter = emitter ?? throw new ArgumentNullException(nameof(emitter));

        public bool Publish(in GroundContact contact, AgentTraceDefinition definition,
            float gaitGain, float loadGain, float materialGain)
        {
            var actor = contact.Key.Execution.Driver;
            if (!definition || string.IsNullOrWhiteSpace(contact.PartId) || string.IsNullOrWhiteSpace(contact.SurfaceId) ||
                actor.Kind != SubjectKind.Agent || string.IsNullOrWhiteSpace(actor.InstanceId) ||
                actor.InstanceId != actor.InstanceId.Trim())
                return false;
            float intensity = StealthTraceRules.FootfallIntensity(true, definition.DefaultIntensity,
                gaitGain, loadGain, materialGain);
            return emitter.TryPublish(contact.Key, definition, new AgentId(actor.InstanceId),
                new AgentWorldPoint(contact.RegionId, contact.Position), intensity, 0, contact.Tick);
        }
    }
}
