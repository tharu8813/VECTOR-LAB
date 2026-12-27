using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Nobody touches the pedals after a crash: the car must not roll on for a hundred metres.
    public static class CrashRollChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private sealed class Run_{public string Name;public float Speed,Side,Width,Push;}
        private static readonly Run_[] All=
        {
            new Run_{Name="wall",Speed=8},new Run_{Name="wall",Speed=14},new Run_{Name="wall",Speed=22},
            new Run_{Name="post",Speed=12,Side=.75f,Width=.3f},new Run_{Name="post",Speed=20,Side=.85f,Width=.3f},
            new Run_{Name="edge",Speed=12,Side=.95f,Width=.3f},new Run_{Name="edge",Speed=20,Side=1,Width=.3f},
            // Struck from behind, standing or going.
            new Run_{Name="pushed",Speed=0,Push=6},new Run_{Name="pushed",Speed=10,Push=6},
            // Runs through something that takes some of its speed.
            new Run_{Name="slowed",Speed=20,Push=-7}
        };
        private static (double far,double after,double stands,int off,double most,double rub) Go(Run_ run,bool stops)
        {
            float z=Math.Max(12,.5f*run.Speed*run.Speed);
            var box=run.Width==0?new StaticBoxContact(new Vector3(-6,-1,z),new Vector3(6,3,z+1)):new StaticBoxContact(new Vector3(run.Side-run.Width/2,-1,z),new Vector3(run.Side+run.Width/2,3,z+run.Width));
            if(run.Push!=0)box=new StaticBoxContact(new Vector3(50,-1,0),new Vector3(51,3,1));
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,
                obstacleField:new SpatialObstacleField(new[]{box}),car:CarSpec.Gourami);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;s.Harm=new EngineHarm();if(stops)s.CrashStop=new SpatialCrashStop();
            int hit=-1;Vector3 at=default;double after=0,stands=-1,most=0;
            for(int t=0;t<120*75;t++)
            {
                bool ready=run.Push!=0&&hit<0&&s.ForwardSpeed>=run.Speed&&t>60;
                // Shared by the whole car over a twentieth of a second.
                if(ready){hit=t;at=s.Center;}
                if(run.Push!=0&&hit>=0&&t<hit+6)for(int i=0;i<s.Rig.Solver.NodeCount;i++)s.Rig.Solver.ApplyImpulse(i,s.Heading*(run.Push/6)*s.Rig.Model.Node(i).Mass);
                var x=s.Step(new RefinedSpatialDrivingSession.Input(hit<0&&s.ForwardSpeed<run.Speed?.7f:0f,0f,0f,0f));
                if(run.Push==0&&hit<0&&(x.ObstacleBodyImpulse+x.ObstacleHubImpulse).sqrMagnitude>0){hit=t;at=s.Center;}
                if(hit<0)continue;double v=(s.Rig.Solver.Momentum()/s.Rig.SprungMass).magnitude;if(t==hit+18)after=v;most=Math.Max(most,(s.Center-at).magnitude);
                if(t>hit+18&&stands<0&&v<.15)stands=(t-hit)/120.0;if(stands>=0&&t>hit+stands*120+120)break;
            }
            return ((s.Center-at).magnitude,after,stands,s.Rig.DetachedWheelCount,hit<0?-1:most,Enumerable.Range(0,4).Max(i=>s.Rig.Rub(i)));
        }
        private static string Table(bool stops,(double far,double after,double stands,int off,double most,double rub)[] r)
        {
            System.Threading.Tasks.Parallel.For(0,All.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=5},i=>r[i]=Go(All[i],stops));
            string text="";for(int i=0;i<All.Length;i++)text+=F($"\n{All[i].Name} {All[i].Speed*3.6:F0} km/h {(All[i].Push!=0?"by "+All[i].Push+" m/s":"")}: {r[i].after*3.6:F0} km/h left, stands after {r[i].stands:F1} s and {r[i].most:F1} m, rub {r[i].rub:F2}, wheels off {r[i].off}");return text;
        }
        public static void Probe()
        {
            var r=new (double,double,double,int,double,double)[All.Length];Debug.Log("VECTOR LAB CRASH ROLL | without"+Table(false,r));Debug.Log("VECTOR LAB CRASH ROLL | with"+Table(true,r));
        }
        public static void Run()
        {
            var r=new (double far,double after,double stands,int off,double most,double rub)[All.Length];string text=Table(true,r);
            for(int i=0;i<r.Length;i++)
            {
                if(r[i].most<0||r[i].stands<0)throw new InvalidOperationException("Crash roll: not struck, or never stands"+text);
                // A tenth of a second and half a second to get slower, then no less than .28 g.
                double may=2+r[i].after*.6+r[i].after*r[i].after/(2*2.7);if(r[i].most>may)throw new InvalidOperationException(F($"Crash roll: {All[i].Name} {r[i].most:F1} m, at most {may:F1}")+text);
            }
            // Full brakes and bumps while parking are no crash; whoever drives on is not held.
            var calm=new SpatialCrashStop();for(int t=0;t<240;t++)if(calm.Step(new Vector3(0,0,Math.Max(0,20-t*11f/120)),0,false,1f/120))throw new InvalidOperationException("Crash roll: brakes taken for a crash");
            calm.Reset();for(int t=0;t<60;t++)if(calm.Step(new Vector3(0,0,t<30?1.5f:-.3f),0,false,1f/120))throw new InvalidOperationException("Crash roll: a bump taken for a crash");
            var on=new SpatialCrashStop();for(int t=0;t<30;t++)on.Step(new Vector3(0,0,t<15?15:9),0,false,1f/120);if(!on.Active)throw new InvalidOperationException("Crash roll: a crash not seen");
            for(int t=0;t<130;t++)if(on.Step(new Vector3(0,0,9),0,true,1f/120))throw new InvalidOperationException("Crash roll: brakes against the throttle");if(on.Active)throw new InvalidOperationException("Crash roll: the driver cannot take over");
            Debug.Log("VECTOR LAB CRASH ROLL PASS"+text);
        }
    }
}
