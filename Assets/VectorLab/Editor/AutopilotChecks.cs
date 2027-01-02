#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The player's own car, with its real body, drives itself through Seoul.
    public static class AutopilotChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Autopilot: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}
        private static readonly bool Trace=Environment.GetEnvironmentVariable("PILOT_TRACE")=="1";
        private sealed class Drive_
        {
            public CityLife Life;public RefinedSpatialDrivingSession Car;public double Way,Seconds,Top,Side,Stood,LongestStand;public int Reds,Touches,Fallen;public string About="",SideAt="";private int lane=-1;private readonly HashSet<int> touched=new HashSet<int>();
            public TrafficVehicle Me=>Life.Player;
            public void Step(double seconds,Func<bool> until=null)
            {
                for(int t=0;t<seconds*120;t++)
                {
                    Life.Before(Car);var p=Life.PilotOn?Life.PilotPedals(Car):(0f,0f,1f,0f);Car.Step(new RefinedSpatialDrivingSession.Input(p.Item1,p.Item2,p.Item3,p.Item4));Life.After(Car);Seconds+=1/120.0;double v=Car.ForwardSpeed;Way+=Math.Abs(v)/120;Top=Math.Max(Top,v);
                    Stood=v<.2?Stood+1/120.0:0;if(Stood>LongestStand){LongestStand=Stood;if(Stood>20)About=F($"stands {Stood:F0} s at {Me.Position.X:F0} {Me.Position.Z:F0}: {Me.Wait} {Me.WaitFor} {Me.Driver?.State}");}
                    if(Trace&&t%1200==0)Console.WriteLine(F($"{Seconds:F0} s: {Me.Position.X:F0} {Me.Position.Z:F0} lane {Me.Lane} at {Me.LaneDistance:F0} of {(Me.Lane<0?0:Life.World.Network.Lanes[Me.Lane].Length):F0} off {Me.LaneOffset:F1} {v*3.6:F0} km/h fixed {Me.Driver?.FixedDestination} dest {Me.Driver?.Destination} {Life.PilotState} {Me.Driver?.Errand?.Now} {Me.Wait} {Me.WaitFor} touches {Touches}"));if(until!=null&&!Life.PilotOn&&until())return;if(t%3!=0||!Life.PilotOn)continue;var net=Life.World.Network;if(Me.Lane!=lane&&Me.Lane>=0){var l=net.Lanes[Me.Lane];if(l.IsConnector&&l.Turn!=TurnKind.Right&&net.Intersections[l.Intersection].Control==IntersectionControl.Signal&&Life.World.Arbiter.Color(l.Id)==SignalColor.Red)Reds++;lane=Me.Lane;}
                    if(!Me.Driver.OffRoad&&Me.Lane>=0&&!net.Lanes[Me.Lane].IsConnector&&Math.Abs(Me.LaneOffset)>Side){Side=Math.Abs(Me.LaneOffset);if(Side>1)SideAt=F($" at {Me.Position.X:F0} {Me.Position.Z:F0}, {v*3.6:F0} km/h, {Me.LaneDistance:F0} of {net.Lanes[Me.Lane].Length:F0} m, {Me.Driver.State}");}
                    foreach(var o in Life.Cars)if(!o.Hidden&&TrafficVehicle.Overlap(Me,o.Body)&&touched.Add(o.Body.Id)){Touches++;About+=F($" touches {o.Kind} {o.Body.Id} at {Me.Position.X:F0} {Me.Position.Z:F0}, {v*3.6:F0} km/h, the other {o.Body.Speed*3.6:F0}, loose {o.Loose}, {Me.Driver.State};");}
                    if(until!=null&&until())return;
                }
            }
            public override string ToString()=>F($"{Way:F0} m in {Seconds:F0} s, up to {Top*3.6:F0} km/h, {Side:F2} m beside the middle of the lane{SideAt}, stood {LongestStand:F0} s at the longest, {Reds} red lights, {Touches} touches, {Life.Fallen-Fallen} knocked over{(About==""?"":" | "+About)}");
        }
        private static VehicleLimits Can(RefinedSpatialDrivingSession car)=>CityLife.Limits(car.Car);
        // On a lane, so many metres along it and beside it.
        private static Drive_ Begin(int seed,double x,double z,double aside=0,double length=90,string spec="Gourami",int cars=-1)
        {
            var life=cars<0?new CityLife(seed:seed):new CityLife(cars,0,seed);RoadLane best=null;double least=1e9,at=0;foreach(var l in life.World.Network.Lanes){if(l.IsConnector||l.Length<length||l.Right>=0)continue;double s=TrafficMath.Clamp(l.Project(new TrafficVector(x,z),out _),25,l.Length-50),d=(l.PointAt(s)-new TrafficVector(x,z)).Length;if(d<least){least=d;best=l;at=s;}}
            var car=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),breakable:true,obstacleField:SpatialCityScenery.CreateField(),movingSlots:6,experimentalAbs:true,experimentalTcs:true,car:CarSpec.For(spec));
            car.Powertrain.RoadManners=true;car.RoadHandling=true;car.Powertrain.ForwardSpeedLimit=70;var p=best.PointAt(at)+best.DirectionAt(at).Left*aside;
            // Whoever stands there already makes room.
            car.Put(new Vector3((float)p.X,.15f+(float)SpatialCity.Height(p.X,p.Z,out _,out _),(float)p.Z),best.DirectionAt(at).Angle,0);var d_=new Drive_{Life=life,Car=car};life.Player.Position=p;life.Player.Heading=best.DirectionAt(at).Angle;foreach(var o in life.Cars)if((o.Body.Position-p).Length<9&&!o.Parked)life.ClearsAway(o);d_.Step(.6);d_.Fallen=life.Fallen;d_.Way=d_.Seconds=d_.LongestStand=0;return d_;
        }
        // Along the road without a place to go to, for three minutes, at several places and in several cars.
        private static void Road(string spec,params (int Seed,double X,double Z)[] from)=>Seoul(()=>
        {
            string all="";foreach(var (seed,x,z) in from)
            {
                var d=Begin(seed,x,z,spec:spec);Require(d.Life.PilotStarts(Can(d.Car),seed),"Does not start: "+d.Life.PilotSays);d.Step(180,()=>!d.Life.PilotOn);all+=" || "+d;
                Require(d.Life.PilotOn,"Gave up: "+d.Life.PilotSays+all);Require(d.Touches==0&&d.Life.Fallen==d.Fallen,"Touches somebody"+all);Require(d.Reds==0,"Over a red light"+all);
                // The longest red in the city lasts 92 s: who meets it comes less far.
                Require(d.Way>(d.LongestStand<70?700:560)&&d.Side<1.1&&d.LongestStand<95,all);
            }
            Console.WriteLine("VECTOR LAB AUTOPILOT ROAD PASS | "+spec+all);
        });
        public static void Along()=>Road("Gourami",(3,40,-60),(4,-320,200));
        public static void AlongOthers()=>Road("Sedan",(5,300,-250),(6,-60,420));
        // To places, one after the other, and stops there beside the kerb.
        private static void Places(int seed,params (double X,double Z)[] to)=>Seoul(()=>
        {
            var d=Begin(seed,to[0].X,to[0].Z);string all="";for(int i=1;i<to.Length;i++)
            {
                var goal=new TrafficVector(to[i].X,to[i].Z);Require(d.Life.PilotStarts(Can(d.Car),seed+i)&&d.Life.PilotTo(goal),"Does not start: "+d.Life.PilotSays+all);double from=d.Seconds,way=d.Way;d.Step(420,()=>!d.Life.PilotOn);double off=(d.Me.Position-goal).Length;all+=F($" | {off:F0} m from it after {d.Seconds-from:F0} s and {d.Way-way:F0} m, {d.Life.PilotSays}");
                Require(d.Life.PilotThere&&d.Life.PilotSays==CityLife.PilotWord.There&&off<75,"Not there"+all+" | "+d);Require(Math.Abs(d.Car.ForwardSpeed)<.5,"Still moves");d.Step(3);
            }
            Require(d.Touches==0&&d.Life.Fallen==d.Fallen&&d.Reds==0,"Touches somebody: "+d+all);Console.WriteLine("VECTOR LAB AUTOPILOT PLACES PASS"+all+" | "+d);
        });
        public static void To()=>Places(3,(40,-60),(-180,150),(260,40));
        public static void ToOthers()=>Places(4,(-320,200),(120,380),(-60,-250));
        // Out of the city, in parts that can run beside each other: to the circuit; from there to the proving ground and on to a village; over the long bridge to the airport; and from its doors to the car park.
        public static void Country()=>Places(5,(2720,110),(OuterLand.CircuitX+140,OuterLand.CircuitZ-540));
        public static void Village()=>Places(5,(OuterLand.CircuitX+140,OuterLand.CircuitZ-540),(OuterLand.ProvingX,OuterLand.ProvingZ+644),(OuterLand.PineX,OuterLand.PineZ));
        public static void Airport()=>Places(6,(-900,110),(-5262+OuterLand.AirportShiftX,OuterLand.AirportShiftZ));
        public static void CarPark()=>Places(6,(-5262+OuterLand.AirportShiftX,OuterLand.AirportShiftZ),(-5040+OuterLand.AirportShiftX,300+OuterLand.AirportShiftZ));
        // Another place while it drives, then none.
        public static void Changes()=>Seoul(()=>
        {
            var d=Begin(8,40,-60);Require(d.Life.PilotStarts(Can(d.Car))&&d.Life.PilotTo(new TrafficVector(-300,250)),"Start");d.Step(15);var goal=new TrafficVector(150,170);Require(d.Life.PilotTo(goal)&&d.Life.PilotGoal.Value.X==150,"Another place");d.Step(360,()=>!d.Life.PilotOn);
            Require(d.Life.PilotThere&&(d.Me.Position-goal).Length<75,F($"Ends {(d.Me.Position-goal).Length:F0} m from the other place, {d.Life.PilotSays}, {d}"));Require(d.Life.PilotStarts(Can(d.Car))&&d.Life.PilotTo(goal+new TrafficVector(400,0))&&d.Life.PilotTo(null),"Off again");double way=d.Way;d.Step(60);Require(d.Life.PilotOn&&d.Way-way>150&&!d.Life.PilotGoal.HasValue,"Goes on along the road: "+d);
            Console.WriteLine("VECTOR LAB AUTOPILOT CHANGES PASS | "+d);
        });
        // As fast as it is told, and no faster than allowed when it is told nothing.
        public static void Speeds()=>Seoul(()=>
        {
            string all="";RoadLane l=null;foreach(var q in CityLife.Streets().Lanes)if(!q.IsConnector&&q.Right<0&&(l==null||q.Length>l.Length))l=q;var at=l.PointAt(l.Length*.1);
            foreach(int kmh in new[]{20,0,60})
            {
                var d=Begin(2,at.X,at.Z,length:l.Length-1,cars:0);d.Life.PilotPace=kmh/3.6;Require(d.Life.PilotStarts(Can(d.Car)),"Start");double limit=d.Life.PilotLimit*3.6;d.Step(kmh==20?10:22);double got=d.Car.ForwardSpeed*3.6,wish=kmh>0?kmh:limit;all+=F($" | asked {kmh}, allowed {limit:F0}: {got:F0}, top {d.Top*3.6:F0}");Require(Math.Abs(d.Top*3.6-wish)<wish*.08+2,all);
                if(kmh==20){d.Life.PilotPace=(20+30)/3.6;d.Step(20);all+=F($", then 50: {d.Top*3.6:F0}");Require(Math.Abs(d.Top*3.6-50)<5,all);}
            }
            Console.WriteLine("VECTOR LAB AUTOPILOT SPEEDS PASS"+all);
        });
        // Out from the kerb, round a car that stands, and not on from where no road is.
        public static void Kerb()=>Seoul(()=>
        {
            var d=Begin(9,-320,200,-1.9);Require(d.Life.PilotStarts(Can(d.Car)),"From the kerb: "+d.Life.PilotSays);d.Step(40);Require(d.Life.PilotOn&&d.Way>60&&d.Touches==0,"Pulls out: "+d.Life.PilotSays+" "+d);d.Life.PilotStops();Require(!d.Life.PilotOn&&d.Me.External&&d.Me.Driver==null,"Lets go");
            var far=Begin(9,-320,200,0,cars:20);far.Life.Player.Heading+=Math.PI;Require(!far.Life.PilotStarts(Can(far.Car))&&(far.Life.PilotSays==CityLife.PilotWord.Askew||far.Life.PilotSays==CityLife.PilotWord.NoRoad),"Against the traffic: "+far.Life.PilotSays);far.Life.Player.Position=new TrafficVector(99999,0);Require(!far.Life.PilotStarts(Can(far.Car))&&far.Life.PilotSays==CityLife.PilotWord.NoRoad,"Where no road is");
            // Somebody has broken down in its lane.
            var r=Begin(12,40,-60,cars:40);var ahead=r.Me.Position+r.Me.Forward*45;r.Life.Stand(5,ahead.X,ahead.Z,r.Me.Heading);Require(r.Life.PilotStarts(Can(r.Car)),"Start");r.Step(75);var past=TrafficVector.Dot(r.Me.Position-ahead,r.Me.Forward);Require(r.Life.PilotOn&&r.Way>90&&r.Touches==0,F($"Round it: {r.Life.PilotSays} {r}"));
            Console.WriteLine("VECTOR LAB AUTOPILOT KERB PASS | "+d+" | round a wreck "+r);
        });
    }
}
#endif
