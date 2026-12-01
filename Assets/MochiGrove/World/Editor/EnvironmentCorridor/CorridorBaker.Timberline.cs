using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        private const string Trial = Folder + "/Timberline";
        private const string TrialScene = Trial + "/Timberline.unity";

        [MenuItem("MochiGrove/World Island/Open Timberline composition trial")]
        public static void OpenTimberline()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(TrialScene);
        }

        [MenuItem("MochiGrove/World Island/Bake Timberline composition folder")]
        public static void SelectTimberline()
        {
            var path=EditorUtility.OpenFolderPanel("Select authored interval mesh and layout", "", "");
            if (!string.IsNullOrEmpty(path) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                BakeTimberline(Path.Combine(path,"land.bin"),Path.Combine(path,"layout.json"));
        }

        public static void BakeTimberlineFromEnvironment()
        {
            BakeTimberline(System.Environment.GetEnvironmentVariable("TIMBERLINE_MESH"),
                System.Environment.GetEnvironmentVariable("TIMBERLINE_LAYOUT"));
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }

        private static void BakeTimberline(string geometry, string layout)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(geometry) || !File.Exists(layout))
                throw new InvalidOperationException("Select the bake output from ComposeCorridor.py while stopped.");
            WorldAssetFiles.EnsureFolder(Trial);
            var scene=EditorSceneManager.OpenScene(Preview);
            var world=scene.GetRootGameObjects().Select(x=>x.GetComponent<WorldStreamer>()).Single(x=>x);
            var art=world.GetComponent<CorridorPresentation>();
            var roots=new Dictionary<Vector2Int,GameObject>();
            GameObject Root(Vector2Int cell)
            {
                if(roots.TryGetValue(cell,out var root))return root;
                root=new GameObject($"Timberline {cell.x}_{cell.y}");
                roots.Add(cell,root);return root;
            }
            var config=JsonUtility.FromJson<TimberlinePalette>(File.ReadAllText(Folder+"/Authoring/Timberline composition.json"));
            var materials=new[]{TrialFloor(config,false),LoadMaterial("Rock"),LoadMaterial("Canopy"),LoadMaterial("Wood"),LoadMaterial("Ground cover"),TrialFloor(config,true),TurfMaterial(config)};
            var meshPacks = new Dictionary<Vector2Int, TimberlineMeshPack>();
            var storedMeshes = new Dictionary<Vector2Int, Dictionary<string, Mesh>>();
            using(var reader=new BinaryReader(File.OpenRead(geometry)))
            {
                int count=reader.ReadInt32();
                for(int i=0;i<count;i++)
                {
                    var cell=new Vector2Int(reader.ReadInt32(),reader.ReadInt32());
                    int surface=reader.ReadInt32();
                    string label=Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
                    int nv=reader.ReadInt32(), nt=reader.ReadInt32();
                    var xyz=new Vector3[nv];var colors=new Color32[nv];var faces=new int[nt];
                    for(int k=0;k<nv;k++)
                    {
                        xyz[k]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        colors[k]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                    }
                    for(int k=0;k<nt;k++)faces[k]=reader.ReadInt32();
                    var pivot=xyz[0];for(int k=0;k<nv;k++)xyz[k]-=pivot;
                    if (!meshPacks.TryGetValue(cell, out var pack))
                    {
                        string path = $"{Trial}/Mesh packs/Land {cell.x}_{cell.y}.asset";
                        pack = WorldAssetFiles.CreateOnce(path, ScriptableObject.CreateInstance<TimberlineMeshPack>);
                        meshPacks.Add(cell, pack);
                        storedMeshes.Add(cell, AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name));
                    }
                    var cellMeshes = storedMeshes[cell];
                    if (!cellMeshes.TryGetValue(label, out var mesh))
                    {
                        mesh = new Mesh { name = label };
                        AssetDatabase.AddObjectToAsset(mesh, pack);
                        cellMeshes.Add(label, mesh);
                    }
                    mesh.Clear();mesh.indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16;
                    mesh.vertices=xyz;mesh.colors32=colors;
                    if(surface==6)
                    {
                        var uv=new Vector2[nv];
                        for(int v=0;v<nv;v+=4)
                        {
                            float atlas=(v/4%4)*.25f;
                            uv[v]=new Vector2(atlas+.001f,.002f);uv[v+1]=new Vector2(atlas+.249f,.002f);
                            uv[v+2]=new Vector2(atlas+.249f,.998f);uv[v+3]=new Vector2(atlas+.001f,.998f);
                        }
                        mesh.uv=uv;
                    }
                    mesh.triangles=faces;mesh.RecalculateNormals();mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var piece=new GameObject(label);
                    piece.transform.SetParent(Root(cell).transform,false);piece.transform.position=pivot;
                    piece.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var mr=piece.AddComponent<MeshRenderer>();mr.sharedMaterial=materials[surface];
                    if(surface==0 || surface==4 || surface==5 || surface==6)mr.shadowCastingMode=ShadowCastingMode.Off;
                    if(surface==0)piece.AddComponent<MeshCollider>().sharedMesh=mesh;
                    if(surface==6) mr.enabled = false;
                }
            }

            var instances=JsonUtility.FromJson<TimberlineLayout>(File.ReadAllText(layout));
            AddRidgelines(instances.cards,world.Definition,Root);
            var prefabs=config.assets.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            var sizes=new float[prefabs.Length];
            for(int i=0;i<prefabs.Length;i++)
            {
                if(!prefabs[i])throw new InvalidDataException("Missing palette entry "+config.assets[i]);
                var lod=prefabs[i].GetComponent<LODGroup>();
                var pieces=lod ? lod.GetLODs()[0].renderers : prefabs[i].GetComponentsInChildren<Renderer>();
                var bounds=pieces[0].bounds;
                foreach(var r in pieces)bounds.Encapsulate(r.bounds);
                sizes[i]=bounds.size.y;
                if(sizes[i]<.01f)throw new InvalidDataException("No height for "+config.assets[i]);
            }
            foreach(var item in instances.items)
            {
                var pos=new Vector3(item.x,item.y,item.z);
                if(!world.Definition.TryGetCell(pos,out var cell))throw new InvalidDataException("Outside world: "+pos);
                var o=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[item.id],Root(cell).transform);
                float scale=item.height/sizes[item.id];
                o.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,item.yaw,0));
                o.transform.localScale=new Vector3(scale*item.breadth,scale,scale*item.breadth);
            }
            var refs=new List<CorridorCellArt>();
            var bundle=ContentGroup();
            foreach(var entry in roots)
            {
                var cell=entry.Key;
                var hand=AssetDatabase.LoadAssetAtPath<GameObject>($"{Trial}/Overrides/{cell.x}_{cell.y}.prefab");
                if(hand)PrefabUtility.InstantiatePrefab(hand,entry.Value.transform);
                string path=Trial+"/"+entry.Value.name+".prefab";
                if(!PrefabUtility.SaveAsPrefabAsset(entry.Value,path))throw new IOException("Cannot save "+path);
                string guid=AssetDatabase.AssetPathToGUID(path);
                var address=bundle.Settings.CreateOrMoveEntry(guid,bundle);
                address.address=$"timberline/{cell.x}_{cell.y}";
                refs.Add(new CorridorCellArt(cell,guid));
                Object.DestroyImmediate(entry.Value);
            }
            WorldAssetFiles.Save(bundle);WorldAssetFiles.Save(bundle.Settings);
            art.Configure(world,refs.ToArray());
            var props=new SerializedObject(world);
            var old=(WorldCellCatalog)props.FindProperty("catalog").objectReferenceValue;
            var definition=WorldAssetFiles.CreateOnce(Trial+"/Trial definition.asset",()=>Object.Instantiate(old.Definition));
            var settings=new SerializedObject(definition);
            string[] first=File.ReadLines(Folder+"/Authoring/Timberline views.csv").First().Split(',');
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            settings.FindProperty("spawnXZ").vector2Value=new Vector2(float.Parse(first[1],culture),float.Parse(first[2],culture));
            settings.ApplyModifiedPropertiesWithoutUndo();
            var catalog=WorldAssetFiles.CreateOnce(Trial+"/Trial catalog.asset", ScriptableObject.CreateInstance<WorldCellCatalog>);
            catalog.Configure(definition,old.Cells.ToList());EditorUtility.SetDirty(catalog);
            world.Configure(catalog,world.Focus,(WorldDistantView)props.FindProperty("distantView").objectReferenceValue);
            world.Focus.rotation=Quaternion.Euler(0,222,0);
            if(!EditorSceneManager.SaveScene(scene,TrialScene,true))throw new IOException("Cannot save Timberline.");
            AssetDatabase.SaveAssets();
            Debug.Log($"TIMBERLINE BAKE {instances.items.Length} instances / {roots.Count} cell leases");
        }

        private static Material LoadMaterial(string label)=>AssetDatabase.LoadAssetAtPath<Material>(Output+"/"+label+".mat");
        private static Material TurfMaterial(TimberlinePalette config)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"/Authoring/ShortTurf.shader");
            var mat=WorldAssetFiles.CreateOnce(Trial+"/Short grass.mat",()=>new Material(shader));
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(config.grassLayers.shortBladeAtlas);
            if(!texture)throw new InvalidDataException("Missing short grass atlas.");
            mat.mainTexture=texture;EditorUtility.SetDirty(mat);return mat;
        }

        private static Material TrialFloor(TimberlinePalette config,bool horizon)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"/Authoring/TimberlineGround.shader");
            var floor=WorldAssetFiles.CreateOnce(Trial+(horizon?"/Ridge ground.mat":"/Forest to snow.mat"),()=>new Material(shader));
            const string soil="Assets/MochiGrove/PlayerEnvironment/Authoring/Textures/";
            const string snow="Assets/MochiGrove/EnvironmentLookPreview/Textures/PowderSnow_";
            void Set(string property,string path)
            {
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(!tex)throw new InvalidDataException("Missing floor texture: "+path);
                floor.SetTexture(property,tex);
            }
            floor.SetFloat("_Horizon", horizon?1:0);
            Set("_Turf",config.grassLayers.surfaceTexture);Set("_TurfNormal",config.grassLayers.surfaceNormal);
            Set("_Loam",soil+"MeadowSoil_Albedo.png");Set("_Moss","Assets/ThirdParty/Patch/TheBlueLandscape/forest_ground_06_baseColor.jpg");
            Set("_MossNormal","Assets/ThirdParty/Patch/TheBlueLandscape/forest_ground_06_normal.jpg");
            Set("_Rock","Assets/ThirdParty/Patch/TheBlueLandscape/mossy_rock_baseColor.jpg");
            Set("_Snow",snow+"Albedo.png");Set("_LoamNormal",soil+"MeadowSoil_Normal.png");Set("_SnowNormal",snow+"Normal.png");
            EditorUtility.SetDirty(floor);return floor;
        }
    }
}
