#if UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    public sealed class CorridorValidationProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            if (string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("MOCHI_CORRIDOR_PROOF"))) return;
            new GameObject("Corridor proof").AddComponent<CorridorValidationProbe>();
        }

        private IEnumerator Start()
        {
            var world = FindAnyObjectByType<WorldBootstrap>();
            var art = FindAnyObjectByType<CorridorPresentation>();
            float deadline = Time.realtimeSinceStartup + 110;
            while (world && !world.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            if (!world || !world.Ready || !art) { Debug.LogError("Corridor bootstrap failed."); EditorApplication.Exit(2); yield break; }
            float loadLimit = Time.realtimeSinceStartup + 30;
            while (art.BoundCellCount == 0 && art.LastError == null && Time.realtimeSinceStartup < loadLimit) yield return null;
            if (art.BoundCellCount == 0) { Debug.LogError(art.LastError ?? "Initial corridor content unavailable."); EditorApplication.Exit(5); yield break; }
            var dir = System.Environment.GetEnvironmentVariable("MOCHI_CORRIDOR_PROOF");
            var evidence = @"D:/Starter Game/My project (1)/Docs/Environment/BlueCorridor";
            Directory.CreateDirectory(evidence);
            var coordinates = File.ReadLines(Path.Combine(dir,"checkpoints.csv")).Select(line => {
                var p=line.Split(',');
                return new Vector2(float.Parse(p[0],CultureInfo.InvariantCulture),float.Parse(p[1],CultureInfo.InvariantCulture));
            }).ToArray();
            var controller=world.Explorer.GetComponent<CharacterController>();
            var explorer=world.Explorer;
            explorer.ControlsEnabled=false;
            var camera=Camera.main;
            string take=System.Environment.GetEnvironmentVariable("MOCHI_CORRIDOR_TAKE")??"corridor";
            int[] shots={4,162,368,655,874,1107,1261,1271,1332,1459,1626};
            string[] labels={"01-rime","02-snow","03-snow-edge","04-wood-edge","05-forest","06-plain-edge","07-creek","08-bridge","09-plain","10-fields","11-gate"};
            int badGround=0, movementRejects=0, fallbackTeleports=0, bridgeContacts=0;
            float worstSupportDelta=0;
            var target=RenderTexture.GetTemporary(1400,788,24,RenderTextureFormat.ARGB32);
            var existing=camera.targetTexture; camera.targetTexture=target;
            Vector3 previous=explorer.transform.position;
            bool walking=true;
            int maxCellArt=0;
            for(int i=0;i<coordinates.Length;i++)
            {
                var point=coordinates[i];
                var position=new Vector3(point.x,0,point.y);
                if(!world.Streamer.IsReadyAt(position))
                {
                    fallbackTeleports++;
                    bool arrived=false;
                    yield return world.Streamer.Teleport(explorer.transform,position,ok=>arrived=ok);
                    if(!arrived){Debug.LogError("Stream transition failed at " + i);EditorApplication.Exit(3);yield break;}
                    walking=false;
                }
                if(!TryGround(position,out Vector3 support)){
                    badGround++;
                    continue;
                }

                if(walking && i>0)
                {
                    for(int sub=1;sub<=8;sub++)
                    {
                        var desired=Vector3.Lerp(previous,support,sub/8f);
                        var current=explorer.transform.position;
                        bool hasGround=TryGround(desired,out var below);
                        var targetStep=new Vector3(desired.x,hasGround?below.y+1.04f:current.y,desired.z);
                        var step=targetStep-current;
                        controller.Move(new Vector3(step.x,Mathf.Clamp(step.y,-.45f,.34f),step.z));
                    }
                    var moved=explorer.transform.position;
                    if(Vector2.Distance(new Vector2(moved.x,moved.z),point) > .65f)
                    {
                        if(movementRejects<24) Debug.Log($"CORRIDOR WALK DEVIATION {i} at {point} while moving from {previous}");
                        movementRejects++;
                        walking=false;
                    }
                    worstSupportDelta=Mathf.Max(worstSupportDelta,Mathf.Abs(moved.y-1.0f-support.y));
                }

                if(i==0 || !walking)
                {
                    controller.enabled=false;
                    explorer.transform.position=support+Vector3.up*1.04f;
                    controller.enabled=true;
                    walking=true;
                }
                previous=support;

                if(i>=1264 && i<=1274 && Physics.Raycast(explorer.transform.position,Vector3.down,out var deck,2) && deck.collider.name.EndsWith(" 10")) bridgeContacts++;
                if(i%6==0) yield return null;
                maxCellArt=Math.Max(maxCellArt,art.BoundCellCount);
                int shot=Array.IndexOf(shots,i);
                if(shot<0) continue;
                for(int frame=0;frame<12;frame++)yield return null;
                var glance=coordinates[Math.Min(coordinates.Length-1,i+(shot==labels.Length-1?8:10))];
                var at=support+Vector3.up*1.71f;
                TryGround(new Vector3(glance.x,0,glance.y),out var look);
                look.y+=shot==labels.Length-1?4.8f:2.9f;
                var eyeRotation=Quaternion.LookRotation(look-at);
                explorer.transform.rotation=Quaternion.identity;
                camera.transform.SetPositionAndRotation(at,eyeRotation);
                camera.fieldOfView=58;
                for(int frame=0;frame<4;frame++){camera.Render();yield return null;}
                var active=RenderTexture.active;RenderTexture.active=target;
                var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(evidence,$"{take}-{labels[shot]}.png"),image.EncodeToPNG());
                RenderTexture.active=active;Destroy(image);
                camera.transform.localPosition=Vector3.up*.70f;
                camera.transform.localRotation=Quaternion.identity;
            }
            camera.targetTexture=existing;RenderTexture.ReleaseTemporary(target);
            bool vacated = false, returned = false;
            yield return world.Streamer.Teleport(explorer.transform,new Vector3(-6500,0,-6000));
            float settle=Time.realtimeSinceStartup+35;
            while((art.BoundCellCount!=0 || art.PendingCellCount!=0) && Time.realtimeSinceStartup<settle) yield return null;
            vacated=art.BoundCellCount==0 && art.PendingCellCount==0 && art.LastError==null;
            Vector2 beginning=coordinates[0];
            yield return world.Streamer.Teleport(explorer.transform,new Vector3(beginning.x,0,beginning.y));
            settle=Time.realtimeSinceStartup+35;
            while(art.BoundCellCount==0 && art.LastError==null && Time.realtimeSinceStartup<settle) yield return null;
            returned=art.BoundCellCount>0 && art.LastError==null;
            string report=$"CORRIDOR PROOF {coordinates.Length} stations; {badGround} without support; {movementRejects} walk deviations; max foot height difference {worstSupportDelta:F2} m; {fallbackTeleports} traversal teleports; {bridgeContacts} bridge contacts; max art cells bound {maxCellArt}; {world.Streamer.LoadsStarted} loads; {world.Streamer.LoadsReleased} releases. Left corridor and released all art: {vacated}; returned and rebound: {returned}.";
            Debug.Log(report);
            File.WriteAllText(Path.Combine(evidence,take+"-validation.txt"),report);
            EditorApplication.Exit(badGround==0 && fallbackTeleports==0 && movementRejects==0 && bridgeContacts>0 && vacated && returned?0:4);

            bool TryGround(Vector3 xz,out Vector3 surface)
            {
                surface=default;
                if(!world.Streamer.TryGetGround(xz,out var terrainHit)) return false;
                surface=terrainHit.point;
                Vector3 above=new Vector3(xz.x,surface.y+6,xz.z);
                if(Physics.Raycast(above,Vector3.down,out var physical,10,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && physical.collider!=controller && physical.point.y>surface.y && physical.point.y<surface.y+3)
                    surface=physical.point;
                return true;
            }
        }
    }
}
#endif