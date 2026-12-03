using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentPhysicalState
    {
        public string id;
        public long wakeAt = -1;
        public long sleepExecution;
        public string sleepActor;
        public long fleeUntil;
        public Vector3 dangerOrigin;
        public bool bound, gagged, disarmed;
        public string carrier;
        public int fireTicks;
        public bool hasPose;
        public Vector3 position;
        public Quaternion rotation;

        internal AgentPhysicalState Capture(Transform view)
        {
            var saved = (AgentPhysicalState)MemberwiseClone();
            saved.hasPose = wakeAt >= 0 || bound || hasPose;
            if (saved.hasPose)
            {
                saved.position = view.position;
                saved.rotation = view.rotation;
            }
            return saved;
        }

        internal PhysicalActorCondition Condition(long tick, bool dead)
        {
            var holder = string.IsNullOrEmpty(carrier) ? default : new AgentId(carrier);
            return new PhysicalActorCondition(dead, wakeAt < 0 ? null : wakeAt, bound, gagged, tick < fleeUntil,
                holder, holder.IsValid ? "carry" : null);
        }
    }
}
