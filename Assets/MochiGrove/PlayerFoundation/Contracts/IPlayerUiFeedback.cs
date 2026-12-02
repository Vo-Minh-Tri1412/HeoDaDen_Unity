using System;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public interface IPlayerUiFeedback
    {
        void PlayUiCue(string cue);
        event Action CastRejected;
    }
}
