using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class SandboxState
    {
        // These two fields are read only while migrating v3.
        public bool eggPlaced, retainedEggState;
        public SandboxEggOwner eggOwner;
        public bool EggOnGround => eggOwner == SandboxEggOwner.Ground;
        public List<SandboxObservation> observations = new();
        public Vector3 eggPosition;
        public bool foodPlaced;
        public bool foodCooked;
        public Vector3 foodPosition;
        public float foodHeatSeconds;
        public Vector3 firePosition;
        public double fireUntil;
        public int fireSequence;
        public bool titanHasScent;
        public Vector3 titanLastScent;
        public double titanSearchUntil;
        public bool titanHasDestination;
        public Vector3 titanDestination;
        public int titanSearchLeg;
        public bool titanPursuing;
        public double titanStrikeAt = -1, titanStrikeReadyAt;
        public bool guardCheckedEgg;
        public Vector3 guardCheckedPosition;
        public Vector3 scoutGuardPosition;
        public double scoutGuardAt = -1;

        internal void Validate(double clock)
        {
            if (!Enum.IsDefined(typeof(SandboxEggOwner), eggOwner) || eggPlaced || retainedEggState ||
                observations == null || observations.Count > 32 || !Finite(eggPosition) || !Finite(foodPosition) || !Finite(firePosition) ||
                !Finite(titanLastScent) || !Finite(titanDestination) || !Finite(scoutGuardPosition) ||
                !Finite(guardCheckedPosition) || !double.IsFinite(titanStrikeAt) || titanStrikeAt < -1 ||
                !double.IsFinite(titanStrikeReadyAt) || titanStrikeReadyAt < 0 ||
                !float.IsFinite(foodHeatSeconds) || foodHeatSeconds < 0 || foodCooked && !foodPlaced ||
                !double.IsFinite(fireUntil) || fireUntil < 0 || fireSequence < 0 ||
                (fireUntil > 0 && fireSequence == 0) || !double.IsFinite(titanSearchUntil) || titanSearchUntil < 0 ||
                titanSearchLeg < 0 || !double.IsFinite(scoutGuardAt) || scoutGuardAt < -1 || scoutGuardAt > clock)
                throw new InvalidDataException("Invalid sandbox state.");
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in observations)
                if (record == null || string.IsNullOrWhiteSpace(record.id) || !keys.Add(record.id) ||
                    !Enum.IsDefined(typeof(SandboxObservationKind), record.kind) ||
                    !Finite(record.position) || !float.IsFinite(record.heading) ||
                    !double.IsFinite(record.observedAt) || record.observedAt < 0 || record.observedAt > clock)
                    throw new InvalidDataException("Invalid scout observation.");
        }

        internal void Remember(string id, SandboxObservationKind kind, Vector3 point,
            float heading, bool hasHeading, string detail, double clock)
        {
            foreach (var value in observations)
                if (value.id == id)
                {
                    value.position = point; value.heading = heading; value.hasHeading = hasHeading;
                    value.detail = detail; value.observedAt = clock;
                    return;
                }
            if (observations.Count < 32)
                observations.Add(new SandboxObservation { id = id, kind = kind, position = point,
                    heading = heading, hasHeading = hasHeading, detail = detail, observedAt = clock });
        }
        internal SandboxObservation Last(string id)
        {
            foreach (var value in observations) if (value.id == id) return value;
            return null;
        }

        internal void Upgrade(double clock, Vector3 lastTitan, double lastTitanAt)
        {
            eggOwner = eggPlaced ? SandboxEggOwner.Ground : SandboxEggOwner.Player;
            eggPlaced = retainedEggState = false;
            titanPursuing = false;
            titanStrikeAt = -1;
            observations = new List<SandboxObservation>();
            if (double.IsFinite(lastTitanAt) && lastTitanAt >= 0 && lastTitanAt <= clock)
                Remember("the-blue", SandboxObservationKind.TheBlue, lastTitan, 0, false, "", lastTitanAt);
            if (double.IsFinite(scoutGuardAt) && scoutGuardAt >= 0 && scoutGuardAt <= clock)
                Remember("guard-route", SandboxObservationKind.Guard, scoutGuardPosition, 0, false, "", scoutGuardAt);
        }

        private static bool Finite(Vector3 point) =>
            float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
    }
}
