using System;
using System.Linq;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class AgentEncounterSave
    {
        public string id, observer, recognizedTarget, region;
        public Vector3 position;
        public long observedTick, expiresTick;
        public float confidence;
        public string[] description;

        internal AgentEncounterSave(in AgentEncounter encounter)
        {
            id = encounter.EncounterId;
            observer = encounter.Observer.Value;
            recognizedTarget = encounter.RecognizedTarget.Value;
            region = encounter.Location.RegionId;
            position = encounter.Location.Position;
            observedTick = encounter.ObservedTick;
            expiresTick = encounter.ExpiresTick;
            confidence = encounter.Confidence01;
            description = encounter.DescriptionTags.ToArray();
        }

        internal AgentEncounter ToEncounter() => new(id, new AgentId(observer),
            string.IsNullOrEmpty(recognizedTarget) ? default : new AgentId(recognizedTarget),
            new AgentWorldPoint(region, position), observedTick, expiresTick, confidence, description);
    }
}
