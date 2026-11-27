using UnityEditor;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static Material ChannelMaterial()
        {
            string path = $"{ForestArt}/Pilot channel.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Required<Shader>(ForestRoot + "/Channel.shader")) { name = "Pilot channel" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildChannelVisual(ForestPilotTerrain field, Transform owner, Material material)
        {
            const float spacing = .45f;
            const int resolution = 76;
            var sampled = new ForestPilotVertex[resolution, resolution];
            var mesh = new ForestPilotMesh();
            var center = field.ChannelCenter;
            for (int z = 0; z < resolution; ++z)
                for (int x = 0; x < resolution; ++x)
                {
                    Vector2 at = center + new Vector2(x - resolution*.5f, z - resolution*.5f) * spacing;
                    Vector3 ground = field.Ground(at);
                    float shore = -field.ShoreDistance(at);
                    float depth = field.WaterHeight - ground.y;
                    float coverage = Smooth(shore,0,.93f) * Smooth(depth,-.03f,.36f);
                    sampled[x,z] = new ForestPilotVertex(new Vector3(at.x,field.WaterHeight+.012f,at.y),
                        Vector3.up,coverage);
                    if (x == 0 || z == 0) continue;
                    var a = sampled[x-1,z-1];
                    var b = sampled[x-1,z];
                    var c = sampled[x,z-1];
                    var d = sampled[x,z];
                    if (a.Alpha+b.Alpha+c.Alpha+d.Alpha <= .0001f) continue;
                    mesh.AddClipped(a,b,c,field.Seam,false);
                    mesh.AddClipped(c,b,d,field.Seam,false);
                }
            SurfaceNode(owner,"Meandering channel",mesh,material,1);
        }
    }
}
