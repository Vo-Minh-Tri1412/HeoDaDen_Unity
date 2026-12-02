using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct PlayerToastView
    {
        public long SequenceId { get; }
        public ToastPriority Priority { get; }
        public string Message { get; }
        public Sprite Icon { get; }

        public PlayerToastView(long sequenceId, ToastPriority priority, string message, Sprite icon = null)
        {
            SequenceId = sequenceId;
            Priority = priority;
            Message = message;
            Icon = icon;
        }
    }
}
