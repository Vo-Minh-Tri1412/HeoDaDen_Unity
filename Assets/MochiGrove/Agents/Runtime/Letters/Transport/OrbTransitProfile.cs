using System;

namespace MochiGrove.Agents.Runtime.Letters.Transport
{
    public readonly struct OrbTransitProfile
    {
        public readonly float SpeedMetersPerSecond, ReceiveRadiusMeters;
        public readonly int DelayTicks;

        public OrbTransitProfile(float speedMetersPerSecond, float receiveRadiusMeters, int delayTicks)
        {
            if (!InformationReadings.NonNegative(speedMetersPerSecond) || speedMetersPerSecond <= 0 ||
                !InformationReadings.NonNegative(receiveRadiusMeters) || delayTicks < 0)
                throw new ArgumentException("Invalid orb transit profile.");
            (SpeedMetersPerSecond, ReceiveRadiusMeters, DelayTicks) =
                (speedMetersPerSecond, receiveRadiusMeters, delayTicks);
        }
    }
}
