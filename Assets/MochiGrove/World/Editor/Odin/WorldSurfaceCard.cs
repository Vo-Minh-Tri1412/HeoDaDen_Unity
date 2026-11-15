using MochiGrove.World.Runtime;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Odin
{
    public sealed class WorldSurfaceCard
    {
        private readonly TerrainSurfaceDefinition surface;

        public WorldSurfaceCard(TerrainSurfaceDefinition definition) => surface = definition;

        [ShowInInspector, ReadOnly, LabelText("ID bề mặt"), PropertyOrder(-10)]
        public string Id => surface.Id;

        [ShowInInspector, ReadOnly, LabelText("TerrainLayer mẫu"), PropertyOrder(-9)]
        public TerrainLayer Template => surface.Template;

        [ShowInInspector, PreviewField(60), AssetsOnly, LabelText("Màu / Albedo"), HorizontalGroup("Textures")]
        public Texture2D Diffuse
        {
            get => Template == null ? null : Template.diffuseTexture;
            set { if (Template == null) return; Record(); Template.diffuseTexture = value; Dirty(); }
        }

        [ShowInInspector, PreviewField(60), AssetsOnly, LabelText("Normal"), HorizontalGroup("Textures")]
        public Texture2D Normal
        {
            get => Template == null ? null : Template.normalMapTexture;
            set { if (Template == null) return; Record(); Template.normalMapTexture = value; Dirty(); }
        }

        [ShowInInspector, PreviewField(60), AssetsOnly, LabelText("Mask"), HorizontalGroup("Textures")]
        public Texture2D Mask
        {
            get => Template == null ? null : Template.maskMapTexture;
            set { if (Template == null) return; Record(); Template.maskMapTexture = value; Dirty(); }
        }

        [ShowInInspector, LabelText("Kích thước lát (m)")]
        public Vector2 Tiling
        {
            get => Template == null ? Vector2.zero : Template.tileSize;
            set { if (Template == null) return; Record(); Template.tileSize = value; Dirty(); }
        }

        [ShowInInspector, Range(0, 1), LabelText("Độ bóng")]
        public float Smoothness
        {
            get => Template == null ? 0 : Template.smoothness;
            set { if (Template == null) return; Record(); Template.smoothness = value; Dirty(); }
        }

        [ShowInInspector, LabelText("Nguồn độ bóng")]
        public TerrainLayerSmoothnessSource SmoothnessSource
        {
            get => Template == null ? TerrainLayerSmoothnessSource.ConstantOnly : Template.smoothnessSource;
            set { if (Template == null) return; Record(); Template.smoothnessSource = value; Dirty(); }
        }

        private void Record() => Undo.RecordObject(Template, "Edit world surface " + Id);
        private void Dirty() => EditorUtility.SetDirty(Template);
    }
}
