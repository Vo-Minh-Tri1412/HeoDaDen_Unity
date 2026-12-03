using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Companions
{
    public static class CompanionMountChoice
    {
        // The world supplies the assigned horse by incarnation and the footing/cargo reads for this tick.
        // Only MountTravel changes occupancy. A rider who is dismounting still has to wait for its receipt.
        public static CompanionTravelMode Evaluate(IMountTravel mount, in SubjectRef horse, AgentId rider,
            StepSupport mountSupport, StepSupport walkingSupport, bool horseCanTravel, bool custodyReady)
        {
            if (!mount.TryRead(horse, out var seat))
                return CompanionTravelMode.Wait;
            var mountedRoute = mountSupport == StepSupport.Ready && horseCanTravel && custodyReady;
            if (seat.rider.Equals(rider))
            {
                if (seat.phase == SeatPhase.Seated)
                    return mountedRoute ? CompanionTravelMode.Ride : CompanionTravelMode.RequestDismount;
                if (seat.phase != SeatPhase.OnFoot)
                    return CompanionTravelMode.Wait;
            }
            if (seat.phase == SeatPhase.OnFoot && !seat.rider.IsValid && mountedRoute)
                return CompanionTravelMode.RequestMount;
            return walkingSupport == StepSupport.Ready ? CompanionTravelMode.Walk : CompanionTravelMode.Wait;
        }
    }
}
