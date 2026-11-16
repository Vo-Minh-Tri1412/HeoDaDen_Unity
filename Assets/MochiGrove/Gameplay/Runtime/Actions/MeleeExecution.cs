namespace MochiGrove.Gameplay.Runtime.Actions
{
    public sealed class MeleeExecution
    {
        private readonly ActionCoordinator actions;
        private ActionToken token;
        private bool running;
        public MeleeSettings Settings { get; private set; }
        public int ElapsedTicks { get; private set; }
        public bool IsRunning => running && actions.Owns(token);
        public bool HitWindowOpen => IsRunning && ElapsedTicks >= Settings.ActiveStartTick && ElapsedTicks < Settings.ActiveEndTick;
        public long ExecutionId => token.Value;

        public MeleeExecution(ActionCoordinator owner) { actions = owner; }

        public bool TryBegin(MeleeSettings settings)
        {
            // Reject default(struct) as well as an already occupied action channel.
            if (settings.MotionTicks < 1 || !actions.TryAcquire(ActionKind.Melee, out var acquired)) return false;
            token = acquired; Settings = settings; ElapsedTicks = 0; running = true;
            return true;
        }

        public void Step()
        {
            if (!IsRunning) { running = false; return; }
            ++ElapsedTicks;
            if (ElapsedTicks < Settings.TotalTicks) return;
            actions.Release(token);
            running = false;
        }

        public void Cancel()
        {
            actions.Release(token);
            running = false;
        }
    }
}
