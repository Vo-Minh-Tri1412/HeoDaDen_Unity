using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionPlan
    {
        public string Id { get; }
        public IReadOnlyList<string> Steps { get; }
        public string CastStep { get; }
        public bool Discretionary { get; }
        public int? Quantity { get; }

        public CompanionPlan(string id, IEnumerable<string> steps, bool discretionary = true,
            string castStep = null, int? quantity = null)
        {
            var ordered = new List<string>(steps ?? throw new ArgumentNullException(nameof(steps)));
            var ids = new HashSet<string>(ordered, StringComparer.Ordinal);
            if (!InformationReadings.HasId(id) || ordered.Count == 0 || ids.Count != ordered.Count ||
                ordered.Exists(step => !InformationReadings.HasId(step)) ||
                (castStep != null && !ids.Contains(castStep)) || quantity <= 0)
                throw new ArgumentException("Invalid companion plan.");
            Id = id;
            Steps = ordered.AsReadOnly();
            Discretionary = discretionary;
            CastStep = castStep;
            Quantity = quantity;
        }
    }
}
