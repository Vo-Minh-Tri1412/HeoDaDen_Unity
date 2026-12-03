using System;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    [Serializable]
    public sealed class CaptureSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public CaptureState state;
    }
}
