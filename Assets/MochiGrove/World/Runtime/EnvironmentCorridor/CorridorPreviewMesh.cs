using System;
using UnityEngine;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    [Serializable]
    public sealed class CorridorPreviewMesh
    {
        [SerializeField] private string original;
        [SerializeField] private Mesh replacement;

        public string Original => original;
        public Mesh Replacement => replacement;

        public CorridorPreviewMesh(string original, Mesh replacement)
        {
            this.original = original;
            this.replacement = replacement;
        }
    }
}
