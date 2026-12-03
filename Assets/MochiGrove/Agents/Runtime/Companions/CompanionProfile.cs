using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionProfile
    {
        public string Id { get; }
        public int InitialAffinity { get; }
        public CompanionRiskPolicy Risk { get; }
        public IReadOnlyDictionary<string, CompanionJob> Jobs { get; }
        public IReadOnlyDictionary<string, CompanionChoicePolicy> Choices { get; }
        public IReadOnlyDictionary<CompanionConstraint, string> Reasons { get; }

        public CompanionProfile(string id, int initialAffinity, CompanionRiskPolicy risk,
            IEnumerable<CompanionJob> jobs, IEnumerable<CompanionChoicePolicy> choices,
            IReadOnlyDictionary<CompanionConstraint, string> reasons)
        {
            if (!InformationReadings.HasId(id) || initialAffinity < 0 || initialAffinity > 100)
                throw new ArgumentException("Invalid companion profile.");
            Id = id;
            InitialAffinity = initialAffinity;
            Risk = risk ?? throw new ArgumentNullException(nameof(risk));
            var jobCatalog = new Dictionary<string, CompanionJob>(StringComparer.Ordinal);
            var choiceCatalog = new Dictionary<string, CompanionChoicePolicy>(StringComparer.Ordinal);
            var reasonKeys = new Dictionary<CompanionConstraint, string>();
            foreach (var job in jobs ?? throw new ArgumentNullException(nameof(jobs)))
                jobCatalog.Add(job.Id, job);
            foreach (var choice in choices ?? throw new ArgumentNullException(nameof(choices)))
                choiceCatalog.Add(choice.Id, choice);
            foreach (CompanionConstraint constraint in Enum.GetValues(typeof(CompanionConstraint)))
            {
                if (constraint == CompanionConstraint.None)
                    continue;
                if (reasons == null || !reasons.TryGetValue(constraint, out var key) || !InformationReadings.HasId(key))
                    throw new ArgumentException("Missing companion reason localization key.", nameof(reasons));
                reasonKeys.Add(constraint, key);
            }

            Jobs = new ReadOnlyDictionary<string, CompanionJob>(jobCatalog);
            Choices = new ReadOnlyDictionary<string, CompanionChoicePolicy>(choiceCatalog);
            Reasons = new ReadOnlyDictionary<CompanionConstraint, string>(reasonKeys);
        }
    }
}
