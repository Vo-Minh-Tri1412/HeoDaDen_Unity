using System;
using MochiGrove.Animation.Runtime.Contracts;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public sealed class AnimationSegment
    {
        public string Id { get; }
        public VisualPhase Phase { get; }
        public ClipSlice Driver { get; }
        public ClipSlice? Partner { get; }

        public AnimationSegment(string id, VisualPhase phase, ClipSlice driver, ClipSlice? partner = null)
        {
            if (string.IsNullOrWhiteSpace(id) || phase == VisualPhase.Finished || !Enum.IsDefined(typeof(VisualPhase), phase) ||
                driver.ClipId == null || (partner.HasValue && partner.Value.ClipId == null))
                throw new ArgumentException("Invalid animation segment.");
            (Id, Phase, Driver, Partner) = (id, phase, driver, partner);
        }
    }
}
