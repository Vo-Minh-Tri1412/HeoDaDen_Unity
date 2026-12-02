using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.PlayerAvatar.Runtime
{
    [DisallowMultipleComponent]
    public sealed class AvatarBodyBindings : MonoBehaviour
    {
        [SerializeField] private AgentBodyPlan bodyPlan;
        [SerializeField] private AvatarBodyPartBinding[] parts = Array.Empty<AvatarBodyPartBinding>();
        [SerializeField] private Transform[] sockets = Array.Empty<Transform>();

        public AgentBodyPlan BodyPlan => bodyPlan;
        public IReadOnlyList<AvatarBodyPartBinding> Parts => parts;

        public bool TryGetSocket(string socketId, out Transform anchor)
        {
            foreach (var socket in sockets)
            {
                if (socket && string.Equals(socket.name, socketId, StringComparison.Ordinal))
                {
                    anchor = socket;
                    return true;
                }
            }
            anchor = null;
            return false;
        }
    }
}
