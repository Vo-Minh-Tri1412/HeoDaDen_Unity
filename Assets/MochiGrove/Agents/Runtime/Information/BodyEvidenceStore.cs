using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed class BodyEvidenceStore : IBodyEvidenceStore
    {
        private readonly Dictionary<string, BodyEvidence> bodies = new(StringComparer.Ordinal);
        private readonly Dictionary<string, CasualtyFact> deaths = new(StringComparer.Ordinal);
        private readonly HashSet<string> lootContainers = new(StringComparer.Ordinal);
        private readonly Dictionary<(AgentId, string), string> occupiedSockets = new();

        public bool TryGetBody(string bodyId, out BodyEvidence body)
        {
            body = default;
            return bodyId != null && bodies.TryGetValue(bodyId, out body);
        }

        public bool TryCreateBody(in CasualtyFact death, in BodyEvidence body)
        {
            return body.Revision == 0 && TryAddRecord(death, body);
        }

        public bool TryUpdateBody(in BodyEvidence replacement, long expectedRevision)
        {
            if (!ValidBody(replacement) || !bodies.TryGetValue(replacement.BodyId, out var current) ||
                current.Disposition == BodyDisposition.Destroyed || current.Revision != expectedRevision ||
                expectedRevision == long.MaxValue || replacement.Revision != expectedRevision + 1 ||
                !replacement.Deceased.Equals(current.Deceased) || replacement.LootContainerId != current.LootContainerId)
                return false;

            var socket = (replacement.Carrier, replacement.CarrierSocketId);
            if (replacement.Disposition == BodyDisposition.Carried &&
                occupiedSockets.TryGetValue(socket, out var occupant) && occupant != current.BodyId)
                return false;

            if (current.Disposition == BodyDisposition.Carried)
                occupiedSockets.Remove((current.Carrier, current.CarrierSocketId));
            if (replacement.Disposition == BodyDisposition.Carried)
                occupiedSockets.Add(socket, replacement.BodyId);
            bodies[current.BodyId] = replacement;
            return true;
        }

        public BodyEvidenceSnapshot CaptureSnapshot()
        {
            var ids = new List<string>(deaths.Keys);
            ids.Sort(StringComparer.Ordinal);
            var records = new (CasualtyFact, BodyEvidence)[ids.Count];
            for (var i = 0; i < ids.Count; i++)
            {
                var death = deaths[ids[i]];
                records[i] = (death, bodies[death.BodyId]);
            }
            return new BodyEvidenceSnapshot { Bodies = records };
        }

        public static BodyEvidenceStore Restore(BodyEvidenceSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Version != BodyEvidenceSnapshot.CurrentVersion || snapshot.Bodies == null)
                throw new ArgumentException("Invalid body snapshot.", nameof(snapshot));

            var store = new BodyEvidenceStore();
            foreach (var record in snapshot.Bodies)
            {
                if (!store.TryAddRecord(record.Death, record.Body))
                    throw new ArgumentException("Invalid body record.", nameof(snapshot));
            }
            return store;
        }

        private bool TryAddRecord(in CasualtyFact death, in BodyEvidence body)
        {
            var socket = (body.Carrier, body.CarrierSocketId);
            if (!InformationReadings.HasId(death.DeathId) || death.BodyId != body.BodyId ||
                !death.Deceased.Equals(body.Deceased) || !InformationReadings.HasPoint(death.Location) ||
                death.DeathTick < 0 || !ValidBody(body) || body.Revision < 0 ||
                (body.Revision == 0 && (body.Disposition != BodyDisposition.AtRest ||
                    !InformationReadings.SamePoint(death.Location, body.Location))) ||
                deaths.ContainsKey(death.DeathId) || bodies.ContainsKey(body.BodyId) ||
                lootContainers.Contains(body.LootContainerId) ||
                (body.Disposition == BodyDisposition.Carried && occupiedSockets.ContainsKey(socket)))
                return false;

            bodies.Add(body.BodyId, body);
            deaths.Add(death.DeathId, death);
            lootContainers.Add(body.LootContainerId);
            if (body.Disposition == BodyDisposition.Carried)
                occupiedSockets.Add(socket, body.BodyId);
            return true;
        }

        private static bool ValidBody(in BodyEvidence body)
        {
            if (!InformationReadings.HasId(body.BodyId) || !body.Deceased.IsValid ||
                !InformationReadings.HasId(body.LootContainerId) ||
                !InformationReadings.HasId(body.MaterialStateId) || !InformationReadings.HasPoint(body.Location) ||
                !InformationReadings.NonNegative(body.MassKg) ||
                !float.IsFinite(body.Rotation.x) || !float.IsFinite(body.Rotation.y) ||
                !float.IsFinite(body.Rotation.z) || !float.IsFinite(body.Rotation.w))
                return false;

            switch (body.Disposition)
            {
                case BodyDisposition.Carried:
                    return body.Carrier.IsValid && !body.Carrier.Equals(body.Deceased) &&
                        InformationReadings.HasId(body.CarrierSocketId);
                case BodyDisposition.AtRest:
                case BodyDisposition.Destroyed:
                    return !body.Carrier.IsValid && string.IsNullOrEmpty(body.CarrierSocketId);
                default:
                    return false;
            }
        }
    }
}
