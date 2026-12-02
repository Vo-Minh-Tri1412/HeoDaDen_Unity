using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    public sealed partial class MissionSession
    {
        internal MissionFlowStage CurrentFlowStage => Tuning.flow ? Tuning.flow.Find(Data.stage, out _) : null;
        internal bool ShowingField => IsField || Data.stage == MissionStage.Recorded;
        internal bool GuardIdentifiedTitan
        {
            get
            {
                foreach (var fact in Data.witnesses)
                    if (Military(fact) && fact.seenAt >= 0) return true;
                return false;
            }
        }

        internal bool HasEnoughCivilianSightings
        {
            get
            {
                int count = 0;
                foreach (var fact in Data.witnesses)
                    if (fact.role == WitnessRole.CivilianGroup && fact.seenAt >= 0 && ValidPublicGroup(fact.id) &&
                        ++count >= Tuning.requiredGroups) return true;
                return false;
            }
        }

        internal bool Completed(Objective objective) => Data.completedObjectives.Contains(objective.Id);

        internal bool TickFlow(Vector3 player)
        {
            Data.player = player;
            bool recorded = false;
            if (!Tuning.flow) return recorded;
            while (Tuning.flow.Find(Data.stage, out int index) is MissionFlowStage stage)
            {
                foreach (var objective in stage.Objectives)
                    if (!Completed(objective) && objective.Evaluate(this))
                        Data.completedObjectives.Add(objective.Id);
                if (string.IsNullOrEmpty(stage.AdvanceOn) || !Data.completedObjectives.Contains(stage.AdvanceOn) ||
                    !Tuning.flow.TryNext(index, out var next)) break;

                EnterStage(next);
                recorded |= next == MissionStage.Recorded;
            }
            return recorded;
        }

        private void EnterStage(MissionStage stage)
        {
            Data.stage = stage;
            if (stage == MissionStage.Campaign && Data.campaignStarted < 0) Data.campaignStarted = Data.clock;
            if (stage == MissionStage.Recorded)
            {
                Data.recordedAt = Data.clock;
                Data.recordedDeaths = Data.deaths;
            }
        }

        private void ValidateFlowProgress(HashSet<string> objectiveIds)
        {
            bool recorded = Data.stage == MissionStage.Recorded;
            if (Tuning.flow && Data.stage != MissionStage.Hub && CurrentFlowStage == null ||
                Data.completedObjectives == null || Data.completedObjectives.Count > (objectiveIds?.Count ?? 0) ||
                !TimeInHistory(Data.recordedAt) || recorded != (Data.recordedAt >= 0) ||
                recorded && (!Tuning.flow || Data.recordedAt < Math.Max(Data.campaignStarted, Data.publicAt)) ||
                Data.recordedDeaths < 0 || Data.recordedDeaths > Data.deaths ||
                !double.IsFinite(Data.nestGuardStartedAt) || Data.nestGuardStartedAt < 0 || Data.nestGuardStartedAt > Data.clock)
                throw new InvalidDataException("Invalid mission flow progress.");
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in Data.completedObjectives)
                if (!objectiveIds.Contains(id) || !unique.Add(id))
                    throw new InvalidDataException("Invalid or duplicate completed objective.");
        }

        internal bool TitanRestingAtNest
        {
            get
            {
                if (Data.sandbox?.eggOwner != SandboxEggOwner.Nest || Data.sandbox.titanPursuing || !TitanWithinNestGuardRadius)
                    return false;
                double phase = (Data.clock - Data.nestGuardStartedAt) %
                    (Tuning.sandboxNestGuardSeconds + Tuning.sandboxNestRestSeconds);
                return phase >= Tuning.sandboxNestGuardSeconds;
            }
        }

        internal bool CanTakeNestEgg => Data.sandbox?.eggOwner == SandboxEggOwner.Nest &&
            (Data.titanHp <= 0 || !TitanWithinNestGuardRadius || TitanRestingAtNest);

        private bool TitanWithinNestGuardRadius
        {
            get
            {
                Vector3 offset = Data.titan - Tuning.sandboxNest;
                offset.y = 0f;
                return offset.sqrMagnitude <= Tuning.sandboxNestGuardRadius * Tuning.sandboxNestGuardRadius;
            }
        }

        internal void ReturnEggToNest()
        {
            var memory = Data.sandbox;
            memory.eggOwner = SandboxEggOwner.Nest;
            memory.eggPosition = Tuning.sandboxNest;
            memory.titanHasScent = memory.titanHasDestination = false;
            Data.nestGuardStartedAt = Data.clock;
        }

        internal void TakeEgg()
        {
            var memory = Data.sandbox;
            if (memory.eggOwner == SandboxEggOwner.Nest && Data.titanHp > 0)
            {
                memory.titanLastScent = Tuning.sandboxNest;
                memory.titanHasScent = true;
                memory.titanHasDestination = false;
                memory.titanSearchUntil = Data.clock + Tuning.sandboxSearchSeconds;
            }
            memory.eggOwner = SandboxEggOwner.Player;
        }
    }
}
