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
        public List<PlacedFoodState> portions = new();
        public List<SandboxPropState> props = new();
        public bool cargoDelivered;
        public RiverSupplyState riverSupply = new();
        // Single-portion payload read from v3/v4.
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
        // Kept in the save shape. Live action tickets are session-local.
        public double titanStrikeAt = -1, titanStrikeReadyAt;
        public bool guardCheckedEgg;
        public Vector3 guardCheckedPosition;
        public Vector3 scoutGuardPosition;
        public double scoutGuardAt = -1;

        internal void Validate(double clock)
        {
            if (riverSupply != null && (!Finite(riverSupply.cargoPosition) || riverSupply.carrying && riverSupply.dropped ||
                riverSupply.delivered && (riverSupply.carrying || riverSupply.dropped)))
                throw new InvalidDataException("Invalid river supply state.");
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
            if (portions == null || foodPlaced || foodCooked || foodHeatSeconds != 0)
                throw new InvalidDataException("Invalid v5 placed-food payload.");
            foreach (var portion in portions)
            {
                if (portion == null || !Guid.TryParseExact(portion.instanceId, "N", out var id) || id == Guid.Empty ||
                    !keys.Add(id.ToString("N")) || !Finite(portion.position) || !float.IsFinite(portion.heatSeconds) ||
                    portion.heatSeconds < 0 || !double.IsFinite(portion.celsius) || portion.celsius < -273.15 ||
                    !double.IsFinite(portion.liquidFraction) || portion.liquidFraction < 0 || portion.liquidFraction > 1)
                    throw new InvalidDataException("Invalid placed-food identity or thermal sample.");
            }
            if (props != null)
                foreach (var prop in props)
                    if (prop == null || !Guid.TryParseExact(prop.id, "N", out var id) || id == Guid.Empty ||
                        !keys.Add(id.ToString("N")) || !Finite(prop.position) || !ValidRotation(prop.rotation) ||
                        !double.IsFinite(prop.celsius) || prop.celsius < -273.15 ||
                        !double.IsFinite(prop.liquidFraction) || prop.liquidFraction < 0 || prop.liquidFraction > 1 ||
                        !float.IsFinite(prop.health) || prop.health < 0)
                        throw new InvalidDataException("Invalid saved movable prop.");
            keys.Clear();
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

        internal void UpgradeFood()
        {
            if (!Finite(foodPosition) || !float.IsFinite(foodHeatSeconds) || foodHeatSeconds < 0 || foodCooked && !foodPlaced)
                throw new InvalidDataException("Invalid legacy food payload.");
            portions = new List<PlacedFoodState>();
            if (foodPlaced)
            {
                var portion = PlacedFoodState.At(foodPosition);
                portion.cooked = foodCooked;
                portion.heatSeconds = foodHeatSeconds;
                portions.Add(portion);
            }
            foodPlaced = foodCooked = false;
            foodHeatSeconds = 0;
            foodPosition = default;
        }

        private static bool ValidRotation(Quaternion value)
        {
            float length = Quaternion.Dot(value, value);
            return float.IsFinite(length) && Mathf.Abs(length - 1) < .01f;
        }

        private static bool Finite(Vector3 point) =>
            float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
    }
}
