using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Projects a committed motor or impact occurrence into Information's trace writer.</summary>
    public sealed class StealthTraceEmitter
    {
        private readonly IAgentTraceField field;
        private readonly HashSet<string> committed = new(StringComparer.Ordinal);

        public StealthTraceEmitter(IAgentTraceField field) =>
            this.field = field ?? throw new ArgumentNullException(nameof(field));

        public bool TryPublish(in ActionEffectKey key, AgentTraceDefinition definition, AgentId source,
            in AgentWorldPoint point, float intensity, float sourceCover, long tick)
        {
            if (!definition || !AppraisalReadings.IsId(definition.Id) || !AppraisalReadings.IsId(key.EffectId) ||
                !AppraisalReadings.IsId(key.Execution.Driver.InstanceId) || key.Execution.Driver.Generation < 0 ||
                key.Execution.Number < 0 || key.Ordinal < 0 || tick < 0 || definition.LifetimeTicks <= 0 ||
                tick > long.MaxValue - definition.LifetimeTicks || !float.IsFinite(intensity) || intensity <= 0 ||
                !AppraisalReadings.IsWorldPoint(point) || !AppraisalReadings.Is01(sourceCover))
                return false;

            string recipient = key.Recipient is SubjectRef body ? Encode(body) : string.Empty;
            string id = FormattableString.Invariant(
                $"effect/{Encode(key.Execution.Driver)}/{key.Execution.Number}/{Uri.EscapeDataString(key.EffectId)}/{key.Ordinal}/{recipient}");
            if (committed.Contains(id) || !field.TryPublish(new AgentTrace(id, definition.Id, point, source, tick, tick,
                tick + definition.LifetimeTicks, definition.Channels, intensity, definition.RangeMeters, sourceCover)))
                return false;
            committed.Add(id);
            return true;
        }

        public IReadOnlyList<string> CaptureCommittedIds()
        {
            var ids = new List<string>(committed);
            ids.Sort(StringComparer.Ordinal);
            return ids.AsReadOnly();
        }

        public bool TryRestoreCommittedIds(IReadOnlyList<string> ids)
        {
            if (ids == null || committed.Count != 0) return false;
            var restored = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (!AppraisalReadings.IsId(id) || !id.StartsWith("effect/", StringComparison.Ordinal) ||
                    !restored.Add(id)) return false;
            committed.UnionWith(restored);
            return true;
        }

        private static string Encode(in SubjectRef subject) => FormattableString.Invariant(
            $"{subject.Kind}/{Uri.EscapeDataString(subject.InstanceId)}/{subject.Generation}");
    }
}
