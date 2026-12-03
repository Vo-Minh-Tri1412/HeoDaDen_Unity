using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class AppraisalProfileBinding
    {
        private readonly AppraisalProfile profile;
        private readonly AppraisalRule[] rules;
        private readonly AgentUtilityCandidate[] candidates;

        internal AppraisalProfileBinding(AppraisalProfile profile, AgentSignalSource source)
        {
            if (!profile.Archetype || !AppraisalReadings.IsId(profile.Archetype.ContentId) ||
                !float.IsFinite(profile.SwitchMargin) || profile.SwitchMargin < 0)
                throw new ArgumentException("Expected a bound appraisal profile and a valid switch margin.", nameof(profile));

            this.profile = profile;
            rules = profile.Rules.OrderByDescending(rule => rule.Priority).ToArray();
            foreach (var rule in rules)
            {
                if (rule.Channels != StimulusChannel.None && !AppraisalReadings.HasUsableChannels(rule.Channels) ||
                    !float.IsFinite(rule.MinimumStrength) || rule.MinimumStrength < 0 ||
                    rule.RestrictHours && (!ValidHourBoundary(rule.StartHour) || !ValidHourBoundary(rule.EndHour)))
                    throw new ArgumentException("Invalid channel, strength or hour in an appraisal rule.", nameof(profile));

                if (!ReferenceEquals(rule.Signal, null) &&
                    (!rule.Signal || !source.TryGetDefinition(rule.Signal.Id, out var definition) || definition != rule.Signal))
                    throw new ArgumentException("An appraisal rule refers to an unregistered signal.", nameof(profile));
                if (!rule.Signal && rule.QualifierIds.Count > 0)
                    throw new ArgumentException("Qualifiers require a signal definition.", nameof(profile));
            }

            var intentIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var response in profile.Responses)
            {
                if (!AppraisalReadings.IsId(response.IntentId) || !intentIds.Add(response.IntentId) ||
                    response.UtilityByDetection == null || response.MinimumAttitude < AgentAttitude.Normal ||
                    response.MaximumAttitude > AgentAttitude.Hostile || response.MinimumAttitude > response.MaximumAttitude)
                    throw new ArgumentException("Invalid or duplicate appraisal response: " + response.IntentId, nameof(profile));
            }
            candidates = new AgentUtilityCandidate[profile.Responses.Count];
        }

        internal AppraisalDecision Decide(AgentAttitude attitude, in AgentPerceptionSample perception,
            in AppraisalContext context, string currentIntentId)
        {
            foreach (var rule in rules)
            {
                if (Matches(rule, perception, context))
                    attitude = (AgentAttitude)Math.Clamp((long)attitude + rule.AttitudeSteps,
                        (long)AgentAttitude.Normal, (long)AgentAttitude.Hostile);
            }

            return ChooseResponse(attitude, perception.Detection01, currentIntentId);
        }

        internal AppraisalDecision DecideEpisode(AppraisalEpisode episode, long tick,
            in AgentPerceptionSample perception, in AppraisalContext context, string currentIntentId,
            AppraisalEpisodePolicy policy, bool witnessed)
        {
            for (int i = 0; i < rules.Length; i++)
            {
                var rule = rules[i];
                bool matches = Matches(rule, perception, context);
                int repeat = matches && witnessed ? policy.RepeatTicks(profile, rule) : 0;
                string occurrence = matches && rule.Signal ? policy.Occurrence(perception, rule.Signal.Id) : null;
                episode.EvaluateRule(i, tick, matches, rule.AttitudeSteps, repeat, occurrence, policy.RetentionTicks);
            }
            return ChooseResponse(episode.AttitudeAt(tick), perception.Detection01, currentIntentId);
        }

        internal int RuleCount => rules.Length;

        private AppraisalDecision ChooseResponse(AgentAttitude attitude, float detection, string currentIntentId)
        {
            int count = 0;
            foreach (var response in profile.Responses)
            {
                if (attitude < response.MinimumAttitude || attitude > response.MaximumAttitude ||
                    !MatchesCapability(response.RequiredCapabilityId))
                    continue;

                float score = response.UtilityByDetection.Evaluate(detection);
                candidates[count++] = new AgentUtilityCandidate(response.IntentId, score);
            }

            string intent = AgentUtility.Select(candidates.AsSpan(0, count), currentIntentId, profile.SwitchMargin);
            if (intent != null)
            {
                foreach (var response in profile.Responses)
                    if (response.IntentId == intent)
                        return new AppraisalDecision(attitude, intent, response.DialogueHookId);
            }

            return new AppraisalDecision(attitude, null, null);
        }

        private bool MatchesCapability(string capability) =>
            string.IsNullOrEmpty(capability) || AppraisalReadings.Contains(profile.Archetype.Capabilities, capability);

        private static bool Matches(in AppraisalRule rule, in AgentPerceptionSample perception, in AppraisalContext context)
        {
            if ((!string.IsNullOrEmpty(rule.RelationId) && rule.RelationId != context.RelationId) ||
                (!string.IsNullOrEmpty(rule.TemperamentId) && rule.TemperamentId != context.TemperamentId) ||
                !AppraisalReadings.ContainsAll(context.MemoryTags, rule.RequiredMemoryTags) ||
                !AppraisalReadings.ContainsAll(context.PlaceTags, rule.RequiredPlaceTags) ||
                (rule.RestrictHours && !InHours(context.WorldHour, rule.StartHour, rule.EndHour)))
                return false;

            var channels = perception.Channels;
            if (rule.Channels != StimulusChannel.None) channels &= rule.Channels;
            if (channels == StimulusChannel.None) return false;
            if (!rule.Signal) return true;
            channels &= rule.Signal.Channels;
            if (channels == StimulusChannel.None || perception.Signals == null) return false;

            foreach (var reading in perception.Signals)
            {
                var value = reading.Value;
                if (value.SignalId == rule.Signal.Id && (channels & reading.Channels) != StimulusChannel.None &&
                    float.IsFinite(value.Strength) && value.Strength >= rule.MinimumStrength &&
                    AppraisalReadings.ContainsAll(value.QualifierIds, rule.QualifierIds))
                    return true;
            }
            return false;
        }

        private static bool ValidHourBoundary(float hour) => float.IsFinite(hour) && hour >= 0 && hour <= 24;

        private static bool InHours(float hour, float start, float end) =>
            float.IsFinite(hour) && hour >= 0 && hour < 24 &&
            (start <= end ? hour >= start && hour < end : hour >= start || hour < end);
    }
}
