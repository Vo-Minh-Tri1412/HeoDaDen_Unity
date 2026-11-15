using System.Collections;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    [DefaultExecutionOrder(-100)]
    public sealed class WorldBootstrap : MonoBehaviour
    {
        [SerializeField] private WorldStreamer streamer;
        [SerializeField] private WorldExplorer explorer;
        public bool Ready { get; private set; }
        public WorldStreamer Streamer => streamer;
        public WorldExplorer Explorer => explorer;

        public void Configure(WorldStreamer world, WorldExplorer preview) { streamer = world; explorer = preview; }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            if (streamer == null || explorer == null)
            { Debug.LogError("[WorldIsland] Bootstrap references are missing.", this); yield break; }
            explorer.ControlsEnabled = false;
            Vector2 spawn = streamer.Definition.SpawnXZ;
            bool arrived = false;
            yield return streamer.Teleport(explorer.transform, new Vector3(spawn.x, 0, spawn.y), ok => arrived = ok);
            if (!arrived) { Debug.LogError("[WorldIsland] Spawn terrain did not become ready.", this); yield break; }
            explorer.BeginWalking();
            Ready = true;
            Debug.Log("[WorldIsland] Ready. WASD move, hold right mouse to look, F walk/fly, Shift boost, Q/E fly down/up.");
        }
    }
}
