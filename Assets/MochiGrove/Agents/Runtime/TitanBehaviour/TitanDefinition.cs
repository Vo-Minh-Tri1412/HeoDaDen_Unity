using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public sealed class TitanDefinition
    {
        private readonly TitanIntentDefinition[] intents;
        private readonly Vector2[] searchOffsets;
        private readonly Dictionary<string, TitanMemoryKind> perceptionKinds;

        public string Id { get; }
        public AgentScheduleProfile Schedule { get; }
        public float SwitchMargin { get; }
        public float TerritoryMetres { get; }
        public float PursuitMetres { get; }
        public long ThreatTicks { get; }
        public long StrikeCooldownTicks { get; }
        public string StrikeDefinitionId { get; }
        public string RoutineInterruptionId { get; }
        public float CuriosityGain { get; }
        public float CuriosityRelief { get; }
        public ReadOnlySpan<TitanIntentDefinition> Intents => intents;
        internal ReadOnlySpan<Vector2> SearchOffsets => searchOffsets;

        public TitanDefinition(string id, AgentScheduleProfile schedule, float switchMargin, float territoryMetres,
            float pursuitMetres, long threatTicks, long strikeCooldownTicks, string strikeDefinitionId,
            string routineInterruptionId, float curiosityGain, float curiosityRelief, TitanIntentDefinition[] intents,
            Vector2[] searchOffsets, IEnumerable<KeyValuePair<string, TitanMemoryKind>> perceptionKinds)
        {
            if (string.IsNullOrWhiteSpace(id) || !schedule.IsValid || !(switchMargin >= 0 && switchMargin <= 1) ||
                !float.IsFinite(territoryMetres) || territoryMetres <= 0 || !float.IsFinite(pursuitMetres) ||
                pursuitMetres <= 0 || threatTicks <= 0 || strikeCooldownTicks <= 0 ||
                string.IsNullOrWhiteSpace(strikeDefinitionId) || string.IsNullOrWhiteSpace(routineInterruptionId) ||
                !(curiosityGain >= 0 && curiosityGain <= 1) || !(curiosityRelief >= 0 && curiosityRelief <= 1))
                throw new ArgumentException("Invalid Titan profile.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool wait = false, returnToNest = false;
            foreach (var intent in intents)
            {
                if (intent == null || !ids.Add(intent.Id)) throw new ArgumentException("Duplicate Titan intent.");
                wait |= intent.Task == TitanTask.Wait;
                returnToNest |= intent.Task == TitanTask.ReturnToNest && intent.WhileCarrying;
            }
            if (!wait || !returnToNest || searchOffsets.Length == 0 || !searchOffsets[0].Equals(Vector2.zero))
                throw new ArgumentException("Titan requires waiting, returning to the nest and a search from the last sample.");

            var offsets = new HashSet<Vector2>();
            foreach (var offset in searchOffsets)
                if (!(offset.sqrMagnitude <= 1) || !offsets.Add(offset))
                    throw new ArgumentException("Invalid or duplicate Titan search offset.");

            this.perceptionKinds = new Dictionary<string, TitanMemoryKind>(StringComparer.Ordinal);
            foreach (var pair in perceptionKinds)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == TitanMemoryKind.Nest ||
                    !Enum.IsDefined(typeof(TitanMemoryKind), pair.Value) || !this.perceptionKinds.TryAdd(pair.Key, pair.Value))
                    throw new ArgumentException("Invalid Titan evidence mapping.");
            }
            this.intents = (TitanIntentDefinition[])intents.Clone();
            this.searchOffsets = (Vector2[])searchOffsets.Clone();
            (Id, Schedule, SwitchMargin, TerritoryMetres, PursuitMetres, ThreatTicks, StrikeCooldownTicks,
                StrikeDefinitionId, RoutineInterruptionId, CuriosityGain, CuriosityRelief) =
                (id, schedule, switchMargin, territoryMetres, pursuitMetres, threatTicks, strikeCooldownTicks,
                    strikeDefinitionId, routineInterruptionId, curiosityGain, curiosityRelief);
        }

        internal bool Classify(string evidenceTypeId, out TitanMemoryKind kind)
        {
            kind = default;
            return evidenceTypeId != null && perceptionKinds.TryGetValue(evidenceTypeId, out kind);
        }
    }
}
