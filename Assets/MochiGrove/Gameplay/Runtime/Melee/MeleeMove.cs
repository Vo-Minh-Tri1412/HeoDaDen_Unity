using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeMove
    {
        private readonly MeleeWindow[] windows;
        private readonly HashSet<string> followUps;
        private readonly (float entry, float active, float recovery) turn;
        private readonly (int start, int end) cancel;

        public string Id { get; }
        public string CapabilityId { get; }
        public string RequiredPoseId { get; }
        public string GripSocketId { get; }
        public MeleeIntentKind Kind { get; }
        public ActionTiming Timing { get; }
        public MeleeImpactProfile Impact { get; }
        public float Stamina { get; }
        public float Reach { get; }
        public int MaxRecipients { get; }
        public bool StopOnRecipient { get; }
        public int BufferTicks { get; }
        public string EntryTraceId { get; }

        public MeleeMove(string id, MeleeIntentKind kind, ActionTiming timing, float stamina, float reach,
            string capabilityId, string requiredPoseId, string gripSocketId, MeleeImpactProfile impact,
            MeleeWindow[] windows, int maxRecipients, bool stopOnRecipient,
            (int ticks, int cancelStart, int cancelEnd, string[] followUps) continuation,
            (float entry, float active, float recovery) turnPerTick, string entryTraceId = null)
        {
            if (string.IsNullOrWhiteSpace(id) || (kind != MeleeIntentKind.Attack && kind != MeleeIntentKind.Step) ||
                !timing.IsValid || timing.ActiveStart > 120 || (kind == MeleeIntentKind.Attack && timing.ActiveStart == 0) ||
                timing.ActiveEnd - timing.ActiveStart > 30 || timing.Duration - timing.ActiveEnd is < 1 or > 180 ||
                !MeleeRules.Nonnegative(stamina) || !MeleeRules.Nonnegative(reach) ||
                (kind == MeleeIntentKind.Attack && (reach == 0 || impact == null || windows == null || windows.Length == 0)) ||
                (kind == MeleeIntentKind.Step && (impact != null || windows?.Length > 0)) ||
                maxRecipients is < 1 or > 4 || continuation.ticks is < 0 or > 12 ||
                continuation.cancelStart < 0 || continuation.cancelStart > continuation.cancelEnd ||
                continuation.cancelEnd > timing.Duration ||
                !(turnPerTick.entry >= 0 && turnPerTick.entry <= 180) ||
                !(turnPerTick.active >= 0 && turnPerTick.active <= 180) ||
                !(turnPerTick.recovery >= 0 && turnPerTick.recovery <= 180))
                throw new ArgumentException("Invalid Melee move definition.");

            (Id, Kind, Timing, Stamina, Reach, CapabilityId, RequiredPoseId, GripSocketId, Impact) =
                (id, kind, timing, stamina, reach, capabilityId, requiredPoseId, gripSocketId, impact);
            (MaxRecipients, StopOnRecipient, BufferTicks, turn, EntryTraceId) =
                (maxRecipients, stopOnRecipient, continuation.ticks, turnPerTick, entryTraceId);
            cancel = (continuation.cancelStart, continuation.cancelEnd);
            followUps = new HashSet<string>(continuation.followUps ?? Array.Empty<string>(), StringComparer.Ordinal);
            this.windows = windows == null ? Array.Empty<MeleeWindow>() : (MeleeWindow[])windows.Clone();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int previousEnd = timing.ActiveStart;
            foreach (var window in this.windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id) || window.Start < previousEnd ||
                    window.End > timing.ActiveEnd || window.Start >= window.End)
                    throw new ArgumentException("Unordered, overlapping or invalid hit windows.");
                previousEnd = window.End;
            }
        }

        internal bool AllowsFollowUp(string id) => followUps.Contains(id);
        internal bool CanCancel(long elapsed) => elapsed >= cancel.start && elapsed < cancel.end;
        internal float Turn(MeleePhase phase) => phase == MeleePhase.Entry ? turn.entry :
            phase == MeleePhase.Active ? turn.active : turn.recovery;

        internal MeleeWindow? Window(long elapsed)
        {
            foreach (var window in windows)
                if (elapsed >= window.Start && elapsed < window.End) return window;
            return null;
        }
    }
}
