using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The drift mode of a road car: a held stick and gas keep it sideways, letting go brings it straight, and it does not spin.
    public static class RoadDriftChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Road drift: "+message);}
        public struct Result{public float Held,Most,After,Speed;public string Way;}
        // Rolls at that speed, turns in with the stick and the gas so far for four seconds, then lets both go; the other way round in between if asked.
        public static Result Slide(CarSpec car,float speed,float stick,float gas,bool drift=true,bool swap=false)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.Open,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;
            for(int t=0;t<2500&&s.ForwardSpeed<speed;t++)s.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));
            Require(s.DriftModeAvailable&&(!drift||s.SetDriftMode(true))&&s.DriftModeActive==drift,"It can be switched on");
            var r=new Result();int all=swap?840:480;
            for(int t=0;t<all+300;t++)
            {
                float turn=t<480?stick:t<all?-stick:0;s.Step(new RefinedSpatialDrivingSession.Input(t<all?gas:0f,0f,0f,turn));
                var ahead=s.Heading;var v=s.Rig.Solver.Momentum()/s.Rig.SprungMass;float along=Vector3.Dot(v,ahead),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,ahead)),angle=(float)(-Math.Atan2(side,along)*180/Math.PI);
                if(t<all){r.Most=Math.Max(r.Most,Math.Abs(angle));if(angle*Math.Sign(turn)>10&&along>3)r.Held+=1/120f;}
                if(t==all-1)r.Speed=v.magnitude;if(t==all+299)r.After=Math.Abs(angle);
                if(t%30==0)r.Way+=F($" {angle:F0}");
            }
            return r;
        }
        public static void Run()
        {
            var runs=new System.Collections.Generic.List<(string name,bool full,Func<Result> run)>();
            foreach(string car in new[]{"Gourami","Sport","Compact","Pickup"})foreach(float v in new[]{14f,24f}){string c=car;float a=v;runs.Add((F($"{c} {a*3.6:F0} km/h"),true,()=>Slide(CarSpec.For(c),a,1,1)));}
            runs.Add(("from side to side",true,()=>Slide(CarSpec.Gourami,16,1,.9f,true,true)));runs.Add(("half the stick",false,()=>Slide(CarSpec.Gourami,20,-.5f,.7f)));
            Result off=default;var r=new Result[runs.Count];System.Threading.Tasks.Parallel.For(0,r.Length+1,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>{if(i==r.Length)off=Slide(CarSpec.Gourami,14,1,1,false);else r[i]=runs[i].run();});
            string text="";for(int i=0;i<r.Length;i++)text+=F($"\n{runs[i].name}: held {r[i].Held:F1} s, most {r[i].Most:F0}, end {r[i].Speed*3.6:F0} km/h, after {r[i].After:F0} |{r[i].Way}");
            for(int i=0;i<r.Length;i++)Require(r[i].Held>(runs[i].full?2.6f:1.8f)&&r[i].Most>(runs[i].full?20:12)&&r[i].Most<48&&r[i].After<4&&r[i].Speed>5,"Held sideways and straight again, "+runs[i].name+text);
            Require(off.Most<8,"Without it the car holds the road: "+off.Most);
            Debug.Log("VECTOR LAB ROAD DRIFT PASS"+text);
        }
        public static void Probe()
        {
            var runs=new System.Collections.Generic.List<(string,Func<Result>)>();
            foreach(var car in new[]{CarSpec.Gourami,CarSpec.For("Sport"),CarSpec.For("Sedan"),CarSpec.For("Compact")})foreach(float v in new[]{8f,14f,20f,28f})foreach(var (k,g) in new[]{(1f,1f),(.5f,.7f)}){var c=car;float a=v,b=k,d=g;runs.Add((F($"{c.Name} {a*3.6:F0} km/h stick {b} gas {d}"),()=>Slide(c,a,b,d)));}
            runs.Add(("Gourami swap",()=>Slide(CarSpec.Gourami,16,1,.9f,true,true)));runs.Add(("Gourami without",()=>Slide(CarSpec.Gourami,14,1,1,false)));
            var r=new Result[runs.Count];System.Threading.Tasks.Parallel.For(0,r.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=9},i=>r[i]=runs[i].Item2());
            string text="";for(int i=0;i<r.Length;i++)text+=F($"\n{runs[i].Item1}: held {r[i].Held:F1} s, most {r[i].Most:F0}, end {r[i].Speed*3.6:F0} km/h, after {r[i].After:F0} |{r[i].Way}");Debug.Log("VECTOR LAB ROAD DRIFTS"+text);
        }
    }
}
