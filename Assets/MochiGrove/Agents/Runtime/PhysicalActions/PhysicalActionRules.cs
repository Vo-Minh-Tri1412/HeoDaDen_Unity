using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class PhysicalActionRules
    {
        private readonly IPhysicalActionWorld world;
        private readonly IAgentAttention attention;
        private readonly IBodyEvidenceStore bodies;
        private readonly ISurpriseRead surprise;

        public PhysicalActionRules(IPhysicalActionWorld world, IAgentAttention attention, IBodyEvidenceStore bodies,
            ISurpriseRead surprise)
        {
            this.world = world;
            this.attention = attention;
            this.bodies = bodies;
            this.surprise = surprise;
        }

        public bool CanApply(in PhysicalActionRequest request, PhysicalVerbBinding binding, long tick,
            out PhysicalContact contact, out PhysicalActorCondition? condition)
        {
            contact = default;
            condition = null;
            var verb = binding.Definition;
            if (!world.TryReadActor(request.Actor, out var actor) || !actor.Archetype ||
                actor.Condition.IsDead || actor.Condition.WakeTick.HasValue ||
                !float.IsFinite(actor.Strength) || actor.Strength < verb.MinimumStrength ||
                !Contains(actor.Archetype.Capabilities, verb.CapabilityId))
                return false;

            var targetId = request.Target.Actor;
            float resistance;
            PhysicalActorReadings target = default;
            if (targetId.IsValid)
            {
                bool self = targetId.Equals(request.Actor);
                if (self)
                    target = actor;
                else if (!world.TryReadActor(targetId, out target))
                    return false;
                if (!target.Archetype || target.Condition.IsDead ||
                    (target.Condition.Carrier.IsValid && !target.Condition.Carrier.Equals(request.Actor)))
                    return false;
                condition = target.Condition;
                resistance = target.Strength;
                if (!self &&
                    (!IsNormalized(target.Courage01) || target.Courage01 > verb.MaximumTargetCourage01 ||
                     (!verb.RequiresFreshSurprise && !AllowsAttention(targetId, request.Actor, verb, tick))))
                    return false;
            }
            else
            {
                if (!bodies.TryGetBody(request.Target.BodyId, out var body) ||
                    !Same(body.BodyId, request.Target.BodyId) || !body.Deceased.IsValid ||
                    (body.Disposition != BodyDisposition.AtRest &&
                     (body.Disposition != BodyDisposition.Carried || !body.Carrier.Equals(request.Actor))))
                    return false;
                targetId = body.Deceased;
                resistance = body.MassKg;
            }

            if (!float.IsFinite(resistance) || resistance < 0 ||
                actor.Strength < verb.TargetStrengthFactor * resistance ||
                !world.TryReadContact(request, verb, out contact) ||
                !Matches(verb.ActorPartId, contact.ActorPartId) ||
                !Matches(verb.TargetPartId, contact.TargetPartId) ||
                !Matches(verb.TargetSocketId, contact.TargetSocketId) ||
                !UsablePart(actor, contact.ActorPartId, requireCondition: true))
                return false;

            if (!request.Target.Actor.IsValid &&
                (!string.IsNullOrEmpty(contact.TargetPartId) || !string.IsNullOrEmpty(contact.TargetSocketId)) &&
                (!world.TryReadActor(targetId, out target) || !target.Condition.IsDead))
                return false;

            return UsablePart(target, contact.TargetPartId, requireCondition: request.Target.Actor.IsValid) &&
                   ValidSocket(target, contact, binding.RequiresTargetAttachment) &&
                   !IsProtected(verb.BlockingEquipmentTags, contact.ProtectiveEquipmentTags);
        }

        public bool AllowsFirstContact(in PhysicalActionRequest request, PhysicalVerbDefinition verb,
            in PhysicalContact contact, long tick)
        {
            if (!verb.RequiresFreshSurprise) return true;
            return surprise != null && request.Target.Actor.IsValid && !request.Target.Actor.Equals(request.Actor) &&
                   !string.IsNullOrWhiteSpace(contact.TargetPartId) &&
                   surprise.TryReadDefenderWindow(request.Target.Subject, request.ExecutionId.Driver, tick,
                       out var sight, out var attitude) &&
                   sight.Status is SightStatus.Visible or SightStatus.NotVisible && sight.Detail == AgentDetail.Near &&
                   sight.SampleTick <= tick && tick < sight.ExpiresTick &&
                   IsAttitude(attitude) && attitude <= verb.MaximumTargetAttitude &&
                   IsNormalized(sight.Detection01) && sight.Detection01 <= verb.MaximumTargetDetection01;
        }

        private bool AllowsAttention(AgentId observer, AgentId actor, PhysicalVerbDefinition verb, long tick)
        {
            if (!attention.TryGetAttention(observer, actor, tick, out var current))
                return true;
            if (!current.Observer.Equals(observer) || !current.ObservedActor.Equals(actor) ||
                !IsAttitude(current.Attitude) || !IsNormalized(current.Detection01))
                return false;
            if (current.SampleTick > tick || tick >= current.ExpiresTick)
                return true;
            return current.Attitude <= verb.MaximumTargetAttitude &&
                   current.Detection01 <= verb.MaximumTargetDetection01;
        }

        private static bool ValidSocket(in PhysicalActorReadings target, in PhysicalContact contact,
            bool requiresAttachment)
        {
            if (string.IsNullOrEmpty(contact.TargetSocketId))
                return !requiresAttachment;
            var plan = target.Archetype ? target.Archetype.Body : null;
            if (!plan)
                return false;
            foreach (var socket in plan.Sockets)
            {
                if (!Same(socket.Id, contact.TargetSocketId))
                    continue;
                if (!Matches(contact.TargetPartId, socket.PartId) || string.IsNullOrEmpty(socket.PartId) ||
                    !UsablePart(target, socket.PartId, requireCondition: !target.Condition.IsDead))
                    return false;

                bool occupied = false;
                if (target.Attachments != null)
                {
                    foreach (var attachment in target.Attachments)
                    {
                        if (!Same(attachment.socketId, socket.Id))
                            continue;
                        if (occupied || string.IsNullOrWhiteSpace(attachment.itemInstanceId))
                            return false;
                        occupied = true;
                    }
                }
                return !requiresAttachment || occupied;
            }
            return false;
        }

        private static bool UsablePart(in PhysicalActorReadings actor, string id, bool requireCondition)
        {
            if (string.IsNullOrEmpty(id))
                return true;
            var plan = actor.Archetype ? actor.Archetype.Body : null;
            if (!plan || !plan.TryResolveExactPart(id, out _))
                return false;
            if (requireCondition && actor.Parts != null)
                foreach (var status in actor.Parts)
                    if (Same(status.partId, id) && (!float.IsFinite(status.condition) || status.condition <= 0))
                        return false;
            return true;
        }

        private static bool IsProtected(IReadOnlyList<string> blockingTags, IReadOnlyList<string> equipmentTags)
        {
            if (blockingTags == null)
                return false;
            foreach (string tag in blockingTags)
                if (!string.IsNullOrEmpty(tag) && Contains(equipmentTags, tag))
                    return true;
            return false;
        }

        private static bool Contains(IReadOnlyList<string> values, string value)
        {
            if (values != null)
                foreach (var candidate in values)
                    if (Same(candidate, value))
                        return true;
            return false;
        }

        private static bool Matches(string required, string actual) => string.IsNullOrEmpty(required) || Same(required, actual);
        internal static bool Same(string first, string second) => string.Equals(first, second, StringComparison.Ordinal);
        internal static bool IsNormalized(float value) => float.IsFinite(value) && value >= 0 && value <= 1;
        internal static bool IsAttitude(AgentAttitude value) => value >= AgentAttitude.Normal && value <= AgentAttitude.Hostile;
    }
}
