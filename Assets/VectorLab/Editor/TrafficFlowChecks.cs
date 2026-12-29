using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // How long the cars of the citizens stand, and why. Whoever stands is asked what they wait for, and so is that one, up to the one
    // at the head: a light, people, a bus at its stop, or nothing at all. VECTOR_LAB_SEED gives another town, to look at several.
    public static class TrafficFlowChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Flow: "+m);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly int Other=int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o)?o:0;
        private static readonly bool Loud=Environment.GetEnvironmentVariable("VECTOR_LAB_LOUD")!=null;
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}
        public enum Why { Signal, Queue, People, Stop, Yields, Full, Obstacle, Ring, Nothing }
        private static Why Reason(CityLife life,TrafficVehicle car,out TrafficVehicle head)
        {
            var world=life.World;head=car;for(int n=0;n<60;n++)
            {
                if(head.Walker)return Why.People;if(head.External)return Why.Obstacle;var d=head.Driver;if(d.Errand!=null&&d.Errand.Now!=TrafficErrand.Phase.Ahead)return Why.Stop;
                if(head.Speed>=.3)return Why.Queue;if(d.Yielding)return Why.People;
                switch(head.Wait)
                {
                    case WaitReason.Signal:return Why.Signal;
                    case WaitReason.ExitFull:if(head.WaitFor<0)return Why.Full;break;
                    case WaitReason.Occupied:case WaitReason.Priority:if(head.WaitFor<0||world.Vehicles[head.WaitFor].Speed>=.3||world.Vehicles[head.WaitFor].Walker)return Why.Yields;break;
                    case WaitReason.Leader:break;
                    // Standing first at the line before red they have not asked yet.
                    default:if(head.NextConnector>=0&&world.Arbiter.NeedsClaim(head.NextConnector)&&world.Arbiter.Color(head.NextConnector)!=SignalColor.Green&&world.Network.Intersections[world.Network.Lanes[head.NextConnector].Intersection].Control==IntersectionControl.Signal)return Why.Signal;return Why.Nothing;
                }
                if(head.WaitFor<0)return Why.Nothing;head=world.Vehicles[head.WaitFor];if(head==car)return Why.Ring;
            }
            return Why.Ring;
        }
        public static void Flow()=>Seoul(()=>
        {
            var life=new CityLife(seed:7+Other){Hour=14};life.Player.Position=new TrafficVector(4000,4000);var sum=new double[9];double all=0,longest=0;int needless=0,minute=0;var since=new Dictionary<int,double>();var told=new HashSet<int>();string where="";const double seconds=300;
            for(int k=0;k<seconds/CityLife.Dt;k++)
            {
                life.Step();if(k%20!=0)continue;
                foreach(var car in life.Cars)
                {
                    var b=car.Body;if(car.Hidden||car.Parked||car.Loose||b.External||b.Driver==null||b.Lane<0)continue;all+=.5;if(b.Speed>=.3||b.Aside||b.Driver.Errand!=null&&b.Driver.Errand.Now!=TrafficErrand.Phase.Ahead){since.Remove(b.Id);told.Remove(b.Id);continue;}
                    var why=Reason(life,b,out var head);sum[(int)why]+=.5;longest=Math.Max(longest,b.StoppedTime);if(b.StoppedTime>90&&told.Add(-1-b.Id))minute++;
                    if(why<Why.Obstacle){since.Remove(b.Id);continue;}if(!since.TryGetValue(b.Id,out double from)){since[b.Id]=life.World.Time;continue;}
                    if(life.World.Time-from>5&&told.Add(b.Id)){needless++;if(Loud||needless<=6)where+=F($"\n  {why} {b.Id} at {b.Position.X:F0} {b.Position.Z:F0} t={life.World.Time:F0} waits {b.Wait} for {b.WaitFor}, head {head.Id} {head.Wait} claim {head.Claim} next {head.NextConnector} lane {head.Lane} {head.LaneDistance:F0}/{(head.Lane<0?0:life.World.Network.Lanes[head.Lane].Length):F0} changing {head.Driver?.Changing}");}
                }
            }
            double still=0;string parts="";for(int i=0;i<sum.Length;i++){still+=sum[i];parts+=F($" {(Why)i} {sum[i]:F0}");}
            double idle=sum[(int)Why.Nothing]+sum[(int)Why.Ring]+sum[(int)Why.Obstacle];
            string what=F($"{all:F0} car-seconds, standing {still/all*100:F1} %:{parts}; without reason {idle:F0} car-s ({idle/all*100:F2} %), {needless} times longer than 5 s, {minute} stood over 90 s, longest {longest:F0} s, {life.World.Collisions} touches ({life.World.FirstCollision}), {life.World.DeadlocksFound} rings, {life.World.DeadlocksUnresolved} jams, mean {life.World.MeanSpeed*3.6:F1} km/h{where}");
            Debug.Log("VECTOR LAB TRAFFIC FLOW | seed "+(7+Other)+" | "+what);Require(life.World.Collisions==0,what);
        });
        // The player leaves the car where it is in the way. What do those behind it do, and after how long?
        private static readonly string[] Ways_={"one lane, middle","one lane, at the line","one lane, across the street","two lanes, middle","two lanes, at the line","two lanes, over both","on the crossing"};
        public static void Player()=>Seoul(()=>
        {
            string all="";int touches=0,stuck=0,done=0,tried=0;double horn=0,past=0;int horned=0,through=0;var net=new CityLife(0,0,1,false).World.Network;
            for(int way=0;way<Ways_.Length;way++)
            {
                var fit=new List<RoadLane>();foreach(var l in net.Lanes)
                {
                    if(l.IsConnector){if(way==6&&l.Turn==TurnKind.Straight&&l.Length>8&&net.Lanes[l.Predecessors[0]].Length>70)fit.Add(l);continue;}
                    if(l.Loops||l.Successors.Count==0||l.Length<75)continue;bool one=l.Left<0&&l.Right<0;if(way<3&&one&&Opposite(net,l)||way>=3&&way<6&&l.Left<0&&l.Right>=0&&net.Lanes[l.Right].Right<0)fit.Add(l);
                }
                if(fit.Count==0){all+=F($"\n  {Ways_[way]}: no such place");continue;}
                for(int n=0;n<2;n++)
                {
                    var l=fit[(n*fit.Count/2+Other*13+5)%fit.Count];var from=way==6?net.Lanes[l.Predecessors[0]]:l;double s=way==6?l.Length*.45:way==1||way==4?l.Length-7:l.Length*.6;var at=l.PointAt(s);var dir=l.DirectionAt(s);double heading=dir.Angle;
                    if(way==2){at+=dir.Left*1.6;heading+=Math.PI*.5;}else if(way==5){at+=dir.Left*-1.7;heading+=.9;}
                    var life=new CityLife(60,40,11+n+way*7+Other,false){Hour=14};life.Player.Position=at;life.Player.Heading=heading;life.Player.Speed=0;foreach(var car in life.Cars)if((car.Body.Position-at).Length<13)life.Stand(life.Cars.IndexOf(car),4000+way*20,4000,0);
                    // Nobody is sent into the place where somebody drives already.
                    double start=way==6?from.Length-14:s-24;foreach(var car in life.Cars)for(int c=0;c<3;c++)if(start-c*10>4&&(car.Body.Position-from.PointAt(start-c*10)).Length<9){life.Stand(life.Cars.IndexOf(car),4000+way*20,4100+n*20,0);break;}
                    var came=new List<TrafficVehicle>();for(int c=0;c<3;c++)if(start-c*10>4){came.Add(life.SendCar(from.Id,start-c*10,4,DriverPersonality.Random(new TrafficRandom(way*10+c+n*3+Other))).Body);}
                    double first=-1,clear=-1;int gone=0;int before=life.World.Collisions;double time=0;const double most=110;
                    for(int k=0;k<most/CityLife.Dt;k++){life.Step();time+=CityLife.Dt;if(k%8!=0)continue;gone=0;foreach(var b in came){if(first<0&&b.Horns>0)first=time;bool off=TrafficVector.Dot(b.Position-at,dir)>7||time>2&&((b.Position-at).Length>70||b.Lane>=0&&!b.External&&b.Speed>1&&b.Lane!=from.Id&&!b.Aside&&TrafficVector.Dot(b.Forward,dir)<.3&&(way!=6||b.Lane!=l.Id&&!net.Lanes[b.Lane].IsConnector));if(off){gone++;if(clear<0)clear=time;}}if(gone==came.Count)break;}
                    tried+=came.Count;done+=gone;stuck+=came.Count-gone;touches+=life.World.Collisions-before;if(first>=0){horn+=first;horned++;}if(clear>=0){past+=clear;through++;}
                    all+=F($"\n  {Ways_[way]} at {at.X:F0} {at.Z:F0}: horn after {first:F1} s, first gone after {clear:F1} s, {gone} of {came.Count} gone after {time:F0} s, touches {life.World.Collisions-before} {life.World.FirstCollision}");
                    if(gone<came.Count)foreach(var b in came)if(TrafficVector.Dot(b.Position-at,dir)<=7&&(b.Position-at).Length<70)all+=F($"\n      still there: {TrafficVector.Dot(b.Position-at,dir):F1} m on, {TrafficVector.Cross(dir,b.Position-at):F1} m aside, {b.StoppedTime:F0} s, {b.Wait} for {b.WaitFor}, lane {b.Lane}{(b.Lane==from.Id?" the same":"")} {b.Driver.State}");
                }
            }
            string what=F($"{done} of {tried} got away, {stuck} stuck, horn after {horn/Math.Max(1,horned):F1} s ({horned}), first away after {past/Math.Max(1,through):F1} s ({through}), {touches} touches{all}");Debug.Log("VECTOR LAB TRAFFIC PLAYER BLOCKS | "+what);Require(touches==0,what);
        });
        // Somebody on foot stands in the street and stays there: a horn, and then slowly round them, never nearer than an arm. Who has only just stopped is waited for.
        public static void Person()=>Seoul(()=>
        {
            string all="";int stuck=0,tried=0,touches=0;double least=99,soon=1e9;var net=new CityLife(0,0,1,false).World.Network;
            foreach(bool one in new[]{true,false})
            {
                var fit=new List<RoadLane>();foreach(var l in net.Lanes)if(!l.IsConnector&&!l.Loops&&l.Successors.Count>0&&l.Length>75&&l.Left<0&&(one?l.Right<0&&Opposite(net,l):l.Right>=0))fit.Add(l);if(fit.Count==0)continue;
                for(int n=0;n<4;n++)
                {
                    var l=fit[(n*fit.Count/4+Other*13+5)%fit.Count];double s=l.Length*.55;var dir=l.DirectionAt(s);var at=l.PointAt(s)+dir.Left*(n%2==0?0:1.3);var life=new CityLife(60,0,11+n+Other,false){Hour=14};life.Player.Position=new TrafficVector(4000,4000);
                    foreach(var car in life.Cars)if((car.Body.Position-at).Length<44)life.Stand(life.Cars.IndexOf(car),4000+n*20,4000+life.Cars.IndexOf(car)*9,0);var came=new List<TrafficVehicle>();for(int c=0;c<3&&s-26-c*10>4;c++)came.Add(life.SendCar(l.Id,s-26-c*10,5,DriverPersonality.Random(new TrafficRandom(c+n*3+Other))).Body);
                    int gone=0;double time=0,first=-1;for(int k=0;k<100/CityLife.Dt&&gone<came.Count;k++)
                    {
                        life.OnFoot(at,default);life.Step();time+=CityLife.Dt;gone=0;foreach(var b in came){var gap=at-b.Position;double ahead=Math.Abs(TrafficVector.Dot(gap,b.Forward))-b.Length*.5,side=Math.Abs(TrafficVector.Cross(b.Forward,gap))-b.Width*.5;double near=ahead>0&&side>0?Math.Sqrt(ahead*ahead+side*side):Math.Max(ahead,side);least=Math.Min(least,near);if(TrafficVector.Dot(b.Position-at,dir)>6||(b.Position-at).Length>60){gone++;if(first<0)first=time;}}
                    }
                    tried+=came.Count;stuck+=came.Count-gone;touches+=life.World.Collisions;if(first>=0)soon=Math.Min(soon,first);all+=F($"\n  {(one?"one lane":"more lanes")} at {at.X:F0} {at.Z:F0}: first past after {first:F0} s, {gone} of {came.Count} after {time:F0} s");
                    if(gone<came.Count)foreach(var b in came)all+=F($"\n    {(b.Position-at).Length:F1} m, {b.Speed:F1} m/s, {b.Wait} {b.WaitFor} {b.StoppedTime:F0} s {b.Driver.State}");
                }
            }
            string what=F($"{tried-stuck} of {tried} got past somebody who stands in the street, the first after {soon:F0} s, never nearer than {least:F2} m, {touches} touches{all}");Require(stuck*10<=tried&&least>.3&&touches==0,what);Debug.Log("VECTOR LAB TRAFFIC PERSON STANDS PASS | "+what);
        });
        private static bool Opposite(RoadNetwork net,RoadLane l){var p=l.PointAt(l.Length*.5);var d=l.DirectionAt(l.Length*.5);var q=p+d.Left*3.5;foreach(var o in net.Lanes)if(!o.IsConnector&&o!=l&&o.Near(q,1.5)&&TrafficVector.Dot(o.DirectionAt(o.Project(q,out _)),d)<-.9)return true;return false;}
    }
}
