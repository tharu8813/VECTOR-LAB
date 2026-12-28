using System;
using System.Linq;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // Citizens towards somebody who lies in the street, towards the player on foot, in the rain and in narrow shops.
    public static class CitizenCareChecks
    {
        private const int Every=8;
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Citizens: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static CityLife Life(int seed,double hour){var life=new CityLife(60,440,seed);life.Player.Position=new TrafficVector(4000,4000);life.Hour=hour;return life;}
        private static bool Lies(CityLife.Person p)=>p.Doing==CityLife.Doing.Down||p.Doing==CityLife.Doing.Rise;
        private static bool Walks(CityLife.Person p)=>p.Doing==CityLife.Doing.Walk&&!p.Within&&p.Act==CityLife.Act.None&&p.Ride==null&&p.Bike==null&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)<-.6;
        private static CityLife.Person Some(CityLife life,int i,Func<CityLife.Person,bool> which)=>life.People.Where(p=>Walks(p)&&which(p)).OrderBy(p=>(p.Look*7919+i)%1009).FirstOrDefault();

        // Now and then somebody falls: the others walk round them, whoever is with them stays, and a stranger comes.
        public static void Fallen()
        {
            int falls=0,over=0,left=0,alone=0,helped=0;string where="";foreach(int seed in new[]{5,6})
            {
                var life=Life(seed,12);CityLife.Person down=null;bool near=false,watched=false;
                for(int i=0;i<40*150;i++)
                {
                    if(i%560==500)
                    {
                        bool pair=i/560%2==0;// Somebody whose companion is just crossing the street is left out: they come over first, and may be far by then.
                        bool By(CityLife.Person q)=>q!=null&&!q.Within&&q.Doing==CityLife.Doing.Walk;down=Some(life,i,p=>pair?By(p.With)||By(p.Friend):p.With==null&&p.Friend==null&&life.People.Count(q=>q!=p&&Walks(q)&&q.With==null&&q.Friend==null&&(q.Position-p.Position).Length<8)>1);
                        if(down!=null){falls++;near=false;watched=!pair;down.Doing=CityLife.Doing.Down;down.Since=0;down.Velocity=default;}
                    }
                    life.Step();if(down==null||i%Every!=0)continue;
                    if(!Lies(down)){if(watched){alone++;if(near)helped++;}var with=down.With??down.Friend;if(!watched&&with!=null&&(with.Position-down.Position).Length>4){left++;where+=F($" [left {life.People.ToList().IndexOf(down)} {life.People.ToList().IndexOf(with)} {with.Aim} {with.Act} {with.Doing} {down.Position.X:F0}/{down.Position.Z:F0} t{life.World.Time:F0}]");}down=null;continue;}
                    var way=TrafficVector.FromAngle(down.Heading);foreach(var p in life.People)
                    {
                        if(p==down||p.Within||Lies(p)||p.Act==CityLife.Act.Away||p.Doing==CityLife.Doing.Aboard)continue;var r=p.Position-down.Position;double d=(r-way*TrafficMath.Clamp(TrafficVector.Dot(r,way),0,1.6*down.Lying)).Length;
                        if(down.Since>1&&d<.3&&p.Velocity.Length>.3){over++;where+=F($" [over {p.Position.X:F0}/{p.Position.Z:F0} t{life.World.Time:F0}]");}if(d<1.7&&p.Velocity.Length<.3)near=true;
                    }
                }
            }
            string text=F($"{falls} falls: {over} moments over somebody lying, {left} companions gone, {helped} of {alone} strangers helped{where}");Debug.Log("CITIZENS | "+text);
            Require(falls>=14,"Enough fall: "+text);Require(over<=2,"Nobody walks over them: "+text);Require(left==0,"Companions stay: "+text);Require(alone>4&&helped>=alone*.7,"Somebody comes: "+text);Debug.Log("VECTOR LAB CITIZENS FALLEN PASS | "+text);
        }
        // The player walks straight on towards somebody, or stands in the way: they go round.
        public static void Player()
        {
            // Reverse motion must reach pedestrians even though the lane model clamps speed to zero.
            {
                var life=Life(5,14);
                for(int i=0;i<40;i++)life.Step();
                var walker=life.People.First(Walks);
                life.Player.Heading=0;
                life.Player.Position=walker.Position+new TrafficVector(2,0);
                life.SetPlayerSpeed(-4);
                life.Step();
                Require(walker.Doing==CityLife.Doing.Down&&walker.Velocity.X<0,"Reverse contact follows the car's motion");
                life.SetPlayerSpeed(-4);
                Require(life.Player.Speed==0&&life.Player.Acceleration==0,"Steady reverse does not brake every tick");
                life.SetPlayerSpeed(3);
                Require(life.Player.Speed==3,"Drive resumes after reverse");
            }
            int met=0,touched=0,stuck=0;double least=9;string where="";foreach(int seed in new[]{5,8})
            {
                var life=Life(seed,14);CityLife.Person p=null;TrafficVector you=default,way=default;double still=0,near=9;bool stands=false;
                for(int i=0;i<40*150;i++)
                {
                    if(i>400&&i%320==0)
                    {
                        if(p!=null){met++;if(near<.47){touched++;where+=F($" [{(stands?"stands":"comes")} {near:F2} {you.X:F0}/{you.Z:F0}]");}if(still>3)stuck++;least=Math.Min(least,near);}
                        stands=i/320%2==0;p=Some(life,i,q=>q.With==null&&q.Friend==null&&q.Velocity.Length>.9);near=9;still=0;if(p!=null){way=p.Velocity.Normalized;you=p.Position+way*7;if(SpatialCity.Curb(you.X,you.Z,out _,out _)>-.6)p=null;}
                    }
                    if(p==null){life.OffFoot();life.Step();continue;}
                    var pace=stands?default:way*-1.4;var to=you+pace*CityLife.Dt;if(SpatialCity.Curb(to.X,to.Z,out _,out _)>-.5)pace=default;you+=pace*CityLife.Dt;life.OnFoot(you,pace);life.Step();
                    double d=(p.Position-you).Length;near=Math.Min(near,d);if(d<2.5&&p.Act==CityLife.Act.None&&p.Doing==CityLife.Doing.Walk&&p.Velocity.Length<.2)still+=CityLife.Dt;
                }
            }
            string text=F($"{met} met the player: {touched} touched, {stuck} got stuck, nearest {least:F2} m{where}");Debug.Log("CITIZENS | "+text);
            Require(met>=20,"Enough meet: "+text);Require(touched<=met/10&&stuck==0,"They go round the player: "+text);Debug.Log("VECTOR LAB CITIZENS PLAYER PASS | "+text);
        }
        // Shop doors stay free: nobody stands in one for long, and nobody walks round and round before it.
        public static void Doors()
        {
            int stood=0,held=0;double overlap=0,inside=0;string where="";foreach(int seed in new[]{5,8})
            {
                var life=Life(seed,12);var doors=SpatialCityPlaces.All.Where(q=>q.Kind==SpatialCityPlaces.Kind.Shop&&q.Room!=null).Select(q=>(At:new TrafficVector(q.At.x,q.At.z),In:new TrafficVector(q.In.x,q.In.z))).ToArray();
                var near=new int[life.People.Count];var still=new double[near.Length];var about=new double[near.Length];for(int k=0;k<near.Length;k++)near[k]=-1;
                for(int i=0;i<40*200;i++)
                {
                    life.Step();if(i<400||i%Every!=0)continue;const double each=Every*CityLife.Dt;
                    for(int k=0;k<near.Length;k++)
                    {
                        var p=life.People[k];int at=-1;if(p.Doing==CityLife.Doing.Walk&&p.Act!=CityLife.Act.Away)for(int j=0;j<doors.Length&&at<0;j++)if((p.Position-doors[j].At).SquareLength<9){var a=doors[j].At;var l=doors[j].In-a;double u=TrafficMath.Clamp(TrafficVector.Dot(p.Position-a,l)/l.SquareLength,0,1);if((p.Position-a-l*u).Length<1.1)at=j;}
                        if(at<0||at!=near[k]){near[k]=at;still[k]=about[k]=0;if(at<0)continue;}
                        inside+=each;var from=doors[at].At;var way=doors[at].In-from;double along=TrafficMath.Clamp(TrafficVector.Dot(p.Position-from,way)/way.SquareLength,0,1);bool amid=(p.Position-from-way*along).Length<.5;
                        if(amid&&p.Velocity.Length<.2){still[k]+=each;if(still[k]>=6&&still[k]<6+each){stood++;where+=F($" [stands {p.Act} {p.Position.X:F1}/{p.Position.Z:F1} t{life.World.Time:F0}]");}}else still[k]=0;
                        if(p.Act!=CityLife.Act.None)about[k]=0;else if(p.Friend==null&&p.With==null&&p.Velocity.Length>.3){about[k]+=each;if(about[k]>=9&&about[k]<9+each){held++;where+=F($" [circles {k} {p.Aim} {(p.Bike!=null?"bike ":"")}{p.Position.X:F1}/{p.Position.Z:F1} t{life.World.Time:F0}]");}}
                        if(!p.Within&&p.With!=null&&!p.With.Within&&(p.With.Position-p.Position).Length<.38)overlap+=each;
                    }
                }
            }
            string text=F($"{inside/60:F0} min in doors: {stood} stood in one for 6 s, {held} went round before one, {overlap:F1} s of pairs in one another{(where.Length>700?where.Substring(0,700):where)}");Debug.Log("CITIZENS | "+text);
            Require(inside>120&&stood<=8&&held==0,"The doors are free: "+text);Require(overlap<=4,"One after the other: "+text);Debug.Log("VECTOR LAB CITIZENS DOORS PASS | "+text);
        }
        // It begins to rain as soon as somebody sits outside: nobody stays on a bench. In shops, bars and restaurants two are never in one place.
        public static void Rain()
        {
            var life=Life(5,13);int before=0,inside=0,left=0,rain=-1;double shared=0;string where="";
            for(int i=0;i<40*210;i++)
            {
                if(rain<0&&i>=40*100&&i<40*190){before=life.People.Count(p=>p.Act==CityLife.Act.Sit);if(before>0||i==40*190-1){rain=i;life.Wetness=1;}}life.Step();if(rain>=0&&i==rain+40*6)left=life.People.Count(p=>p.Act==CityLife.Act.Sit);if(i<400||i%Every!=0)continue;
                var all=life.People.Where(p=>p.Within&&p.Act!=CityLife.Act.Away&&p.Seat<=0).ToList();inside+=all.Count;
                for(int a=0;a<all.Count;a++)for(int b=a+1;b<all.Count;b++)if((all[a].Position-all[b].Position).Length<.3&&Math.Abs(all[a].Depth-all[b].Depth)<1){shared+=Every*CityLife.Dt;if(where.Length<300)where+=F($" [{all[a].Act}/{all[b].Act} {all[a].Position.X:F1}/{all[a].Position.Z:F1} t{life.World.Time:F0}]");}
            }
            string text=F($"{before} on benches, {left} of them 6 s into the rain; {inside*Every*CityLife.Dt/60:F0} min of standing and walking indoors, {shared:F1} s of it in one another{where}");Debug.Log("CITIZENS | "+text);
            Require(before>0&&left==0,"Up from the benches: "+text);Require(shared<=1.5,"Room for everybody: "+text);Debug.Log("VECTOR LAB CITIZENS RAIN PASS | "+text);
        }
    }
}
