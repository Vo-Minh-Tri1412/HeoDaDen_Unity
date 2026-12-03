namespace MochiGrove.Agents.Runtime.Companions.Exposure
{
    public readonly struct ExposureReaction
    {
        public readonly ExposureNotice Notice;
        public readonly ExposureStage Stage;
        public readonly ExposureCaptureResponse CaptureResponse;
        public readonly bool Scold;
        public readonly long Tick;

        public ExposureAction Action => Stage switch
        {
            ExposureStage.WitnessPending => ExposureAction.InterceptWitnessOrWarnPartner,
            ExposureStage.DescriptionSpreading => ExposureAction.WarnAndTakeOverVisibleWork,
            ExposureStage.Pursued => ExposureAction.DropWorkAndHelpEscape,
            _ => ExposureAction.None
        };

        public bool EndsWork => Stage == ExposureStage.Pursued || CaptureResponse != ExposureCaptureResponse.None;

        internal ExposureReaction(in ExposureNotice notice, ExposureStage stage, ExposureCaptureResponse captureResponse,
            bool scold, long tick) =>
            (Notice, Stage, CaptureResponse, Scold, Tick) = (notice, stage, captureResponse, scold, tick);
    }
}
