using System;
using System.Collections.Generic;
using MochiGrove.World.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public static class EnvironmentCoverage
    {
        public static void ValidateMatterHierarchy(Transform root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var ids = new HashSet<Guid>();
            foreach (var body in root.GetComponentsInChildren<EnvironmentBody>(true))
            {
                if (!ids.Add(body.LocalId)) throw new InvalidOperationException("Duplicate authored local body GUID in hierarchy: " + body.name);
                body.MaterialSnapshot(); body.CaptureVolume();
            }
            foreach (var exclusion in root.GetComponentsInChildren<EnvironmentExclusion>(true))
                if (string.IsNullOrWhiteSpace(exclusion.Reason)) throw new InvalidOperationException("Excluded environment object needs a reason: " + exclusion.name);
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                if (!(collider is TerrainCollider) && collider.GetComponentInParent<EnvironmentBody>(true) == null &&
                    collider.GetComponentInParent<EnvironmentExclusion>(true) == null &&
                    collider.GetComponentInParent<ReactiveMatter>(true) == null)
                    throw new InvalidOperationException("Unclassified physical collider: " + collider.name);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                if (renderer.GetComponentInParent<EnvironmentBody>(true) == null &&
                    renderer.GetComponentInParent<EnvironmentExclusion>(true) == null &&
                    renderer.GetComponentInParent<WorldDistantView>(true) == null &&
                    renderer.GetComponentInParent<ReactiveMatter>(true) == null)
                    throw new InvalidOperationException("Renderer needs a matter proxy or explicit presentation-only classification: " + renderer.name);
        }
    }
}
