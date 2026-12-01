using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class MissionSnapshot
    {
        public const int PreviousVersion = 1;
        public const int Version = 2;
        public const int LegacyEggVersion = 3;
        public const int PreviousSandboxVersion = 4;
        public const int SandboxVersion = 5;
        public int schemaVersion = Version;
        public MissionStage stage;
        public MissionLesson lessons;
        public bool knowsSchedules, trialScanned, trialMapRead, hasSummoning, wonDuel, helpedKingdom, riverFrozen;
        public int duelLosses, briefingPage;
        public MissionCause searchCause, publicCause;
        public string searchSource, publicSource;
        public double searchAt = -1, publicAt = -1;
        public double clock, campaignStarted = -1;
        public List<WitnessFact> witnesses = new List<WitnessFact>();
        public List<MissionSignal> clues = new List<MissionSignal>();
        public int eggSlot = -1;
        public Vector3 titan, player, tabby, lastObserved, flamePosition;
        public double lastObservedAt = -1;
        public double warmUntil, restUntil;
        public bool atWall;
        public float tabbyHp, titanHp;
        public string playerData;
        public ExpeditionState expedition;
        public SandboxState sandbox;
    }
}
