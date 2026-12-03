using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    public sealed class MountDefinition
    {
        private readonly MountGait[] gaits;
        private readonly Dictionary<string, int> order = new(StringComparer.Ordinal);

        public string Id { get; }
        public string SeatId { get; }
        public float RecoveryPerSecond { get; }
        public float AlarmHigh { get; }
        public float AlarmLow { get; }
        public long CalmTicks { get; }
        public float FleeMetres { get; }
        public float MountHorseMaxSpeed { get; }
        public float EntrySpeed { get; }
        public float PairTolerance { get; }
        public long ReservationTicks { get; }
        public float DeadZone { get; }
        public float ArrivalMetres { get; }
        public float MaxSegmentMetres { get; }
        public long BlockedTimeout { get; }
        public string AlarmGait { get; }
        public ReadOnlySpan<MountGait> Gaits => gaits;

        public MountDefinition(string id, string seatId, MountGait[] gaits, float recoveryPerSecond, float alarmHigh,
            float alarmLow, long calmTicks, float fleeMetres, float mountHorseMaxSpeed, float entrySpeed,
            float pairTolerance, long reservationTicks, float deadZone, float arrivalMetres, float maxSegmentMetres,
            long blockedTimeout, string alarmGait)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(seatId) || gaits == null || gaits.Length == 0 ||
                !float.IsFinite(recoveryPerSecond) || recoveryPerSecond < 0 ||
                !(alarmLow >= 0 && alarmLow < alarmHigh && alarmHigh <= 1) || calmTicks <= 0 ||
                !Positive(fleeMetres) || !float.IsFinite(mountHorseMaxSpeed) || mountHorseMaxSpeed < 0 ||
                !Positive(entrySpeed) || !Positive(pairTolerance) || reservationTicks <= 0 ||
                !(deadZone >= 0 && deadZone < 1) || !Positive(arrivalMetres) ||
                !Positive(maxSegmentMetres) || blockedTimeout <= 0)
                throw new ArgumentException("Invalid mount definition.");

            this.gaits = (MountGait[])gaits.Clone();
            for (int i = 0; i < gaits.Length; i++)
            {
                if (gaits[i].Id == null || i > 0 && gaits[i].MetresPerSecond <= gaits[i - 1].MetresPerSecond ||
                    !order.TryAdd(gaits[i].Id, i))
                    throw new ArgumentException("Gaits must have unique IDs in increasing speed order.");
            }
            if (IndexOf(alarmGait) < 0) throw new ArgumentException("Alarm gait is absent from the mount definition.");

            (Id, SeatId, RecoveryPerSecond, AlarmHigh, AlarmLow, CalmTicks, FleeMetres, MountHorseMaxSpeed,
                EntrySpeed, PairTolerance, ReservationTicks, DeadZone, ArrivalMetres, MaxSegmentMetres,
                BlockedTimeout, AlarmGait) =
                (id, seatId, recoveryPerSecond, alarmHigh, alarmLow, calmTicks, fleeMetres, mountHorseMaxSpeed,
                entrySpeed, pairTolerance, reservationTicks, deadZone, arrivalMetres, maxSegmentMetres,
                blockedTimeout, alarmGait);
        }

        internal int IndexOf(string gaitId) => gaitId != null && order.TryGetValue(gaitId, out int index) ? index : -1;

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }
}
