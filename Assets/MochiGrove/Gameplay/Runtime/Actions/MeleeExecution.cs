namespace MochiGrove.Gameplay.Runtime.Actions
{
    public sealed class MeleeExecution
    {
        private readonly TimedAction timeline;
        public MeleeSettings Settings { get; private set; }
        public int ElapsedTicks => timeline.ElapsedTicks;
        public bool IsRunning => timeline.IsRunning;
        public bool HitWindowOpen => Phase == ActionPhase.Active;
        public long ExecutionId => timeline.ExecutionId;
        public ActionPhase Phase => timeline.Phase;
        public float MotionProgress => timeline.MotionProgress;
        public float ExitBlend => timeline.ExitBlend;

        public MeleeExecution(ActionCoordinator owner) => timeline = new TimedAction(owner, ActionKind.Melee);

        public bool TryBegin(MeleeSettings settings)
        {
            if (!timeline.TryBegin(settings.Timing)) return false;
            Settings = settings;
            return true;
        }

        public void Step() => timeline.Step();
        public void Cancel() => timeline.Cancel();
    }
}
