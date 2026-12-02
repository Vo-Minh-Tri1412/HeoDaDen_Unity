using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    internal sealed class WildlifeTestWorld : IWildlifeWorld
    {
        public static readonly AgentWorldPoint CommittedLocation = new("region", new Vector3(8, 0, 0));

        private readonly IAgentTraceField traces;
        private readonly HashSet<(AgentId, long)> applied = new();
        public List<WildlifeActionRequest> Commits { get; } = new();
        public int CommitAttempts { get; private set; }
        public int Portions { get; private set; } = 1;
        public bool Reachable = true;
        public bool SafeEggLanding = true;
        public bool RejectCommit;
        public bool EggViable { get; set; } = true;
        public AgentWorldPoint EggLocation { get; private set; } = new("region", Vector3.left);
        public BodyEvidence Body { get; private set; } = new("body", new AgentId("deceased"),
            CommittedLocation, Quaternion.identity, 50, "material", "loot", BodyDisposition.AtRest, default, null, 0);

        public WildlifeTestWorld(IAgentTraceField traces) => this.traces = traces;

        public bool CanExecute(in WildlifeActionRequest request)
        {
            if (!Reachable || applied.Contains((request.Actor, request.Execution))) return false;
            return (request.WorldEffectId, request.InteractionRef) switch
            {
                ("egg.roll", "site.egg") => SafeEggLanding && EggViable && EggLocation.Position == Vector3.left,
                ("body.feed", "site.body") => Body.Disposition == BodyDisposition.AtRest && Portions > 0,
                ("body.circle", "site.body") => Body.Disposition == BodyDisposition.AtRest,
                ("move.flee", "site.escape") or ("herd.flee", "site.escape") => true,
                ("territory.attack", "site.escape") or ("routine.move", "site.routine") => true,
                _ => false
            };
        }

        public bool TryCommit(in WildlifeActionRequest request, out AgentWorldPoint effectLocation)
        {
            effectLocation = default;
            CommitAttempts++;
            if (RejectCommit || !CanExecute(request)) return false;

            switch (request.WorldEffectId)
            {
                case "egg.roll": EggLocation = CommittedLocation; break;
                case "body.feed": Portions--; break;
                case "herd.flee": traces.TrySetCover("track", 1, request.Tick); break;
            }
            applied.Add((request.Actor, request.Execution));
            Commits.Add(request);
            effectLocation = CommittedLocation;
            return true;
        }

        public void CarryBody()
        {
            Body = new BodyEvidence(Body.BodyId, Body.Deceased, Body.Location, Body.Rotation, Body.MassKg,
                Body.MaterialStateId, Body.LootContainerId, BodyDisposition.Carried, new AgentId("carrier"),
                "socket", Body.Revision + 1);
        }
    }
}
