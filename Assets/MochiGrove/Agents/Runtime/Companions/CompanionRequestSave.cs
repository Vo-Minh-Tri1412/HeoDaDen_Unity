using System;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionRequestSave
    {
        public string sender, recipient, request, job, plan, target, goalRegion, rendezvousRegion;
        public int revision, quantity;
        public Vector3 goal, rendezvous;
        public long expires;

        public CompanionRequestSave(in CompanionRequest value)
        {
            sender = value.Sender.Value;
            recipient = value.Recipient.Value;
            request = value.RequestId;
            job = value.JobId;
            plan = value.PlanId;
            target = value.TargetInstanceId;
            revision = value.Revision;
            quantity = value.Quantity;
            goalRegion = value.Goal.RegionId;
            goal = value.Goal.Position;
            rendezvousRegion = value.Rendezvous.RegionId;
            rendezvous = value.Rendezvous.Position;
            expires = value.ExpiresTick;
        }

        public CompanionRequest Read() => new(new AgentId(sender), new AgentId(recipient), request, job,
            plan, target, revision, quantity, new AgentWorldPoint(goalRegion, goal),
            new AgentWorldPoint(rendezvousRegion, rendezvous), expires);
    }
}
