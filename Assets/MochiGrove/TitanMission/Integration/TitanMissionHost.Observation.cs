using System;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private ActionTiming titanStrikeTiming;
        private FoundationHealthReceiver sandboxPlayerHealth;
        internal ActionPhase TitanStrikePhase => titan.Strike.Phase;
        internal int TitanStrikeTicksUntilContact => titan.Strike.Phase == ActionPhase.Windup
            ? titan.Strike.Timing.ActiveStart - titan.Strike.ElapsedTicks : 0;

        private void BindSandboxCombat()
        {
            sandboxPlayerHealth = actor.GetComponent<FoundationHealthReceiver>();
            if (!sandboxPlayerHealth) throw new InvalidOperationException("The sandbox actor needs a bound combat damage receiver.");
            // Preserve the sandbox's flat armor mitigation. Health ownership and evasion are shared.
            sandboxPlayerHealth.Bind(vitals, inventory, (damage, defense) => Mathf.Max(1, damage - defense));
            int windup = Mathf.Max(1, ActionTiming.ToTicks(tuning.sandboxStrikeWindup));
            int recovery = Mathf.Max(1, ActionTiming.ToTicks(tuning.attackInterval));
            titanStrikeTiming = new ActionTiming(windup, windup + 1, windup + 1, recovery - 1);
        }

        private void ApplySandboxThreat()
        {
            var data = Session.Data;
            var behavior = data.sandbox;
            var strike = titan.Strike;
            if (!behavior.titanPursuing || data.titanHp <= 0)
            {
                strike.Cancel();
                return;
            }
            if (strike.IsRunning)
            {
                strike.Step();
                if (strike.Phase != ActionPhase.Active) return;
            }
            Vector3 player = actor.transform.position;
            bool canStrike = Vector3.Distance(player, data.titan) <= tuning.sandboxStrikeRange &&
                !Physics.Linecast(data.titan + Vector3.up * 2.25f, player + Vector3.up, blockers, QueryTriggerInteraction.Ignore);
            if (!strike.IsRunning)
            {
                if (canStrike) strike.TryBegin(titanStrikeTiming);
                return;
            }
            if (!canStrike)
            {
                Say("The Blue missed.");
                return;
            }

            const int titanActorId = 2;
            var contact = new HitRequest(titanActorId, strike.ExecutionId, "the-blue.strike", tuning.meleeThreat,
                player + Vector3.up, (player - data.titan).normalized);
            var damage = sandboxPlayerHealth.ReceiveHit(contact);
            if (damage.Evaded)
            {
                Say("Dodged The Blue's strike.");
                return;
            }
            if (!damage.Applied) return;
            Say("The Blue counterattacked.");
            if (damage.RemainingHealth > 0) return;
            behavior.titanPursuing = false;
            strike.Cancel();
            if (sandbox.Orb.Active) sandbox.Orb.End();
            Place(fieldSpawn.position);
            var stats = inventory.Stats;
            vitals.ChangeHealth(stats.MaxHealth, stats.MaxHealth);
        }

        private void CheckOddEgg(SandboxState state, double now)
        {
            if (state.guardCheckedEgg && (state.guardCheckedPosition - state.eggPosition).sqrMagnitude < .36f) return;
            foreach (var guard in witnesses)
            {
                if (!guard.CanInvestigate(Session) || !guard.SeesObject(sandboxEggTarget)) continue;
                state.guardCheckedEgg = true;
                state.guardCheckedPosition = state.eggPosition;
                guard.Investigate(state.eggPosition, now, ClueOrigin.Perceived);
                bool companion = RelayInvestigation(guard, state.eggPosition, now);
                Say(companion ? "Guard spotted something strange and called backup." : "Guard is inspecting something strange.");
                return;
            }
        }

        private void RelayFieldStimulus(MissionWitnessView origin, MissionSignal signal) =>
            RelayInvestigation(origin, signal.position, Session.Data.clock);

        private bool RelayInvestigation(MissionWitnessView origin, Vector3 point, double now)
        {
            MissionWitnessView recipient = null;
            float nearest = 18 * 18;
            foreach (var other in witnesses)
            {
                if (other == origin || !other.CanInvestigate(Session) || other.HasLiveInvestigation(now) ||
                    !field.World.IsReadyAt(other.transform.position)) continue;
                float distance = (other.transform.position - origin.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                recipient = other;
                nearest = distance;
            }
            if (!recipient) return false;
            recipient.Investigate(point, now, ClueOrigin.Reported, origin.Identity);
            return true;
        }

        private void ObserveSandbox()
        {
            double now = Session.Data.clock;
            if (now < nextObservation) return;
            nextObservation = now + .2;
            Transform eyes = view.Camera.transform;
            float range = (sandbox.Orb.Active ? sandbox.Orb.SightRange : tuning.scoutRange) * field.Visibility;
            var state = Session.Data.sandbox;

            Record(titanTarget, "the-blue", SandboxObservationKind.TheBlue, true, titan.Activity);
            foreach (var guard in sandbox.Orb.WatchTargets)
            {
                if (!guard || !guard.TryGetComponent<MissionWitnessView>(out var witness) || !witness.Presence) continue;
                Record(guard, witness.Identity, SandboxObservationKind.Guard, true, "Spotted");
            }
            string eggDetail = state.eggOwner switch
            {
                SandboxEggOwner.TheBlue => "Held by The Blue",
                SandboxEggOwner.Nest => "In nest",
                _ => "On the ground"
            };
            Record(sandboxEggTarget, "the-blue-egg", SandboxObservationKind.Egg, false, eggDetail);
            if (state.EggOnGround) CheckOddEgg(state, now);

            void Record(ReactionTarget target, string id, SandboxObservationKind kind, bool heading, string detail)
            {
                if (!target || !target.isActiveAndEnabled) return;
                var sight = scout.Sample(eyes, target, range, Mathf.Clamp(view.Camera.fieldOfView, 1, 170), blockers);
                if (!sight.Visible) return;
                var point = target.transform.position;
                state.Remember(id, kind, point, heading ? target.transform.eulerAngles.y : 0, heading, detail, now);
            }
        }
    }
}
