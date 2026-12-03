using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    internal static class EcosystemCrownMesh
    {
        public static bool Bake(MeshFilter filter, Vector3 crownCentre, bool[] leafSubmeshes, string path)
        {
            var source = filter.sharedMesh;
            var vertices = source.vertices;
            var normals = source.normals;
            if (normals.Length != vertices.Length || leafSubmeshes.Length == 0) return false;
            var usage = new byte[vertices.Length];
            for (int i = 0; i < source.subMeshCount; i++)
            {
                byte mask = (byte)(leafSubmeshes[Mathf.Min(i, leafSubmeshes.Length - 1)] ? 1 : 2);
                foreach (int index in source.GetIndices(i)) usage[index] |= mask;
            }

            var tangent = source.tangents;
            bool hasTangents = tangent.Length == vertices.Length;
            var toWorld = filter.transform.localToWorldMatrix;
            var toObjectNormal = toWorld.transpose;
            bool changed = false;
            for (int i = 0; i < vertices.Length; i++)
            {
                // Some packs share vertices between bark and leaves. Leave those junctions intact.
                if (usage[i] != 1) continue;
                var radial = toWorld.MultiplyPoint3x4(vertices[i]) - crownCentre;
                if (radial.sqrMagnitude < 1e-8f) continue;
                var normal = toObjectNormal.MultiplyVector(radial).normalized;
                normals[i] = normal;
                if (hasTangents)
                {
                    var original = tangent[i];
                    var projected = Vector3.ProjectOnPlane(original, normal).normalized;
                    tangent[i] = new Vector4(projected.x, projected.y, projected.z, original.w);
                }
                changed = true;
            }
            if (!changed) return false;

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = Object.Instantiate(source);
                mesh.name = source.name + " (crown)";
                mesh.normals = normals;
                if (hasTangents) mesh.tangents = tangent;
                AssetDatabase.CreateAsset(mesh, path);
            }
            filter.sharedMesh = mesh;
            return true;
        }
    }
}
