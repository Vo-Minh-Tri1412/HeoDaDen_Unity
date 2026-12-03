using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public sealed class AbstractEncounterRule
    {
        private readonly EncounterProfile profile;
        private readonly EncounterRandom random;

        public AbstractEncounterRule(EncounterProfile profile, EncounterRandom random)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public IReadOnlyList<EncounterOrder> Plan(EncounterFrame frame)
        {
            var sides = frame.Actors.GroupBy(actor => actor.SideId, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal).ToArray();
            if (sides.Length > 2)
                throw new ArgumentException("More than two sides requires Near.", nameof(frame));

            string sideA = sides.Length > 0 ? sides[0].Key : null;
            bool opposing = sides.Length == 2;
            int edge = 0;
            if (opposing)
            {
                edge = TeamPower(sides[0], frame.SideAStealthBonus) - TeamPower(sides[1], frame.SideBStealthBonus) +
                    random.DrawSigned(frame.Step, 0, profile.Variance);
            }

            var orders = new List<EncounterOrder>();
            foreach (var actor in frame.Actors.OrderBy(value => value.Actor, Comparer<SubjectRef>.Create(EncounterContactWindow.CompareSubjects)))
            {
                if (!InformationReadings.HasId(actor.RouteSegmentId) || (!actor.CanAct && !actor.CanWithdraw))
                    continue;
                bool contested = frame.Pairs.Any(pair => pair.Observer.Equals(actor.Actor) && pair.ExitContested);
                int ownEdge = actor.SideId == sideA ? edge : -edge;
                if ((actor.Intent == EncounterIntent.Advance && actor.CanAct && !contested) ||
                    (actor.Intent == EncounterIntent.Avoid && actor.CanAct && !contested) ||
                    (actor.Intent == EncounterIntent.Withdraw && actor.CanWithdraw && (!contested || (opposing && ownEdge >= profile.EscapeMargin))))
                    orders.Add(new EncounterOrder(EncounterEffectKind.AdvanceRoute, actor.Actor, null, actor.RouteSegmentId));
            }

            if (frame.Step.Phase == EncounterPhase.Exchange && opposing)
            {
                var impacts = new List<EncounterOrder>(2);
                if (edge > -profile.Edge)
                    AddImpact(frame, sides[0], sides[1], impacts);
                if (edge < profile.Edge)
                    AddImpact(frame, sides[1], sides[0], impacts);

                // Any equal-tick impacts go through the C07 owner's existing tie-break.
                orders.AddRange(impacts.OrderBy(impact => impact.ContactTick));
            }
            return orders.AsReadOnly();
        }

        private static int TeamPower(IEnumerable<EncounterActorRead> side, int stealthBonus)
        {
            int strongest = 0;
            int total = 0;
            bool active = false;
            foreach (var actor in side)
            {
                if (!actor.CanAct)
                    continue;

                active = true;
                strongest = Math.Max(strongest, actor.Power);
                total += actor.Power;
            }
            return active ? strongest + (total - strongest) / 2 + stealthBonus : 0;
        }

        private static void AddImpact(EncounterFrame frame, IEnumerable<EncounterActorRead> side,
            IEnumerable<EncounterActorRead> opponents, List<EncounterOrder> impacts)
        {
            var subjectOrder = Comparer<SubjectRef>.Create(EncounterContactWindow.CompareSubjects);
            foreach (var actor in side.Where(value => value.CanAct && value.Intent == EncounterIntent.Strike &&
                    InformationReadings.HasId(value.MoveId)).OrderByDescending(value => value.Power)
                .ThenBy(value => value.Actor, subjectOrder))
            {
                var contact = frame.Pairs.Where(pair => pair.Observer.Equals(actor.Actor) && pair.ContactCandidateId != null &&
                        opponents.Any(other => pair.Subject.Equals(other.Actor)))
                    .OrderByDescending(pair => pair.Exposure).ThenBy(pair => pair.Subject, subjectOrder).FirstOrDefault();
                if (contact.ContactCandidateId == null)
                    continue;

                impacts.Add(new EncounterOrder(EncounterEffectKind.ResolveImpact, actor.Actor, contact.Subject,
                    actor.MoveId, contact.ContactCandidateId, contact.ContactTick));
                return;
            }
        }
    }
}
