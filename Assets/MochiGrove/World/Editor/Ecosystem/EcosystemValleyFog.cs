using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.Ecosystem
{
    internal static class EcosystemValleyFog
    {
        public static void Create(string folder, Terrain backdrop, SourceField source)
        {
            const int resolution = 128;
            var origin = backdrop.transform.position;
            var size = backdrop.terrainData.size;
            float step = size.x / resolution;
            var samples = new Color[resolution * resolution];
            for (int j = 0; j < resolution; j++)
            for (int i = 0; i < resolution; i++)
            {
                float x = origin.x + (i + 0.5f) * step, z = origin.z + (j + 0.5f) * step;
                float h = source.Elevation(x, z);
                const float radius = 65f;
                float ring = (source.Elevation(x + radius, z) + source.Elevation(x - radius, z)
                    + source.Elevation(x, z + radius) + source.Elevation(x, z - radius)) * 0.25f;
                float pocket = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.25f, 8f, ring - h));
                samples[j * resolution + i] = new Color(Mathf.Clamp01((h - origin.y) / size.y), pocket, 0, 1);
            }

            string fieldPath = folder + "/ReviewFogField.asset";
            var field = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true)
            {
                name = "Valley height and enclosure", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            field.SetPixels(samples);
            field.Apply();
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(fieldPath);
            if (existing)
            {
                EditorUtility.CopySerialized(field, existing);
                Object.DestroyImmediate(field);
                field = existing;
            }
            else AssetDatabase.CreateAsset(field, fieldPath);

            string materialPath = folder + "/ReviewFog.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                var shader = Shader.Find("MochiGrove/Review Valley Fog");
                if (!shader) throw new System.InvalidOperationException("Review Valley Fog shader is missing.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_ValleyField", field);
            material.SetVector("_FieldRect", new Vector4(origin.x, origin.z, 1f / size.x, 1f / size.z));
            material.SetVector("_HeightRange", new Vector4(origin.y, size.y, 0, 0));
            EditorUtility.SetDirty(material);

            // The shader draws in clip space. The wide bounds keep the mesh in the camera's culling volume.
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Valley fog";
            screen.transform.SetPositionAndRotation(origin + size * 0.5f, Quaternion.Euler(90f, 0, 0));
            screen.transform.localScale = new Vector3(size.x, size.z, 1);
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            var renderer = screen.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
