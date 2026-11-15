using System;
using System.Collections.Generic;
using System.Reflection;
using MochiGrove.World.Runtime;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace MochiGrove.World.Editor.Odin
{
    public sealed class WorldPaletteAttributeProcessor : OdinAttributeProcessor<TerrainSurfacePalette>
    {
        public override void ProcessChildMemberAttributes(InspectorProperty parentProperty, MemberInfo member, List<Attribute> attributes)
        {
            if (member.Name == "terrainMaterial")
            {
                attributes.Add(new LabelTextAttribute("Material địa hình"));
                attributes.Add(new RequiredAttribute());
                attributes.Add(new AssetsOnlyAttribute());
            }
            if (member.Name == "surfaces")
            {
                attributes.Add(new LabelTextAttribute("Các lớp bề mặt"));
                attributes.Add(new TableListAttribute { AlwaysExpanded = true, ShowIndexLabels = true });
            }
        }
    }
}
