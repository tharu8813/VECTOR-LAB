using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // A car that comes down after a jump: it sinks into its springs, rises once and stands, and does not go on hopping on its tyres.
    public static class LandingChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Landing: "+message);}
        public struct Result{public float Fell,Hop,Rise,Quiet,Deepest;public int Hops,Lost;public double Air;public string Way;}
        // Thrown up while it rolls, with this upward speed; level, or nose down by the turning speed given.
        public static Result Land(CarSpec car,float roll,float up,float pitch=0,float lean=0,float gas=0)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;
            for(int t=0;t<2000&&s.ForwardSpeed<roll;t++)s.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));
            for(int t=0;t<60;t++)s.Step(default);
            float rest=s.Center.y,top=rest,low=rest;s.Throw(Vector3.up*up,pitch,lean);var foot=new RefinedSpatialDrivingSession.Input(gas,0f,0f,0f);
            var r=new Result();bool down=false,off=true,sunk=false;int air=0;string way="";
            for(int t=0;t<120*8;t++)
            {
                var x=s.Step(foot);float y=s.Center.y;bool ground=x.GroundImpulse.y+x.BodyContactImpulse.y>1e-4f;
                if(!down){top=Math.Max(top,y);if(ground&&t>12&&y<top){down=true;off=false;r.Fell=top-rest;}else continue;}
                low=Math.Min(low,y);if(y<rest)sunk=true;if(sunk)r.Rise=Math.Max(r.Rise,y-rest);
                // Off the ground again, all four wheels.
                if(!ground){air++;r.Hop=Math.Max(r.Hop,y-rest);if(!off&&air==4)r.Hops++;off|=air>=4;r.Air+=1/120.0;}else{air=0;off=false;}
                if(Math.Abs(y-rest)>.02f)r.Quiet=0;else r.Quiet+=1/120f;
                if(t%12==0&&way.Length<260)way+=F($" {(y-rest)*100:F0}");
            }
            r.Deepest=rest-low;r.Quiet=8-r.Quiet;r.Lost=s.Rig.DetachedWheelCount;r.Way=way;return r;
        }
        public static void Probe()
        {
            var runs=new System.Collections.Generic.List<(string name,Func<Result> run)>();
            foreach(float up in new[]{3f,5f,7f,9f})foreach(var (p,l) in new[]{(0f,0f),(.6f,0f),(-.6f,0f),(0f,.6f),(.4f,.4f)}){float u=up,a=p*4/up,b=l*4/up;runs.Add((F($"up {u} pitch {a:F2} lean {b:F2}"),()=>Land(CarSpec.Gourami,20,u,a,b)));}
            foreach(float up in new[]{3f,5f,7f}){float u=up;runs.Add((F($"up {u} gas"),()=>Land(CarSpec.Gourami,20,u,0,0,1)));runs.Add((F($"up {u} fast"),()=>Land(CarSpec.Gourami,38,u,.1f,0,.6f)));}
            var r=new Result[runs.Count];System.Threading.Tasks.Parallel.For(0,runs.Count,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=9},i=>r[i]=runs[i].run());
            string text="";for(int i=0;i<r.Length;i++)text+=F($"\n{runs[i].name}: fell {r[i].Fell:F2} m, hops {r[i].Hops}, {r[i].Air:F2} s, up {r[i].Hop*100:F0} cm, down {r[i].Deepest*100:F0}, lost {r[i].Lost} |{r[i].Way}");
            Debug.Log("VECTOR LAB LANDINGS"+text);
        }
        public static void Run()
        {
            var runs=new (CarSpec car,float roll,float up,float pitch,float lean)[]{(CarSpec.Gourami,20,3,0,0),(CarSpec.Gourami,20,5,-.48f,0),(CarSpec.Gourami,20,5,0,.48f),(CarSpec.Sedan,20,5,0,0),(CarSpec.Gourami,20,7,0,.34f),(CarSpec.Gourami,20,9,0,0),(CarSpec.Gourami,20,9,-.27f,0),(CarSpec.Gourami,20,9,0,.27f)};
            var r=new Result[runs.Length];System.Threading.Tasks.Parallel.For(0,runs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>r[i]=Land(runs[i].car,runs[i].roll,runs[i].up,runs[i].pitch,runs[i].lean));
            string text="";for(int i=0;i<r.Length;i++)text+=F($"\n{runs[i].car.Name} up {runs[i].up} pitch {runs[i].pitch} lean {runs[i].lean}: fell {r[i].Fell:F2} m, up to {r[i].Rise*100:F0} cm, {r[i].Hops} hops, down to {r[i].Deepest*100:F0} cm, wheels lost {r[i].Lost}");
            // Before the tires took anything from such a blow the last three went up 106, 124 and 159 cm, up to five times.
            for(int i=0;i<r.Length;i++)Require(r[i].Rise<(runs[i].up<6?.16f:.45f)&&r[i].Hops<=(runs[i].up<6?0:2)&&r[i].Lost==0,"It hops on its tires "+i+text);
            Debug.Log("VECTOR LAB LANDING PASS"+text);
        }
    }
}
