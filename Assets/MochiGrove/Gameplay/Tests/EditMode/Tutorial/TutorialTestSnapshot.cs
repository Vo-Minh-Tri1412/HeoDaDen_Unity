using System;
using MochiGrove.Gameplay.Runtime.Tutorial;

namespace MochiGrove.Gameplay.Tests.EditMode.Tutorial
{
    internal sealed class TutorialTestSnapshot : ITutorialSnapshot
    {
        private readonly Func<bool> restore;
        public int Restores { get; private set; }
        public bool Disposed { get; private set; }

        public TutorialTestSnapshot(Func<bool> restore) => this.restore = restore;

        public bool TryRestore()
        {
            Restores++;
            return restore();
        }

        public void Dispose() => Disposed = true;
    }
}
