using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>The body system owns body revision and part reads consumed by melee, PhysicalActions, and Integration.</summary>
    public interface IAgentBodyRead
    {
        bool TryReadPlan(in SubjectRef subject, long tick, out string bodyPlanId, out long revision);
        bool TryReadExactPart(in SubjectRef subject, long revision, string partId, out PartCondition condition);
        bool TryReadSocket(in SubjectRef subject, long revision, string socketId,
            out BodySocket socket, out Guid? entryId);
        bool TryCollectCoverage(in SubjectRef subject, long revision, string exactPartId,
            Vector3 localIncoming, List<BodyCoverageRead> destination);
    }
}
