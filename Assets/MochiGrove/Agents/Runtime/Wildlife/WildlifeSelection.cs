using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    internal static class WildlifeSelection
    {
        private const StimulusChannel KnownChannels =
            StimulusChannel.Sight | StimulusChannel.Hearing | StimulusChannel.Scent;

        public static void Validate(WildlifeProfile profile)
        {
            if (!profile || !profile.Archetype || !ValidId(profile.Archetype.ContentId) ||
                !float.IsFinite(profile.SwitchMargin) || profile.SwitchMargin < 0 ||
                profile.AvoidThreatTags.Count == 0 || !ValidTags(profile.AvoidThreatTags))
                throw new ArgumentException("Wildlife needs a bound archetype, switch margin and threat tags.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool canAvoid = false;
            foreach (var intent in profile.Intents)
            {
                if (!ValidId(intent.Id) || !ids.Add(intent.Id) || !ValidId(intent.WorldEffectId) ||
                    !ValidId(intent.RequiredCapabilityId) || !ValidTags(intent.RequiredPerceivedTags))
                    throw new ArgumentException("Invalid or duplicate wildlife intent: " + intent.Id);

                foreach (var input in intent.Utility)
                    if (input.Curve == null || !float.IsFinite(ReadInput(input.InputId, default, 0)))
                        throw new ArgumentException("Invalid wildlife utility input: " + input.InputId);

                var trace = intent.EmittedTrace;
                if (trace && (!ValidId(trace.Id) || !UsableChannels(trace.Channels) || trace.LifetimeTicks <= 0 ||
                    !float.IsFinite(trace.DefaultIntensity) || trace.DefaultIntensity < 0 ||
                    !float.IsFinite(trace.RangeMeters) || trace.RangeMeters < 0))
                    throw new ArgumentException("Invalid wildlife trace: " + trace.Id);

                canAvoid |= intent.Id == profile.AvoidIntentId &&
                    Contains(profile.Archetype.Capabilities, intent.RequiredCapabilityId);
            }
            if (!canAvoid) throw new ArgumentException("Wildlife needs a legal avoidance intent.");
        }

        public static bool IsLocal(in WildlifeOpportunity opportunity, AgentRecord actor, long tick)
        {
            var evidence = opportunity.Evidence;
            return ValidId(evidence.ObservationId) &&
                evidence.Observer.Equals(actor.Id) && IsPoint(evidence.Location) &&
                evidence.Location.RegionId == actor.regionId && UsableChannels(evidence.Channel) &&
                evidence.ObservedTick >= 0 && evidence.ObservedTick <= tick && tick < evidence.ExpiresTick &&
                evidence.Confidence01 > 0 && evidence.Confidence01 <= 1;
        }

        public static bool IsPoint(in AgentWorldPoint point) => ValidId(point.RegionId) &&
            float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) && float.IsFinite(point.Position.z);

        public static bool HasInteraction(in WildlifeOpportunity opportunity) => ValidId(opportunity.InteractionRef);

        public static bool Contains(IReadOnlyList<string> values, string value)
        {
            if (values == null) return false;
            for (int i = 0; i < values.Count; i++)
                if (values[i] == value) return true;
            return false;
        }

        public static bool IsThreat(in WildlifeOpportunity opportunity, WildlifeProfile profile)
        {
            foreach (string tag in profile.AvoidThreatTags)
                if (Contains(opportunity.PerceivedTags, tag)) return true;
            return false;
        }

        public static bool Matches(in WildlifeIntent intent, in WildlifeOpportunity opportunity)
        {
            foreach (string tag in intent.RequiredPerceivedTags)
                if (!Contains(opportunity.PerceivedTags, tag)) return false;
            return true;
        }

        public static float Score(in WildlifeIntent intent, AgentNeeds needs, float confidence)
        {
            double score = 0;
            foreach (var input in intent.Utility)
                score += input.Curve.Evaluate(Math.Clamp(ReadInput(input.InputId, needs, confidence), 0, 1));
            if (!double.IsFinite(score)) throw new InvalidOperationException("Non-finite wildlife score: " + intent.Id);
            return (float)Math.Clamp(score, -float.MaxValue, float.MaxValue);
        }

        private static float ReadInput(string id, AgentNeeds needs, float confidence) => id switch
        {
            "hunger" => needs.hunger,
            "thirst" => needs.thirst,
            "fatigue" => needs.fatigue,
            "fear" => needs.fear,
            "confidence" => confidence,
            _ => float.NaN
        };

        private static bool ValidTags(IReadOnlyList<string> tags)
        {
            foreach (string tag in tags)
                if (!ValidId(tag)) return false;
            return true;
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static bool UsableChannels(StimulusChannel channels) =>
            channels != StimulusChannel.None && (channels & ~KnownChannels) == 0;
    }
}
