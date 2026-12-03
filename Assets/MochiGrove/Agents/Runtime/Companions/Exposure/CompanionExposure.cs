using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Companions.Exposure
{
    public sealed class CompanionExposure
    {
        private readonly string attemptId;
        private readonly SubjectRef companion, partner;
        private readonly AgentId companionId, partnerId;
        private readonly CompanionExposureProfile profile;
        private readonly ICompanion relationship;
        private readonly Func<ExposureNotice, bool> verifyKnownFact;
        private readonly Dictionary<string, ExposureIncidentSave> incidents = new(StringComparer.Ordinal);
        private readonly Dictionary<long, ExposureCaptureResponse> captures = new();
        private int carelessCount;
        private bool reacting;

        /// <param name="verifyKnownFact">Checks the committed observation or delivered report/letter, including the
        /// source's authorization to support the full notice. A post's current state cannot authorize a notice.</param>
        public CompanionExposure(string attemptId, SubjectRef companion, SubjectRef partner, CompanionExposureProfile profile,
            ICompanion relationship, Func<ExposureNotice, bool> verifyKnownFact, ExposureSaveSection saved = null)
        {
            if (!InformationReadings.HasId(attemptId) || !IsAgent(companion) || !IsAgent(partner) ||
                companion.InstanceId == partner.InstanceId)
                throw new ArgumentException("Invalid exposure relationship.");
            (this.attemptId, this.companion, this.partner) = (attemptId, companion, partner);
            (companionId, partnerId) = (new AgentId(companion.InstanceId), new AgentId(partner.InstanceId));
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.verifyKnownFact = verifyKnownFact ?? throw new ArgumentNullException(nameof(verifyKnownFact));
            if (saved != null)
                Restore(saved);
        }

        public bool TryReact(in ExposureNotice notice, long tick, out ExposureReaction reaction)
        {
            reaction = default;
            if (reacting || !Accepts(notice, tick))
                return false;

            incidents.TryGetValue(notice.IncidentId, out var previous);
            if (notice.Stage == ExposureStage.Captured && previous.captureId != notice.CaptureId &&
                (previous.captureId != 0 || captures.ContainsKey(notice.CaptureId)))
                return false;
            bool advances = notice.Stage > previous.stage;
            bool countCareless = notice.Careless && !previous.careless;
            if (!advances && !countCareless)
                return false;

            reacting = true;
            try
            {
                if (!verifyKnownFact(notice))
                    return false;
                bool scold = countCareless && carelessCount >= profile.CarelessThreshold - 1;
                if (scold && !relationship.RecordKnownChoice(new KnownChoice(notice.IncidentId, notice.EvidenceId,
                    profile.CarelessPolicyId, partnerId, companionId, notice.KnownTick)))
                    return false;

                bool newCapture = advances && notice.Stage == ExposureStage.Captured;
                var response = newCapture ? DecideCapture() : ExposureCaptureResponse.None;
                if (newCapture)
                    captures.Add(notice.CaptureId, response);
                incidents[notice.IncidentId] = new ExposureIncidentSave
                {
                    incidentId = notice.IncidentId,
                    stage = advances ? notice.Stage : previous.stage,
                    careless = previous.careless || countCareless,
                    captureId = newCapture ? notice.CaptureId : previous.captureId,
                    captureResponse = newCapture ? response : previous.captureResponse
                };
                if (countCareless)
                    carelessCount++;
                reaction = new ExposureReaction(notice, advances ? notice.Stage : ExposureStage.None, response, scold, tick);
                return true;
            }
            finally
            {
                reacting = false;
            }
        }

        public ExposureCaptureResponse ReadCaptureResponse(long captureId) =>
            captures.TryGetValue(captureId, out var response) ? response : ExposureCaptureResponse.None;

        public ExposureSaveSection Capture()
        {
            if (reacting)
                throw new InvalidOperationException("Save exposure after the reaction commits.");
            return new ExposureSaveSection
            {
                schemaVersion = ExposureSaveSection.Version,
                attemptId = attemptId,
                companionId = companion.InstanceId,
                companionGeneration = companion.Generation,
                partnerId = partner.InstanceId,
                partnerGeneration = partner.Generation,
                incidents = incidents.Values.OrderBy(row => row.incidentId, StringComparer.Ordinal).ToArray()
            };
        }

        private bool Accepts(in ExposureNotice notice, long tick)
        {
            if (notice.AttemptId != attemptId || !companion.Equals(notice.Companion) || !partner.Equals(notice.Partner) ||
                !InformationReadings.HasId(notice.IncidentId) || !InformationReadings.HasId(notice.EvidenceId) ||
                notice.KnownTick < 0 || notice.KnownTick > tick || tick >= notice.ExpiresTick ||
                notice.KnownLevel is < 0 or > 3 || (notice.Stage != ExposureStage.Captured && notice.CaptureId != 0) ||
                (notice.LastKnownPoint is AgentWorldPoint point && !InformationReadings.HasPoint(point)))
                return false;

            return notice.Stage switch
            {
                ExposureStage.WitnessPending => notice.Witness is SubjectRef witness && IsAgent(witness) &&
                    witness.InstanceId != companion.InstanceId && witness.InstanceId != partner.InstanceId,
                ExposureStage.DescriptionSpreading => notice.KnownLevel >= 1,
                ExposureStage.Pursued => notice.LastKnownPoint.HasValue,
                ExposureStage.Captured => notice.CaptureId > 0,
                _ => false
            };
        }

        private ExposureCaptureResponse DecideCapture()
        {
            if (relationship.ReadAffinity(companionId, partnerId) >= profile.RescueAffinity)
                return ExposureCaptureResponse.AttemptRescueAndWithdrawWounded;
            return profile.AllowLethalCaptureResponse
                ? ExposureCaptureResponse.TargetPartnerAndGuards : ExposureCaptureResponse.None;
        }

        private void Restore(ExposureSaveSection saved)
        {
            if (saved.schemaVersion != ExposureSaveSection.Version || saved.attemptId != attemptId ||
                saved.companionId != companion.InstanceId || saved.partnerId != partner.InstanceId ||
                saved.companionGeneration != companion.Generation || saved.partnerGeneration != partner.Generation ||
                saved.incidents == null)
                throw new InvalidDataException("Exposure save does not match this relationship.");

            foreach (var row in saved.incidents)
            {
                if (!InformationReadings.HasId(row.incidentId) || row.stage is <= ExposureStage.None or > ExposureStage.Captured ||
                    row.captureResponse is < ExposureCaptureResponse.None or > ExposureCaptureResponse.TargetPartnerAndGuards ||
                    (row.stage == ExposureStage.Captured
                        ? row.captureId <= 0 || !captures.TryAdd(row.captureId, row.captureResponse)
                        : row.captureId != 0 || row.captureResponse != ExposureCaptureResponse.None) ||
                    !incidents.TryAdd(row.incidentId, row))
                    throw new InvalidDataException("Invalid or duplicate exposure incident.");
                if (row.careless)
                    carelessCount++;
            }
        }

        private static bool IsAgent(in SubjectRef actor) => actor.Kind == SubjectKind.Agent && actor.Generation >= 0 &&
            InformationReadings.HasId(actor.InstanceId);
    }
}
