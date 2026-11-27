using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace MochiGrove.World.Runtime
{
    internal sealed class WorldCellLease
    {
        public WorldCellEntry Entry { get; }
        public AsyncOperationHandle<SceneInstance> Handle { get; set; }
        public WorldCellLoadState State { get; set; }
        public WorldCell Cell { get; set; }
        public bool ReleaseRequested { get; set; }
        public int ReadyGeneration { get; set; }

        public WorldCellLease(WorldCellEntry entry)
        {
            Entry = entry;
            State = WorldCellLoadState.Loading;
        }
    }
}
