using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    public sealed class WorldDistantView : MonoBehaviour
    {
        [SerializeField] private List<WorldProxyEntry> cells = new List<WorldProxyEntry>();

        public void Configure(List<WorldProxyEntry> proxies) => cells = new List<WorldProxyEntry>(proxies);

        public void SetDetailed(Vector2Int coordinate, bool detailed)
        {
            foreach (var cell in cells)
                if (cell.Coordinate == coordinate && cell.Renderer != null)
                { cell.Renderer.enabled = !detailed; return; }
        }

        public void ShowAll()
        {
            foreach (var cell in cells) if (cell.Renderer != null) cell.Renderer.enabled = true;
        }
    }
}
