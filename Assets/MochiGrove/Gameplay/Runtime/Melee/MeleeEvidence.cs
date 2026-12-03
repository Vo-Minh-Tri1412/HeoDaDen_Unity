using System.Globalization;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public readonly struct MeleeEvidence
    {
        public readonly ActionEffectKey Effect;
        public readonly MeleeTraceProfile Profile;
        public readonly string RegionId;
        public readonly (float x, float y, float z) Position;
        public readonly long Tick;
        public long Expires => Tick + Profile.Lifetime;

        private MeleeEvidence(in ActionEffectKey effect, MeleeTraceProfile profile, string regionId,
            (float x, float y, float z) position, long tick) =>
            (Effect, Profile, RegionId, Position, Tick) = (effect, profile, regionId, position, tick);

        public static MeleeEvidence FromImpact(in HitResolved hit, MeleeTraceProfile profile)
        {
            string window = hit.Key.WindowId;
            // A length prefix preserves identity even when authored IDs contain arbitrary delimiters.
            string id = "melee.impact/" + window.Length.ToString(CultureInfo.InvariantCulture) + "/" +
                window + (hit.Key.WorldFeatureId ?? "");
            var effect = new ActionEffectKey(hit.Key.Execution, id, 0, hit.Key.Recipient);
            return new MeleeEvidence(effect, profile, hit.Contact.RegionId, hit.Contact.Point, hit.Tick);
        }

        // Used by the adapter to refresh a stationary supported mark with the same sample ordinal.
        public static bool TryFromSource(in ActionEffectKey effect, MeleeTraceProfile profile, string region,
            (float x, float y, float z) position, long tick, bool voice, bool gagged, bool needsSupport, bool supported,
            out MeleeEvidence evidence)
        {
            evidence = default;
            if (profile == null || string.IsNullOrWhiteSpace(region) || tick < 0 ||
                tick > long.MaxValue - profile.Lifetime || !float.IsFinite(position.x) ||
                !float.IsFinite(position.y) || !float.IsFinite(position.z) ||
                (voice && gagged) || (needsSupport && !supported)) return false;
            evidence = new MeleeEvidence(effect, profile, region, position, tick);
            return true;
        }
    }
}
