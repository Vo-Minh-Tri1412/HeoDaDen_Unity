using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionJob
    {
        public string Id { get; }
        public long MaximumTicks { get; }
        public IReadOnlyList<CompanionPlan> Plans { get; }

        // First plan is the primary plan. Remaining entries are ordered counteroffers.
        public CompanionJob(string id, long maximumTicks, params CompanionPlan[] plans)
        {
            if (!InformationReadings.HasId(id) || maximumTicks < 60 || maximumTicks > 216000 ||
                plans == null || plans.Length < 1 || plans.Length > 4)
                throw new ArgumentException("Invalid companion job.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var plan in plans)
            {
                if (plan == null || !ids.Add(plan.Id))
                    throw new ArgumentException("Duplicate or missing companion plan.");
            }
            Id = id;
            MaximumTicks = maximumTicks;
            Plans = Array.AsReadOnly((CompanionPlan[])plans.Clone());
        }

        public CompanionPlan FindPlan(string id)
        {
            foreach (var plan in Plans)
            {
                if (plan.Id == id)
                    return plan;
            }
            return null;
        }
    }
}
