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
        public const int ThermalSandboxVersion = 5;
        public const int FlowSandboxVersion = 6;
        public const int AgentSandboxVersion = 7;
        public const int SandboxVersion = 8;
        public int schemaVersion = Version;
        public MissionStage stage;
        public MissionLesson lessons; // reserved
        public bool knowsSchedules, trialScanned, trialMapRead, hasSummoning, wonDuel, helpedKingdom, riverFrozen; // reserved
        public int duelLosses, briefingPage; // reserved
        public MissionCause searchCause, publicCause;
        public string searchSource, publicSource;
        public double searchAt = -1, publicAt = -1;
        public long searchTriggerTick = -1, searchDecisionTick = -1, searchDeploymentTick = -1;
        public double clock, campaignStarted = -1;
        public List<string> completedObjectives = new();
        public double recordedAt = -1;
        public int recordedDeaths;
        public double nestGuardStartedAt;
        public List<WitnessFact> witnesses = new List<WitnessFact>();
        public List<MissionSignal> clues = new List<MissionSignal>();
        public string traceData;
        public long nextTraceId;
        public int eggSlot = -1; // reserved
        public Vector3 titan, player;
        public Vector3 tabby, lastObserved, flamePosition; // reserved
        public double lastObservedAt = -1; // reserved
        public double warmUntil; // reserved
        public double restUntil;
        public bool atWall;
        public bool hasRestPoint;
        public Vector3 restPoint;
        public int deaths;
        public float tabbyHp; // reserved
        public float titanHp;
        public string playerData;
        public string agentData;
        public ExpeditionState expedition;
        public SandboxState sandbox;
    }
}
