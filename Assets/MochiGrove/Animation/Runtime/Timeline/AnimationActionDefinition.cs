using System;
using System.Collections.Generic;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public sealed class AnimationActionDefinition
    {
        private readonly AnimationVariant[] variants;
        private readonly Dictionary<string, AnimationMarker> ownerMarkers = new(StringComparer.Ordinal);
        internal IReadOnlyList<AnimationMarker> CosmeticMarkers { get; }
        public string Id { get; }

        public AnimationActionDefinition(string id, AnimationVariant[] variants, params AnimationMarker[] markers)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Action Id is required.", nameof(id));
            Id = id;
            this.variants = (AnimationVariant[])variants.Clone();
            for (int i = 0; i < variants.Length; i++)
            {
                var row = variants[i] ?? throw new ArgumentException("Null animation variant.");
                for (int j = 0; j < i; j++)
                    if (variants[j].Matches(row.Driver, row.Partner, row.Exact))
                        throw new ArgumentException($"Duplicate animation variant for {id}.");
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var cosmetic = new List<AnimationMarker>();
            foreach (var marker in markers)
            {
                if (marker == null || !ids.Add(marker.Id))
                    throw new ArgumentException($"Duplicate or missing marker for {id}.");
                if (marker.OwnerCommitted) ownerMarkers.Add(marker.Id, marker);
                else cosmetic.Add(marker);
            }
            CosmeticMarkers = cosmetic.AsReadOnly();
        }

        internal AnimationVariant Resolve(AnimationRigIdentity driver, AnimationRigIdentity partner)
        {
            if (driver == null) return null;
            AnimationVariant fallback = null;
            foreach (var variant in variants)
            {
                if (variant.Matches(driver, partner, true)) return variant;
                if (variant.Matches(driver, partner, false)) fallback = variant;
            }
            return fallback;
        }

        internal bool TryOwnerMarker(string id, out AnimationMarker marker) => ownerMarkers.TryGetValue(id, out marker);
    }
}
