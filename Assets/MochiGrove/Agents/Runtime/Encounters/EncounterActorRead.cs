using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public readonly struct EncounterActorRead
    {
        public readonly SubjectRef Actor;
        public readonly string SideId, MoveId, RouteSegmentId;
        public readonly EncounterIntent Intent;
        public readonly long OwnerRevision;
        public readonly int Power;
        public readonly bool CanAct, CanWithdraw;

        public EncounterActorRead(SubjectRef actor, string sideId, EncounterIntent intent, long ownerRevision,
            bool canAct, bool canWithdraw, float strength, float health, float morale, float terrain, float lightFit,
            string moveId = null, string routeSegmentId = null)
        {
            if (!InformationReadings.HasId(sideId) || !Enum.IsDefined(typeof(EncounterIntent), intent) || ownerRevision < 0)
                throw new ArgumentException("Invalid actor reading.");
            Power = (40 * Score(strength) + 25 * Score(health) + 15 * Score(morale) + 10 * Score(terrain) + 10 * Score(lightFit)) / 100;
            (Actor, SideId, Intent, OwnerRevision, CanAct, CanWithdraw, MoveId, RouteSegmentId) =
                (actor, sideId, intent, ownerRevision, canAct, canWithdraw, moveId, routeSegmentId);
        }

        private static int Score(float reading)
        {
            if (!InformationReadings.Normalized(reading))
                throw new ArgumentOutOfRangeException(nameof(reading));
            return (int)Math.Floor(reading * 100f + 0.5f);
        }
    }
}
