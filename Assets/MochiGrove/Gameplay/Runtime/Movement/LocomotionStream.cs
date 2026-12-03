using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Movement
{
    public sealed class LocomotionStream : ILocomotionRead
    {
        private readonly SubjectRef subject;
        private readonly ActionExecutionId travel;
        private LocomotionRead latest;
        private int ordinal;
        private bool sampled;

        public event Action<GroundContact> GroundContactCommitted;

        public LocomotionStream(SubjectRef subject, long travelExecution)
        {
            if (string.IsNullOrWhiteSpace(subject.InstanceId) || subject.Generation < 0 || travelExecution <= 0)
                throw new ArgumentException("A registered subject and travel execution are required.");
            this.subject = subject;
            travel = new ActionExecutionId(subject, travelExecution);
        }

        public bool Publish(long tick, string stance, string gait, Vector3 localVelocity, bool supported, float cycle)
        {
            if (tick < 0 || (sampled && tick <= latest.Tick) || string.IsNullOrWhiteSpace(stance) ||
                string.IsNullOrWhiteSpace(gait) || !float.IsFinite(cycle) || cycle < 0 || cycle >= 1 ||
                !float.IsFinite(localVelocity.x) || !float.IsFinite(localVelocity.y) ||
                !float.IsFinite(localVelocity.z))
                return false;
            latest = new LocomotionRead(subject, stance, gait, localVelocity, supported, cycle, tick);
            sampled = true;
            return true;
        }

        public bool CommitContact(long tick, string region, string part, string surface, Vector3 point)
        {
            if (!sampled || tick != latest.Tick || !latest.Supported || string.IsNullOrWhiteSpace(region) ||
                string.IsNullOrWhiteSpace(part) || string.IsNullOrWhiteSpace(surface) ||
                !float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z) ||
                ordinal == int.MaxValue)
                return false;
            var key = new ActionEffectKey(travel, "ground-contact", ++ordinal, null);
            GroundContactCommitted?.Invoke(new GroundContact(key, region, part, surface, point, tick));
            return true;
        }

        public bool TryRead(in SubjectRef subject, long tick, out LocomotionRead reading)
        {
            reading = default;
            if (!sampled || !this.subject.Equals(subject) || tick < latest.Tick) return false;
            reading = latest;
            return true;
        }
    }
}
