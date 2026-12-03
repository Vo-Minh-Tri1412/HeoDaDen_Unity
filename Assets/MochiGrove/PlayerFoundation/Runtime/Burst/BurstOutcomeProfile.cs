using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    public abstract class BurstOutcomeProfile : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string cueKey;

        public string Id => id;
        public string CueKey => cueKey;
        public abstract bool IsPureMana { get; }
        public abstract int DurationTicks { get; }
        public virtual float? FixedMana => null;

        public virtual bool IsValid(CastMethod method) => BurstId.Valid(id) && DurationTicks > 0 &&
            (!FixedMana.HasValue || FixedMana.Value is >= 8 and <= 40);
    }
}
