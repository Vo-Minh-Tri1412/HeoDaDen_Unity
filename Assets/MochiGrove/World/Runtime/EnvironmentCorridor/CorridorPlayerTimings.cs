#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEngine;
using UnityEngine.Profiling;

namespace MochiGrove.World.Runtime.EnvironmentCorridor
{
    public sealed class CorridorPlayerTimings : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnableBenchmark()
        {
            if (!System.Environment.GetCommandLineArgs().Contains("-timberlineTimings")) return;
            new GameObject("Timberline frame timings").AddComponent<CorridorPlayerTimings>();
        }

        private IEnumerator Start()
        {
            string dir=System.Environment.GetEnvironmentVariable("TIMBERLINE_EVIDENCE");
            string take=System.Environment.GetEnvironmentVariable("TIMBERLINE_TAKE");
            string poses=System.Environment.GetEnvironmentVariable("TIMBERLINE_VIEWS");
            if(!Path.IsPathRooted(dir) || !File.Exists(poses) || string.IsNullOrEmpty(take))
            {
                Debug.LogError("Benchmark requires an evidence folder, take and view coordinates.");
                Application.Quit(2);yield break;
            }
            var world=FindAnyObjectByType<WorldBootstrap>();
            var art=FindAnyObjectByType<CorridorPresentation>();
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Application.runInBackground=true;
            float deadline=Time.realtimeSinceStartup+120;
            while((!world.Ready || !world.Streamer.IsSettled || art.PendingCellCount>0) && Time.realtimeSinceStartup<deadline)yield return null;
            if(!world.Ready || !world.Streamer.IsSettled || art.LastError!=null){Application.Quit(3);yield break;}
            world.Explorer.ControlsEnabled=false;
            var timing=new FrameTiming[1];
            var cam=Camera.main;cam.fieldOfView=55;
            var report=new List<string>{"pose,device,width,height,frames,wallMedianMs,wallP95Ms,cpuMedianMs,gpuMedianMs,gpuP95Ms,gpuSamples,allocatedMiB"};
            foreach(string line in File.ReadLines(poses))
            {
                var p=line.Split(',');
                if(p[0]!="snow-forward" && p[0]!="grove" && p[0]!="random-2" && p[0]!="high")continue;
                float Val(int i)=>float.Parse(p[i],CultureInfo.InvariantCulture);
                var pos=new Vector3(Val(1),0,Val(2));
                bool ok=false;yield return world.Streamer.Teleport(world.Explorer.transform,pos,value=>ok=value);
                if(!ok){Debug.LogError("Survey camera could not reach "+pos);Application.Quit(4);yield break;}
                while(!world.Streamer.IsSettled || art.PendingCellCount>0)yield return null;
                if(!world.Streamer.TryGetGround(pos,out var ground) ||
                    !world.Streamer.TryGetGround(new Vector3(Val(3),0,Val(4)),out var ahead))
                    {Application.Quit(5);yield break;}
                var eye=ground.point+Vector3.up*Val(5);
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(ahead.point+Vector3.up*2.30f-eye));
                var cpu=new List<double>();var gpu=new List<double>();var wall=new List<double>();
                for(int i=-40;i<110;i++)
                {
                    FrameTimingManager.CaptureFrameTimings();yield return null;
                    if(i<0)continue;
                    wall.Add(Time.unscaledDeltaTime*1000);
                    if(FrameTimingManager.GetLatestTimings(1,timing)==0)continue;
                    if(timing[0].cpuFrameTime>0)cpu.Add(timing[0].cpuFrameTime);
                    if(timing[0].gpuFrameTime>0)gpu.Add(timing[0].gpuFrameTime);
                }
                string Percentile(List<double> values,double fraction)
                {
                    if(values.Count==0)return "n/a";values.Sort();
                    return values[Math.Min(values.Count-1,(int)(values.Count*fraction))].ToString("F2",CultureInfo.InvariantCulture);
                }
                report.Add(string.Join(",",p[0],SystemInfo.graphicsDeviceName,Screen.width,Screen.height,wall.Count,
                    Percentile(wall,.5),Percentile(wall,.95),Percentile(cpu,.5),Percentile(gpu,.5),Percentile(gpu,.95),gpu.Count,
                    (Profiler.GetTotalAllocatedMemoryLong()/1048576.0).ToString("F1",CultureInfo.InvariantCulture)));
            }
            Vector3 original=world.Explorer.transform.position;
            const float seconds=90;
            deadline=Time.realtimeSinceStartup+seconds;
            yield return world.Streamer.Teleport(world.Explorer.transform,new Vector3(-6500,0,-6000));
            while(art.BoundCellCount+art.PendingCellCount>0 && Time.realtimeSinceStartup<deadline)yield return null;
            bool released=art.BoundCellCount+art.PendingCellCount==0;
            yield return world.Streamer.Teleport(world.Explorer.transform,original);
            deadline=Time.realtimeSinceStartup+seconds;
            while(art.BoundCellCount==0 && Time.realtimeSinceStartup<deadline)yield return null;
            bool returned=art.BoundCellCount>0 && art.LastError==null;
            File.WriteAllLines(Path.Combine(dir,take+"-player.csv"),report);
            File.WriteAllText(Path.Combine(dir,take+"-streaming.txt"),$"All corridor content released: {released}; rebound on return: {returned}. Loads {world.Streamer.LoadsStarted}, releases {world.Streamer.LoadsReleased}.");
            Debug.Log("TIMBERLINE PLAYER FINISHED");Application.Quit(released && returned?0:6);
        }
    }
}
#endif