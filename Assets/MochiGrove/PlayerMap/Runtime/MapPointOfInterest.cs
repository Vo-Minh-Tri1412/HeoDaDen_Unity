using System;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime
{
    [Serializable]
    public sealed class MapPointOfInterest
    {
        [SerializeField] private string id;
        [SerializeField] private string label;
        [SerializeField] private MapPoiKind kind;
        [SerializeField] private Vector2 worldXZ;

        public string Id => id;
        public string Label => label;
        public MapPoiKind Kind => kind;
        public Vector2 WorldXZ => worldXZ;
        public MapFilter Filter => kind == MapPoiKind.Settlement ? MapFilter.Settlements : MapFilter.Landmarks;
    }
}
