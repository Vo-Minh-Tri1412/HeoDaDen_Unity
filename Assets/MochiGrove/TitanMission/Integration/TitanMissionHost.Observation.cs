using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private void ApplySandboxThreat()
        {
            var data = Session.Data;
            var behavior = data.sandbox;
            if (!behavior.titanPursuing || data.titanHp <= 0) return;
            Vector3 player = actor.transform.position;
            bool canStrike = Vector3.Distance(player, data.titan) <= tuning.sandboxStrikeRange &&
                !Physics.Linecast(data.titan + Vector3.up * 2.25f, player + Vector3.up, blockers, QueryTriggerInteraction.Ignore);
            if (!canStrike) { behavior.titanStrikeAt = -1; return; }
            if (behavior.titanStrikeAt < 0)
            {
                if (data.clock >= behavior.titanStrikeReadyAt)
                    behavior.titanStrikeAt = data.clock + tuning.sandboxStrikeWindup;
                return;
            }
            if (data.clock < behavior.titanStrikeAt) return;

            behavior.titanStrikeAt = -1;
            behavior.titanStrikeReadyAt = data.clock + tuning.attackInterval;
            var stats = inventory.Stats;
            vitals.ChangeHealth(-Mathf.Max(1, tuning.meleeThreat - stats.Defense), stats.MaxHealth);
            Say("The Blue đánh trả.");
            if (vitals.Health > 0) return;
            behavior.titanPursuing = false;
            if (sandbox.Orb.Active) sandbox.Orb.End();
            Place(fieldSpawn.position);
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
                guard.Investigate(state.eggPosition, now + 6);
                MissionWitnessView companion = null;
                float nearest = 18 * 18;
                foreach (var other in witnesses)
                {
                    if (other == guard || !other.CanInvestigate(Session)) continue;
                    float distance = (other.transform.position - guard.transform.position).sqrMagnitude;
                    if (distance >= nearest) continue;
                    companion = other;
                    nearest = distance;
                }
                if (companion) companion.Investigate(state.eggPosition, now + 6);
                Say(companion ? "Lính thấy vật lạ và gọi đồng đội đến xem." : "Lính đang kiểm tra một vật lạ.");
                return;
            }
        }

        private void ObserveSandbox()
        {
            double now = Session.Data.clock;
            if (now < nextObservation) return;
            nextObservation = now + .2;
            Transform eyes = view.Camera.transform;
            float range = sandbox.Orb.Active ? sandbox.Orb.SightRange : tuning.scoutRange;
            var state = Session.Data.sandbox;

            Record(titanTarget, "the-blue", SandboxObservationKind.TheBlue, true, titan.Activity);
            foreach (var guard in sandbox.Orb.WatchTargets)
            {
                if (!guard || !guard.TryGetComponent<MissionWitnessView>(out var witness) || !witness.Presence) continue;
                Record(guard, witness.Identity, SandboxObservationKind.Guard, true, "Đã nhìn thấy");
            }
            string eggDetail = state.eggOwner switch
            {
                SandboxEggOwner.TheBlue => "The Blue đang giữ",
                SandboxEggOwner.Nest => "Ở ổ",
                _ => "Trên mặt đất"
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
