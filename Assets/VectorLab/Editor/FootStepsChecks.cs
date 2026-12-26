using System;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The recorded first and last steps and turns of the player: at every moment of the stride,
    // against walls and with a wish that changes all the time.
    public static class FootStepsChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Foot steps: "+m);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private sealed class Walker
        {
            public readonly FootPlayer P;public readonly FootWorld W;private readonly TownPeople.Person who;private readonly FootPose pose;private readonly FootStance stance;
            private readonly TownPeople.Turn[] local=new TownPeople.Turn[TownPeople.Bones];private readonly Vector3[] was=new Vector3[TownPeople.Bones];
            private readonly FootWorld.Hull car=new FootWorld.Hull{At=new TrafficVector(900,900),HalfLength=2,HalfWidth=1,Own=true};
            private Vector3 l0,r0;private bool l1,r1,any;public double Clock,Joint,Slide,Slides;public int Held,Bad;public string Where="",Slid="";
            public Walker(TownPeople all,int person,FootWorld world=null){who=all.People[person];pose=new FootPose(all,who);stance=new FootStance(pose);P=new FootPlayer(default,0){Steps=new FootSteps(all,who)};W=world??new FootWorld();}
            // One picture, two ticks.
            public void Frame(TrafficVector wish,bool run)
            {
                for(int k=0;k<2;k++){W.Gather(P.Position,car);P.Step(wish,run,W);}Clock+=1/60.0;
                pose.Pose(P.Stride,P.Speed,Clock,P.Lying,local,out var hip,P.State==FootPlayer.Doing.Rise);P.Steps.Lay(local,ref hip,1,P.Lying);bool? L=null,R=null;bool led=P.Steps.Stands(out bool l,out bool r)&&P.Lying<=0;if(led){L=l;R=r;}
                stance.Stand(P.Position.X,P.Position.Z,P.Heading,P.Speed,P.Lying,1/60f,(x,z)=>0,local,ref hip,L,R);double c=Math.Cos(P.Heading),d=Math.Sin(P.Heading);
                for(int b=0;b<was.Length;b++)
                {
                    var q=TownPeople.Reach(who,local,hip,(TownPeople.Bone)b,out _);Require(!float.IsNaN(q.x+q.y+q.z),"Number");q=new Vector3((float)(P.Position.X+q.x*d+q.z*c),q.y,(float)(P.Position.Z-q.x*c+q.z*d));
                    double v=(q-was[b]).magnitude*60;was[b]=q;if(any&&P.Lying<=0&&v>Joint){Joint=v;Where=F($"{(TownPeople.Bone)b} at {Clock:F2}");}
                }
                Vector3 a=was[(int)TownPeople.Bone.LeftToe],e=was[(int)TownPeople.Bone.RightToe];
                // A foot that has stood for two pictures stays where it is.
                if(led&&any){void Same(Vector3 x,Vector3 y,bool on){if(!on)return;var g=x-y;g.y=0;double v=g.magnitude*60;Slides+=v;Held++;if(v>.3)Bad++;if(v>Slide){Slide=v;Slid=F($"{P.Steps.Playing} at {Clock:F2}, share {P.Steps.Share(1):F2}, {x}");}}Same(a,l0,l&&l1&&held>5);Same(e,r0,r&&r1&&held>5);}
                held=led&&(l==l1&&r==r1)?held+1:0;l0=a;r0=e;l1=led&&l;r1=led&&r;any=true;
            }
            private int held;
        }
        // Out of breath after a run, an hour into the game: the chest goes up and down a few times and does not shake.
        private static string OutOfBreath()
        {
            const double dt=1/60.0;var local=new TownPeople.Turn[TownPeople.Bones];var breath=new Breath();double seconds=3600,last=0,way=0,fastest=0;int turns=0;
            for(int f=0;f<16*60;f++)
            {
                double speed=f<240?FootPlayer.Run:0;seconds+=dt;breath.Step(speed,dt);for(int i=0;i<local.Length;i++)local[i]=TownPeople.Turn.None;var hip=Vector3.zero;
                FootPose.BreatheAndLook(local,ref hip,seconds,speed,breath,0,0);var chest=local[(int)TownPeople.Bone.Spine]*local[(int)TownPeople.Bone.Spine2]*Vector3.up;
                double lean=Math.Atan2(chest.z,chest.y)*180/Math.PI,step=lean-last;if(f>0){fastest=Math.Max(fastest,Math.Abs(step)/dt);if(step*way<0)turns++;way=step;}last=lean;
            }
            string text=F($" | out of breath: chest at most {fastest:F1} degrees/s, {turns} times back or forth in 16 s");Require(breath.Exertion==0&&fastest<15&&turns>=8&&turns<20,"The chest shakes"+text);return text;
        }
        public static void Run()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var east=new TrafficVector(1,0);string text=OutOfBreath();
            foreach(int person in new[]{10,4})
            {
                // Off and away, and to rest at twelve moments of the stride.
                foreach(bool run in new[]{false,true})
                {
                    double first=0,near=99,far=0,longest=0,joint=0,slide=0;string where="",slid="";
                    for(int s=0;s<12;s++)
                    {
                        var w=new Walker(all,person);double until=2.2+s*.09;while(w.Clock<until){w.Frame(east,run);if(first==0&&w.P.Velocity.Length>1)first=w.Clock;}
                        double full=w.P.Velocity.Length,x=w.P.Position.X,time=0;Require(Math.Abs(full-(run?FootPlayer.Run:FootPlayer.Walk))<.05,"At its speed "+full);
                        for(int i=0;i<180;i++){w.Frame(default,run);if(w.P.Velocity.Length>.15)time=w.Clock-until;}
                        Require(w.P.Velocity.Length==0&&w.P.Speed<.01&&w.P.Steps.Share(1)==0&&w.P.Heading==0,F($"Stands at last: {w.P.Velocity.Length} {w.P.Steps.Share(1)}"));Require(w.P.Steps.Treads>=2,"Feet are heard "+w.P.Steps.Treads);
                        double way=w.P.Position.X-x;near=Math.Min(near,way);far=Math.Max(far,way);longest=Math.Max(longest,time);if(w.Slide>slide){slide=w.Slide;slid=w.Slid;}if(w.Joint>joint){joint=w.Joint;where=w.Where;}
                    }
                    text+=F($" | {person}{(run?" run":" walk")}: 1 m/s after {first:F2} s, stops in {near:F2} to {far:F2} m, {longest:F2} s, slides {slide*100:F1} cm/s {slid}, joints {joint:F1} m/s {where}");
                    Require(first<.75&&far<(run?4.6:1.25)&&longest<1.6,"Quick enough"+text);Require(slide<.05,"Standing feet stay"+text);Require(joint<(run?22:13),"No jump"+text);
                }
                // Round on the spot, then off.
                foreach(double angle in new[]{-3.1,-2.2,-1.3,-.6,.6,1.3,2.2,3.1})
                {
                    var w=new Walker(all,person);for(int i=0;i<30;i++)w.Frame(default,false);double done=0;while(w.Clock<4){w.Frame(TrafficVector.FromAngle(angle),false);if(done==0&&w.P.Velocity.Length>1&&Math.Abs(Math.IEEERemainder(w.P.Heading-angle,2*Math.PI))<.1)done=w.Clock-.5;}
                    text+=F($" | {person} turn {angle*57.3:F0}: off after {done:F2} s, {w.Slide*100:F1} cm/s {w.Slid}, {w.Joint:F1} m/s");Require(done>0&&done<1.9&&w.Slide<.3&&w.Joint<10.5,"Turns"+text);
                }
                // Any wish at any time, with walls; the body stays whole and always gets away again.
                var random=new System.Random(person);var room=new FootWorld(boxes:new[]{new StaticBoxContact(new Vector3(5,0,-9),new Vector3(5.2f,3,9)),new StaticBoxContact(new Vector3(-5.2f,0,-9),new Vector3(-5,3,9)),new StaticBoxContact(new Vector3(-9,0,5),new Vector3(9,3,5.2f)),new StaticBoxContact(new Vector3(-9,0,-5.2f),new Vector3(9,3,-5))});
                var t=new Walker(all,person,room);double way_=0;for(int i=0;i<900;i++)
                {
                    var wish=random.NextDouble()<.3?default:TrafficVector.FromAngle(random.NextDouble()*6.3)*(random.NextDouble()<.3?.4:1);bool run=random.NextDouble()<.5;int n=2+(int)(random.NextDouble()*random.NextDouble()*110);
                    var from=t.P.Position;for(int k=0;k<n;k++)t.Frame(wish,run);way_+=(t.P.Position-from).Length;Require(Math.Abs(t.P.Position.X)<4.9&&Math.Abs(t.P.Position.Z)<4.9,"Through the wall");
                    if(i%150==149){t.P.Knock(east*2,3);for(int k=0;k<420;k++)t.Frame(default,false);Require(t.P.State==FootPlayer.Doing.Upright,"Up again");}
                }
                text+=F($" | {person} anyhow: {t.Clock:F0} s, {way_:F0} m, joints {t.Joint:F1} m/s {t.Where}, slides {t.Slide*100:F0} cm/s {t.Slid}, on average {t.Slides/Math.Max(1,t.Held)*100:F1}, {t.Bad} of {t.Held}");Require(way_>200&&t.Joint<32&&t.Bad<t.Held*.03,"Anyhow"+text);
            }
            Debug.Log("VECTOR LAB FOOT STEPS PASS"+text);
        }
    }
}
