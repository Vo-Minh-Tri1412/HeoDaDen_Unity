using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Environment.Integration
{
    internal sealed class LocalIllumination : IDisposable
    {
        private const int MaximumPatches = 72;
        private readonly Transform root;
        private readonly List<(Vector3 position, float radius, float strength, long expires, Light light, GameObject visual)> patches = new();
        private Material lightOrbMaterial;
        private Material shadowShroudMaterial;

        internal LocalIllumination(Transform root) => this.root = root;

        internal void Stamp(Vector3 position, float radius, float strength, long expires)
        {
            if (patches.Count == MaximumPatches) RemoveAt(0);
            Light light = null;
            GameObject visual = null;
            if (strength > 0)
            {
                var node = new GameObject("Elemental light");
                node.layer = 2;
                node.transform.SetParent(root, false);
                node.transform.position = position;
                light = node.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1, .91f, .68f);
                light.range = radius;
                light.intensity = 3 * strength;
                visual = CreateMarker(node.transform, .26f, EnsureLightMaterial());
            }
            else if (strength < 0)
            {
                var node = new GameObject("Elemental darkness");
                node.layer = 2;
                node.transform.SetParent(root, false);
                node.transform.position = position;
                visual = CreateMarker(node.transform, Mathf.Max(1.2f, radius * .65f), EnsureShadowMaterial());
                if (!visual) UnityEngine.Object.Destroy(node);
                else visual = node;
            }
            patches.Add((position, radius, strength, expires, light, visual));
        }

        private static GameObject CreateMarker(Transform parent, float diameter, Material material)
        {
            if (!material) return null;
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Illumination visual";
            orb.layer = 2;
            UnityEngine.Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.SetParent(parent, false);
            orb.transform.localPosition = Vector3.zero;
            orb.transform.localScale = Vector3.one * diameter;
            var renderer = orb.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return orb;
        }

        private Material EnsureLightMaterial()
        {
            if (lightOrbMaterial) return lightOrbMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (!shader) return null;
            lightOrbMaterial = new Material(shader) { name = "ElementalLightOrb" };
            lightOrbMaterial.SetColor("_BaseColor", new Color(2.2f, 1.85f, .95f, .88f));
            return lightOrbMaterial;
        }

        private Material EnsureShadowMaterial()
        {
            if (shadowShroudMaterial) return shadowShroudMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return null;
            shadowShroudMaterial = new Material(shader) { name = "ElementalShadowShroud" };
            shadowShroudMaterial.SetFloat("_Surface", 1);
            shadowShroudMaterial.SetFloat("_ZWrite", 0);
            shadowShroudMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            shadowShroudMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            shadowShroudMaterial.SetOverrideTag("RenderType", "Transparent");
            shadowShroudMaterial.renderQueue = 3000;
            shadowShroudMaterial.SetColor("_BaseColor", new Color(.06f, .04f, .14f, .38f));
            return shadowShroudMaterial;
        }

        internal float Read(Vector3 point, LayerMask occluders)
        {
            float value = 1;
            foreach (var patch in patches)
            {
                float distance = Vector3.Distance(point, patch.position);
                if (distance >= patch.radius ||
                    Physics.Linecast(patch.position, point, occluders, QueryTriggerInteraction.Ignore)) continue;
                value += patch.strength * (1 - distance / patch.radius);
            }
            return Mathf.Clamp(value, .18f, 1.7f);
        }

        internal void Expire(long tick)
        {
            for (int i = patches.Count - 1; i >= 0; --i)
                if (patches[i].expires <= tick) RemoveAt(i);
        }

        private void RemoveAt(int index)
        {
            var entry = patches[index];
            if (entry.light)
            {
                entry.light.enabled = false;
                UnityEngine.Object.Destroy(entry.light.gameObject);
            }
            else if (entry.visual)
            {
                UnityEngine.Object.Destroy(entry.visual);
            }
            patches.RemoveAt(index);
        }

        public void Dispose()
        {
            while (patches.Count > 0) RemoveAt(patches.Count - 1);
            if (lightOrbMaterial) UnityEngine.Object.Destroy(lightOrbMaterial);
            if (shadowShroudMaterial) UnityEngine.Object.Destroy(shadowShroudMaterial);
            lightOrbMaterial = null;
            shadowShroudMaterial = null;
        }
    }
}
