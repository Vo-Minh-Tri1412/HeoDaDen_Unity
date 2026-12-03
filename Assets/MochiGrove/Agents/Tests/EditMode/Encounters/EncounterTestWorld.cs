using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Encounters;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Agents.Tests.EditMode.Encounters
{
    internal sealed class EncounterTestWorld : IAbstractEncounterWorld, IReportChannelWorld
    {
        internal readonly SubjectRef Scout = new(SubjectKind.Agent, "scout", 1);
        internal readonly SubjectRef Guard = new(SubjectKind.Agent, "guard", 1);
        internal readonly SubjectRef Escort = new(SubjectKind.Agent, "escort", 1);
        internal readonly List<HitResolved> Hits = new();
        internal readonly List<EncounterOrder> Orders = new();
        internal EncounterStatus ReadStatus = EncounterStatus.Ready;
        internal EncounterStatus CommitStatus = EncounterStatus.Committed;
        internal bool AllowHandoff = true, ReverseRead, CertifyContact = true, Contested = true, FailAfterEffect;
        internal int ScoutHealth = 31;
        internal EncounterStep? Transferred;
        internal EncounterIntent ScoutIntent = EncounterIntent.Withdraw;

        internal EncounterContactWindow Window(string id = "episode", long from = 0, long to = 20) =>
            new(id, from, to, new[] { Scout, Escort, Guard }, true);

        public EncounterStatus Read(in EncounterStep step, IReadOnlyList<SubjectRef> participants, out EncounterFrame frame)
        {
            frame = null;
            if (ReadStatus != EncounterStatus.Ready)
                return ReadStatus;

            // TODO(author) SD10 scenario scores and route settings, for rules only.
            var actors = new[]
            {
                new EncounterActorRead(Scout, "a", ScoutIntent, 0, true, true, .72f, .72f, .72f, .72f, .72f,
                    moveId: "scout", routeSegmentId: "withdraw"),
                new EncounterActorRead(Guard, "b", EncounterIntent.Strike, 0, true, false, .65f, .65f, .65f, .65f, .65f,
                    moveId: "guard"),
                new EncounterActorRead(Escort, "b", EncounterIntent.Strike, 0, true, false, .52f, .52f, .52f, .52f, .52f,
                    moveId: "escort")
            };
            var pairs = new[]
            {
                new EncounterPairRead(Scout, Guard, 70, CertifyContact ? "scout-contact" : null, step.Tick, Contested),
                new EncounterPairRead(Guard, Scout, 70, CertifyContact ? "guard-contact" : null, step.Tick),
                new EncounterPairRead(Escort, Scout, 90, CertifyContact ? "escort-contact" : null, step.Tick)
            };
            if (ReverseRead)
            {
                Array.Reverse(actors);
                Array.Reverse(pairs);
            }
            frame = new EncounterFrame(step, 0, actors, pairs);
            return EncounterStatus.Ready;
        }

        public EncounterStatus TryCommit(EncounterFrame frame, IReadOnlyList<EncounterOrder> orders, out EncounterStepReceipt receipt)
        {
            if (CommitStatus != EncounterStatus.Committed)
            {
                receipt = null;
                return CommitStatus;
            }

            Orders.AddRange(orders);
            var keys = orders.Select(order => CommitCanonicalOrder(frame.Step, order)).ToArray();
            if (FailAfterEffect && keys.Length > 0)
                throw new InvalidOperationException("Fixture effect owner could not finish the step.");
            receipt = new EncounterStepReceipt(frame.Step, keys);
            return CommitStatus;
        }

        internal ActionEffectKey CommitCanonicalOrder(in EncounterStep step, in EncounterOrder order)
        {
            var execution = new ActionExecutionId(order.Actor, step.Ordinal);
            var key = new ActionEffectKey(execution, order.MoveOrRouteId, 0, order.Recipient);
            if (order.Kind == EncounterEffectKind.ResolveImpact && order.Recipient.Value.Equals(Scout))
            {
                // TODO(author) Fixture owner has already resolved mitigation; resolver only proposes contact.
                ScoutHealth -= 9;
                Hits.Add(new HitResolved(new ImpactKey(execution, order.MoveOrRouteId, order.Recipient, null),
                    step.Tick, default, default, "region",
                    (0, 0, 0), (9, ScoutHealth), default, default, false, null));
            }
            return key;
        }

        public bool TryTransferNear(in EncounterStep step, IReadOnlyList<SubjectRef> participants)
        {
            if (AllowHandoff)
                Transferred = step;
            return AllowHandoff;
        }

        public bool CanSend(in ReportDelivery delivery, ReportChannel channel, long tick) => true;
        public bool CanReceive(in ReportDelivery delivery, ReportChannel channel, long tick) => true;
    }
}
