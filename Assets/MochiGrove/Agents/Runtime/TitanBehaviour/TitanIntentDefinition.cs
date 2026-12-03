using System;
using System.Linq;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public sealed class TitanIntentDefinition
    {
        private readonly TitanUtilityTerm[] terms;

        public string Id { get; }
        public TitanTask Task { get; }
        public TitanMemoryKind? TargetKind { get; }
        public string CapabilityId { get; }
        public string PartId { get; }
        public bool WhileCarrying { get; }

        public TitanIntentDefinition(string id, TitanTask task, TitanMemoryKind? targetKind,
            string capabilityId, string partId, bool whileCarrying, params TitanUtilityTerm[] terms)
        {
            if (string.IsNullOrWhiteSpace(id) || !Enum.IsDefined(typeof(TitanTask), task) ||
                targetKind.HasValue && !Enum.IsDefined(typeof(TitanMemoryKind), targetKind.Value) ||
                terms == null || terms.Any(term => term == null) || terms.Sum(term => (double)term.Weight) <= 0 ||
                whileCarrying && task is not (TitanTask.ReturnToNest or TitanTask.Rest or TitanTask.Confront) ||
                task == TitanTask.Wait && (targetKind.HasValue || capabilityId != null || partId != null) ||
                (task is TitanTask.ReturnToNest or TitanTask.GuardNest) && targetKind != TitanMemoryKind.Nest ||
                task == TitanTask.Forage && targetKind != TitanMemoryKind.Food ||
                task == TitanTask.Confront && targetKind != TitanMemoryKind.Danger)
                throw new ArgumentException("Invalid Titan intent definition.");
            (Id, Task, TargetKind, CapabilityId, PartId, WhileCarrying) =
                (id, task, targetKind, capabilityId, partId, whileCarrying);
            this.terms = (TitanUtilityTerm[])terms.Clone();
        }

        internal float Score(in AgentNeeds needs, float curiosity, float territory, float confidence)
        {
            double score = 0, weights = 0;
            foreach (var term in terms)
            {
                float input = term.Drive switch
                {
                    TitanDrive.Constant => 1,
                    TitanDrive.Hunger => needs.hunger,
                    TitanDrive.Fatigue => needs.fatigue,
                    TitanDrive.Curiosity => curiosity,
                    TitanDrive.Territory => territory,
                    _ => confidence
                };
                weights += term.Weight;
                score += term.Score(input);
            }
            return (float)(score / weights);
        }
    }
}
