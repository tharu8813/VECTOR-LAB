using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Wheels stay on in ordinary knocks and come off only in hard ones.
    public static class WheelLossChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        // Hits a box whose middle is off to the side by the given metres; width 0 is a wall.
        // Momentum no known force explains, the most of any tick.
        private static double Residual;
        public static (int lost,int broken,string text) Hit(float speed,float side,float width,bool bend=true)
        {
            float z=Math.Max(12,.5f*speed*speed);
            var box=width==0?new StaticBoxContact(new Vector3(-6,-1,z),new Vector3(6,3,z+1)):new StaticBoxContact(new Vector3(side-width/2,-1,z),new Vector3(side+width/2,3,z+width));
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,
                obstacleField:new SpatialObstacleField(new[]{box}),car:CarSpec.Gourami);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=true;s.Rig.HubsBend=bend;
            var held=s.Rig.Momentum();bool touched=false;int after=0;var peak=new float[4,2];
            for(int t=0;t<3200&&after<150;t++)
            {
                var x=s.Step(touched?new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f):new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<speed?.7f:0f,0f,0f,0f));
                var now=s.Rig.Momentum();if(t>0)Residual=Math.Max(Residual,(now-held-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse-s.LastAirImpulse-s.LastLooseImpulse).magnitude);held=now;
                touched|=(x.ObstacleBodyImpulse+x.ObstacleHubImpulse).sqrMagnitude>0;if(!touched)continue;after++;
                for(int i=0;i<4;i++)for(int k=0;k<2;k++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;if(s.Rig.Failure(c,k).Cause!=RefinedSpatialSuspension.FailureCause.None)continue;
                    var g=s.Rig.EvaluateGuide(c,k);peak[i,k]=Math.Max(peak[i,k],Math.Abs(g.Extension/g.RestLength));
                }
            }
            string text=(touched?"":" NOT TOUCHED")+F($" stop {s.Rig.HardestStop:F0}");
            for(int i=0;i<4;i++)for(int k=0;k<2;k++)
            {
                var f=s.Rig.Failure((RefinedSuspensionSupport.Corner)i,k);
                text+=f.Cause==RefinedSpatialSuspension.FailureCause.None?F($" {peak[i,k]:F2}"):F($" {(f.Cause==RefinedSpatialSuspension.FailureCause.AnchorLost?"anchor":"BREAK")}({f.Strain:F2})");
            }
            return (s.Rig.DetachedWheelCount,s.Rig.BrokenGuideCount,text);
        }
        // Along a row of posts at the side of the road, steering into them.
        private static (int lost,int broken) Aside(CarSpec car,float speed)
        {
            var posts=new StaticBoxContact[60];for(int i=0;i<posts.Length;i++)posts[i]=new StaticBoxContact(new Vector3(4,-1,10+i*4),new Vector3(4.4f,3,10.4f+i*4));
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,obstacleField:new SpatialObstacleField(posts),car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;
            for(int t=0;t<2500&&s.ForwardSpeed<speed;t++)s.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));
            for(int t=0;t<360;t++)s.Step(new RefinedSpatialDrivingSession.Input(t<200?.5f:0f,0f,t<200?0f:1f,t<200?.5f:0f));
            return(s.Rig.DetachedWheelCount,s.Rig.BrokenGuideCount);
        }
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Wheel loss: "+message);}
        public static void Run()
        {
            (int lost,int broken,string text)[] r=null;var runs=new (float v,float side,float width)[]{(14,0,0),(12,.75f,.3f),(12,1,2),(12,.05f,.3f),(30,0,0),(27,.75f,.3f),(40,.75f,.3f),(55,.8f,.3f)};r=new (int,int,string)[runs.Length];
            System.Threading.Tasks.Parallel.For(0,runs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>r[i]=Hit(runs[i].v,runs[i].side,runs[i].width));
            string text="";for(int i=0;i<r.Length;i++)text+=F($" | {runs[i].v*3.6:F0} km/h at {runs[i].side}: off {r[i].lost}, torn {r[i].broken}{r[i].text.Split(new[]{" stop "},StringSplitOptions.None)[1].Split(' ')[0].Insert(0," stop ")}");
            Require(Residual<2,"Momentum out of nowhere "+Residual);text+=F($" | residual {Residual:F2}");
            for(int i=0;i<6;i++)Require(r[i].lost==0,"Wheels hold in ordinary crashes"+text);
            Require(r[6].broken>0||r[7].broken>0,"The worst crash tears suspension arms"+text);
            var row=new[]{(car:CarSpec.Gourami,v:10f),(car:CarSpec.Gourami,v:18f),(car:CarSpec.Gourami,v:25f),(car:CarSpec.Sedan,v:10f),(car:CarSpec.Sedan,v:18f),(car:CarSpec.Sedan,v:25f)};var side=new (int lost,int broken)[row.Length];
            System.Threading.Tasks.Parallel.For(0,row.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>side[i]=Aside(row[i].car,row[i].v));
            for(int i=0;i<row.Length;i++){text+=F($" | {row[i].car.Name} into posts at {row[i].v*3.6:F0}: off {side[i].lost}, torn {side[i].broken}");Require(side[i].lost==0,"Wheels hold along a row of posts"+text);}
            // On its own a wheel rolls, leans over and comes to lie flat; it gains no energy.
            var w=Send(4,.2f,12);double before=Energy(w),rise=0;int t=0;
            for(;t<120*40&&w.Still<60;t++){w.Step(1f/120,at=>(new Vector3(at.x,0,at.z),Vector3.up),null);double e=Energy(w);rise=Math.Max(rise,e-before);before=e;Require(w.Place.y>.07f,"Sinks into the ground "+w.Place.y);}
            Require(w.Still>=60&&Math.Abs(w.Axle.y)>.95f&&Math.Abs(w.Place.y-SpatialLooseWheel.HalfWidth)<.02f&&w.Place.magnitude>4&&rise<1,F($"Rolls and lies down after {t/120.0:F1} s: {w.Place} axle {w.Axle.y:F2} rise {rise:F2}"));
            // Against a wall it bounces back instead of passing through.
            var b=Send(8,0,24);float far=0;for(int k=0;k<360;k++){b.Step(1f/120,at=>(new Vector3(at.x,0,at.z),Vector3.up),x=>x.Box(new Vector3(0,1,6),new Vector3(3,1,.5f),new Vector3(1,0,0),new Vector3(0,1,0),new Vector3(0,0,1),Vector3.zero));far=Math.Max(far,b.Place.z);}
            Require(far<5.25f&&far>5.05f&&b.Place.z<far-.3f,"A wall stops it at "+far+", then "+b.Place.z);
            Debug.Log("VECTOR LAB WHEEL LOSS PASS"+text+F($" | a loose wheel lies down after {t/120.0:F1} s, {w.Place.magnitude:F0} m away"));
        }
        private static SpatialLooseWheel Send(float speed,float tilt,float spin)=>
            new SpatialLooseWheel(40,1.2f,.33f,new Vector3(0,.5f,0),new Vector3(0,0,speed),new Vector3((float)Math.Cos(tilt),(float)Math.Sin(tilt),0),new Vector3(0,0,1),spin,new Vector3(0,.4f,0));
        private static double Energy(SpatialLooseWheel w)=>20*w.Speed.sqrMagnitude+40*9.81*w.Place.y+.5*Vector3.Dot(w.Turning,TurnMomentum(w));
        // A wheel sent off on its own over flat ground: where it goes and how it ends.
        public static string Roll(float speed,float tilt,float spin,bool log=false)
        {
            var axle=new Vector3((float)Math.Cos(tilt),(float)Math.Sin(tilt),0);
            var w=new SpatialLooseWheel(40,1.2f,.33f,new Vector3(0,.5f,0),new Vector3(0,0,speed),axle,new Vector3(0,0,1),spin,new Vector3(0,.4f,0));
            double Energy()=>20*w.Speed.sqrMagnitude+40*9.81*w.Place.y+.5*Vector3.Dot(w.Turning,TurnMomentum(w));
            double start=Energy(),most=start,last=start,low=9,rise=0;int fell=-1,t=0;string path="";
            for(;t<120*40&&w.Still<60;t++)
            {
                w.Step(1f/120,at=>(new Vector3(at.x,0,at.z),Vector3.up),null);double e=Energy();rise=Math.Max(rise,e-last);last=e;most=Math.Max(most,e);
                if(fell<0&&Math.Abs(w.Axle.y)>.8f)fell=t;low=Math.Min(low,w.Place.y);
                if(log&&t%60==0)path+=F($" ({w.Place.x:F1},{w.Place.z:F1} h{w.Place.y:F2} a{w.Axle.y:F2} v{w.Speed.magnitude:F1})");
            }
            return F($"{speed:F0} m/s tilt {tilt:F1}: over after {fell/120.0:F1} s, still after {t/120.0:F1} s at ({w.Place.x:F1},{w.Place.z:F1}) height {w.Place.y:F3} axle up {Math.Abs(w.Axle.y):F2}, energy {start:F0} most {most:F0} rise {rise:F1}, lowest {low:F2}")+path;
        }
        private static Vector3 TurnMomentum(SpatialLooseWheel w)
        {float along=Vector3.Dot(w.Turning,w.Axle);const float across=.6f+40*SpatialLooseWheel.HalfWidth*SpatialLooseWheel.HalfWidth/3;return(w.Turning-w.Axle*along)*across+w.Axle*(along*1.2f);}
        public static void Probe()
        {
            Debug.Log("LOOSE WHEEL\n"+string.Join("\n",new[]{Roll(12,.05f,36,true),Roll(4,.2f,12),Roll(20,0,60),Roll(3,1.2f,0),Roll(0,.1f,0),Roll(8,.5f,-10)}));
            var jobs=new List<(string,Func<(int,int,string)>)>();
            foreach(float v in new[]{8f,14f,18f,24f,30f}){float w=v;jobs.Add((F($"wall {v*3.6:F0} km/h"),()=>Hit(w,0,0)));}
            foreach(float v in new[]{8f,12f,18f,25f}){float w=v;jobs.Add((F($"pole at the wheel {v*3.6:F0}"),()=>Hit(w,.75f,.3f)));jobs.Add((F($"half the front {v*3.6:F0}"),()=>Hit(w,1f,2f)));jobs.Add((F($"pole in the middle {v*3.6:F0}"),()=>Hit(w,.05f,.3f)));}
            var text=new string[jobs.Count];System.Threading.Tasks.Parallel.For(0,jobs.Count,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=8},i=>{var r=jobs[i].Item2();text[i]=jobs[i].Item1+": wheels off "+r.Item1+", guides broken "+r.Item2+" |"+r.Item3;});
            Debug.Log("WHEEL LOSS\n"+string.Join("\n",text));
        }
    }
}
