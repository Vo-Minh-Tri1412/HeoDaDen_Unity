namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct ActiveCastHudView
    {
        public string ElementId { get; }
        public string ElementName { get; }
        public string DrawnHint { get; }
        public string AimedHint { get; }
        public string PlacedHint { get; }
        public string ChannelHint { get; }
        public bool IsDrawing { get; }
        public float DrawRemainingFraction { get; }
        public bool DrawBlocked { get; }
        public bool IsAiming { get; }
        public bool AimReady { get; }
        public bool IsChannelling { get; }

        public ActiveCastHudView(string elementId, string elementName, string drawnHint, string aimedHint, string placedHint, string channelHint, bool isDrawing, float drawRemainingFraction, bool drawBlocked, bool isAiming, bool aimReady, bool isChannelling)
        {
            ElementId = elementId;
            ElementName = elementName;
            DrawnHint = drawnHint;
            AimedHint = aimedHint;
            PlacedHint = placedHint;
            ChannelHint = channelHint;
            IsDrawing = isDrawing;
            DrawRemainingFraction = drawRemainingFraction;
            DrawBlocked = drawBlocked;
            IsAiming = isAiming;
            AimReady = aimReady;
            IsChannelling = isChannelling;
        }
    }
}
