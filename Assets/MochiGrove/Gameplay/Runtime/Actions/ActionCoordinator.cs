using System;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    // One owner for mutually exclusive executions. Cooldowns deliberately live elsewhere.
    public sealed class ActionCoordinator
    {
        private long sequence;
        private ActionToken current;
        public ActionKind Kind { get; private set; }
        internal long ActiveExecutionNumber => IsBusy ? current.Value : 0;
        public bool IsBusy => Kind != ActionKind.None;

        public bool TryAcquire(ActionKind kind, out ActionToken token)
        {
            if (kind == ActionKind.None) throw new ArgumentOutOfRangeException(nameof(kind));
            token = default;
            if (IsBusy) return false;
            token = current = new ActionToken(this, ++sequence);
            Kind = kind;
            return true;
        }

        public bool Owns(ActionToken token) => IsBusy && token.Value != 0 && current.Equals(token);

        public bool Release(ActionToken token)
        {
            if (!Owns(token)) return false;
            Kind = ActionKind.None;
            current = default;
            return true;
        }

        public void CancelAll() { Kind = ActionKind.None; current = default; ++sequence; }
    }
}
