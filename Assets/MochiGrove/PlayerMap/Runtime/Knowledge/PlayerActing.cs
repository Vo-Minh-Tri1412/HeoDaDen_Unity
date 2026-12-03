using System;
using System.Collections.Generic;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>Runtime entry points for the dedicated rebindable action and the reaction palette.</summary>
    public sealed class PlayerActing
    {
        public const string OpenActionName = "ActingPalette";
        private readonly Dictionary<string, ActingReactionDefinition> reactions = new(StringComparer.Ordinal);
        private ActingSightSignal active;
        private long lastCommitTick = -1;

        public bool PaletteOpen { get; private set; }
        public IReadOnlyCollection<ActingReactionDefinition> Reactions => reactions.Values;

        public PlayerActing(IEnumerable<ActingReactionDefinition> definitions)
        {
            foreach (var definition in definitions)
                reactions.Add(definition.Id, definition);
        }

        public static bool CanBindControl(string controlPath)
        {
            if (string.IsNullOrWhiteSpace(controlPath)) return false;
            int separator = controlPath.LastIndexOf('/');
            if (separator <= 0 || separator == controlPath.Length - 1) return false;
            var control = controlPath.AsSpan(separator + 1);
            return !control.Equals("tab".AsSpan(), StringComparison.OrdinalIgnoreCase) &&
                !control.Equals("#(tab)".AsSpan(), StringComparison.OrdinalIgnoreCase);
        }

        public bool TryOpenPalette(string actionName, string performedControlPath, bool canAct)
        {
            if (!canAct || PaletteOpen || !string.Equals(actionName, OpenActionName, StringComparison.Ordinal) ||
                !CanBindControl(performedControlPath))
                return false;
            PaletteOpen = true;
            return true;
        }

        public bool TryAct(string reactionId, long tick, bool canAct)
        {
            if (!PaletteOpen || !canAct || tick < 0 || tick <= lastCommitTick || tick < active.EndTick ||
                string.IsNullOrWhiteSpace(reactionId) || !reactions.TryGetValue(reactionId, out var reaction) ||
                reaction.DurationTicks > long.MaxValue - tick)
                return false;

            PaletteOpen = false;
            active = new ActingSightSignal(reaction.SignalId, reaction.QualifierId, tick, tick + reaction.DurationTicks);
            lastCommitTick = tick;
            return true;
        }

        public void ClosePalette() => PaletteOpen = false;

        public void Interrupt(long tick)
        {
            if (tick < lastCommitTick) return;
            ClosePalette();
            active = default;
        }

        public bool TryReadSightCandidate(long tick, out ActingSightSignal signal)
        {
            if (active.SignalId != null && tick >= active.StartTick && tick < active.EndTick)
            {
                signal = active;
                return true;
            }

            signal = default;
            return false;
        }
    }
}
