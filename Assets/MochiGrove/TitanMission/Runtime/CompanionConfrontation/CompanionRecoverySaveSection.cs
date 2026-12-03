using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    [Serializable]
    public sealed class CompanionRecoverySaveSection
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public string duel, outcome, region, deathReceipt;
        public DuelDisposition disposition;
        public Vector3 collapse;
        public long decided, wake, processedThrough;
        public bool contactCut, finishRequested, completed;
    }
}
