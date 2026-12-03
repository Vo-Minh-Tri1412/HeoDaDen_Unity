using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.EggCondition;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.EggCondition
{
    internal sealed class EggTestWorld : IEggConditionWorld, IEggLedgerWorld, IEggRollWorld, IWildlifeWorld
    {
        internal static readonly Guid Egg = new("a2fbef64-8b62-4d14-9d4d-2df96e685f38");
        internal static readonly Guid Entry = new("f0986479-13ed-4eed-8796-f5a21412e2b0");
        internal static readonly SubjectRef Subject = new(SubjectKind.WorldObject, Egg.ToString(), 1);

        internal double Cold = -4, Ambient = 18, Hot = 25;
        internal long ColdUntil, WarmUntil, Revision;
        internal bool Full, Closed, SocketBusy, Guarded, Unsafe, Fleeing, MissingHeat, RefuseLoss, Dead, VerifiedDrop;
        internal string Container = "ground";
        internal AgentWorldPoint Position = new("snow", Vector3.zero);
        internal EggLost? Tombstone;
        internal int Moves;

        // TODO(author) Exaggerated test curves make thermal deadlines observable in a short fixture.
        internal static EggDefinition Definition(string id = "egg.test", float hardShell = 120) =>
            new(id, new[] { new Vector2(-4, .125f), new Vector2(18, .5f), new Vector2(25, .5f) },
                new[] { new Vector2(-4, .36f), new Vector2(18, 1), new Vector2(25, 2) },
                new[] { Vector2.zero, new Vector2(hardShell, 1) });

        internal EggConditionSystem Open(EggDefinition profile = null, double fresh = 1)
        {
            profile ??= Definition();
            return new EggConditionSystem(this, _ => profile, new[]
            {
                new EggConditionState
                {
                    Egg = Egg, Recipient = Subject, DefinitionId = profile.Id, Freshness = fresh,
                    Integrity = 1, DecayStartFreshness = fresh
                }
            });
        }

        internal static ActionEffectKey Key(int sequence, int generation = 1) =>
            new(new ActionExecutionId(new SubjectRef(SubjectKind.Agent, "actor.test", generation), sequence),
                "effect.test", 0, Subject);

        public bool TrySample(Guid egg, long firstTick, long throughTick, out long sampledThrough, out double celsius)
        {
            sampledThrough = firstTick <= ColdUntil ? Math.Min(ColdUntil, throughTick) :
                firstTick <= WarmUntil ? Math.Min(WarmUntil, throughTick) : throughTick;
            celsius = firstTick <= ColdUntil ? Cold : firstTick <= WarmUntil ? Ambient : Hot;
            return egg == Egg && !MissingHeat;
        }

        public bool TryTombstone(in EggLost loss)
        {
            if (RefuseLoss || Tombstone.HasValue || loss.Egg != Egg) return false;
            Tombstone = loss;
            return true;
        }

        public bool TryRead(Guid egg, out Guid entry, out SubjectRef subject, out string containerId,
            out AgentWorldPoint location, out long revision)
        {
            (entry, subject, containerId, location, revision) = (Entry, Subject, Container, Position, Revision);
            return egg == Egg && !Tombstone.HasValue;
        }

        public bool TryCommit(in EggMoveReceipt request, Guid entry, string sourceContainerId,
            Predicate<EggAccess> admit, out long revision, out AgentWorldPoint location)
        {
            revision = Revision;
            location = Position;
            var access = new EggAccess(!Dead, true, true, !Closed, !Closed, !Full, !SocketBusy, Guarded,
                !Unsafe, Unsafe, Container == "ground", Fleeing,
                VerifiedDrop && Dead && (Container == "pockets" || Container == "mother.socket"));
            if (entry != Entry || sourceContainerId != Container || request.ExpectedRevision != Revision ||
                !admit(access)) return false;
            Container = request.TargetContainerId ?? "ground";
            Position = request.Target;
            location = Position;
            Moves++;
            revision = ++Revision;
            return true;
        }

        public bool TryPrepareRoll(in WildlifeActionRequest request, out EggMoveReceipt move)
        {
            var execution = new ActionExecutionId(new SubjectRef(SubjectKind.Agent, request.Actor.Value, 1),
                request.Execution);
            var key = new ActionEffectKey(execution, request.WorldEffectId, 0, Subject);
            move = new EggMoveReceipt(key, Egg, request.Tick, Revision, 0, EggMove.Roll, null,
                new AgentWorldPoint(Position.RegionId, Position.Position + Vector3.forward), false);
            return !Fleeing;
        }

        public bool CanExecute(in WildlifeActionRequest request) => request.WorldEffectId == "flee.test";

        public bool TryCommit(in WildlifeActionRequest request, out AgentWorldPoint effectLocation)
        {
            effectLocation = Position;
            return CanExecute(request);
        }
    }
}
