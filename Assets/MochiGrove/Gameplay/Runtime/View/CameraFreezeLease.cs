using System;
using MochiGrove.Gameplay.Runtime.Trajectory;
namespace MochiGrove.Gameplay.Runtime.View
{
    public sealed class CameraFreezeLease : IDisposable
    {
        private ThirdPersonView owner;
        private readonly long version;
        public CameraSnapshot Snapshot { get; }
        public int Width { get; }
        public int Height { get; }
        internal CameraFreezeLease(ThirdPersonView view, long ticket, CameraSnapshot snapshot, int width, int height)
        { owner = view; version = ticket; Snapshot = snapshot; Width = width; Height = height; }
        public void Dispose() { var previous = owner; owner = null; previous?.ReleaseFreeze(version); }
    }
}
