using System;
using MochiGrove.Agents.Runtime.EggCondition;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public sealed class TitanEggCare
    {
        public const int SectionVersion = 1;
        private readonly SubjectRef mother;
        private readonly Guid egg;
        private readonly EggCustodyAdapter custody;
        private readonly string carryContainer, nestContainer;
        private readonly AgentWorldPoint nest;
        private readonly long guardTicks, cycleTicks;
        private readonly float guardRadius;
        private TitanNestState state;

        public TitanEggCare(in SubjectRef mother, Guid egg, EggCustodyAdapter custody, string carryContainer,
            string nestContainer, in AgentWorldPoint nest, long guardTicks, long restTicks, float guardRadius,
            in TitanNestState saved)
        {
            if (mother.Kind != SubjectKind.Agent || string.IsNullOrWhiteSpace(mother.InstanceId) ||
                mother.Generation < 0 || egg == Guid.Empty || string.IsNullOrWhiteSpace(carryContainer) ||
                string.IsNullOrWhiteSpace(nestContainer) || carryContainer == nestContainer ||
                string.IsNullOrWhiteSpace(nest.RegionId) || !float.IsFinite(nest.Position.sqrMagnitude) ||
                guardTicks <= 0 || restTicks <= 0 || !float.IsFinite(guardRadius) || guardRadius <= 0 ||
                saved.DepositedAt < 0 || saved.DepositRevision < 0)
                throw new ArgumentException("Invalid Titan egg care configuration.");

            this.custody = custody ?? throw new ArgumentNullException(nameof(custody));
            this.mother = mother;
            this.egg = egg;
            this.carryContainer = carryContainer;
            this.nestContainer = nestContainer;
            this.nest = nest;
            this.guardTicks = guardTicks;
            cycleTicks = checked(guardTicks + restTicks);
            this.guardRadius = guardRadius;
            state = saved;
        }

        public TitanNestState Capture() => state;

        // IdentifiedEgg is authorized by the contact adapter at reach, after access and socket checks.
        public bool TryPickUp(in ActionEffectKey contact, long tick, Guid identifiedEgg, long sourceRevision,
            in AgentWorldPoint carryAnchor) =>
            contact.Execution.Driver.Equals(mother) && identifiedEgg == egg &&
            custody.TryMove(contact, tick, egg, sourceRevision, EggMove.PickUp, carryContainer, carryAnchor, out _);

        public bool TryDeposit(in ActionEffectKey contact, long tick, long sourceRevision)
        {
            if (!contact.Execution.Driver.Equals(mother) ||
                !custody.TryTransferFrom(contact, tick, egg, sourceRevision, carryContainer, nestContainer, nest,
                    out long revision))
                return false;

            if (revision > state.DepositRevision) state = new TitanNestState(tick, revision);
            return true;
        }

        public bool IsGuarded(in AgentWorldPoint motherPosition, bool alive, bool interrupted, long tick)
        {
            if (!alive || tick < state.DepositedAt || motherPosition.RegionId != nest.RegionId ||
                !custody.TryLocate(egg, out var holder, out _, out _) || holder != nestContainer)
                return false;

            Vector3 offset = motherPosition.Position - nest.Position;
            offset.y = 0;
            return offset.magnitude <= guardRadius &&
                (interrupted || (tick - state.DepositedAt) % cycleTicks < guardTicks);
        }
    }
}
