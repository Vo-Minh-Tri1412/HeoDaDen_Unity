using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    internal sealed class PhysicalActionTestWorld : IPhysicalActionWorld, IAgentAttention, IBodyEvidenceStore, ISurpriseRead
    {
        public readonly Dictionary<AgentId, PhysicalActorReadings> Actors = new();
        public readonly Dictionary<(AgentId, AgentId), AgentAttention> Attention = new();
        public readonly Dictionary<(SubjectRef, SubjectRef), (SightReading sight, AgentAttitude attitude)> Surprise = new();
        public readonly Dictionary<string, BodyEvidence> Bodies = new();
        public readonly List<PhysicalActionEffect> Applied = new();
        public readonly List<PhysicalActionEffect> Attempts = new();
        public bool InReach = true;
        public bool SlotAvailable = true;
        public PhysicalContact Contact = new("hand", "contact", "fixture.socket", null);
        public Func<PhysicalActionEffect, bool> Reject;

        private readonly Dictionary<(AgentId, long, int), PhysicalActionOutcome> commits = new();
        private readonly Dictionary<AgentId, (AgentId, long, int)> sleepSources = new();

        public bool TryReadActor(AgentId actor, out PhysicalActorReadings readings) =>
            Actors.TryGetValue(actor, out readings);

        public bool TryReadContact(in PhysicalActionRequest request, PhysicalVerbDefinition verb, out PhysicalContact contact)
        {
            contact = Contact;
            return InReach;
        }

        public bool TryGetAttention(AgentId observer, AgentId actor, long tick, out AgentAttention attention) =>
            Attention.TryGetValue((observer, actor), out attention);

        public bool TryReadDefenderWindow(in SubjectRef defender, in SubjectRef initiator, long tick,
            out SightReading sight, out AgentAttitude attitude)
        {
            bool found = Surprise.TryGetValue((defender, initiator), out var window);
            (sight, attitude) = window;
            return found;
        }

        public void CollectObservers(AgentId actor, long tick, List<AgentAttention> destination) =>
            throw new NotSupportedException();

        public bool TryGetBody(string bodyId, out BodyEvidence body) => Bodies.TryGetValue(bodyId, out body);

        public bool TryCreateBody(in CasualtyFact death, in BodyEvidence body) => throw new NotSupportedException();

        public bool TryUpdateBody(in BodyEvidence replacement, long expectedRevision) => throw new NotSupportedException();

        public void SetCondition(AgentId actor, PhysicalActorCondition condition)
        {
            var current = Actors[actor];
            Actors[actor] = new PhysicalActorReadings(current.Archetype, condition, current.Parts,
                current.Attachments, current.Strength, current.Courage01);
        }

        public void ReplaceSleepSource(AgentId target, AgentId actor, long execution) =>
            sleepSources[target] = (actor, execution, 0);

        public bool TryCommit(in PhysicalActionEffect effect, out PhysicalActionOutcome outcome)
        {
            var request = effect.Request;
            var key = (request.Actor, request.Execution, effect.StageIndex);
            Attempts.Add(effect);
            if (commits.TryGetValue(key, out outcome))
                return true;
            if (Reject?.Invoke(effect) == true)
                return false;

            BodyEvidence? body = null;
            PhysicalActorCondition? condition = null;
            var target = request.Target.Actor;
            if (target.IsValid)
            {
                var previous = Actors[target].Condition;
                switch (effect.EffectId)
                {
                    case "fixture.sleep":
                        sleepSources[target] = key;
                        condition = new PhysicalActorCondition(false, effect.CommitTick + 5, false, false, false, default, null);
                        break;
                    case "fixture.wake":
                        if (!sleepSources.TryGetValue(target, out var source) ||
                            !source.Equals((request.Actor, request.Execution, -2 - effect.StageIndex)) ||
                            previous.IsDead || !previous.WakeTick.HasValue || effect.CommitTick < previous.WakeTick)
                            return false;
                        sleepSources.Remove(target);
                        condition = new PhysicalActorCondition(false, null, previous.IsBound, previous.IsGagged,
                            previous.IsFleeing, previous.Carrier, previous.CarrierSocketId);
                        break;
                    case "fixture.extended":
                        condition = new PhysicalActorCondition(true, null, false, false, false, default, null);
                        break;
                    case "fixture.carry":
                        if (!SlotAvailable || previous.Carrier.IsValid)
                            return false;
                        condition = new PhysicalActorCondition(false, previous.WakeTick, previous.IsBound, previous.IsGagged,
                            previous.IsFleeing, request.Actor, "fixture.carry-slot");
                        break;
                    case "fixture.release":
                        condition = new PhysicalActorCondition(previous.IsDead, previous.WakeTick, previous.IsBound,
                            previous.IsGagged, previous.IsFleeing, default, null);
                        break;
                    case "fixture.detach":
                        var actorReadings = Actors[target];
                        var attachments = new List<SocketAttachment>(actorReadings.Attachments);
                        string socketId = effect.Contact.TargetSocketId;
                        if (attachments.RemoveAll(item => item.socketId == socketId) != 1)
                            return false;
                        Actors[target] = new PhysicalActorReadings(actorReadings.Archetype, previous,
                            actorReadings.Parts, attachments, actorReadings.Strength, actorReadings.Courage01);
                        condition = previous;
                        break;
                    default:
                        condition = previous;
                        break;
                }
                SetCondition(target, condition.Value);
            }
            else
            {
                if (!Bodies.TryGetValue(request.Target.BodyId, out var previous) ||
                    previous.Disposition == BodyDisposition.Destroyed ||
                    (previous.Carrier.IsValid && !previous.Carrier.Equals(request.Actor)))
                    return false;
                bool release = effect.StageIndex == PhysicalActions.ReleaseStageIndex;
                if (!release && !SlotAvailable)
                    return false;
                body = new BodyEvidence(previous.BodyId, previous.Deceased, previous.Location,
                    Quaternion.identity, previous.MassKg, previous.MaterialStateId, previous.LootContainerId,
                    release ? BodyDisposition.AtRest : BodyDisposition.Carried, release ? default : request.Actor,
                    release ? null : "fixture.carry-slot", previous.Revision + 1);
                Bodies[previous.BodyId] = body.Value;
            }

            outcome = new PhysicalActionOutcome(effect, condition, body);
            commits.Add(key, outcome);
            Applied.Add(effect);
            return true;
        }
    }
}
