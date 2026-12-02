using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class MissionFlowStage
    {
        [SerializeField] private MissionStage stage;
        [SerializeField] private string titleKey;
        [SerializeField] private Objective[] objectives;
        [SerializeField] private string advanceOn;

        internal MissionStage Stage => stage;
        internal string TitleKey => titleKey;
        internal Objective[] Objectives => objectives;
        internal string AdvanceOn => advanceOn;
    }
}
