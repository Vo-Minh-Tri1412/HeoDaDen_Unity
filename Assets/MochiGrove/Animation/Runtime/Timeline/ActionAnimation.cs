using System;
using System.Collections.Generic;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Animation.Runtime.Timeline
{
    public sealed class ActionAnimation : IActionAnimation
    {
        private readonly Dictionary<string, AnimationActionDefinition> definitions = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AnimationRigIdentity> rigs = new(StringComparer.Ordinal);
        private readonly Dictionary<ActionExecutionId, AnimationExecution> active = new();
        private readonly Dictionary<SubjectRef, AnimationExecution> roles = new();
        private readonly Dictionary<(SubjectKind, string), SubjectRef> incarnations = new();
        private readonly Dictionary<SubjectRef, long> highWater = new();
        private readonly HashSet<SubjectRef> cueDemand = new();
        private readonly HashSet<(string, string, string)> missing = new();
        private readonly List<AnimationFact> pending = new();
        private readonly Action<string> diagnose;
        private readonly Comparison<AnimationFact> compareFacts;
        private long committedTick = -1;

        public ActionAnimation(IEnumerable<AnimationActionDefinition> definitions,
            IEnumerable<AnimationRigIdentity> rigs, Action<string> diagnose = null)
        {
            foreach (var definition in definitions) this.definitions.Add(definition.Id, definition);
            foreach (var rig in rigs) this.rigs.Add(rig.ProfileId, rig);
            this.diagnose = diagnose;
            compareFacts = CompareFacts;
        }

        public bool Register(in SubjectRef subject)
        {
            if (!Valid(subject)) return false;
            var key = (subject.Kind, subject.InstanceId);
            if (incarnations.TryGetValue(key, out var old))
            {
                if (subject.Generation <= old.Generation) return subject.Equals(old);
                if (roles.TryGetValue(old, out var execution)) Retire(execution);
                highWater.Remove(old);
                cueDemand.Remove(old);
            }
            incarnations[key] = subject;
            return true;
        }

        public BindResult Bind(in AnimationRequest request)
        {
            var driver = request.Driver.Subject;
            var partner = request.Partner?.Subject;
            if (!Current(driver) || driver.Kind != SubjectKind.Agent || !driver.Equals(request.Execution.Driver) ||
                request.Execution.Number <= 0 || request.BindTick < 0 ||
                (request.Mode != BindMode.Live && request.Mode != BindMode.Restore) ||
                string.IsNullOrWhiteSpace(request.ActionId) || string.IsNullOrWhiteSpace(request.Driver.RigProfileId) ||
                (partner.HasValue && (!Current(partner.Value) || driver.Equals(partner.Value) ||
                    string.IsNullOrWhiteSpace(request.Partner.Value.RigProfileId))))
                return BindResult.Rejected;

            if (active.TryGetValue(request.Execution, out var retry))
                return retry.Request.ActionId == request.ActionId && retry.Request.BindTick == request.BindTick &&
                    retry.Request.Mode == request.Mode && retry.Request.Driver.RigProfileId == request.Driver.RigProfileId &&
                    Nullable.Equals(retry.Request.Partner?.Subject, partner) &&
                    retry.Request.Partner?.RigProfileId == request.Partner?.RigProfileId
                    ? BindResult.AlreadyBound : BindResult.Rejected;

            if (request.BindTick < committedTick ||
                (highWater.TryGetValue(driver, out long previous) && request.Execution.Number <= previous) ||
                roles.ContainsKey(driver) || (partner.HasValue && roles.ContainsKey(partner.Value)))
                return BindResult.Rejected;

            definitions.TryGetValue(request.ActionId, out var definition);
            rigs.TryGetValue(request.Driver.RigProfileId, out var driverRig);
            AnimationRigIdentity partnerRig = null;
            if (partner.HasValue) rigs.TryGetValue(request.Partner.Value.RigProfileId, out partnerRig);
            var variant = partner.HasValue && partnerRig == null ? null : definition?.Resolve(driverRig, partnerRig);
            var execution = new AnimationExecution(request, definition, variant);
            active.Add(request.Execution, execution);
            roles.Add(driver, execution);
            if (partner.HasValue) roles.Add(partner.Value, execution);
            highWater[driver] = request.Execution.Number;
            if (variant != null) return BindResult.Bound;
            if (missing.Add((request.ActionId, request.Driver.RigProfileId, request.Partner?.RigProfileId)))
                diagnose?.Invoke($"Missing animation binding for {request.ActionId} ({request.Driver.RigProfileId}, {request.Partner?.RigProfileId}).");
            return BindResult.NoVisualBinding;
        }

        public bool Sync(in AnimationPhaseRead phase)
        {
            if (!Accepts(phase.Execution, phase.Sequence, phase.Tick, out var execution) ||
                phase.StartTick < 0 || phase.StartTick > phase.Tick ||
                (phase.EndTick.HasValue && phase.EndTick.Value < phase.StartTick) ||
                !Enum.IsDefined(typeof(VisualPhase), phase.Phase))
                return false;

            bool restore = execution.Sequence < 0 && execution.Request.Mode == BindMode.Restore;
            bool terminal = phase.Phase == VisualPhase.Finished;
            if ((!terminal && string.IsNullOrWhiteSpace(phase.SegmentId)) ||
                (!restore && phase.StartTick != phase.Tick) ||
                (restore && phase.Tick != execution.Request.BindTick))
                return false;

            AnimationSegment segment = null;
            if (!terminal && execution.Variant != null)
            {
                if (execution.Variant.TrySegment(phase.SegmentId, out segment))
                {
                    if (segment.Phase != phase.Phase) return false;
                }
                else if (phase.Phase != VisualPhase.Interrupt)
                {
                    return false;
                }
            }

            Sweep(execution, phase.Tick, true);
            execution.Phase = phase;
            execution.Segment = segment;
            execution.Sequence = phase.Sequence;
            execution.OwnerTick = phase.Tick;
            execution.DriverCueThrough = execution.PartnerCueThrough = restore ? phase.Tick : phase.Tick - 1;
            if (!restore) pending.Add(Fact(execution, execution.Request.Driver.Subject,
                FactKind.Phase, phase.Sequence, phase.Tick));
            if (terminal) Retire(execution);
            return true;
        }

        public bool Mark(in AnimationAnchorRead anchor)
        {
            if (!Accepts(anchor.Execution, anchor.Sequence, anchor.Tick, out var execution) ||
                execution.Sequence < 0 || string.IsNullOrEmpty(anchor.MarkerId) || execution.Definition == null ||
                !execution.Definition.TryOwnerMarker(anchor.MarkerId, out var marker) ||
                marker.SegmentId != execution.Phase.SegmentId)
                return false;
            execution.Sequence = anchor.Sequence;
            execution.OwnerTick = anchor.Tick;
            pending.Add(Fact(execution, execution.Request.Driver.Subject, FactKind.OwnerMarker,
                anchor.Sequence, anchor.Tick, marker));
            return true;
        }

        public void SetCueDemand(in SubjectRef subject, bool enabled, long tick)
        {
            if (!Current(subject) || tick < committedTick || enabled == cueDemand.Contains(subject)) return;
            if (enabled) cueDemand.Add(subject);
            else cueDemand.Remove(subject);
            if (roles.TryGetValue(subject, out var execution))
            {
                if (subject.Equals(execution.Request.Driver.Subject))
                    execution.DriverCueThrough = Math.Max(execution.DriverCueThrough, tick);
                else
                    execution.PartnerCueThrough = Math.Max(execution.PartnerCueThrough, tick);
            }
        }

        public void Advance(long throughTick, bool includeCosmeticCues, List<AnimationFact> destination)
        {
            if (throughTick < committedTick || throughTick < 0) return;
            foreach (var execution in active.Values)
                Sweep(execution, throughTick, includeCosmeticCues);
            committedTick = throughTick;
            if (pending.Count > 1) pending.Sort(compareFacts);
            int retained = 0;
            for (int i = 0; i < pending.Count; i++)
            {
                var fact = pending[i];
                if (fact.Tick > throughTick) pending[retained++] = fact;
                else if (includeCosmeticCues || fact.Kind != FactKind.CosmeticMarker) destination.Add(fact);
            }
            pending.RemoveRange(retained, pending.Count - retained);
        }

        public bool TrySample(in SubjectRef subject, double sampleTick, out AnimationTrackRead track)
        {
            track = default;
            if (!double.IsFinite(sampleTick) || !roles.TryGetValue(subject, out var execution) ||
                execution.Segment == null) return false;
            var slice = subject.Equals(execution.Request.Driver.Subject) ? execution.Segment.Driver : execution.Segment.Partner.Value;
            var phase = execution.Phase;
            double elapsed = Math.Min(sampleTick, Math.Max(committedTick, execution.OwnerTick)) - phase.StartTick;
            track = new AnimationTrackRead(phase.Execution, execution.Request.ActionId, phase.SegmentId,
                slice.ClipId, slice.Sample(elapsed, phase.EndTick - phase.StartTick));
            return true;
        }

        private void Sweep(AnimationExecution execution, long tick, bool include)
        {
            if (execution.Segment == null) return;
            SweepRole(execution, execution.Request.Driver.Subject, execution.Segment.Driver, false,
                tick, include, ref execution.DriverCueThrough);
            if (execution.Request.Partner.HasValue)
                SweepRole(execution, execution.Request.Partner.Value.Subject, execution.Segment.Partner.Value, true,
                    tick, include, ref execution.PartnerCueThrough);
        }

        private void SweepRole(AnimationExecution execution, SubjectRef subject, ClipSlice slice, bool partner,
            long tick, bool include, ref long cursor)
        {
            if (tick <= cursor) return;
            long previous = cursor;
            cursor = tick;
            if (!include || !cueDemand.Contains(subject)) return;
            var phase = execution.Phase;
            long period = phase.EndTick.HasValue ? phase.EndTick.Value - phase.StartTick : slice.LoopTicks;
            bool loop = !phase.EndTick.HasValue && period > 0;
            var markers = execution.Definition.CosmeticMarkers;
            for (int i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                if (marker.Partner != partner || marker.SegmentId != phase.SegmentId ||
                    (!phase.EndTick.HasValue && !loop && marker.Offset != 0)) continue;
                long offset = (long)Math.Ceiling(marker.Offset * period);
                if (offset > tick - phase.StartTick) continue;
                long first = phase.StartTick + offset;
                long occurrence = loop && previous >= first ? (previous - first) / period + 1 : 0;
                long last = loop ? (tick - first) / period : 0;
                for (; occurrence <= last; occurrence++)
                {
                    long crossing = first + occurrence * period;
                    if (crossing > previous)
                        pending.Add(Fact(execution, subject, FactKind.CosmeticMarker, phase.Sequence, crossing, marker, occurrence));
                }
            }
        }

        private static AnimationFact Fact(AnimationExecution execution, SubjectRef subject, FactKind kind,
            int sequence, long tick, AnimationMarker marker = null, long occurrence = 0) =>
            new(kind, execution.Request.ActionId, execution.Request.Execution, subject, sequence,
                execution.Phase.Phase, execution.Phase.SegmentId, tick, marker?.Id, marker?.Kind, occurrence);

        private int CompareFacts(AnimationFact a, AnimationFact b)
        {
            int order = a.Tick.CompareTo(b.Tick);
            if (order != 0) return order;
            order = StringComparer.Ordinal.Compare(a.Execution.Driver.InstanceId, b.Execution.Driver.InstanceId);
            if (order != 0) return order;
            order = a.Execution.Driver.Generation.CompareTo(b.Execution.Driver.Generation);
            if (order != 0) return order;
            order = a.Execution.Number.CompareTo(b.Execution.Number);
            if (order != 0) return order;
            order = a.SourceSequence.CompareTo(b.SourceSequence);
            if (order != 0) return order;
            order = a.Kind.CompareTo(b.Kind);
            if (order != 0 || a.Kind != FactKind.CosmeticMarker) return order;
            var rows = definitions[a.ActionId].CosmeticMarkers;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Id == a.MarkerId) return rows[i].Id == b.MarkerId ? a.Occurrence.CompareTo(b.Occurrence) : -1;
                if (rows[i].Id == b.MarkerId) return 1;
            }
            return 0;
        }

        private bool Accepts(ActionExecutionId id, int sequence, long tick, out AnimationExecution execution) =>
            active.TryGetValue(id, out execution) && sequence > execution.Sequence &&
            tick >= execution.OwnerTick && tick >= committedTick;

        private bool Current(SubjectRef subject) =>
            Valid(subject) && incarnations.TryGetValue((subject.Kind, subject.InstanceId), out var registered) &&
            registered.Equals(subject);

        private static bool Valid(SubjectRef subject) => !string.IsNullOrWhiteSpace(subject.InstanceId) &&
            subject.Generation >= 0 && Enum.IsDefined(typeof(SubjectKind), subject.Kind);

        private void Retire(AnimationExecution execution)
        {
            active.Remove(execution.Request.Execution);
            roles.Remove(execution.Request.Driver.Subject);
            if (execution.Request.Partner.HasValue) roles.Remove(execution.Request.Partner.Value.Subject);
        }
    }
}
