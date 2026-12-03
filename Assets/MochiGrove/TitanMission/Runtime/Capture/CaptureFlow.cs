using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    /// <summary>Owns custody transitions for one subject in one attempt. The host owns presentation and physics.</summary>
    public sealed class CaptureFlow
    {
        private readonly CapturePolicy policy;
        private readonly ICaptureCompanionDecision companion;
        private CaptureState state;

        public CaptureState State => state;

        public CaptureFlow(AgentId subject, CapturePolicy policy, ICaptureCompanionDecision companion = null)
        {
            if (!subject.IsValid)
                throw new ArgumentException("Expected a stable subject ID.", nameof(subject));
            this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
            if (policy.Arrival is not (CaptureArrival.Detain or CaptureArrival.HandOff))
                throw new ArgumentException("Invalid arrival policy.", nameof(policy));

            this.companion = companion;
            state.subject = subject;
        }

        /// <param name="captureId">A positive, increasing restraint ID within the subject's attempt.</param>
        public bool TryCapture(long captureId, in CaptureEncounter encounter, IReadOnlyList<CaptureRoute> routes)
        {
            if (state.phase is not (CapturePhase.Free or CapturePhase.Escaped) ||
                captureId <= state.captureId || !encounter.Restrained || routes == null)
                return false;

            var reason = CaptureRules.Decide(encounter);
            if (reason == CaptureReason.None)
                return false;

            CaptureRoute? nearest = null;
            for (int i = 0; i < routes.Count; i++)
            {
                var route = routes[i];
                if (route.IsValid(state.subject) && (!nearest.HasValue || route.Precedes(nearest.Value)))
                    nearest = route;
            }
            if (!nearest.HasValue)
                return false;

            state = new CaptureState
            {
                subject = state.subject,
                captureId = captureId,
                phase = CapturePhase.GreyOut,
                reason = reason,
                route = nearest.Value,
                wantedPostId = state.wantedPostId
            };
            return true;
        }

        /// <summary>Greys out while the host positions the cart, cage, passenger and guards.</summary>
        public bool TryStartTransport(long captureId)
        {
            if (!At(captureId, CapturePhase.GreyOut))
                return false;
            state.phase = CapturePhase.Transport;
            return true;
        }

        public bool TryAdvance(long captureId, float distanceTravelledMeters)
        {
            if (!At(captureId, CapturePhase.Transport) || !float.IsFinite(distanceTravelledMeters) ||
                distanceTravelledMeters <= state.progressMeters || distanceTravelledMeters > state.route.DistanceMeters)
                return false;
            state.progressMeters = distanceTravelledMeters;
            return true;
        }

        /// <summary>Reevaluate while travelling until Companion commits to an action.</summary>
        public bool TryPlanIntervention(long captureId)
        {
            if (!At(captureId, CapturePhase.Transport) || state.intervention != CaptureIntervention.None ||
                companion == null)
                return false;

            var decision = companion.Decide(state);
            if (decision is not (CaptureIntervention.Rescue or CaptureIntervention.Attack))
                return false;
            state.intervention = decision;
            return true;
        }

        /// <summary>The host reports what happened in the rescue or attack, keyed to the same capture.</summary>
        public bool TryResolveIntervention(long captureId, bool succeeded)
        {
            if (state.captureId != captureId || !state.InterventionPending)
                return false;

            state.interventionResolved = true;
            if (succeeded)
            {
                if (state.intervention == CaptureIntervention.Rescue)
                    Escape();
                else
                    state.phase = CapturePhase.Killed;
            }
            return true;
        }

        public bool TrySelfEscape(long captureId)
        {
            if (!policy.AllowSelfEscape || state.captureId != captureId ||
                state.phase is not (CapturePhase.Transport or CapturePhase.Detained or CapturePhase.ArrivalHandoff))
                return false;

            Escape();
            return true;
        }

        /// <summary>The host confirms arrival at the committed destination.</summary>
        public bool TryArrive(long captureId, string postId)
        {
            if (!At(captureId, CapturePhase.Transport) || state.route.PostId != postId)
                return false;

            state.progressMeters = state.route.DistanceMeters;
            state.phase = policy.Arrival == CaptureArrival.Detain ? CapturePhase.Detained : CapturePhase.ArrivalHandoff;
            return true;
        }

        public CaptureSaveSection CaptureSave() => new() { state = state };

        public static CaptureFlow Restore(AgentId subject, CapturePolicy policy, CaptureSaveSection saved,
            ICaptureCompanionDecision companion = null)
        {
            var flow = new CaptureFlow(subject, policy, companion);
            if (saved == null)
                return flow;

            var restored = saved.state;
            if (saved.version != CaptureSaveSection.CurrentVersion ||
                !restored.subject.Equals(subject) || !IsValid(restored))
                throw new ArgumentException("Invalid capture section.", nameof(saved));
            flow.state = restored;
            return flow;
        }

        private bool At(long captureId, CapturePhase phase) => state.captureId == captureId && state.phase == phase;

        private void Escape()
        {
            state.wantedPostId = state.route.PostId;
            state.phase = CapturePhase.Escaped;
        }

        private static bool IsValid(in CaptureState saved)
        {
            if (saved.phase == CapturePhase.Free)
                return saved.captureId == 0 && saved.reason == CaptureReason.None &&
                    string.IsNullOrEmpty(saved.route.PostId) && saved.progressMeters == 0 && !saved.IsNearWanted &&
                    saved.intervention == CaptureIntervention.None && !saved.interventionResolved;

            if (saved.phase < CapturePhase.GreyOut || saved.phase > CapturePhase.Killed || saved.captureId <= 0 ||
                saved.reason < CaptureReason.ConfirmedSubject || saved.reason > CaptureReason.CommandDescription ||
                !saved.route.IsValid(saved.subject) || !float.IsFinite(saved.progressMeters) ||
                saved.progressMeters < 0 || saved.progressMeters > saved.route.DistanceMeters ||
                saved.intervention < CaptureIntervention.None || saved.intervention > CaptureIntervention.Attack ||
                (saved.interventionResolved && saved.intervention == CaptureIntervention.None) ||
                (saved.IsNearWanted && string.IsNullOrWhiteSpace(saved.wantedPostId)))
                return false;

            return saved.phase switch
            {
                CapturePhase.GreyOut => saved.progressMeters == 0 && saved.intervention == CaptureIntervention.None,
                CapturePhase.Detained or CapturePhase.ArrivalHandoff => saved.progressMeters == saved.route.DistanceMeters,
                CapturePhase.Escaped => saved.wantedPostId == saved.route.PostId,
                CapturePhase.Killed => saved.intervention == CaptureIntervention.Attack && saved.interventionResolved,
                _ => true
            };
        }
    }
}
