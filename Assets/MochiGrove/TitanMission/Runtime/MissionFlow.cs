using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Mission Flow")]
    public sealed class MissionFlow : ScriptableObject
    {
        [SerializeField] private MissionFlowStage[] stages;

        internal MissionStage First => stages[0].Stage;

        internal MissionFlowStage Find(MissionStage stage, out int index)
        {
            for (index = 0; index < stages.Length; index++)
                if (stages[index].Stage == stage) return stages[index];
            return null;
        }

        internal bool TryNext(int index, out MissionStage next)
        {
            next = index + 1 < stages.Length ? stages[index + 1].Stage : default;
            return index + 1 < stages.Length;
        }

        internal HashSet<string> Validate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var stageIds = new HashSet<MissionStage>();
            if (stages == null || stages.Length == 0)
                throw new InvalidOperationException("Mission flow needs at least one stage.");
            for (int i = 0; i < stages.Length; i++)
            {
                var stage = stages[i];
                if (stage == null || stage.Stage == MissionStage.Hub || !Enum.IsDefined(typeof(MissionStage), stage.Stage) ||
                    !stageIds.Add(stage.Stage) || string.IsNullOrWhiteSpace(stage.TitleKey) || stage.Objectives == null)
                    throw new InvalidOperationException("Invalid or duplicate mission stage.");
                bool hasExit = false;
                foreach (var objective in stage.Objectives)
                {
                    if (objective == null || !objective.Valid || !ids.Add(objective.Id))
                        throw new InvalidOperationException("Invalid or duplicate mission objective.");
                    hasExit |= objective.Id == stage.AdvanceOn;
                }
                if (i + 1 < stages.Length ? !hasExit : !string.IsNullOrEmpty(stage.AdvanceOn))
                    throw new InvalidOperationException("Mission stage exit must reference an objective in that stage.");
            }
            return ids;
        }
    }
}
