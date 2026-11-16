using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.World.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/World/Terrain Surface Palette")]
    public sealed class TerrainSurfacePalette : ScriptableObject
    {
        [SerializeField] private Material terrainMaterial;
        [SerializeField] private List<TerrainSurfaceDefinition> surfaces = new List<TerrainSurfaceDefinition>();

        public Material TerrainMaterial => terrainMaterial;
        public IReadOnlyList<TerrainSurfaceDefinition> Surfaces => surfaces;

        public void Configure(Material material, List<TerrainSurfaceDefinition> definitions)
        {
            terrainMaterial = material;
            surfaces = new List<TerrainSurfaceDefinition>(definitions);
            Validate();
        }

        public void Validate()
        {
            if (terrainMaterial == null || terrainMaterial.shader == null || !terrainMaterial.shader.isSupported ||
                !DeclaresTerrainContract(terrainMaterial.shader))
                throw new InvalidOperationException("A Terrain-compatible material is required.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var surface in surfaces)
            {
                if (surface == null || string.IsNullOrWhiteSpace(surface.Id) || !ids.Add(surface.Id) ||
                    surface.Template == null || surface.Template.diffuseTexture == null ||
                    surface.Template.tileSize.x <= 0 || surface.Template.tileSize.y <= 0)
                    throw new InvalidOperationException("Every surface needs a unique ID, texture and positive tiling.");
                foreach (char character in surface.Id)
                    if (!char.IsLetterOrDigit(character) && character != '_' && character != '-')
                        throw new InvalidOperationException("Surface IDs use letters, digits, underscores or hyphens.");
            }
            if (surfaces.Count == 0)
                throw new InvalidOperationException("Surface palette is empty.");
        }

        private static bool DeclaresTerrainContract(Shader shader)
        {
            // Material.GetTag selects an active SubShader and can return the fallback before
            // an Editor render loop initializes Shader.globalRenderPipeline. Read authored metadata.
            var tag = new ShaderTagId("TerrainCompatible");
            for (int index = 0; index < shader.subshaderCount; ++index)
                if (string.Equals(shader.FindSubshaderTagValue(index, tag).name, "True", StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        public TerrainSurfaceDefinition GetSurface(string id)
        {
            foreach (var surface in surfaces)
                if (surface.Id == id)
                    return surface;
            throw new InvalidOperationException("Missing terrain surface: " + id);
        }
    }
}
