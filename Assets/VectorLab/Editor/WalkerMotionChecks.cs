using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The people of the town from near by: do their feet stay put while they set off, stop and
    // turn round, and does the body go over from one thing to the next without a jump?
    public static class WalkerMotionChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Walker motion: "+m);}
        private struct Seen{public double Slip,Bare,Hand,BareHand;}
        // A walker who goes along at a speed and turns, both given for every moment.
        private static Seen Watch(TownPeople all,double seconds,Func<double,double> speed,Func<double,double> heading,Func<double,TownPeople.Kind> kind,Func<double,bool> afraid=null)
        {
            var who=all.People[3];var feet=new FootPose(all,who);var motion=new WalkerMotion(all,who,5);var turns=new TownPeople.Turn[TownPeople.Bones];double x=0,z=0,stride=0;
            var s=new Seen();int n=0;var last=new Vector3[6];bool any=false;const float dt=1/60f;
            for(int f=0;f<seconds*60;f++)
            {
                double t=f/60.0,v=speed(t),h=heading(t);x+=Math.Cos(h)*v*dt;z+=Math.Sin(h)*v*dt;stride+=v*dt/TownPeople.Cycle(v);double c=Math.Cos(h),d=Math.Sin(h);
                Vector3 On(Vector3 q)=>new Vector3((float)(x+q.x*d+q.z*c),q.y,(float)(z-q.x*c+q.z*d));var now=new Vector3[6];double seat=v<.1?0:-1;
                all.Pose(who,stride,v,t,0,turns,out var hip,kind(t),false,seat);feet.Feet(turns,hip,out now[0],out now[1]);now[2]=TownPeople.Reach(who,turns,hip,TownPeople.Bone.RightHand,out _);
                float body=motion.Pose(x,z,h,stride,v,t,0,false,kind(t),seat,0,afraid!=null&&afraid(t),dt,(a,b)=>0,turns,out hip);c=Math.Cos(motion.Facing);d=Math.Sin(motion.Facing);Require(Math.Abs(body)<1e-4,"Stands on the ground");
                feet.Feet(turns,hip,out now[3],out now[4]);now[5]=TownPeople.Reach(who,turns,hip,TownPeople.Bone.RightHand,out _);for(int i=0;i<6;i++){Require(!float.IsNaN(now[i].x+now[i].y+now[i].z),"Numbers");if(i%3!=2)now[i]=On(now[i]);}
                if(any&&f>12)
                {
                    double Flat(int i){double a=now[i].x-last[i].x,b=now[i].z-last[i].z;return Math.Sqrt(a*a+b*b)*60;}
                    double Low(int i)=>now[i].y<now[i+1].y?Flat(i):Flat(i+1);s.Bare+=Low(0);s.Slip+=Low(3);n++;
                    s.BareHand=Math.Max(s.BareHand,(now[2]-last[2]).magnitude);s.Hand=Math.Max(s.Hand,(now[5]-last[5]).magnitude);
                }
                last=now;any=true;
            }
            s.Slip/=n;s.Bare/=n;return s;
        }
        public static void Run()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));string text="";
            const TownPeople.Kind idle=TownPeople.Kind.Idle;double Ramp(double t,double a,double b)=>Math.Max(0,Math.Min(1,(t-a)/(b-a)));
            var names=new[]{"walk","set off and stop","turn on the spot","round a corner","take up the telephone","start"};
            var seen=new[]
            {
                Watch(all,8,t=>1.3,t=>0,t=>idle),
                Watch(all,8,t=>1.3*Ramp(t%4,.5,.9)*(1-Ramp(t%4,2.5,2.8)),t=>0,t=>idle),
                Watch(all,8,t=>0,t=>1.6*(Ramp(t,1,1.7)-Ramp(t,4,4.7)),t=>idle),
                Watch(all,6,t=>1.3,t=>1.57*Ramp(t,2,2.8),t=>idle),
                Watch(all,8,t=>0,t=>0,t=>t<2?idle:t<4?TownPeople.Kind.Phone:t<6?TownPeople.Kind.Text:idle),
                Watch(all,4,t=>1.3,t=>0,t=>idle,t=>t>1.5&&t<2.3)
            };
            for(int i=0;i<names.Length;i++)text+=F($" | {names[i]}: feet {seen[i].Slip*100:F1} cm/s (before {seen[i].Bare*100:F1}), hand at most {seen[i].Hand*100:F1} cm a frame (before {seen[i].BareHand*100:F1})");
            Debug.Log("WALKER MOTION"+text);
            for(int i=0;i<names.Length;i++){Require(seen[i].Slip<.09,names[i]+" slides"+text);Require(seen[i].Hand<.11,names[i]+" jumps"+text);}
            Debug.Log("VECTOR LAB WALKER MOTION PASS"+text);WoundChecks.Run();
        }
    }
}
