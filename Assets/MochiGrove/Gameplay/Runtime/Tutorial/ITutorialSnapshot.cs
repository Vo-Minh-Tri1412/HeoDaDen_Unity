using System;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    /// <summary>Host-owned memento captured before slow time. Restore may be called repeatedly.</summary>
    public interface ITutorialSnapshot : IDisposable
    {
        bool TryRestore();
    }
}
