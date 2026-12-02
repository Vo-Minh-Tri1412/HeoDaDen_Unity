using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace MochiGrove.Agents.Runtime
{
    public sealed class WildlifeBehaviour : IWildlifeBehaviour
    {
        private readonly IWildlifeWorld world;
        private readonly IAgentTraceField traces;
        private readonly HashSet<string> continuousTraceKinds;
        private readonly HashSet<WildlifeProfile> validatedProfiles = new();
        private readonly Dictionary<AgentId, WildlifeProgress> progress = new();
        private AgentUtilityCandidate[] candidates = Array.Empty<AgentUtilityCandidate>();
        private (WildlifeIntent Intent, string InteractionRef)[] choices =
            Array.Empty<(WildlifeIntent, string)>();
        private bool stepping;

        public WildlifeBehaviour(IWildlifeWorld world, IAgentTraceField traces,
            IEnumerable<string> continuousTraceKindIds = null)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.traces = traces ?? throw new ArgumentNullException(nameof(traces));
            continuousTraceKinds = new HashSet<string>(continuousTraceKindIds ?? Array.Empty<string>(),
                StringComparer.Ordinal);
        }

        public void Step(in WildlifeReadings readings, WildlifeProfile profile, long tick)
        {
            if (stepping) throw new InvalidOperationException("Wildlife steps must be ordered by the host.");
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            var actor = readings.Actor ?? throw new ArgumentException("Expected a wildlife actor.", nameof(readings));
            if (actor.action == null || !actor.Id.IsValid || !actor.needs.IsFinite)
                throw new ArgumentException("Invalid wildlife actor record.", nameof(readings));
            if (!validatedProfiles.Contains(profile))
            {
                WildlifeSelection.Validate(profile);
                validatedProfiles.Add(profile);
            }
            if (actor.ArchetypeId != profile.Archetype.ContentId)
                throw new ArgumentException("Wildlife profile does not match the actor archetype.", nameof(profile));

            if (!progress.TryGetValue(actor.Id, out var state))
            {
                state = new WildlifeProgress();
                progress.Add(actor.Id, state);
                // An in-flight action restored without its world handle must replan under a new execution.
                actor.action.TryInterrupt();
            }
            if (tick <= state.LastTick) return;
            state.LastTick = tick;

            stepping = true;
            try { Advance(readings, profile, state, tick); }
            finally { stepping = false; }
        }

        private void Advance(in WildlifeReadings readings, WildlifeProfile profile, WildlifeProgress state, long tick)
        {
            var actor = readings.Actor;
            var action = actor.action;
            var condition = readings.Condition;
            if (condition.IsDead || condition.WakeTick.HasValue || condition.IsBound || condition.Carrier.IsValid)
            {
                action.TryInterrupt();
                return;
            }

            bool active = action.Phase is AgentActionPhase.Entry or AgentActionPhase.Execute;
            if (active && !SameRoutine(state.Routine, readings.Routine))
            {
                action.TryInterrupt();
                active = false;
            }
            if (!TrySelect(readings, profile, active ? state.InteractionRef : null, tick, out var choice))
            {
                action.TryInterrupt();
                return;
            }
            if (!active || action.IntentId != choice.Intent.Id || state.InteractionRef != choice.InteractionRef)
            {
                action.TryInterrupt();
                if (action.TryEnter(choice.Intent.Id))
                {
                    state.InteractionRef = choice.InteractionRef;
                    state.Routine = readings.Routine;
                }
                return;
            }
            if (action.TryExecute()) return;

            var request = new WildlifeActionRequest(actor.Id, action.Execution, choice.Intent.Id,
                choice.Intent.WorldEffectId, choice.InteractionRef, tick);
            var trace = choice.Intent.EmittedTrace;
            long expiry = trace ? checked(tick + trace.LifetimeTicks) : 0;
            AgentWorldPoint location = default;
            if (!action.TryCommit(() => world.TryCommit(request, out location)))
            {
                action.TryInterrupt();
                return;
            }
            if (trace) PublishTrace(request, location, trace, expiry, state);
        }

        private bool TrySelect(in WildlifeReadings readings, WildlifeProfile profile, string retainedInteraction,
            long tick, out (WildlifeIntent Intent, string InteractionRef) choice)
        {
            choice = default;
            var opportunities = readings.Opportunities;
            if (opportunities == null || opportunities.Count == 0) return false;

            var actor = readings.Actor;
            bool threat = false;
            for (int i = 0; i < opportunities.Count && !threat; i++)
                threat = WildlifeSelection.IsLocal(opportunities[i], actor, tick) &&
                    WildlifeSelection.IsThreat(opportunities[i], profile);

            if (!threat && (readings.Routine?.IsInterrupted == true || readings.Condition.IsFleeing)) return false;

            if (candidates.Length < profile.Intents.Count)
            {
                candidates = new AgentUtilityCandidate[profile.Intents.Count];
                choices = new (WildlifeIntent, string)[profile.Intents.Count];
            }
            int count = 0;
            string currentId = null;
            foreach (var intent in profile.Intents)
            {
                if (threat != (intent.Id == profile.AvoidIntentId) ||
                    !WildlifeSelection.Contains(profile.Archetype.Capabilities, intent.RequiredCapabilityId)) continue;
                string currentRef = actor.action.IntentId == intent.Id ? retainedInteraction : null;
                if (!TrySelectInteraction(readings, profile, intent, currentRef, threat, tick,
                    out string interaction, out float score)) continue;
                candidates[count] = new AgentUtilityCandidate(intent.Id, score);
                choices[count++] = (intent, interaction);
                if (interaction == currentRef) currentId = intent.Id;
            }

            string selected = AgentUtility.Select(candidates.AsSpan(0, count), currentId, profile.SwitchMargin);
            for (int i = 0; i < count; i++)
            {
                if (candidates[i].Id != selected) continue;
                choice = choices[i];
                return true;
            }
            return false;
        }

        private bool TrySelectInteraction(in WildlifeReadings readings, WildlifeProfile profile,
            in WildlifeIntent intent, string retainedInteraction, bool threat, long tick,
            out string interaction, out float bestScore)
        {
            interaction = null;
            bestScore = float.NegativeInfinity;
            var actor = readings.Actor;
            var opportunities = readings.Opportunities;
            for (int i = 0; i < opportunities.Count; i++)
            {
                var opportunity = opportunities[i];
                if (!WildlifeSelection.HasInteraction(opportunity) || !WildlifeSelection.IsLocal(opportunity, actor, tick) ||
                    (threat && !WildlifeSelection.IsThreat(opportunity, profile)) ||
                    !WildlifeSelection.Matches(intent, opportunity)) continue;
                string handle = opportunity.InteractionRef;
                bool retained = handle == retainedInteraction;
                long execution = retained ? actor.action.Execution : checked(actor.action.Execution + 1);
                var request = new WildlifeActionRequest(actor.Id, execution, intent.Id, intent.WorldEffectId, handle, tick);
                if (!world.CanExecute(request)) continue;

                float score = WildlifeSelection.Score(intent, actor.needs, opportunity.Evidence.Confidence01);
                if (interaction != null)
                {
                    bool bestIsRetained = interaction == retainedInteraction;
                    if (bestIsRetained && !retained) continue;
                    if (bestIsRetained == retained && (score < bestScore ||
                        score == bestScore && StringComparer.Ordinal.Compare(handle, interaction) >= 0)) continue;
                }
                interaction = handle;
                bestScore = score;
            }
            return interaction != null;
        }

        private void PublishTrace(in WildlifeActionRequest request, AgentWorldPoint location,
            AgentTraceDefinition definition, long expiry, WildlifeProgress state)
        {
            if (!WildlifeSelection.IsPoint(location))
                throw new InvalidOperationException("A wildlife trace needs the committed world location.");
            bool continuous = continuousTraceKinds.Contains(definition.Id);
            var previous = state.Trace;
            bool refresh = continuous && previous.KindId == definition.Id && request.Tick < previous.ExpiresTick &&
                previous.Location.RegionId == location.RegionId && state.TraceIntentId == request.IntentId &&
                state.TraceInteractionRef == request.InteractionRef;
            string id = refresh ? previous.TraceId : CreateTraceId(request.Actor, request.Execution);
            long created = refresh ? previous.CreatedTick : request.Tick;
            var trace = new AgentTrace(id, definition.Id, location, request.Actor, created, request.Tick, expiry,
                definition.Channels, definition.DefaultIntensity, definition.RangeMeters, 0);
            traces.Publish(trace);
            if (!continuous) return;
            state.Trace = trace;
            state.TraceIntentId = request.IntentId;
            state.TraceInteractionRef = request.InteractionRef;
        }

        private static string CreateTraceId(AgentId actor, long execution)
        {
            // W2 projects the trace ID to observers, so keep the source key out of its visible form.
            var sourceKey = FormattableString.Invariant($"{actor.Value}:{execution}");
            using var hash = SHA256.Create();
            return "wildlife:" + Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(sourceKey)));
        }

        private static bool SameRoutine(RoutineActivity? previous, RoutineActivity? current)
        {
            if (!previous.HasValue || !current.HasValue) return previous.HasValue == current.HasValue;
            var before = previous.Value;
            var after = current.Value;
            return before.RoutineId == after.RoutineId && before.BlockId == after.BlockId &&
                before.ActivityId == after.ActivityId && before.StartsOnWorldDay == after.StartsOnWorldDay &&
                before.StartedTick == after.StartedTick && before.IsInterrupted == after.IsInterrupted;
        }
    }
}
