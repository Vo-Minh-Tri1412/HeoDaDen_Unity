using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    [DisallowMultipleComponent]
    public sealed class CorridorDressingPreview : MonoBehaviour
    {
        [SerializeField] private CorridorPresentation presentation;
        [SerializeField] private CorridorPreviewMesh[] croppedMeshes;

        private readonly Dictionary<string, Mesh> replacements = new();
        private readonly Dictionary<MeshFilter, Mesh> originals = new();

        public void Configure(CorridorPresentation source, CorridorPreviewMesh[] cropped)
        {
            presentation = source;
            croppedMeshes = cropped;
        }

        private void OnEnable()
        {
            if (!presentation || croppedMeshes == null)
            {
                Debug.LogError("The corridor preview requires its presentation and baked mesh replacements.", this);
                enabled = false;
                return;
            }
            foreach (var mesh in croppedMeshes) replacements.Add(mesh.Original, mesh.Replacement);
            presentation.Attached += Replace;
            presentation.Releasing += Restore;
            presentation.VisitAttached(Replace);
        }

        private void OnDisable()
        {
            if (presentation)
            {
                presentation.Attached -= Replace;
                presentation.Releasing -= Restore;
            }
            foreach (var (filter, mesh) in originals)
                if (filter) filter.sharedMesh = mesh;
            originals.Clear();
            replacements.Clear();
        }

        private void Replace(Vector2Int _, Transform root)
        {
            foreach (Transform child in root)
            {
                if (!replacements.TryGetValue(child.name, out var candidate) || !child.TryGetComponent<MeshFilter>(out var filter))
                    continue;
                if (originals.TryAdd(filter, filter.sharedMesh)) filter.sharedMesh = candidate;
            }
        }

        private void Restore(Vector2Int _, Transform root)
        {
            foreach (Transform child in root)
                if (child.TryGetComponent<MeshFilter>(out var filter) && originals.Remove(filter, out var mesh))
                    filter.sharedMesh = mesh;
        }
    }
}
