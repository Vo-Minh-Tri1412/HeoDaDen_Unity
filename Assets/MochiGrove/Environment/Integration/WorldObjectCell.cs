using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    internal sealed class WorldObjectCell
    {
        [SerializeField] private Vector2Int coordinate;
        [SerializeField] private Transform contents;

        internal Vector2Int Coordinate => coordinate;
        internal Transform Contents => contents;
        internal Guid Scope => new Guid(coordinate.x + 1, (short)(coordinate.y + 1), 0x605, new byte[8]);
    }
}
