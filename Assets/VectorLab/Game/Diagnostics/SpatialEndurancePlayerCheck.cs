using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug = UnityEngine.Debug;

namespace VectorLab.Game.Diagnostics
{
    // Five minutes (36,000 ticks) of one session in the built player:
    // -batchmode -nographics -vector-spatial-endurance [-vector-spatial-advanced]
    // The harness check spatial-endurance-drive measures shape in more detail;
    // this confirms the same condition with the player's compiler and kernels.
    public static class SpatialEndurancePlayerCheck
    {
        private const string Flag="-vector-spatial-endurance";
        private const int TotalTicks=36000,MinuteTicks=7200;
        private const float MaxSpeed=20;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RunFromCommandLine()
        {
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,Flag)<0)return;
            bool advanced=Array.IndexOf(args,"-vector-spatial-advanced")>=0;
            try
            {
                Run(advanced);
                Application.Quit(0);
            }
            catch(Exception e)
            {
                Debug.LogError("VECTOR LAB SPATIAL ENDURANCE FAIL | "+(advanced?"advanced":"default")+" | "+e);
                Application.Quit(1);
            }
        }
        private static void Require(bool ok,string what,int tick)
        {if(!ok)throw new InvalidOperationException(what+" at tick "+tick);}

        private static void Run(bool advanced)
        {
            var s=advanced?SpatialBenchmarkPlan.CreateAdvancedSession():
                new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,experimentalAbs:true,experimentalTcs:true);
            string preset=advanced?"advanced":"default";
            double maxResidual=0,distance=0;float maxSpeed=0,stoppedHeight=0;var last=s.Center;
            var times=new List<double>(MinuteTicks);
            for(int t=0;t<TotalTicks;t++)
            {
                // 30 s cycle: launch, weave, stop, reverse, stop, relaunch, stop.
                int cycle=t/3600,k=t%3600;
                float cruise=new[]{8f,10f,12f,7f,9f}[cycle%5],amplitude=new[]{.6f,.45f,.35f,1f,.8f}[cycle%5];
                bool gas=k<1920||k>=2940&&k<3300,reverse=k>=2280&&k<2760;
                float steer=k>=480&&k<1920?((k-480)/360%2==0?-amplitude:amplitude):0;
                var input=new RefinedSpatialDrivingSession.Input(gas&&s.ForwardSpeed<cruise?1f:0,reverse?1f:0,gas||reverse?0:1f,steer);
                var before=s.Rig.Momentum();
                long start=Stopwatch.GetTimestamp();
                var x=s.Step(input);
                times.Add((Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency);
                double residual=(s.Rig.Momentum()-before-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse).magnitude;
                float speed=(s.Rig.Momentum()/s.Rig.TotalMass).magnitude;
                // Written so NaN fails too.
                Require(residual<.2,"Momentum residual "+residual,t);
                Require(speed<MaxSpeed,"Speed "+speed,t);
                Require(s.Center.y>.2f&&s.Center.y<1,"Body height "+s.Center.y,t);
                Require(s.Rig.BrokenGuideCount==0&&s.Rig.DetachedWheelCount==0,"Suspension failure",t);
                maxResidual=Math.Max(maxResidual,residual);maxSpeed=Mathf.Max(maxSpeed,speed);
                distance+=(s.Center-last).magnitude;last=s.Center;
                if(k==1899)Require(s.ForwardSpeed>3,"Still drives",t);
                if(k==2759)Require(s.ForwardSpeed<-1,"Still reverses",t);
                if(k==3599)
                {
                    for(int i=0;i<s.Rig.Solver.BeamCount;i++)Require(!s.Rig.Solver.IsBroken(i),"Broken beam "+i,t);
                    Require(Mathf.Abs(s.ForwardSpeed)<.3f,"Still stops",t);
                    if(cycle==0)stoppedHeight=s.Center.y;
                    Require(Mathf.Abs(s.Center.y-stoppedHeight)<.02f,"Standing height drift",t);
                }
                if((t+1)%MinuteTicks==0)
                {
                    var a=times.ToArray();double sum=0;foreach(double v in a)sum+=v;times.Clear();
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,"VECTOR LAB SPATIAL ENDURANCE MINUTE | {0} | {1} | mean {2:F3} p95 {3:F3} ms | height {4:F4} m",
                        preset,(t+1)/MinuteTicks,sum/a.Length,SpatialBenchmarkPlan.Percentile(a,.95),s.Center.y));
                }
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "VECTOR LAB SPATIAL ENDURANCE PASS | {0} | {1} ticks | {2:F0} m | max speed {3:F2} m/s | residual {4:F4} Ns",
                preset,TotalTicks,distance,maxSpeed,maxResidual));
        }
    }
}
