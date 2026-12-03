using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Scores one authored candidate from a filtered local decision frame for AgentUtility.Select.</summary>
    public sealed class MeleeUtilityProfile
    {
        private readonly MeleeUtilityTerm[] terms;
        public string Id { get; }
        public float Bias { get; }

        public MeleeUtilityProfile(string id, float bias, params MeleeUtilityTerm[] terms)
        {
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(bias) || terms == null)
                throw new ArgumentException("Invalid Melee utility definition.");
            (Id, Bias, this.terms) = (id, bias, (MeleeUtilityTerm[])terms.Clone());
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var term in terms)
                if (term.Curve == null || !ids.Add(term.SignalId)) throw new ArgumentException("Missing or duplicate utility term.");
        }

        public bool TryScore(IReadOnlyDictionary<string, float> localSignals, bool legal, out float score)
        {
            score = default;
            if (!legal) return false;
            double result = Bias;
            foreach (var term in terms)
            {
                if (localSignals.TryGetValue(term.SignalId, out float value) && MeleeRules.Unit(value))
                    result += term.Weight * (double)term.Curve.Sample(value);
                else if (term.Required) return false;
            }
            score = (float)result;
            return float.IsFinite(score);
        }
    }
}
