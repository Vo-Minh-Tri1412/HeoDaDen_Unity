using System;
using MochiGrove.Agents.Runtime.Companions;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxTabbySave
    {
        public Vector3 position, rendezvous, reportAt, orbAt;
        public bool responding;
        public string flareId, packetId;
        public long lastFlareTick, observedTick, receivedTick, expiresTick;
        public CompanionSaveSection companion;
    }
}
