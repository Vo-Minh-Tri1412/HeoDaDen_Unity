using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentCasualtySave
    {
        public string id, deceased, unit, area, body, region;
        public Vector3 position;
        public long tick;

        internal AgentCasualtySave(CasualtyFact value)
        {
            id = value.DeathId;
            deceased = value.Deceased.Value;
            unit = value.UnitId;
            area = value.EncounterAreaId;
            body = value.BodyId;
            region = value.Location.RegionId;
            position = value.Location.Position;
            tick = value.DeathTick;
        }

        internal CasualtyFact ToCasualty() => new(id, new AgentId(deceased), unit, area,
            string.IsNullOrEmpty(body) ? null : body, new AgentWorldPoint(region, position), tick);
    }
}
