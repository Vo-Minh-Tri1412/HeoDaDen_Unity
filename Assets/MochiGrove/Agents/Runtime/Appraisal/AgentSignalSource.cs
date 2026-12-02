using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Session catalog and latest authoritative frame per actor. Publish before sampling the same tick.</summary>
    public sealed class AgentSignalSource : IAgentSignalSource
    {
        private readonly Dictionary<string, AgentSignalDefinition> definitions = new(StringComparer.Ordinal);
        private readonly Dictionary<AgentId, AgentSignalFrame> frames = new();

        public void Register(AgentSignalDefinition definition)
        {
            if (!definition || !AppraisalReadings.IsId(definition.Id) ||
                !AppraisalReadings.HasUsableChannels(definition.Channels))
                throw new ArgumentException("Expected a signal definition with an ID and usable channels.", nameof(definition));

            if (definitions.TryGetValue(definition.Id, out var registered) && registered != definition)
                throw new InvalidOperationException("Duplicate signal ID: " + definition.Id);
            definitions[definition.Id] = definition;
        }

        public bool TryGetDefinition(string signalId, out AgentSignalDefinition definition)
        {
            definition = null;
            return signalId != null && definitions.TryGetValue(signalId, out definition) && definition;
        }

        public bool TryPublish(in AgentSignalFrame frame)
        {
            if (!frame.Actor.IsValid || frame.Tick < 0 || !AppraisalReadings.IsWorldPoint(frame.Position) ||
                frames.TryGetValue(frame.Actor, out var previous) && frame.Tick <= previous.Tick)
                return false;

            var values = new AgentSignalValue[frame.Signals?.Count ?? 0];
            for (int i = 0; i < values.Length; i++)
            {
                var value = frame.Signals[i];
                if (!TryGetDefinition(value.SignalId, out _) || !float.IsFinite(value.Strength) || value.Strength < 0)
                    return false;

                var qualifiers = value.QualifierIds;
                for (int j = 0; j < (qualifiers?.Count ?? 0); j++)
                    if (!AppraisalReadings.IsId(qualifiers[j])) return false;
                values[i] = new AgentSignalValue(value.SignalId, value.Strength, AppraisalReadings.Copy(qualifiers));
            }

            frames[frame.Actor] = new AgentSignalFrame(frame.Actor, frame.Position, frame.Tick, Array.AsReadOnly(values));
            return true;
        }

        public bool TryRead(AgentId actor, long tick, out AgentSignalFrame frame)
        {
            if (frames.TryGetValue(actor, out frame) && frame.Tick == tick) return true;
            frame = default;
            return false;
        }

        public void RemoveActor(AgentId actor) => frames.Remove(actor);
    }
}
