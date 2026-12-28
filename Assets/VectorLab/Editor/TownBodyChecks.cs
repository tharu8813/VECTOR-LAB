using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The cars of the traffic near the player are the player's kind of car, driven with pedals and wheel.
    internal static class TownBodyChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Town bodies: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly RefinedSpatialDrivingSession.Input Still=new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f);
        private static (CityLife Life,RefinedSpatialDrivingSession Player) Town(int bodies,int cars=100,bool threads=true,int seed=7)
        {
            var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad();var field=SpatialCityScenery.CreateField();
            var player=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,obstacleField:field,movingSlots:6,experimentalAbs:true,experimentalTcs:true,car:CarSpec.Gourami);
            player.Rig.Solver.TrackProjectionEnergy=false;player.Rig.SteadyBody=player.Rig.HubsBend=true;player.Harm=new EngineHarm();player.Powertrain.RoadManners=true;player.RoadHandling=true;player.Powertrain.ForwardSpeedLimit=70;
            var life=new CityLife(cars,40,seed){Threads=threads};life.GiveBodies(road,field,bodies,true);return (life,player);
        }
        // One of them alone: goes where it is put, turns with it, gets away, holds a speed, and stops.
        public static void Alone()
        {
            var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad();var rig=new TownRig(road,SpatialCityScenery.CreateField());Require(rig.Ready,"Not ready: "+rig.Failure);
            string all="";
            var net=CityLife.Streets();var used=new List<RoadLane>();
            foreach(var l in net.Lanes)if(!l.IsConnector&&l.Length>110&&used.Count<3&&!used.Exists(u=>TrafficVector.Dot(u.DirectionAt(20),l.DirectionAt(20))>.9)&&(l.PointAt(100)-l.PointAt(5)-l.DirectionAt(5)*95).Length<.1)used.Add(l);
            foreach(var l in used)
            {
                var at=l.PointAt(12);double heading=l.DirectionAt(12).Angle;rig.Put(new CityLife.Car{Body=new TrafficVehicle()},at.X,0,at.Z,heading,10);
                Require(Math.Abs(Math.IEEERemainder(rig.Heading-heading,2*Math.PI))<.02&&Math.Abs(rig.Center.x-at.X)<.02&&Math.Abs(rig.Speed-10)<.3,"Put "+rig.Heading+" "+rig.Center+" "+rig.Speed);
                double height=rig.Center.y,sink=0;for(int t=0;t<240;t++){rig.Drive(new TrafficControl(0,(.12+BicycleModel.Resistance(10))/BicycleModel.DriveLimit(10),0));rig.Step();sink=Math.Max(sink,Math.Abs(rig.Center.y-height));}
                Require(rig.Failure==null,"Failed "+rig.Failure);double kept=rig.Speed,turned=Math.IEEERemainder(rig.Heading-heading,2*Math.PI);
                int stop=0;double before=rig.Speed;while(rig.Speed>.2&&stop<1200){rig.Drive(new TrafficControl(0,0,3/BicycleModel.MaxBrake));rig.Step();stop++;}
                double braking=before/(stop/120.0);
                for(int t=0;t<240;t++){rig.Drive(new TrafficControl(0,2/BicycleModel.DriveLimit(rig.Speed),0));rig.Step();}double away=rig.Speed/2;
                all+=F($" | 10 m/s kept {kept:F1}, turned {turned*57.3:F1} deg, bob {sink*100:F1} cm, asked 3 brakes {braking:F1}, asked 2 pulls {away:F1} m/s2");
                Require(Math.Abs(kept-10)<1.2&&Math.Abs(turned)<.03&&sink<.05&&braking>2.3&&braking<3.7&&away>1.4&&away<2.6&&!rig.Bent,all);rig.Settle();Require(rig.Ready,"Again");
            }
            Debug.Log("VECTOR LAB TOWN BODY PASS"+all);
        }
        // Traffic round a player who stands at the side of a street: with bodies it goes on as without.
        public static void Traffic()
        {
            // The bigger city needs more cars for as many to come by.
            var (life,player)=Town(8,SpatialCity.Seoul?340:170);Require(life.BodiesReady==8,"Ready "+life.BodiesReady+" "+life.BodyTrouble);
            // Beside the big crossing in the middle of the town.
            player.Put(new Vector3(SpatialCity.Seoul?4:11,.15f,-24),Math.PI/2,0);var seen=new HashSet<CityLife.Car>();double driven=0,seconds=0,worst=0,off=0;int most=0;var clock=new Stopwatch();long ticks=0;double slowest=0;string about="";
            // Who comes by in the first minute is left to chance: longer when few have.
            for(int t=0;t<120*70||t<120*160&&(seen.Count<10||most<4);t++)
            {
                clock.Restart();life.Before(player);player.Step(Still);life.After(player);double ms=clock.Elapsed.TotalMilliseconds;if(t>240){worst=Math.Max(worst,ms);slowest+=ms;ticks++;}
                if(t%30!=0)continue;most=Math.Max(most,life.Bodies.Count);
                foreach(var rig in life.Bodies)
                {
                    var car=rig.Car;if(car.Parked)continue;seen.Add(car);driven+=Math.Max(0,rig.Speed)*.25;seconds+=.25;
                    if(car.Loose&&about=="")about=F($"t={t/120.0:F0}: car {car.Body.Id} at {car.Body.Position.X:F0} {car.Body.Position.Z:F0} loose, blow {car.Blow:F0}, {car.Trouble}, lane {car.Body.Lane}, offset {car.Body.LaneOffset:F1}");
                    if(!car.Loose&&car.Body.Driver!=null&&!car.Body.Driver.Changing&&!car.Body.Driver.Passing&&car.Body.Driver.Errand==null)off=Math.Max(off,Math.Abs(car.Body.LaneOffset));
                }
            }
            string all=F($"{seen.Count} cars had a body, at most {most} at once, {driven/Math.Max(1,seconds):F1} m/s, farthest off the lane {off:F2} m, {life.World.Collisions} collisions, {life.Knocks} knocks, {slowest/ticks:F2} ms a tick, worst {worst:F1}");
            Debug.Log("TOWN "+all+" "+about+" "+life.World.FirstCollision+" "+life.BodyTrouble);
            Require(life.BodyTrouble==null,"Trouble "+life.BodyTrouble);Require(seen.Count>=10&&most>=4&&driven/seconds>2&&off<1.3&&life.Knocks==0,all+" "+about);
            Debug.Log("VECTOR LAB TOWN TRAFFIC BODIES PASS | "+all);
        }
        // What bodies cost beside the player's own car.
        public static void Cost()
        {
            string all="";var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad();var field=SpatialCityScenery.CreateField();var crew=new TownRig.Crew();
            var rigs=new List<TownRig>();for(int i=0;i<8;i++)rigs.Add(new TownRig(road,field));var lane=CityLife.Streets().Lanes[0];
            foreach(int n in new[]{1,2,4,6,8})
            {
                var some=rigs.GetRange(0,n);foreach(var rig in some)rig.Brake(1);var time=new Stopwatch();
                for(int t=0;t<300;t++){if(t==60)time.Restart();crew.Begin(some);crew.Finish();}
                all+=F($" {n}: {time.Elapsed.TotalMilliseconds/240:F2} ms");
            }
            Debug.Log("TOWN COST"+all);
        }
        // Into the back of a car: both are dented, nothing is lost, the other driver stops and goes on later.
        public static void Crash()
        {
            string all="";
            foreach(float speed in new[]{4f,14f})
            {
                var (life,player)=Town(4,60);CityLife.Car hit=null;
                // Somebody alone on a long straight lane.
                foreach(var car in life.Cars){if(car.Parked||car.Body.Driver==null)continue;hit=car;break;}
                RoadLane lane=null;foreach(var l in life.World.Network.Lanes)if(!l.IsConnector&&l.Length>120&&(lane==null||l.Length>lane.Length)&&l.DirectionAt(10).X==0)lane=l;
                foreach(var car in life.Cars)if(car!=hit&&!car.Parked&&car.Body.Lane==lane.Id)life.World.Return(car.Body,(lane.Id+1)%2==0?0:1,5);
                life.World.Return(hit.Body,lane.Id,60);hit.Before=hit.Body.Position;hit.HeadingBefore=hit.Body.Heading;
                var behind=lane.PointAt(60-11-speed*.6);player.Put(new Vector3((float)behind.X,0,(float)behind.Z),hit.Body.Heading,speed);
                float before=0,after=0,mine=0;double resumed=-1;int strike=-1;float dent=0;
                for(int t=0;t<120*30;t++)
                {
                    life.Before(player);player.Step(strike>=0||t>120*6?Still:new RefinedSpatialDrivingSession.Input(.25f,0f,0f,0f));life.After(player);
                    if(hit.Rig!=null&&strike<0&&hit.Loose){strike=t;before=player.ForwardSpeed;}
                    if(strike>=0&&t==strike+60&&hit.Rig!=null){after=(float)hit.Rig.Speed;mine=player.ForwardSpeed;}
                    if(hit.Rig!=null)dent=Math.Max(dent,hit.Rig.Pushed[1]);
                    if(strike>=0&&resumed<0&&!hit.Loose)resumed=(t-strike)/120.0;
                }
                string one=F($" | struck at {before:F1} m/s: theirs {after:F1}, mine {mine:F1} after half a second, rear pushed in {dent*100:F0} cm, bent {hit.Rig?.Bent} {hit.Crumpled}, {hit.Trouble}, on its way after {resumed:F1} s, {life.BodyTrouble}");all+=one;
                Require(strike>=0,"Never met"+one);
                if(speed<5)Require(resumed>2&&resumed<20&&dent<.12f,"A light knock"+one);
                else Require(after>2&&dent>.02f&&dent<.2f&&(hit.Rig==null?hit.Crumpled:hit.Rig.Bent),"A hard one"+one);
            }
            Debug.Log("VECTOR LAB TOWN CRASH BODIES PASS"+all);
        }
    }
}
