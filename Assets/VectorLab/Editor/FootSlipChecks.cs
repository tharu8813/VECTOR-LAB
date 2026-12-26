using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Do the feet stay where they are put down?
    public static class FootSlipChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Foot slip: "+m);}
        public struct Slip{public double Mean,Most,Bare,Jump,Knee;public override string ToString()=>F($"{Mean*100:F1} cm/s (bare {Bare*100:F0}), most {Most*100:F0}, jump {Jump*100:F1} cm");}
        // Speed over the ground of the lower foot, frame by frame.
        public static Slip Measure(TownPeople all,double seconds,Func<double,(TrafficVector Wish,bool Run)> plan,double from=.0)
        {
            var who=all.People[10];var pose=new FootPose(all,who);var stance=new FootStance(pose);var p=new FootPlayer(default,0){Steps=new FootSteps(all,who)};var w=new FootWorld();
            var car=new FootWorld.Hull{At=new TrafficVector(900,900),HalfLength=2,HalfWidth=1,Own=true};var local=new TownPeople.Turn[TownPeople.Bones];
            var s=new Slip();int n=0;Vector3 l0=default,r0=default,bl0=default,br0=default;bool any=false;
            for(int f=0;f<seconds*60;f++)
            {
                var plan_=plan(f/60.0);for(int k=0;k<2;k++){w.Gather(p.Position,car);p.Step(plan_.Wish,plan_.Run,w);}
                double c=Math.Cos(p.Heading),d=Math.Sin(p.Heading);Vector3 On(Vector3 q)=>new Vector3((float)(p.Position.X+q.x*d+q.z*c),q.y,(float)(p.Position.Z-q.x*c+q.z*d));
                pose.Pose(p.Stride,p.Speed,f/60.0,0,local,out var pelvis);p.Steps.Lay(local,ref pelvis,1,0);bool? onL=null,onR=null;if(p.Steps.Stands(out bool sl,out bool sr)){onL=sl;onR=sr;}pose.Feet(local,pelvis,out var bl,out var br);bl=On(bl);br=On(br);
                stance.Stand(p.Position.X,p.Position.Z,p.Heading,p.Speed,0,1/60f,(x,z)=>0,local,ref pelvis,onL,onR);pose.Feet(local,pelvis,out var l,out var r);l=On(l);r=On(r);
                if(any&&f/60.0>=from)
                {
                    double Flat(Vector3 a,Vector3 b){double x=a.x-b.x,z=a.z-b.z;return Math.Sqrt(x*x+z*z)*60;}
                    double v=l.y<r.y?Flat(l,l0):Flat(r,r0),b=bl.y<br.y?Flat(bl,bl0):Flat(br,br0);
                    if(Math.Min(l.y,r.y)<pose.Sole+.025){s.Mean+=v;s.Bare+=b;n++;if(l.y<pose.Sole+.02&&l0.y<pose.Sole+.02)s.Most=Math.Max(s.Most,Flat(l,l0));if(r.y<pose.Sole+.02&&r0.y<pose.Sole+.02)s.Most=Math.Max(s.Most,Flat(r,r0));}
                    s.Jump=Math.Max(s.Jump,Math.Max((l-l0).magnitude,(r-r0).magnitude));
                }
                l0=l;r0=r;bl0=bl;br0=br;any=true;
            }
            s.Mean/=Math.Max(1,n);s.Bare/=Math.Max(1,n);return s;
        }
        public static void Run()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var east=new TrafficVector(1,0);var north=new TrafficVector(0,1);
            var names=new[]{"walk","half walk","run","start and stop","bend","turn on the spot"};var plans=new Func<double,(TrafficVector,bool)>[]{t=>(east,false),t=>(east*.5,false),t=>(east,true),t=>(t%3<1.6?east:default,false),
                t=>(TrafficVector.FromAngle(t*.9),false),t=>(t%2<.25?north*(t%4<2?1:-1)*.06:default,false)};
            string text="";var r=new Slip[names.Length];for(int i=0;i<r.Length;i++){r[i]=Measure(all,8,plans[i],i<3?2.5:.2);text+=" | "+names[i]+" "+r[i];}
            Debug.Log("FOOT SLIP"+text);
            for(int i=0;i<r.Length;i++)Require(r[i].Mean<(i==2?.45:.09),names[i]+text);
            Debug.Log("VECTOR LAB FOOT SLIP PASS"+text);
        }
    }
}
