using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    [InitializeOnLoad]
    internal static class TimberlineProof
    {
        private const string Root = "Assets/MochiGrove/World/BlueCorridor/";
        private static WorldBootstrap world;
        private static CorridorPresentation presentation;
        private static string output, take;
        private static string[] samples, walk;
        private static int index, countdown;
        private static Camera cam;
        private static RenderTexture target;
        private static readonly List<double> cpu = new(), gpu = new(), sync = new();
        private static readonly FrameTiming[] timing = new FrameTiming[1];
        private static int frame;
        private static bool moving;
        private static double timeout;
        private static Vector3 lastGround;
        private static int blocked;
        private static long peakMemory;

        static TimberlineProof()
        {
            if (string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("TIMBERLINE_TAKE"))) return;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    timeout=EditorApplication.timeSinceStartup+140;
                    EditorApplication.update+=Tick;
                }
            };
        }

        public static void Run()
        {
            string name=System.Environment.GetEnvironmentVariable("TIMBERLINE_TAKE");
            EditorSceneManager.OpenScene(Root+(name=="before"?"BlueCorridor.unity":"Timberline/Timberline.unity"));
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            try { Step(); }
            catch (Exception error) { Debug.LogException(error); Finish(2); }
        }

        private static void Step()
        {
            if (!world) world=Object.FindAnyObjectByType<WorldBootstrap>();
            if (!presentation) presentation=Object.FindAnyObjectByType<CorridorPresentation>();
            if (!world || !world.Ready || !world.Streamer.IsSettled || !presentation || presentation.PendingCellCount>0)
            {
                if (EditorApplication.timeSinceStartup>timeout) throw new TimeoutException("World or corridor art did not settle.");
                return;
            }
            timeout=EditorApplication.timeSinceStartup+100;
            if (!cam)
            {
                cam=Camera.main; take=System.Environment.GetEnvironmentVariable("TIMBERLINE_TAKE");
                output=System.Environment.GetEnvironmentVariable("TIMBERLINE_EVIDENCE");
                Directory.CreateDirectory(output);
                samples=File.ReadAllLines(Root+"Authoring/Timberline views.csv");
                walk=File.ReadAllLines(Root+"Authoring/Timberline walk.csv");
                world.Explorer.ControlsEnabled=false;
                var row=samples[0].Split(',');
                var controller=world.Explorer.GetComponent<CharacterController>();controller.enabled=false;
                world.Explorer.transform.position=new Vector3(Number(row[1]), Ground(Number(row[1]),Number(row[2])).y+1.05f, Number(row[2]));
                controller.enabled=true;
                target=new RenderTexture(1360,768,24);
                target.Create();cam.targetTexture=target;cam.fieldOfView=55;countdown=20;
                return;
            }
            if(countdown-->0) return;
            if(!moving && index==samples.Length)
            {
                moving=true;index=0;
                Directory.CreateDirectory(Path.Combine(output,take+"-frames"));
                cam.targetTexture=null; target.Release();Object.DestroyImmediate(target);
                target=new RenderTexture(1024,576,24);target.Create();cam.targetTexture=target;
            }
            if(moving && index==walk.Length)
            {
                cpu.Sort();gpu.Sort();sync.Sort();
                string Metric(List<double> list) => list.Count>0 ? $"median={list[list.Count/2]:F2} ms, p95={list[(int)(list.Count*.95)]:F2} ms, n={list.Count}" : "unavailable";
                string report=$"{SystemInfo.graphicsDeviceName}; {SystemInfo.graphicsDeviceType}; Editor Play Mode.\n"+
                    $"Walk {walk.Length} frames, {blocked} controller deviations over 0.75 m.\n"+
                    $"Game CPU frame timings: {Metric(cpu)}\nGPU frame timings: {Metric(gpu)}\n"+
                    $"Synchronized camera render and one-pixel readback: {Metric(sync)}\n"+
                    $"Peak Unity allocated memory sampled: {peakMemory/1048576.0:F1} MiB.\n"+
                    $"Streamed loads {world.Streamer.LoadsStarted}, releases {world.Streamer.LoadsReleased}, bound art cells {presentation.BoundCellCount}, pending {presentation.PendingCellCount}, error {presentation.LastError}.";
                File.WriteAllText(Path.Combine(output,take+"-measurement.txt"),report);
                Debug.Log("TIMBERLINE VALIDATED "+report);Finish(0);return;
            }
            var data=(moving?walk[index]:samples[index]).Split(',');
            float x=Number(data[1]),z=Number(data[2]);
            Vector3 surface=Ground(x,z);
            var actor=world.Explorer.transform;
            var cc=world.Explorer.GetComponent<CharacterController>();
            if (!moving || index==0)
            {
                cc.enabled=false; actor.position=surface+Vector3.up*1.04f;cc.enabled=true;
            }
            else
            {
                for (int j=1;j<=3;j++)
                {
                    var step=Vector3.Lerp(lastGround,surface,j/3f)+Vector3.up*1.02f-actor.position;
                    cc.Move(new Vector3(step.x,Mathf.Clamp(step.y,-.45f,.34f),step.z));
                }
                if(Vector2.Distance(new Vector2(actor.position.x,actor.position.z),new Vector2(x,z))>.75f)blocked++;
            }
            lastGround=surface;
            var at=(moving?actor.position-Vector3.up*1.02f:surface)+Vector3.up*Number(data[5]);
            var look=Ground(Number(data[3]),Number(data[4]))+Vector3.up*(data.Length>6?Number(data[6]):moving?2.1f:2.30f);
            cam.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look-at));
            if(!moving) {for(int k=0;k<2;k++) cam.Render();}
            var timer=System.Diagnostics.Stopwatch.StartNew();
            cam.Render();
            if(moving && index%5==0)
            {
                AsyncGPUReadback.Request(target,0,target.width/2,1,target.height/2,1,0,1).WaitForCompletion();
                sync.Add(timer.Elapsed.TotalMilliseconds);
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,timing)>0)
                {
                    if(timing[0].cpuFrameTime>0)cpu.Add(timing[0].cpuFrameTime);
                    if(timing[0].gpuFrameTime>0)gpu.Add(timing[0].gpuFrameTime);
                }
                peakMemory=Math.Max(peakMemory,Profiler.GetTotalAllocatedMemoryLong());
            }
            RenderTexture previous=RenderTexture.active;
            RenderTexture.active=target;
            var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();
            string file=moving?Path.Combine(output,take+"-frames",data[0]+".jpg"):Path.Combine(output,take+"-"+data[0]+".jpg");
            File.WriteAllBytes(file,texture.EncodeToJPG(moving?81:94));
            RenderTexture.active=previous;Object.DestroyImmediate(texture);
            index++;frame++;
        }

        private static Vector3 Ground(float x,float z)
        {
            if(!world.Streamer.TryGetGround(new Vector3(x,0,z),out var hit))
                throw new InvalidOperationException($"No streamed terrain at {x}, {z}.");
            var contact=hit.point;
            if (take!="before" && Physics.Raycast(contact+Vector3.up*6,Vector3.down,out var local,7,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                local.collider is MeshCollider && local.collider.name.EndsWith(" 0") && local.point.y>contact.y)
                contact=local.point;
            return contact;
        }

        private static float Number(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
        private static void Finish(int result)
        {
            EditorApplication.update-=Tick;
            if(cam) cam.targetTexture=null;
            if(target){target.Release();Object.DestroyImmediate(target);}
            EditorApplication.Exit(result);
        }
    }
}