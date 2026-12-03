using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [Serializable]
    public struct DealReward
    {
        // TODO(author) Choose the reward and its quantity.
        [SerializeField] private string rewardId;
        [SerializeField] private int quantity;

        public string RewardId => rewardId;
        public int Quantity => quantity;
        public bool IsValid => !string.IsNullOrWhiteSpace(rewardId) && rewardId == rewardId.Trim() && quantity > 0;
    }
}
