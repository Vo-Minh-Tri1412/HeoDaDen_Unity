using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        private static void AddRidgelines(TimberlinePlant[] plants,IslandDefinition island,Func<Vector2Int,GameObject> root)
        {
            string[] types={"Alder canopy 1","Alder canopy 2","Rime spruce 1","Rime spruce 2","Rime spruce 3"};
            var materials=new Material[types.Length];
            for(int i=0;i<types.Length;i++)
            {
                var material=WorldAssetFiles.CreateOnce(Trial+"/Palette/"+types[i]+".mat",
                    ()=>new Material(AssetDatabase.LoadAssetAtPath<Shader>(Folder+"/Authoring/Ridgeline.shader")));
                material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Trial+"/Palette/"+types[i]+".png");
                if(!material.mainTexture)throw new InvalidOperationException("Missing distant foliage texture "+types[i]);
                EditorUtility.SetDirty(material);materials[i]=material;
            }
            foreach(var cluster in plants.GroupBy(p=>(p.id, x:Mathf.FloorToInt(p.x/110), z:Mathf.FloorToInt(p.z/110),
                cell:island.TryGetCell(new Vector3(p.x,p.y,p.z),out var cell)?cell:throw new InvalidOperationException("Outside island"))))
            {
                var vertex=new List<Vector3>();var uv=new List<Vector2>();var tint=new List<Color32>();var indices=new List<int>();
                var key=cluster.Key;
                var origin=new Vector3(key.x*110,0,key.z*110);
                foreach(var plant in cluster)
                {
                    for(int face=0;face<2;face++)
                    {
                        float angle=plant.yaw+face*Mathf.PI*.5f;
                        var at=new Vector3(plant.x,plant.y,plant.z)-origin;
                        var right=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*plant.height*plant.breadth*(plant.id<2?.48f:.30f);
                        var top=Vector3.up*plant.height;
                        int k=vertex.Count;
                        vertex.Add(at-right);vertex.Add(at+right);vertex.Add(at+right+top);vertex.Add(at-right+top);
                        uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
                        byte v=(byte)(190+Mathf.RoundToInt(40*Mathf.PerlinNoise(plant.x*.11f,plant.z*.11f)));
                        for(int n=0;n<4;n++)tint.Add(new Color32(v,v,v,255));
                        indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
                    }
                }
                string folder=$"{Trial}/Ridge meshes/{key.cell.x}_{key.cell.y}";
                WorldAssetFiles.EnsureFolder(folder);
                string name=$"Crown {key.id} {key.x}_{key.z}";
                var mesh=WorldAssetFiles.CreateOnce($"{folder}/{name}.asset",()=>new Mesh());
                mesh.Clear();mesh.SetVertices(vertex);mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(indices,0);
                mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var group=new GameObject(name);group.transform.SetParent(root(key.cell).transform,false);group.transform.position=origin;
                group.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=group.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[key.id];renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
}