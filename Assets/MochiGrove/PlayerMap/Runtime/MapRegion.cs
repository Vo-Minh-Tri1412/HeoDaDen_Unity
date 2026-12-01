using System;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime
{
    [Serializable]
    public sealed class MapRegion
    {
        [SerializeField] private string id;
        [SerializeField] private string label;
        [SerializeField] private Rect worldBounds;

        public string Id => id;
        public string Label => label;
        public Rect WorldBounds => worldBounds;
    }
}
