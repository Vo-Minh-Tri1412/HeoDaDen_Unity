using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentBodySave
    {
        public string id, death, actor, unit, area, region, material, loot, carrier, socket;
        public Vector3 deathPosition, position;
        public Quaternion rotation;
        public float mass;
        public long deathTick, revision;
        public BodyDisposition disposition;

        internal AgentBodySave(in CasualtyFact casualty, in BodyEvidence body)
        {
            id = body.BodyId;
            death = casualty.DeathId;
            actor = casualty.Deceased.Value;
            unit = casualty.UnitId;
            area = casualty.EncounterAreaId;
            region = body.Location.RegionId;
            material = body.MaterialStateId;
            loot = body.LootContainerId;
            carrier = body.Carrier.Value;
            socket = body.CarrierSocketId;
            deathPosition = casualty.Location.Position;
            position = body.Location.Position;
            rotation = body.Rotation;
            mass = body.MassKg;
            deathTick = casualty.DeathTick;
            revision = body.Revision;
            disposition = body.Disposition;
        }

        internal (CasualtyFact Death, BodyEvidence Body) ToRecord()
        {
            var deceased = new AgentId(actor);
            var holder = string.IsNullOrEmpty(carrier) ? default : new AgentId(carrier);
            return (new CasualtyFact(death, deceased, unit, area, id, new AgentWorldPoint(region, deathPosition), deathTick),
                new BodyEvidence(id, deceased, new AgentWorldPoint(region, position), rotation, mass, material, loot,
                    disposition, holder, socket, revision));
        }
    }
}
