using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class MissionCombatTarget : MonoBehaviour, IDamageReceiver
    {
        [SerializeField] private MissionCombatRole role;
        [SerializeField] private string witnessId;
        private MissionSession session;
        internal void Bind(MissionSession next) => session = next;

        public bool CanReceiveHits => isActiveAndEnabled && session != null && (role switch
        {
            MissionCombatRole.Titan => session.CanDamageTitan,
            MissionCombatRole.Tabby => session.Data.stage == MissionStage.Duel && session.Data.tabbyHp > 0,
            _ => session.Fact(witnessId) is { health: > 0, hostile: true, diedAt: < 0, escapedAt: < 0, arrivedAt: < 0 }
        });

        public DamageResult ReceiveHit(HitRequest request)
        {
            if (!CanReceiveHits || !request.IsValid) return default;
            float before;
            float remaining;
            switch (role)
            {
                case MissionCombatRole.Titan:
                    before = session.Data.titanHp;
                    session.DamageTitan(request.Damage);
                    remaining = session.Data.titanHp;
                    break;
                case MissionCombatRole.Tabby:
                    before = session.Data.tabbyHp;
                    session.DamageTabby(request.Damage);
                    remaining = session.Data.tabbyHp;
                    break;
                default:
                    before = session.Fact(witnessId).health;
                    remaining = session.DamageGuard(witnessId, request.Damage);
                    break;
            }
            return new DamageResult(before - remaining, remaining);
        }
    }
}
