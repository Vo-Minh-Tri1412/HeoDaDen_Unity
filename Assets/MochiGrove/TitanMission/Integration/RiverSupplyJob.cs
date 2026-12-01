using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class RiverSupplyJob
    {
        private static readonly Guid CargoId = new("da8b12ef-995e-4eb1-b350-583238a00e4a");
        private static readonly Guid StationId = new("81d20159-8302-49ff-b0e3-514f5d04efba");
        private readonly TitanMissionHost host;
        private readonly FoundationProgress bag;
        private readonly WorldObjectRegistry objects;
        private readonly RiverSupplyState state;
        private readonly RiverSupplyDefinition setup;
        private readonly FoundationStack[] required;
        private Transform cargo, station;
        internal IEnumerable<WorldInteraction> Interactions { get; }
        internal Vector3 Depot => setup.depot;
        internal Vector3 Destination => setup.station;
        internal IReadOnlyList<Vector3> Detour => setup.detour;
        internal string Prompt
        {
            get
            {
                if (state.delivered) return "River Supply · Delivered";
                Vector3 target = state.carrying ? setup.station : state.dropped ? state.cargoPosition : setup.depot;
                Vector3 offset = target - host.Actor.transform.position;
                offset.y = 0;
                Vector3 forward = host.View.Forward;
                forward.y = 0;
                float angle = Vector3.SignedAngle(forward, offset, Vector3.up);
                string bearing = offset.sqrMagnitude < 4 ? "nearby" : Mathf.Abs(angle) > 145 ? "behind" :
                    angle > 30 ? "to your right" : angle < -30 ? "to your left" : "ahead";
                return state.carrying
                    ? $"Carrying Crate · Outpost {bearing}, {offset.magnitude:0} m · T Drop"
                    : $"River Supply · Crate {bearing}, {offset.magnitude:0} m";
            }
        }

        internal RiverSupplyJob(TitanMissionHost host, FoundationProgress bag, WorldObjectRegistry objects,
            RiverSupplyState state, RiverSupplyDefinition setup)
        {
            this.host = host;
            this.bag = bag;
            this.objects = objects;
            this.state = state;
            this.setup = setup;
            if (!setup.stationPrefab || !setup.meal || !setup.water || setup.meal.Id == setup.water.Id ||
                !bag.Items.ContainsKey(setup.meal.Id) || !bag.Items.ContainsKey(setup.water.Id) ||
                !host.Field.Contains(setup.depot) || !host.Field.Contains(setup.station) ||
                host.Field.InWetChannel(setup.depot) || host.Field.InWetChannel(setup.station) ||
                state.dropped && !host.Field.Contains(state.cargoPosition))
                throw new InvalidDataException("Invalid river supply binding.");
            required = new[] { new FoundationStack(setup.meal.Id, 1), new FoundationStack(setup.water.Id, 1) };
            Interactions = new[]
            {
                new WorldInteraction("E Carry Supply Crate", () =>
                    !state.carrying && !state.delivered && cargo && cargo.gameObject.activeSelf ? cargo.position : null, Take),
                new WorldInteraction("E Deliver Crate, Cooked Meat & Boiled Water", () =>
                    state.carrying && station && station.gameObject.activeSelf ? station.position : null, Deliver)
            };
            Step();
        }

        internal void Step()
        {
            UpdateMarker(StationId, setup.stationPrefab, setup.station, true, .05f, ref station);
            if (state.carrying)
            {
                var actor = host.Actor.transform;
                Vector3 back = actor.TransformPoint(new Vector3(0, 1.15f, -.42f));
                if (!cargo) cargo = objects.Spawn(CargoId, setup.cargoPrefab, back);
                else if (!cargo.gameObject.activeSelf) objects.SetPlacement(CargoId, back);
                cargo.SetPositionAndRotation(back, actor.rotation);
                return;
            }
            Vector3 point = state.dropped ? state.cargoPosition : setup.depot;
            if (state.dropped && host.Field.World.IsReadyAt(point) && !host.Field.AllowsPlayer(point))
            {
                state.dropped = false;
                point = setup.depot;
                host.SandboxNotice("The ice under the crate melted. Crate returned to depot.");
            }
            UpdateMarker(CargoId, setup.cargoPrefab, point, !state.carrying && !state.delivered, .35f, ref cargo);
        }

        private void UpdateMarker(Guid id, Transform prefab, Vector3 point, bool present, float height, ref Transform instance)
        {
            // IsReadyAt is checked every step; terrain rays are only needed when an instance is shown or moved.
            bool ready = present && host.Field.World.IsReadyAt(point);
            if (!ready)
            {
                if (instance && instance.gameObject.activeSelf) objects.SetPlacement(id, null);
                return;
            }
            if (instance && instance.gameObject.activeSelf)
            {
                Vector3 offset = instance.position - point;
                offset.y = 0;
                if (offset.sqrMagnitude < .001f) return;
            }
            if (!host.Field.TrySurface(point, out var support)) return;
            Vector3 position = support.point + Vector3.up * height;
            if (instance) objects.SetPlacement(id, position);
            else instance = objects.Spawn(id, prefab, position);
            instance.rotation = Quaternion.identity;
        }

        private bool Take()
        {
            if (state.carrying || state.delivered || host.Mounted) return false;
            state.carrying = true;
            state.dropped = false;
            Step();
            host.SandboxNotice("Carrying crate. Bring 1 Cooked Meat and 1 Boiled Water to the outpost.");
            return true;
        }

        internal void Drop()
        {
            if (!state.carrying) return;
            Vector3 point = host.Actor.transform.position + host.Actor.transform.forward * 1.15f;
            if (!host.Field.AllowsPlayer(point) || !host.Field.TrySurface(point, out var support) ||
                Physics.Linecast(host.Actor.transform.position + Vector3.up, support.point + Vector3.up * .35f,
                    host.SandboxBlockers, QueryTriggerInteraction.Ignore))
            {
                host.SandboxNotice("Solid ground or frozen ice is required to set down the crate.");
                return;
            }
            state.cargoPosition = support.point;
            state.carrying = false;
            state.dropped = true;
            Step();
        }

        private bool Deliver()
        {
            if (!state.carrying || state.delivered || host.Mounted) return false;
            if (bag.TryExchange(required, Array.Empty<FoundationStack>()) != PlayerCommandResult.Ok)
            {
                host.SandboxNotice("Outpost requires 1 Cooked Meat and 1 Boiled Water.");
                return false;
            }
            state.delivered = true;
            state.carrying = false;
            state.dropped = false;
            Step();
            host.SandboxNotice("Delivered crate and supplies to the river outpost.");
            return true;
        }
    }
}
