using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime.Claims;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [CreateAssetMenu(menuName = "MochiGrove/Missions/Secret Deal")]
    public sealed class SecretDealDefinition : ScriptableObject
    {
        [SerializeField] private string id, offerTextKey;
        [SerializeField] private string[] acceptConditions = Array.Empty<string>();
        [SerializeField] private string[] handoverConditions = Array.Empty<string>();
        [SerializeField] private string[] alternateHandoverConditions = Array.Empty<string>();
        [SerializeField] private EvidenceCriterion[] requiredEvidence = Array.Empty<EvidenceCriterion>();
        [SerializeField] private DealReward reward;
        // TODO(author) Configure deadlines in world ticks. -1 represents an opportunity without this deadline.
        [SerializeField] private long acceptByTick = -1, deliverWithinTicks = -1;

        public string Id => id;
        public string OfferTextKey => offerTextKey;
        public long AcceptByTick => acceptByTick;
        public long DeliverWithinTicks => deliverWithinTicks;
        public DealReward Reward => reward;
        public IReadOnlyList<string> AcceptConditions => Array.AsReadOnly(acceptConditions);
        public IReadOnlyList<string> HandoverConditions => Array.AsReadOnly(handoverConditions);
        public IReadOnlyList<string> AlternateHandoverConditions => Array.AsReadOnly(alternateHandoverConditions);
        public IReadOnlyList<EvidenceCriterion> RequiredEvidence => Array.AsReadOnly(requiredEvidence);

        public bool IsValid => HasId(id) && HasId(offerTextKey) && reward.IsValid &&
            acceptByTick >= -1 && (deliverWithinTicks == -1 || deliverWithinTicks > 0) &&
            ValidIds(acceptConditions) && ValidIds(handoverConditions) &&
            ValidIds(alternateHandoverConditions) && ValidEvidence();

        private bool ValidEvidence()
        {
            if (requiredEvidence == null)
                return false;
            var distinct = new HashSet<string>(StringComparer.Ordinal);
            foreach (var criterion in requiredEvidence)
            {
                if (!criterion.IsValid || !distinct.Add(criterion.TypeId))
                    return false;
            }
            return true;
        }

        private static bool ValidIds(string[] values)
        {
            if (values == null)
                return false;
            var distinct = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (!HasId(value) || !distinct.Add(value))
                    return false;
            }
            return true;
        }

        private static bool HasId(string value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();
    }
}
