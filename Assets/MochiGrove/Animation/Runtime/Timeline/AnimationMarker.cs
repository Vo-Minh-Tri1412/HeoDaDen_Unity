using System;
using MochiGrove.Animation.Runtime.Contracts;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public sealed class AnimationMarker
    {
        public string Id { get; }
        public string SegmentId { get; }
        public MarkerKind Kind { get; }
        public bool OwnerCommitted { get; }
        public double Offset { get; }
        public bool Partner { get; }

        public AnimationMarker(string id, string segmentId, MarkerKind kind, bool ownerCommitted = true,
            double offset = 0, bool partner = false)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(segmentId) ||
                !Enum.IsDefined(typeof(MarkerKind), kind) || !double.IsFinite(offset) || offset < 0 || offset > 1 ||
                (ownerCommitted && partner) || (!ownerCommitted &&
                (kind == MarkerKind.HitOpen || kind == MarkerKind.HitClose || kind == MarkerKind.Release)))
                throw new ArgumentException("Invalid animation marker.");
            (Id, SegmentId, Kind, OwnerCommitted, Offset, Partner) = (id, segmentId, kind, ownerCommitted, offset, partner);
        }
    }
}
