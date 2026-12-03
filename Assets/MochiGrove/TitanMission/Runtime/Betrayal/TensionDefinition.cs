using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [CreateAssetMenu(menuName = "MochiGrove/Missions/Chapter Tension")]
    public sealed class TensionDefinition : ScriptableObject
    {
        // TODO(author) Tune war pressure and public support and author the priority-ordered ending rows.
        [SerializeField] private SoldierRankWeight[] ranks = Array.Empty<SoldierRankWeight>();
        [SerializeField, Min(0)] private float warPerDamage, overrunWar, confirmedLureWar;
        [SerializeField, Min(0)] private float supportPerPublicGroup, witnessedInterceptionSupport;
        [SerializeField] private TensionEndingRule[] endings = Array.Empty<TensionEndingRule>();

        public float WarPerDamage => warPerDamage;
        public float OverrunWar => overrunWar;
        public float ConfirmedLureWar => confirmedLureWar;
        public float SupportPerPublicGroup => supportPerPublicGroup;
        public float WitnessedInterceptionSupport => witnessedInterceptionSupport;

        public bool IsValid
        {
            get
            {
                if (ranks == null || endings == null || !ValidWeight(warPerDamage) || !ValidWeight(overrunWar) ||
                    !ValidWeight(confirmedLureWar) || !ValidWeight(supportPerPublicGroup) || !ValidWeight(witnessedInterceptionSupport))
                    return false;

                var rankIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var rank in ranks)
                {
                    if (string.IsNullOrWhiteSpace(rank.RankId) || !rankIds.Add(rank.RankId) || !ValidWeight(rank.WarPressure))
                        return false;
                }
                foreach (var row in endings)
                {
                    if (!row.IsValid)
                        return false;
                }
                return true;
            }
        }

        public bool TryReadRankWeight(string rankId, out float weight)
        {
            foreach (var rank in ranks)
            {
                if (rank.RankId == rankId)
                {
                    weight = rank.WarPressure;
                    return true;
                }
            }
            weight = 0f;
            return false;
        }

        public string SelectEnding(TensionSummary summary)
        {
            if (summary == null)
                throw new ArgumentNullException(nameof(summary));
            foreach (var row in endings)
            {
                if (row.Matches(summary))
                    return row.OutcomeId;
            }
            return null;
        }

        internal static bool ValidWeight(float value) => float.IsFinite(value) && value >= 0f;
    }
}
