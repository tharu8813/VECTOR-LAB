#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Bodies that fall by themselves: they hold together, stay out of the ground, keep their balance after
    // a small push and lose it after a big one, and always get up again, in the town and on foot.
    public static class LivingBodyChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Living body: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static TownPeople People()=>TownPeople.Parse(File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));
        private static double Flat(double x,double z)=>0;
        private static LivingBody Stand(TownPeople all,int person,double speed,double x=3000,double z=-2000)
        {var who=all.People[person%all.People.Length];var t=new TownPeople.Turn[TownPeople.Bones];new FootPose(all,who).Pose(.2,speed,0,0,t,out var hip);var b=new LivingBody(all,who,1,x,0,z,0,t,hip);b.Go(new Vector3((float)speed,0,0));return b;}
        public static void Body()
        {
            var all=People();string text="";
            // Balance: less of it the harder the push.
            int last=99;foreach(double v in new[]{.5,1.5,2.5,3.5,5})
            {
                int kept=0;for(int k=0;k<16;k++)
                {
                    var b=Stand(all,k/8*7+3,0);double a=k%8*Math.PI/4;b.Push(new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a))*(float)(73*v),1.15f);
                    for(int i=0;i<600&&!b.Caught&&b.Now==LivingBody.Mood.Reel;i++)b.Step(1/120.0,Flat);if(b.Caught)kept++;
                }
                Require(kept<=last+1,F($"Harder pushes are no easier: {kept} at {v}"));last=kept;text+=F($" {v} m/s: {kept}/16");if(v<1)Require(kept==16,"A nudge throws nobody");if(v>4.5)Require(kept==0,"Nobody stands that");
            }
            // Cars from slow to fast, from the side and from behind; a stair of a kerb; and passed out.
            double high=0,gap=0,sunk=0,fast=0,longest=0;
            foreach(double v in new[]{2.0,5,9,14})foreach(int way in new[]{0,1})
            {
                var b=Stand(all,way*8+2,way*1.3);double at=-2.7,pace=v,dt=1/120.0,fell=-1;var f=way==0?new TrafficVector(0,1):new TrafficVector(1,0);
                double Ground(double x,double z)=>x>3001?.13:0;var solids=new LivingBody.Solid[1];
                for(int i=0;i<120*14&&!b.Risen&&!b.Caught;i++)
                {
                    solids[0]=LivingBody.Car(new TrafficVector(3000,-2000)+f*at+f.Left*.2,f.Angle,f*pace,0,2.3,.92,0);at+=pace*dt;pace=Math.Max(0,pace-7*dt);b.Surround(solids);b.Step(dt,Ground);double t=i*dt;
                    if(b.Now==LivingBody.Mood.Rise){high=Math.Max(high,b.Height-Ground(b.Middle.X,b.Middle.Z));continue;}gap=Math.Max(gap,b.Gap());sunk=Math.Max(sunk,b.Sunk((x,z)=>Math.Min(Ground(x-.25,z),Ground(x,z))));for(int k=0;k<LivingBody.Parts;k++){var s=b.SpeedOf(k);Require(!float.IsNaN(s.x+s.y+s.z),"Numbers");fast=Math.Max(fast,s.magnitude/(v+4));}
                    if(b.Now==LivingBody.Mood.Fall&&fell<0)fell=t;if(b.Quiet&&t>2.5){longest=Math.Max(longest,t);b.Rise();}
                }
                Require(b.Risen||b.Caught,F($"Up again after {v} m/s"));Require(v<4||!b.Caught,F($"{v} m/s takes them off their feet"));
            }
            Require(high<.34,F($"Turns over on the ground, not in the air: {high*100:F0} cm"));Require(gap<.06,F($"Joints hold, {gap*100:F1} cm"));Require(sunk<.05,F($"Out of the ground, {sunk*100:F1} cm"));Require(fast<3,"Nothing is flung off, "+fast);
            var limp=Stand(all,5,0);limp.Out=true;for(int i=0;i<720;i++)limp.Step(1/120.0,Flat);Require(limp.Now==LivingBody.Mood.Lie&&limp.Height<.3f&&limp.Asleep,"Passed out: "+limp.Now+" "+limp.Height);
            // The picture begins as it was drawn and ends as the recording goes on.
            var c=Stand(all,3,0);var turns=new TownPeople.Turn[TownPeople.Bones];new FootPose(all,c.Who).Pose(.2,0,0,0,turns,out var hip);var was=TownPeople.Reach(c.Who,turns,hip,TownPeople.Bone.Head,out _);c.Show(1,3000,0,-2000,0,turns,out hip);double jump=(TownPeople.Reach(c.Who,turns,hip,TownPeople.Bone.Head,out _)-was).magnitude;Require(jump<.02,"Begins where it stood: "+jump);
            c.Topple();for(int i=0;i<1200&&!c.Quiet;i++)c.Step(1/120.0,Flat);c.Rise();for(int i=0;i<240&&!c.Risen;i++)c.Step(1/120.0,Flat);double worst=0;c.Show(1,c.Stand.X,0,c.Stand.Z,c.Heading,turns,out hip);var then=new Vector3[TownPeople.Bones];for(int k=0;k<then.Length;k++)then[k]=TownPeople.Reach(c.Who,turns,hip,(TownPeople.Bone)k,out _);
            all.Pose(c.Who,0,0,0,1,turns,out hip,TownPeople.Kind.Idle,true);for(int k=0;k<then.Length;k++)worst=Math.Max(worst,(TownPeople.Reach(c.Who,turns,hip,(TownPeople.Bone)k,out _)-then[k]).magnitude);Require(worst<.04,"Goes over into getting up: "+worst);
            var watch=System.Diagnostics.Stopwatch.StartNew();var d=Stand(all,3,0);d.Topple();for(int i=0;i<240;i++)d.Step(1/120.0,Flat);double cost=watch.Elapsed.TotalMilliseconds/240;
            Debug.Log(F($"VECTOR LAB LIVING BODY PASS | kept their feet{text} | joints {gap*100:F1} cm, ground {sunk*100:F1} cm, hips {high*100:F0} cm up while turning over, quiet after {longest:F1} s, {cost:F3} ms a tick"));
        }
        // Between a car that has come to a stand and a shop front nobody stays hanging, or upside down with the
        // legs against the wall: they slide down and come to lie.
        public static void Pinned()
        {
            var all=People();double longest=0,late=0,gap=0,sunk=0;string worst="",text="";
            foreach(double wall in new[]{.7,1.2})foreach(double room in new[]{.35,.6,.9})foreach(double v in new[]{4.0,6,9,11})foreach(int way in new[]{0,1,2})
            {
                var b=Stand(all,way*8+2,way==2?1.3:0);double end=-2000+wall,at=-2002.95,pace=v,dt=1/120.0,hangs=0,most=0,lain=0,lies=-1;var solids=new LivingBody.Solid[2];solids[1]=new LivingBody.Solid{X=3000,Z=end+.2,Low=0,High=3,HalfLength=6,HalfWidth=.2f};
                string name=F($"{v} m/s, wall {wall} m, room {room} m, {way}");
                for(int i=0;i<120*14&&lies<0;i++)
                {
                    double stop=end-room-2.3;at=Math.Min(stop,at+pace*dt);pace=at>=stop?0:Math.Max(0,pace-3*dt);solids[0]=LivingBody.Car(new TrafficVector(3000+(way==1?.6:0),at),Math.PI/2,new TrafficVector(0,pace),0,2.3,.92,0);b.Surround(solids);b.Step(dt,Flat);gap=Math.Max(gap,b.Gap());sunk=Math.Max(sunk,b.Sunk(Flat));
                    if(b.Caught)break;bool low=b.PartAt(LivingBody.Pelvis).y<.32f&&b.PartAt(LivingBody.Chest).y<.42f&&Math.Max(b.PartAt(LivingBody.LFoot).y,b.PartAt(LivingBody.RFoot).y)<.30f;
                    // While they fight for balance or curl up in pain they are not hanging.
                    if(b.Now==LivingBody.Mood.Reel||low||b.Now==LivingBody.Mood.Lie&&b.PartAt(LivingBody.Pelvis).y<.24f&&(lain+=dt)<2)hangs=0;else hangs+=dt;most=Math.Max(most,hangs);if(b.Quiet){if(!low)text+=" | "+name+" quiet but propped up";lies=i*dt;}
                }
                if(most>longest){longest=most;worst=name;}if(lies<0&&!b.Caught)text+=" | "+name+" never lies";late=Math.Max(late,lies);
            }
            Debug.Log(F($"Living body pinned: hanging {longest:F1} s at most ({worst}), quiet after {late:F1} s, joints {gap*100:F1} cm, ground {sunk*100:F1} cm{text}"));
            Require(text=="","Comes to lie"+text);Require(longest<LongestHang,F($"Slides down soon, {longest:F1} s at {worst}"));Require(gap<.06,F($"Joints hold, {gap*100:F1} cm"));Require(sunk<.05,F($"Out of the ground, {sunk*100:F1} cm"));
        }
        private const double LongestHang=4;
        public static void Foot()
        {
            var all=People();var who=all.People[3];string text="";
            foreach(double speed in new[]{.8,3,8,16})
            {
                var w=new FootWorld();var p=new FootPlayer(default,0);p.Flesh=(f,y)=>{var t=new TownPeople.Turn[TownPeople.Bones];new FootPose(all,who).Pose(f.Stride,f.Speed,0,f.Lying,t,out var hip);return new LivingBody(all,who,1,f.Position.X,double.IsNaN(y)?0:y,f.Position.Z,f.Heading,t,hip);};
                double at=-7,pace=speed,up=-1,step=0;var last=p.Position;
                for(int i=0;i<120*20;i++)
                {
                    if(p.Falls>0)pace=Math.Max(0,pace-7/120.0);else if(at>9)pace=0;at+=pace/120;w.Gather(p.Position,new FootWorld.Hull{At=new TrafficVector(0,at),Heading=Math.PI/2,HalfLength=2.45,HalfWidth=.96,Velocity=new TrafficVector(0,pace),Own=true});
                    p.Step(default,false,w);step=Math.Max(step,(p.Position-last).Length);last=p.Position;if(p.Falls>0&&up<0&&p.State==FootPlayer.Doing.Upright)up=i/120.0;
                }
                Require(p.Falls==(speed>FootPlayer.KnockSpeed?1:0),F($"{speed} m/s: {p.Falls} falls"));Require(p.State==FootPlayer.Doing.Upright&&p.Body==null&&p.Lying==0,F($"{speed} m/s: on their feet, {p.State}"));Require(!FootWorld.Touch(w.Car,p.Position,.2,out _,out _),"Beside the car");Require(step<.5,F($"{speed} m/s: no leap, {step:F2} m"));
                text+=F($" {speed} m/s {p.Position.Z:F1} m{(p.Staggers>0?" kept":"")}");
            }
            // Out cold until somebody wakes them.
            {var w=new FootWorld();var p=new FootPlayer(default,0);p.Flesh=(f,y)=>Stand(all,3,0,0,0);p.Knock(new TrafficVector(4,0),12);p.Out=true;for(int i=0;i<120*20;i++){w.Gather(p.Position,new FootWorld.Hull{At=new TrafficVector(90,90),HalfLength=2,HalfWidth=1});p.Step(default,false,w);}Require(p.State==FootPlayer.Doing.Down&&p.Lying==1,"Stays down");p.Wake();Require(p.State==FootPlayer.Doing.Upright&&p.Body==null,"Awake");}
            Debug.Log("VECTOR LAB LIVING BODY FOOT PASS |"+text);
        }
        public static void Town()
        {
            var all=People();var life=new CityLife(0,30,parked:false);string text="";
            CityLife.Person Free(){foreach(var q in life.People)if(q.Hurt==null&&q.Doing==CityLife.Doing.Walk&&q.Act==CityLife.Act.None&&q.Friend==null&&q.With==null&&q.Ride==null&&q.Bike==null&&!q.Within&&!q.Tours&&q.Cab==null)return q;return null;}
            foreach(double speed in new[]{3.0,8,14})
            {
                var p=Free();Require(p!=null,"Somebody in the street");p.Embody(all,all.People[p.Look%all.People.Length],1);life.Player.Position=p.Position+new TrafficVector(0,40);life.Strike(p,speed,1500);Require(p.Body!=null,"Has a body");double up=-1,leap=0;var was=p.Position;
                for(int i=0;i<40*40&&up<0;i++){life.Step();leap=Math.Max(leap,(p.Position-was).Length);was=p.Position;if(p.Doing!=CityLife.Doing.Down&&p.Doing!=CityLife.Doing.Rise)up=i*CityLife.Dt;}
                Require(up>0&&p.Body==null&&p.Lying==0,F($"{speed} m/s: up again, {p.Doing}"));Require(leap<.9,F($"{speed} m/s: no leap, {leap:F2} m"));text+=F($" {speed} m/s up after {up:F1} s;");
            }
            // The player runs into somebody.
            var one=Free();one.Embody(all,all.People[3],1);life.Player.Position=one.Position+new TrafficVector(0,40);var from=one.Position-TrafficVector.FromAngle(one.Heading);Require(life.Bump(one,TrafficVector.FromAngle(one.Heading)*2,from)&&one.Body!=null&&one.Hurt==null,"Bumped");double steady=-1;for(int i=0;i<1200&&steady<0;i++){life.Step();if(one.Body==null&&one.Doing!=CityLife.Doing.Rise&&one.Doing!=CityLife.Doing.Down)steady=i*CityLife.Dt;}Require(steady>.2,"Walks on");
            // Far away it stays the plain fall.
            var far=Free();far.Embody(all,all.People[3],1);life.Player.Position=far.Position+new TrafficVector(0,400);life.Strike(far,8,1500);Require(far.Body==null&&far.Doing==CityLife.Doing.Down,"Far away");
            Debug.Log("VECTOR LAB LIVING BODY TOWN PASS |"+text+F($" bumped, on after {steady:F1} s, {life.Staggers} kept their feet"));
        }
    }
}
#endif
