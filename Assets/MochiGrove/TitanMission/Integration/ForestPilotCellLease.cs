using MochiGrove.World.Runtime;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class ForestPilotCellLease
    {
        public WorldCell Cell;
        public AsyncOperationHandle<GameObject> Handle;
        public GameObject Root;
    }
}
