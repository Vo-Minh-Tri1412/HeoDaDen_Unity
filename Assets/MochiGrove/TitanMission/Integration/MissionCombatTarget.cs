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
            // Any living witness creature can be hurt; there is no civilian/guard special-casing.
            MissionCombatRole.Guard => session.IsField && session.Fact(witnessId) is { health: > 0, diedAt: < 0, escapedAt: < 0, arrivedAt: < 0 } fact &&
                fact.role != WitnessRole.WallPublic,
            _ => false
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
                    session.DamageTitan(DamageRules.Resolve(request.Damage, before));
                    remaining = session.Data.titanHp;
                    break;
                case MissionCombatRole.Guard:
                    before = session.Fact(witnessId).health;
                    remaining = session.DamageWitness(witnessId, DamageRules.Resolve(request.Damage, before), transform.position);
                    break;
                default:
                    return default;
            }
            return new DamageResult(before - remaining, remaining);
        }
    }
}
