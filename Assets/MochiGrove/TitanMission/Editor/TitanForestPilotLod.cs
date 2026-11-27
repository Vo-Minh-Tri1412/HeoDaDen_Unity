using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static Renderer[] ForestFarCrown(Transform parent, string name, float height, float radius, bool snowy, Vector2 xzOffset)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var texture = new List<Vector2>();
            var faces = new List<int>();
            if (snowy)
            {
                for (int tier = 0; tier < 5; ++tier)
                {
                    float radiusAtTier = radius * (1f-tier*.17f);
                    float y = height * (.38f+tier*.135f);
                    Vector3 center = new Vector3(.01f*radius*tier,y,.08f*radius);
                    for (int turn = 0; turn < 3; ++turn)
                    {
                        Vector3 direct = Quaternion.Euler(0,turn*60,0)*Vector3.right;
                        Card(center,direct*radiusAtTier,Vector3.up*(height*.097f)+
                            Vector3.Cross(direct,Vector3.up)*radiusAtTier*.58f);
                    }
                }
            }
            else
            {
                for (int crown = 0; crown < 6; ++crown)
                {
                    var side = Quaternion.Euler(0,crown*137.508f,0)*Vector3.right;
                    var heightAtCrown = height * (.6f + .075f*crown);
                    var center = Vector3.up * heightAtCrown + side * radius * (crown == 5 ? .09f : .39f)
                        + new Vector3(xzOffset.x,0,xzOffset.y);
                    for (int cross = 0; cross < 3; ++cross)
                    {
                        var axis = Quaternion.Euler(0,(cross*60+crown*40)%360,0)*Vector3.right;
                        var spread = (cross==2
                            ? Vector3.Cross(axis,Vector3.up)*radius*.56f + Vector3.up*height*.063f
                            : Vector3.up*height*.115f);
                        Card(center,axis*radius*.54f,spread);
                    }
                }
            }

            var mesh = new Mesh { name = name + " distant canopy" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,texture);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateBounds();
            string meshPath = $"{ForestArt}/{mesh.name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (asset) { EditorUtility.CopySerialized(mesh,asset); Object.DestroyImmediate(mesh); }
            else { asset = mesh; AssetDatabase.CreateAsset(asset,meshPath); }
            var node = new GameObject("LOD1 Canopy");
            node.transform.SetParent(parent,false);
            node.AddComponent<MeshFilter>().sharedMesh = asset;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = snowy
                ? LitForestMaterial("Snowy needles",MegaKit+"Leaf_Pine_C.png",new Color(.91f,.98f,1),true,true)
                : ForestDeciduousLeaf(name);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return new[] { renderer, BuildFarTrunk(parent,name,height,radius) };

            void Card(Vector3 at, Vector3 horizontal, Vector3 vertical)
            {
                int offset = vertices.Count;
                vertices.Add(at-horizontal-vertical);
                vertices.Add(at+horizontal-vertical);
                vertices.Add(at-horizontal+vertical);
                vertices.Add(at+horizontal+vertical);
                texture.AddRange(new[] { Vector2.zero,Vector2.right,Vector2.up,Vector2.one });
                var localNormal = (Vector3.Cross(horizontal,vertical).normalized * .38f + Vector3.up).normalized;
                for (int index=0; index<4; ++index) normals.Add(localNormal);
                faces.AddRange(new[] {offset,offset+2,offset+1,offset+1,offset+2,offset+3});
            }
        }

        private static Renderer BuildFarTrunk(Transform parent, string name, float height, float crown)
        {
            const int sides = 7;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            for (int i = 0; i <= sides; ++i)
            {
                var outside = Quaternion.Euler(0,360f*i/sides,0) * Vector3.right;
                points.Add(outside * crown * .13f - Vector3.up*.06f);
                points.Add(outside * crown * .035f + Vector3.up*(height*.82f));
                uv.Add(new Vector2((float)i/sides,0));
                uv.Add(new Vector2((float)i/sides,1));
                if (i == 0) continue;
                int a = 2*i-2;
                indices.AddRange(new[] {a,a+2,a+1,a+2,a+3,a+1});
            }
            var expected = new Mesh { name = name + " distant trunk" };
            expected.SetVertices(points);
            expected.SetUVs(0,uv);
            expected.SetTriangles(indices,0);
            expected.RecalculateNormals();
            expected.RecalculateBounds();
            string path = $"{ForestArt}/{expected.name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh) { EditorUtility.CopySerialized(expected,mesh); Object.DestroyImmediate(expected); }
            else { mesh = expected; AssetDatabase.CreateAsset(mesh,path); }
            var branch = new GameObject("LOD1 Trunk");
            branch.transform.SetParent(parent,false);
            branch.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = branch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ForestBark(name);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }
    }
}
