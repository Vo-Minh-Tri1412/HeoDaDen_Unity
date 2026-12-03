using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.MountTravel;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.MountTravel
{
    internal sealed class MountTestWorld : IMountWorld, IAgentFooting, IActionParticipation
    {
        internal readonly Dictionary<SubjectRef, AgentWorldPoint> Positions = new();
        internal readonly Dictionary<SubjectRef, float> Cargo = new();
        internal readonly Dictionary<SubjectRef, SubjectRef> MountedOn = new();
        private readonly Dictionary<ActionExecutionId, SubjectRef?> held = new();

        internal StepSupport Standing = StepSupport.Ready, Route = StepSupport.Ready;
        internal bool LeftBlocked, RightBlocked, RevisionChanged, ReleaseReady, RoutineAvailable;
        internal float LegMultiplier = 1;
        internal long Revision = 1;
        internal float LastLoad, LargestPairDelta;
        internal int SupportLost, StreamRequests, StepCommits;

        internal static SubjectRef Agent(string id) => new(SubjectKind.Agent, id, 1);
        internal static AgentWorldPoint Point(float x = 0, float z = 0) => new("field", new Vector3(x, 0, z));

        public bool TryReadHorse(in SubjectRef horse, SubjectRef? rider, out MountFrame frame)
        {
            float cargo = Cargo.GetValueOrDefault(horse) + (rider.HasValue ? 60 : 0);
            frame = new MountFrame(Positions[horse], 0, 300, cargo, cargo > 100 ? .5f : 1,
                LegMultiplier, 1, true, true);
            return true;
        }

        public bool TryReadRider(in SubjectRef rider, out AgentWorldPoint pose, out bool alive)
        {
            alive = true;
            return Positions.TryGetValue(rider, out pose);
        }

        public bool TryPairTarget(in SubjectRef horse, in SubjectRef rider, string seatId, SeatPhase phase,
            int side, long tick, out AgentWorldPoint destination, out bool phaseEnd)
        {
            destination = phase == SeatPhase.Mounting ? Point(2) : Point(1);
            phaseEnd = true;
            return side == -1 ? !LeftBlocked : !RightBlocked;
        }

        public bool TryMoveRider(in SubjectRef horse, in SubjectRef rider, string seatId, in AgentWorldPoint from,
            in AgentWorldPoint to, SeatPhase phase, bool? seatAuthority, long tick)
        {
            LargestPairDelta = Mathf.Max(LargestPairDelta, Vector3.Distance(from.Position, to.Position));
            Positions[rider] = to;
            if (seatAuthority == true) MountedOn.Add(rider, horse);
            if (seatAuthority == false) MountedOn.Remove(rider);
            return true;
        }

        public bool TryReleaseIncapacitated(in SubjectRef horse, in SubjectRef rider, string seatId,
            in AgentWorldPoint origin, long tick)
        {
            if (!ReleaseReady || !MountedOn.Remove(rider)) return false;
            Positions[rider] = origin;
            return true;
        }

        public StepSupport ResolveSegment(in SubjectRef horse, in AgentWorldPoint from, in AgentWorldPoint goal,
            float maxMetres, long tick, out AgentWorldPoint directionTarget)
        {
            directionTarget = new AgentWorldPoint(from.RegionId, Vector3.MoveTowards(from.Position, goal.Position, maxMetres));
            return Route;
        }

        public bool TryCommitStep(in SubjectRef horse, in AgentWorldPoint from, in AgentWorldPoint to,
            string gait, long footingRevision, long tick)
        {
            if (RevisionChanged || footingRevision != Revision) return false;
            Positions[horse] = to;
            StepCommits++;
            return true;
        }

        public void OnSupportLost(in SubjectRef horse, long tick) => SupportLost++;
        public void RequestStream(in AgentWorldPoint location) => StreamRequests++;
        public bool TryReadRoutineTarget(in SubjectRef horse, long tick, out AgentWorldPoint target)
        {
            target = Point(0, 30);
            return RoutineAvailable;
        }

        public StepSupport Probe(in SubjectRef actor, in AgentWorldPoint from, in AgentWorldPoint to, string gaitId,
            float supportedKg, long tick, out AgentWorldPoint supportedTo, out long worldRevision)
        {
            LastLoad = supportedKg;
            supportedTo = to;
            worldRevision = Revision;
            return from.Position.Equals(to.Position) ? Standing : StepSupport.Ready;
        }

        public bool TryAcquire(in ActionExecutionId execution, ActionKind kind, SubjectRef? partner)
        {
            foreach (var pair in held)
                if (pair.Key.Driver.Equals(execution.Driver) || NullableSubjectEquals(pair.Value, partner)) return false;
            return held.TryAdd(execution, partner);
        }

        public bool Owns(in ActionExecutionId execution) => held.ContainsKey(execution);
        public bool Release(in ActionExecutionId execution) => held.Remove(execution);

        private static bool NullableSubjectEquals(SubjectRef? a, SubjectRef? b) => System.Nullable.Equals(a, b);
    }
}
