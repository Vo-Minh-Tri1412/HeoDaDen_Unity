using System;

namespace MochiGrove.Agents.Runtime.Companions.Exposure
{
    public sealed class CompanionExposureProfile
    {
        public int RescueAffinity { get; }
        public int CarelessThreshold { get; }
        public string CarelessPolicyId { get; }
        public bool AllowLethalCaptureResponse { get; }

        public CompanionExposureProfile(int rescueAffinity, int carelessThreshold, string carelessPolicyId,
            bool allowLethalCaptureResponse)
        {
            if (rescueAffinity < 0 || rescueAffinity > 100)
                throw new ArgumentOutOfRangeException(nameof(rescueAffinity));
            if (carelessThreshold < 2)
                throw new ArgumentOutOfRangeException(nameof(carelessThreshold));
            if (!InformationReadings.HasId(carelessPolicyId))
                throw new ArgumentException("Exposure requires a Companion affinity policy.", nameof(carelessPolicyId));
            (RescueAffinity, CarelessThreshold, CarelessPolicyId, AllowLethalCaptureResponse) =
                (rescueAffinity, carelessThreshold, carelessPolicyId, allowLethalCaptureResponse);
        }
    }
}
