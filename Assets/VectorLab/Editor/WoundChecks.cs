#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Hurt by how hard the blow was, slower by how much it hurts, better by rest up to where a doctor is needed.
    public static class WoundChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Wounds: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Rules()
        {
            double last=0;foreach(double v in new[]{1.3,3,5.5,8.3,11,13.9}){double l=Wounds.Loss(v,1400);Require(l>last,"Faster hurts more at "+v);Require(Wounds.Loss(v,2500)>=l&&Wounds.Loss(v,900)<=l,"Heavier hurts more at "+v);last=l;}
            Wounds.Grade After(double kmh){var w=new Wounds();return w.Strike(Wounds.Loss(kmh/3.6,1400));}
            Require(After(5)==Wounds.Grade.Light&&After(15)==Wounds.Grade.Light&&After(30)==Wounds.Grade.Middle&&After(40)==Wounds.Grade.Heavy&&After(52)==Wounds.Grade.Out,F($"Grades: {After(5)} {After(15)} {After(30)} {After(40)} {After(52)}"));
            // A bruise passes; more than that stays until somebody treats it.
            var a=new Wounds();a.Strike(20);double s=0;while(a.Step(.1,true)&&s<900)s+=.1;Require(s>20&&s<90,"A bruise passes in "+s+" s");
            var b=new Wounds();b.Strike(50);for(int i=0;i<9000;i++)b.Step(.1,true);Require(b.Now==Wounds.Grade.Middle&&!b.Runs&&b.Health>64,"Wants a doctor: "+b.Health);b.Medicine();for(int i=0;i<900;i++)b.Step(.1,true);Require(b.Health==100&&b.Limp==0,"Medicine: "+b.Health);
            var c=new Wounds();c.Strike(80);c.Medicine();for(int i=0;i<9000;i++)c.Step(.1,true);Require(c.Now==Wounds.Grade.Middle,"Medicine alone does not do for a bad one: "+c.Health);c.Treat(75);Require(c.Runs,"Treated");
            var d=new Wounds();d.Strike(500);d.Medicine();d.Rest(50);for(int i=0;i<900;i++)d.Step(.1,true);Require(d.Now==Wounds.Grade.Out,"Nobody comes to by waiting");d.Treat(50);Require(d.Now==Wounds.Grade.Middle&&d.Most==100,"Found and treated");
            var e=new Wounds();e.Strike(500,CityLife.Least,true);Require(e.Now==Wounds.Grade.Heavy&&e.Most==100,"The people of the town never pass out");
        }
        // The player with a hurt leg: slower, uneven, no running, and as fast as ever once it is well.
        private static string Walks()
        {
            var car=new FootWorld.Hull{At=new TrafficVector(900,900),HalfLength=2,HalfWidth=1};var w=new FootWorld();string text="";double before=9;
            foreach(double health in new[]{100.0,80,50,15})
            {
                var hurt=new Wounds();hurt.Strike(100-health);var p=new FootPlayer(default,0){Limp=hurt.Limp,Lame=!hurt.Runs};double low=9,high=0,sum=0;int n=0;
                for(int i=0;i<960;i++){w.Gather(p.Position,car);p.Step(new TrafficVector(1,0),true,w);if(i<480)continue;low=Math.Min(low,p.Speed);high=Math.Max(high,p.Speed);sum+=p.Speed;n++;}
                double pace=sum/n;Require(pace<before,"Slower with "+health);Require(health<65?pace<2&&pace>.6:pace>3,F($"Pace {pace:F2} with {health}"));Require(health>90||(high-low)/pace>.05,"Uneven steps with "+health);before=pace;text+=F($" {health:F0}%: {pace:F2} m/s ({low:F2} to {high:F2})");
            }
            // Out cold until somebody wakes them.
            var o=new FootPlayer(default,0);o.Knock(new TrafficVector(3,0),20);o.Out=true;for(int i=0;i<120*40;i++){w.Gather(o.Position,car);o.Step(new TrafficVector(1,0),true,w);}Require(o.State==FootPlayer.Doing.Down,"Stays down");o.Wake();for(int i=0;i<240;i++){w.Gather(o.Position,car);o.Step(new TrafficVector(1,0),false,w);}Require(o.State==FootPlayer.Doing.Upright&&o.Speed>1.8,"Walks again");
            return text;
        }
        // The limping body: feet where the walk has them, a dip and a lean over the hurt leg, a hand that reaches the thigh.
        private static string Body()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));string text="";
            foreach(int number in new[]{3,10})foreach(int side in new[]{1,-1})
            {
                var who=all.People[number];var pose=new FootPose(all,who);var t=new TownPeople.Turn[TownPeople.Bones];double off=0,hand=0,on=0,over=0;int n=0;float low=9,high=-9;
                for(int i=0;i<48;i++)
                {
                    double stride=i/48.0;pose.Pose(stride,1.1,0,0,t,out var hip);pose.Feet(t,hip,out var l,out var r);float tall=hip.y;var chest=pose.Joint(t,hip,TownPeople.Bone.Head);
                    pose.Limp(t,ref hip,stride,1.1,1,side,true);pose.Feet(t,hip,out var a,out var b);off=Math.Max(off,Math.Max((a-l).magnitude,(b-r).magnitude));low=Math.Min(low,hip.y-tall);high=Math.Max(high,hip.y-tall);
                    // Over the leg that stands: at the middle of the hurt step the other foot is in the air.
                    if(Wounds.Sway(stride,side)>.8){on+=side>0?l.y-r.y:r.y-l.y;over+=side*(pose.Joint(t,hip,TownPeople.Bone.Head).x-chest.x);n++;}
                    var thigh=pose.Joint(t,hip,side>0?TownPeople.Bone.RightThigh:TownPeople.Bone.LeftThigh);var knee=pose.Joint(t,hip,(TownPeople.Bone)((int)(side>0?TownPeople.Bone.RightThigh:TownPeople.Bone.LeftThigh)+1));
                    hand=Math.Max(hand,(pose.Joint(t,hip,side>0?TownPeople.Bone.RightHand:TownPeople.Bone.LeftHand)-(thigh+(knee-thigh)*.42f)).magnitude);
                }
                text+=F($" | {number}/{side}: feet {off*100:F1} cm, dips {low*100:F1} to {high*100:F1} cm, other foot {on/n*100:F1} cm up, leans {over/n*100:F1} cm, hand {hand*100:F0} cm from the thigh");
                Require(off<.03,"The feet stay"+text);Require(low<-.04&&high>-.03,"Dips"+text);Require(on/n>.02,"Carried by the hurt leg"+text);Require(over/n>.03,"Leans over it"+text);Require(hand<.25,"Holds the thigh"+text);
            }
            return text;
        }
        // People of the town: knocked down by a car in the street, up again, slow and lame, and well again in the end.
        private static string Town()
        {
            var life=new CityLife(0,30,parked:false);life.Player.Position=new TrafficVector(4000,4000);string text="";
            foreach(double speed in new[]{3.0,8,14})
            {
                CityLife.Person p=null;foreach(var q in life.People)if(q.Hurt==null&&q.Doing==CityLife.Doing.Walk&&q.Act==CityLife.Act.None&&q.Friend==null&&q.With==null&&q.Ride==null){p=q;break;}
                double own=p.Pace;life.Strike(p,speed,1500);double up=0,talks=0,fast=0,well=0;double limp=p.Hurt.Limp;
                for(double t=0;t<1200&&p.Hurt!=null;t+=CityLife.Dt)
                {
                    life.Step();bool lies=p.Doing==CityLife.Doing.Down||p.Doing==CityLife.Doing.Rise;if(lies)up=t;if(p.SpeaksUntil>life.World.Time&&!lies)talks+=CityLife.Dt;if(!lies&&t<up+25)fast=Math.Max(fast,p.Velocity.Length);well=t;
                }
                Require(p.Hurt==null&&p.Pace==own,F($"Well again after {speed}"));Require(up<30,"Up again after "+up);if(speed>5)Require(fast<2.2,F($"Lame after {speed}: {fast:F2} m/s"));if(speed<5)Require(talks>2,"Has something to say: "+talks);
                text+=F($" | {speed} m/s: limp {limp:F2}, up after {up:F0} s, then at most {fast:F2} m/s, says so for {talks:F0} s, well after {well:F0} s");
            }
            return text;
        }
        // The words before the game: only somebody who had the time to read them gets past, and they say what they have to.
        private static void Warning()
        {
            var w=new StartWarning();w.Step(9,true);Require(!w.Shown&&!w.Read,"Not before it begins");w.Begin();w.Step(30,true);Require(!w.Read&&w.Since<=.11f,"One long frame is not reading");for(int i=0;i<20;i++)w.Step(.1f,true);Require(!w.Read,"Not too soon");for(int i=0;i<30;i++)w.Step(.1f,false);Require(w.Ready&&!w.Read&&w.Seen==1,"Waits for a word");w.Step(.1f,true);Require(w.Read&&!w.Done,"Fades");for(int i=0;i<9;i++)w.Step(.1f,false);Require(w.Done&&!w.Shown&&w.Seen==0,"Gone");
            string all="";for(int i=0;i<StartWarning.Parts;i++)all+=StartWarning.Heading(i,true)+StartWarning.Text(i,true);foreach(string word in new[]{"교통사고 묘사","트라우마","자제","현실과 많이 다릅니다","따라 하지"})Require(all.Contains(word),"Says "+word);
        }
        public static void Run()
        {
            Rules();Warning();string text=Walks()+Body()+Town();Debug.Log("VECTOR LAB WOUNDS PASS |"+text);
        }
    }
}
#endif
