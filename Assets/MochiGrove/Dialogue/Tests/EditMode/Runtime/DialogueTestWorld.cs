using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Dialogue.Tests.EditMode.Runtime
{
    internal sealed class DialogueTestWorld : IDialogueWorld
    {
        internal readonly SubjectRef Guard = new(SubjectKind.Agent, "guard", 2);
        internal readonly SubjectRef Traveler = new(SubjectKind.Agent, "traveler", 1);
        internal readonly SubjectRef Bystander = new(SubjectKind.Agent, "bystander", 1);
        internal readonly List<DialogueHandoff> Handoffs = new();
        internal readonly HashSet<SubjectRef> Missing = new();
        internal readonly HashSet<SubjectRef> Gagged = new();
        internal readonly HashSet<SubjectRef> CannotUnderstand = new();
        internal readonly HashSet<(SubjectRef, SubjectRef)> Blocked = new();
        internal readonly Dictionary<SubjectRef, int> Generations = new();
        internal Func<DialogueConditionRead, DialogueTruth> Condition = _ => DialogueTruth.Unknown;
        internal Func<DialogueHandoff, DialogueHandoffResult> Commit = _ => DialogueHandoffResult.Applied;
        internal float Distance = 3;
        internal float Reach = 4;
        internal bool DenyLease;
        internal bool RevokeReadOnAcquire;
        internal bool ShopOwnsFocus;
        internal int ReleaseCount;
        internal int Capacity => participants.Count;
        internal string ReasonTextKey;

        private readonly Dictionary<ActionExecutionId, (SubjectRef First, SubjectRef Second)> participants = new();
        private long sequence;

        public bool TryReadAccess(in SubjectRef speaker, in SubjectRef? listener, long tick,
            out DialogueAccessRead reading)
        {
            reading = default;
            if (!Ready(speaker) || (listener.HasValue && !Ready(listener.Value)))
                return false;
            bool understands = !listener.HasValue || !CannotUnderstand.Contains(listener.Value);
            bool qualified = !listener.HasValue || !Blocked.Contains((speaker, listener.Value));
            var point = new AgentWorldPoint("region", new Vector3(5, 0, 7));
            reading = new DialogueAccessRead(point, Distance, Reach, true, !Gagged.Contains(speaker),
                listener.HasValue, listener.HasValue, understands, qualified, true);
            return true;
        }

        private bool Ready(in SubjectRef actor) => !Missing.Contains(actor) &&
            (!Generations.TryGetValue(actor, out int current) || actor.Generation == current);

        public DialogueTruth Evaluate(in DialogueConditionRead query) => Condition(query);

        public bool TryIssueExecution(in SubjectRef initiator, out ActionExecutionId execution)
        {
            execution = new ActionExecutionId(initiator, ++sequence);
            return true;
        }

        public bool TryAcquire(in ActionExecutionId execution, in SubjectRef initiator, in SubjectRef partner)
        {
            if (DenyLease || ShopOwnsFocus || participants.Count != 0)
                return false;
            participants.Add(execution, (initiator, partner));
            if (RevokeReadOnAcquire)
                Missing.Add(partner);
            return true;
        }

        public bool Owns(in ActionExecutionId execution) => participants.ContainsKey(execution);

        public void Release(in ActionExecutionId execution)
        {
            if (participants.Remove(execution))
                ++ReleaseCount;
        }

        public DialogueHandoffResult TryHandoff(in DialogueHandoff handoff, out string reasonTextKey)
        {
            Handoffs.Add(handoff);
            reasonTextKey = ReasonTextKey;
            return Commit(handoff);
        }
    }
}
