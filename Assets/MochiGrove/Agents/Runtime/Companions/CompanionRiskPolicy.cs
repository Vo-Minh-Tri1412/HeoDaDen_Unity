using System;
using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionRiskPolicy
    {
        private readonly float hardThreat;
        private readonly float baseBudget;
        private readonly float affinityGain;
        private readonly int maximumGuards;

        public CompanionRiskPolicy(float hardThreat, float baseBudget, float affinityGain, int maximumGuards)
        {
            if (!InformationReadings.Normalized(hardThreat) || !InformationReadings.Normalized(baseBudget) ||
                !InformationReadings.Normalized(affinityGain) || baseBudget + affinityGain > hardThreat ||
                maximumGuards < 0 || maximumGuards > 16)
                throw new ArgumentException("Invalid companion risk policy.");
            this.hardThreat = hardThreat;
            this.baseBudget = baseBudget;
            this.affinityGain = affinityGain;
            this.maximumGuards = maximumGuards;
        }

        public CompanionConstraint Evaluate(in PlanReading reading, int affinity, bool discretionary, bool requiresMana)
        {
            if (reading.MissionConflict)
                return CompanionConstraint.Goal;
            if (reading.SurvivalUrgent || reading.Threat01 > hardThreat)
                return CompanionConstraint.Threat;
            if (reading.GuardContacts > maximumGuards)
                return CompanionConstraint.Patrol;
            if (!reading.Capable)
                return CompanionConstraint.Condition;
            if (requiresMana && (!InformationReadings.NonNegative(reading.Mana) ||
                !InformationReadings.NonNegative(reading.CastCost) || !InformationReadings.NonNegative(reading.Reserve) ||
                reading.Mana - reading.CastCost < reading.Reserve))
                return CompanionConstraint.Reserve;
            if (!reading.KnownRoute || !reading.GuardCountComplete || reading.GuardContacts < 0 ||
                !InformationReadings.Normalized(reading.Threat01))
                return CompanionConstraint.Unverified;
            if (discretionary && reading.Threat01 > baseBudget + affinityGain * (affinity / 100f))
                return CompanionConstraint.Trust;
            return CompanionConstraint.None;
        }
    }
}
