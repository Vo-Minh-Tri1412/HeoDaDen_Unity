using System;
using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime
{
    internal sealed class DialogueRules
    {
        private readonly DialogueCatalog catalog;
        private readonly IDialogueWorld world;

        internal DialogueRules(DialogueCatalog catalog, IDialogueWorld world)
        {
            this.catalog = catalog;
            this.world = world;
        }

        internal DialogueDefinition Select(PendingDialogueHook entry, long tick)
        {
            var hook = entry.Hook;
            var variants = catalog.Variants(hook.HookId);
            for (int i = 0; i < variants.Count; ++i)
            {
                var candidate = variants[i];
                if (Access(candidate, hook, tick) == DialogueAccess.Available &&
                    Matches(candidate.Conditions, hook, tick))
                    return candidate;
            }
            return null;
        }

        internal DialogueAccess Access(DialogueDefinition definition, in DialogueHook hook, long tick)
        {
            var voice = catalog.Voice(definition.AccessVoiceProfileId);
            var first = ReadChannel(hook.Initiator, hook.Partner, voice.RangeMeters, definition.RequireQualifiedChannel,
                tick, out _);
            if (definition.Mode != DialogueMode.Conversation)
                return first;
            var second = ReadChannel(hook.Partner.Value, hook.Initiator, voice.RangeMeters,
                definition.RequireQualifiedChannel, tick, out _);
            return (DialogueAccess)Math.Max((int)first, (int)second);
        }

        internal DialogueAccess LineAccess(DialogueSession session, DialogueNode line, long tick,
            out DialogueAccessRead reading)
        {
            var speaker = session.Resolve(line.Role);
            var listener = line.Role == DialogueRole.Initiator ? session.Hook.Partner : session.Hook.Initiator;
            float range = Math.Min(catalog.Voice(line.VoiceProfileId).RangeMeters,
                catalog.Voice(session.Definition.AccessVoiceProfileId).RangeMeters);
            return ReadChannel(speaker, listener, range, session.Definition.RequireQualifiedChannel, tick, out reading);
        }

        internal DialogueAccess ReadChannel(in SubjectRef speaker, in SubjectRef? listener, float range,
            bool requireQualified, long tick, out DialogueAccessRead reading, bool requireParticipation = true)
        {
            if (!world.TryReadAccess(speaker, listener, tick, out reading) ||
                !reading.SpeakerReady || !reading.SpeakerCanSpeak ||
                (requireParticipation && !reading.ParticipationAllowed) ||
                !DialogueCatalog.IsId(reading.VoicePoint.RegionId) || !Finite(reading.VoicePoint.Position.x) ||
                !Finite(reading.VoicePoint.Position.y) || !Finite(reading.VoicePoint.Position.z))
                return DialogueAccess.Unavailable;
            if (!listener.HasValue)
                return DialogueAccess.Available;
            if (!reading.ListenerReady || !reading.ListenerCanHearSpeech || !reading.ListenerCanUnderstand ||
                !Finite(reading.DistanceMeters) || !Finite(reading.LocalReachMeters) ||
                reading.DistanceMeters < 0 || reading.LocalReachMeters < 0)
                return DialogueAccess.Unavailable;
            if (reading.DistanceMeters > Math.Min(range, reading.LocalReachMeters) ||
                (requireQualified && !reading.ChannelQualified))
                return DialogueAccess.ChannelLost;
            return DialogueAccess.Available;
        }

        internal bool Matches(IReadOnlyList<DialogueConditionGroup> groups, in DialogueHook hook, long tick)
        {
            if (groups.Count == 0)
                return true;
            for (int i = 0; i < groups.Count; ++i)
            {
                var conditions = groups[i].All;
                bool groupMatches = true;
                for (int j = 0; j < conditions.Count; ++j)
                {
                    var condition = conditions[j];
                    bool primary = condition.SubjectRole == DialogueRole.Initiator;
                    var read = new DialogueConditionRead(condition.Predicate, condition.OperandId,
                        primary ? hook.Initiator : hook.Partner.Value, primary ? hook.Partner : hook.Initiator, tick);
                    var expected = condition.Negated ? DialogueTruth.False : DialogueTruth.True;
                    if (world.Evaluate(read) != expected)
                    {
                        groupMatches = false;
                        break;
                    }
                }
                if (groupMatches)
                    return true;
            }
            return false;
        }

        internal int AvailableOptions(DialogueSession session, long tick)
        {
            int mask = 0;
            var options = session.Node.Options;
            for (int i = 0; i < options.Count; ++i)
                if (Matches(options[i].Conditions, session.Hook, tick))
                    mask |= 1 << i;
            return mask;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
