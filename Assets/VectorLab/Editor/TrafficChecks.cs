using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // Headless checks of the civilian traffic AI on hand-made roads, with a light
    // bicycle car. They say nothing about the soft-body player car.
    public static class TrafficChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Traffic: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);

        // ---- data, routing and lookup ----

        private static void CheckMerge()
        {
            var b=new RoadNetworkBuilder();
            int junction=b.Node(0,0,IntersectionControl.Priority);
            b.Connect(b.Node(0,-150),junction,12);
            b.Connect(b.Node(-200,0),junction,18,2,1);
            b.Connect(junction,b.Node(200,0),18,2,1);
            var n=b.Build();
            var turn=n.Lanes.Find(l=>l.IsConnector&&l.Turn==TurnKind.Right&&l.RoadPriority==0);
            var exit=n.Lanes[turn.Successors[0]];
            Require(exit.Right<0&&exit.Left>=0,"Right turn must join the outside lane");
            var straight=n.Lanes.Find(l=>l.IsConnector&&l.Turn==TurnKind.Straight&&l.Successors.Contains(exit.Id));
            var approach=n.Lanes[turn.Predecessors[0]];
            var main=n.Lanes[straight.Predecessors[0]];
            var w=new TrafficWorld(n,5);
            var me=w.AddCar(approach.Id,approach.Length-4,0,new DriverPersonality(),exit.Id);
            var fast=w.AddCar(main.Id,main.Length-32,16,new DriverPersonality(),exit.Id);
            fast.NextConnector=straight.Id;
            WaitReason Check()=>w.Arbiter.Evaluate(me,turn.Id,1,2,6,out _);
            Require(Check()==WaitReason.Priority,"Yield to through traffic");
            w.Release(fast);fast.Position=new TrafficVector(-10000,-10000);
            Require(Check()==WaitReason.None,"Accept clear merge");
        }

        public static void Network()
        {
            CheckMerge();
            var n=TrafficTestNetworks.Blocks();int signalled=0,unsignalled=0,neighbours=0,left=0;
            foreach(var x in n.Intersections)
            {
                if(x.Control==IntersectionControl.Signal)signalled++;
                if(x.Control==IntersectionControl.Priority)unsignalled++;
                if(x.Control!=IntersectionControl.Signal)continue;
                foreach(int a in x.Connectors)
                {
                    int green=0;const int samples=6000;double cycle=0;foreach(var p in x.Phases)cycle+=p.Duration;
                    for(int i=0;i<samples;i++)
                    {
                        double t=i*cycle/samples;if(x.ColorAt(a,t)!=SignalColor.Green)continue;green++;
                        foreach(var k in n.Lanes[a].Conflicts)
                            if(x.ColorAt(k.Other,t)==SignalColor.Green)
                            {
                                // Only an unprotected left turn may share its green with a conflicting stream.
                                Require(n.Lanes[a].Turn==TurnKind.Left||n.Lanes[k.Other].Turn==TurnKind.Left,$"connectors {a} and {k.Other} are green together");left++;
                            }
                    }
                    Require(green>0,$"connector {a} never gets green");
                }
            }
            foreach(var l in n.Lanes)if(l.Left>=0)neighbours++;
            Require(signalled>=1&&unsignalled>=1&&neighbours>=2&&left>0,"the test network lacks a required feature");
            Console.WriteLine($"VECTOR LAB TRAFFIC NETWORK | lanes={n.Lanes.Count} intersections={n.Intersections.Count} signalled={signalled} unsignalled={unsignalled}");
        }

        public static void Route()
        {
            var n=TrafficTestNetworks.Blocks();var router=new LaneRouter(n);
            var route=new List<int>();var plain=new List<int>();int pairs=0;long guided=0,blind=0;
            for(int a=0;a<n.Lanes.Count;a++)for(int b=0;b<n.Lanes.Count;b++)
            {
                double cost=router.Find(a,b,route);guided+=router.Expanded;
                double best=router.Find(a,b,plain,true,false);blind+=router.Expanded;pairs++;
                Require(cost<double.PositiveInfinity,$"no route {a}->{b}");
                Require(Math.Abs(cost-best)<1e-9,F($"route {a}->{b} costs {cost}, the best is {best}"));
                Require(route[0]==a&&route[route.Count-1]==b,"route has wrong ends");
                for(int i=1;i<route.Count;i++)
                {
                    var l=n.Lanes[route[i-1]];
                    Require(l.Successors.Contains(route[i])||l.Left==route[i]||l.Right==route[i],$"route {a}->{b} jumps from {l.Id} to {route[i]}");
                }
            }
            Require(guided<blind,"the A* heuristic saves nothing");
            Console.WriteLine($"VECTOR LAB TRAFFIC ROUTE | pairs={pairs} expanded A*={guided} Dijkstra={blind}");
        }

        public static void SpatialHash()
        {
            var r=new TrafficRandom(5);var hash=new TrafficSpatialHash(25,64);var points=new List<TrafficVector>();var found=new List<int>();
            for(int i=0;i<400;i++){var p=new TrafficVector(r.Range(-600,600),r.Range(-600,600));points.Add(p);hash.Add(p);}
            for(int q=0;q<500;q++)
            {
                var c=new TrafficVector(r.Range(-650,650),r.Range(-650,650));double radius=r.Range(1,140);
                hash.Query(c,radius,found);var expected=new List<int>();
                for(int i=0;i<points.Count;i++)if((points[i]-c).SquareLength<=radius*radius)expected.Add(i);
                Require(found.Count==expected.Count,"spatial hash count differs from a full search");
                for(int i=0;i<found.Count;i++)Require(found[i]==expected[i],"spatial hash differs from a full search");
            }
            Console.WriteLine("VECTOR LAB TRAFFIC HASH | 500 queries match a full search");
        }

        // ---- ten minutes of traffic ----

        private struct Outcome{public int Collisions,Found,Unresolved,Arrivals,Changes,Emergencies;public double Mean,LongestStop,LaneError,Digest,Wall;}

        private static Outcome Simulate(int seed,int cars,double minutes,StreamWriter csv)
        {
            var clock=Stopwatch.StartNew();
            var world=new TrafficWorld(TrafficTestNetworks.Blocks(),seed);world.Populate(cars);
            long ticks=(long)Math.Round(minutes*60/world.Dt);var before=new TrafficVector[cars];
            for(long k=0;k<ticks;k++)
            {
                for(int i=0;i<cars;i++)before[i]=world.Vehicles[i].Position;
                world.Step();
                for(int i=0;i<cars;i++)
                {
                    var car=world.Vehicles[i];double moved=(car.Position-before[i]).Length;
                    // The AI only has pedals and a wheel, so no car may move faster than it drives.
                    Require(moved<=(car.Speed+.2)*world.Dt+1e-9&&!double.IsNaN(moved),F($"car {i} jumped {moved} m at t={world.Time}"));
                }
            }
            var o=new Outcome{Collisions=world.Collisions,Found=world.DeadlocksFound,Unresolved=world.DeadlocksUnresolved,Mean=world.MeanSpeed,LongestStop=world.LongestStop,LaneError=world.WorstLaneError};
            foreach(var car in world.Vehicles)
            {
                o.Arrivals+=car.Driver.Arrivals;o.Changes+=car.Driver.LaneChanges;o.Emergencies+=car.Driver.EmergencyStops;
                o.Digest+=car.Position.X*(car.Id+1)+car.Position.Z*(car.Id+3)+car.Heading;
            }
            o.Wall=clock.Elapsed.TotalSeconds;
            string line=F($"seed={seed} cars={cars} collisions={o.Collisions} deadlocks={o.Found} unresolved={o.Unresolved} mean={o.Mean*3.6:F1} km/h arrivals={o.Arrivals} lane changes={o.Changes} emergency stops={o.Emergencies} longest stop={o.LongestStop:F1} s lane error={o.LaneError:F2} m wall={o.Wall:F1} s");
            Console.WriteLine("VECTOR LAB TRAFFIC | "+line);
            if(o.Collisions>0)Console.WriteLine("  first collision: "+world.FirstCollision);
            Console.WriteLine("  longest stop: "+world.LongestStopDetail+" | lane error: "+world.WorstLaneDetail);
            csv.WriteLine(F($"{seed},{cars},{minutes},{o.Collisions},{o.Found},{o.Unresolved},{o.Mean:R},{o.Arrivals},{o.Changes},{o.Emergencies},{o.LongestStop:R},{o.LaneError:R}"));csv.Flush();
            return o;
        }
        private static void Accept(Outcome o)
        {
            Require(o.Collisions==0,$"{o.Collisions} collisions");
            Require(o.Unresolved==0,$"{o.Unresolved} unresolved deadlocks");
            // A car that stands for two full minutes is stuck, whatever the reason.
            Require(o.LongestStop<120,F($"a car stood still for {o.LongestStop:F0} s"));
            Require(o.LaneError<1,F($"a car left its lane centre by {o.LaneError:F2} m"));
            Require(o.Mean>4&&o.Arrivals>0,F($"traffic barely moves: {o.Mean:F1} m/s"));
        }
        private static StreamWriter Csv(string name,string header)
        {
            Directory.CreateDirectory("Logs/ResearchHarness");
            var w=new StreamWriter("Logs/ResearchHarness/"+name+".csv");w.WriteLine(header);return w;
        }
        private const string RunHeader="seed,cars,minutes,collisions,deadlocks_found,deadlocks_unresolved,mean_speed_mps,arrivals,lane_changes,emergency_stops,longest_stop_s,lane_error_m";

        public static void TenMinutes()
        {
            using(var csv=Csv("traffic-simulation",RunHeader))
            {
                var first=Simulate(1,30,10,csv);Accept(first);
                for(int seed=2;seed<=5;seed++)Accept(Simulate(seed,30,10,csv));
                var again=Simulate(1,30,10,csv);
                Require(again.Digest==first.Digest&&again.Mean==first.Mean,"the same seed gave a different result");
            }
        }
        public static void Dense()
        {
            using(var csv=Csv("traffic-dense",RunHeader))
                for(int seed=11;seed<=15;seed++)Accept(Simulate(seed,60,10,csv));
        }

        // ---- single situations ----

        // Four cars reach an equal crossing together and each yields to its right.
        public static void Deadlock()
        {
            int found=0;
            for(int seed=1;seed<=10;seed++)
            {
                var n=TrafficTestNetworks.EqualCrossing();var world=new TrafficWorld(n,seed);
                foreach(var x in n.Intersections)
                {
                    if(x.Control!=IntersectionControl.Equal)continue;
                    foreach(int c in x.Connectors)
                        if(n.Lanes[c].Turn==TurnKind.Straight)
                        {
                            RoadLane entry=n.Lanes[n.Lanes[c].Predecessors[0]];
                            world.AddCar(entry.Id,entry.Length-45,8,new DriverPersonality(),n.Lanes[c].Successors[0]);
                        }
                }
                Require(world.Vehicles.Count==4,"the crossing should have four straight ways");
                double done=-1;
                for(int k=0;k<60/world.Dt&&done<0;k++)
                {
                    world.Step();bool all=true;foreach(var car in world.Vehicles)all&=car.Driver.Arrivals>0;
                    if(all)done=world.Time;
                }
                found+=world.DeadlocksFound;
                Require(done>0&&world.Collisions==0&&world.DeadlocksUnresolved==0,F($"seed {seed}: crossing not cleared, collisions={world.Collisions}, unresolved={world.DeadlocksUnresolved}"));
                Require(world.DeadlocksFound>0,"four cars yielding to each other were not recognised as a deadlock");
                if(seed==1)Console.WriteLine(F($"VECTOR LAB TRAFFIC DEADLOCK | four-way standoff cleared after {done:F1} s"));
            }
            Console.WriteLine($"VECTOR LAB TRAFFIC DEADLOCK | runs=10 found={found} unresolved=0");
        }

        // A normal driver behind a slow one passes on the left and returns to the right.
        public static void Bends()
        {
            var points=new List<TrafficVector>();
            double heading=0;
            var p=new TrafficVector(0,0);
            for(int i=0;i<650;i++)
            {
                points.Add(p);
                if(i>=100&&i<420)heading+=((i-100)/80%2==0?1:-1)/110.0;
                p+=new TrafficVector(Math.Cos(heading),Math.Sin(heading));
            }
            foreach(bool alert in new[]{false,true})
            {
                var network=new RoadNetwork();
                var lane=network.AddLane(25,points.ToArray());
                var bend=network.AddLane(25,lane.End,p,p+new TrafficVector(10,-20),p+new TrafficVector(0,-20));
                var back=network.AddLane(25,bend.End,new TrafficVector(-20,bend.End.Z));
                var join=network.AddLane(25,back.End,back.End+new TrafficVector(-10,0),new TrafficVector(-10,0),lane.Start);
                bend.Intersection=network.AddIntersection(p,10,IntersectionControl.None).Id;
                join.Intersection=network.AddIntersection(lane.Start,10,IntersectionControl.None).Id;
                network.Link(lane,bend);
                network.Link(bend,back);
                network.Link(back,join);
                network.Link(join,lane);
                network.Complete();
                var world=new TrafficWorld(network,3);
                var car=world.AddCar(lane.Id,10,23,new DriverPersonality());
                car.Driver.Alert=alert;
                double peak=0;
                while(world.Time<50&&car.LaneDistance<470)
                {
                    world.Step();
                    lane.Project(car.Position,out double offset);
                    peak=Math.Max(peak,Math.Abs(offset));
                }
                Console.WriteLine(F($"Bends alert={alert} peak={peak:F3} m travel={car.LaneDistance:F1}"));
                Require(car.LaneDistance>=470&&peak<.30,"Lost lane on alternating bends");
            }
        }

        public static void ExternalLanes()
        {
            var roads=TrafficTestNetworks.Blocks();
            var world=new TrafficWorld(roads,3);
            var car=world.AddExternal(default,0,0);
            int cases=0;
            foreach(var path in roads.Lanes)
            for(int k=0;k<=10;k++)
            foreach(double shift in new[]{-2.21,-1.0,0,1.0,2.21})
            {
                double s=path.Length*k/10;
                var dir=path.DirectionAt(s);
                car.Position=path.PointAt(s)+dir.Left*shift;car.Heading=dir.Angle;
                world.Step();
                int expected=-1;double best=2.2,distance=0,offset=0;
                foreach(var lane in roads.Lanes)
                {
                    if(!lane.Near(car.Position,best))continue;
                    double along=lane.Project(car.Position,out double side);
                    if(along<0||along>lane.Length||Math.Abs(side)>=best||TrafficVector.Dot(lane.DirectionAt(along),car.Forward)<.7)continue;
                    expected=lane.Id;best=Math.Abs(side);distance=along;offset=side;
                }
                Require(car.Lane==expected && (expected<0||car.LaneDistance==distance&&car.LaneOffset==offset),"external lane projection differs");
                cases++;
            }
            Console.WriteLine("VECTOR LAB EXTERNAL LANES PASS | "+cases);
        }

        public static void HornAfterImpact()
        {
            var n=TrafficTestNetworks.Highway(1500);
            var road=n.Lanes.Find(l=>l.Right>=0&&!l.IsConnector);
            var world=new TrafficWorld(n,3);
            var driver=world.AddCar(road.Id,40,10,new DriverPersonality{Politeness=.8});
            world.Release(driver);
            driver.Position=new TrafficVector(-10000,-10000);
            world.Step();
            Require(driver.Lane==-1,"released vehicle still on road");
            driver.Driver.Hear();
            Require(driver.Driver.ManualLaneChange==0,"off-road horn scheduled a lane change");
            var onRoad=world.AddCar(road.Id,40,10,new DriverPersonality{Politeness=.8});
            onRoad.Driver.Hear();
            Require(onRoad.Driver.ManualLaneChange==-1,"on-road driver did not yield");
            Console.WriteLine("VECTOR LAB HORN AFTER IMPACT PASS");
        }

        public static void Overtake()
        {
            var n=TrafficTestNetworks.Highway(1500);var world=new TrafficWorld(n,3);
            RoadLane right=n.Lanes[0].Left>=0?n.Lanes[0]:n.Lanes[n.Lanes[0].Right];int goal=n.Lanes[right.Successors[0]].Successors[0];
            var slow=world.AddCar(right.Id,120,6,new DriverPersonality{SpeedFactor=.4},goal);
            var fast=world.AddCar(right.Id,40,14,new DriverPersonality(),goal);
            double left=-1,back=-1;bool indicated=false;
            for(int k=0;k<80/world.Dt&&back<0;k++)
            {
                world.Step();
                indicated|=left<0&&fast.Lane==right.Id&&fast.Indicator==1;
                if(left<0&&fast.Lane==right.Left)left=world.Time;
                if(left>=0&&fast.Lane==right.Id&&!fast.Driver.Changing&&fast.LaneDistance>slow.LaneDistance)back=world.Time;
            }
            Require(left>0&&indicated,"the fast driver never indicated and pulled out");
            Require(back>0,"the fast driver did not return to the right lane ahead of the slow one");
            Require(world.Collisions==0&&fast.Driver.EmergencyStops==0&&slow.Driver.EmergencyStops==0,"overtaking caused danger");
            Console.WriteLine(F($"VECTOR LAB TRAFFIC OVERTAKE | out at {left:F1} s, back at {back:F1} s"));
        }

        // ---- cut-ins ----

        private struct CutIn{public int Kind;public double Speed,Ahead,CutterSpeed,Duration,Brake,FromSide;}
        private const double CutInStart=2,CutInEnd=12;

        // Prescribed motion of the other car, relative to the lane it enters.
        private static void Place(CutIn c,RoadLane lane,double origin,double t,TrafficVehicle car)
        {
            double Along(double x)
            {
                double u=x-CutInStart;
                if(c.Kind==2)return u<=0?0:u*u<c.CutterSpeed*c.CutterSpeed/4?u*u:c.CutterSpeed*u-c.CutterSpeed*c.CutterSpeed/4;
                double brakeAt=CutInStart+c.Duration;
                if(c.Brake<=0||x<=brakeAt)return c.CutterSpeed*x;
                double b=Math.Min(x-brakeAt,c.CutterSpeed/c.Brake);
                return c.CutterSpeed*(brakeAt+b)-.5*c.Brake*b*b;
            }
            double Side(double x){double u=TrafficMath.Clamp((x-CutInStart)/c.Duration,0,1);return c.FromSide*(1-u*u*(3-2*u));}
            TrafficVector At(double x){double s=origin+Along(x);return lane.PointAt(s)+lane.DirectionAt(s).Left*Side(x);}
            const double h=.01;TrafficVector a=At(t-h),b0=At(t),d=At(t+h);
            TrafficVector v=(d-a)*(.5/h);double old=car.Speed,heading=car.Heading;
            car.Position=b0;car.Speed=v.Length;if(v.Length>.2)car.Heading=v.Angle;
            car.YawRate=t>h?Math.IEEERemainder(car.Heading-heading,2*Math.PI)/.02:0;car.Acceleration=t>h?(car.Speed-old)/.02:0;
        }

        // Replays the cut-in with fixed pedals from the first sideways movement on.
        // Full brake with no reaction time tells whether any driver could avoid it by
        // braking; holding the speed tells whether there was any danger at all.
        private static bool Survives(CutIn c,RoadLane lane,double origin,TrafficVehicle atStart,bool brake)
        {
            var me=new TrafficVehicle{Position=atStart.Position,Heading=atStart.Heading,Speed=atStart.Speed,Acceleration=atStart.Acceleration,Control=new TrafficControl(0,brake?0:BicycleModel.Resistance(atStart.Speed)/BicycleModel.DriveLimit(atStart.Speed),brake?1:0)};
            if(!brake)me.Acceleration=0;
            var other=new TrafficVehicle();
            for(double t=CutInStart;t<CutInEnd;t+=.02)
            {
                Place(c,lane,origin,t,other);if(TrafficVehicle.Overlap(me,other))return false;
                BicycleModel.Step(me,.02);
            }
            return true;
        }

        public static void CutIns()
        {
            var random=new TrafficRandom(77);var n=TrafficTestNetworks.Highway(1500);
            RoadLane lane=n.Lanes[0].Left>=0?n.Lanes[0]:n.Lanes[n.Lanes[0].Right];
            int avoidable=0,avoided=0,allHit=0;const int trials=600;var byKind=new int[3,2];
            using(var csv=Csv("traffic-cut-in","trial,kind,speed_mps,bumper_gap_m,cutter_speed_mps,duration_s,cutter_brake_mps2,dangerous_and_avoidable,collided,emergency_stops"))
            {
                for(int i=0;i<trials;i++)
                {
                    var c=new CutIn{Kind=i%3,Speed=random.Range(8,16.5)};
                    // 0 cut in and keep going, 1 cut in and brake hard, 2 pull out from the kerb.
                    c.CutterSpeed=c.Kind==2?random.Range(3,7):c.Speed*random.Range(.35,1);
                    c.Ahead=random.Range(1,c.Kind==2?45:22);c.Duration=random.Range(.9,2.2);
                    c.Brake=c.Kind==1?random.Range(4,8):0;c.FromSide=c.Kind==2?-3.2:3.5;
                    var who=DriverPersonality.Random(random);who.SpeedFactor=c.Speed/lane.SpeedLimit;
                    var world=new TrafficWorld(n,i);var car=world.AddCar(lane.Id,60,c.Speed,who);
                    // Start the other car so that the bumper gap is right when it starts to move over.
                    double origin=60+c.Speed*CutInStart+c.Ahead+car.Length-(c.Kind==2?0:c.CutterSpeed*CutInStart);
                    var other=world.AddExternal(default,0,0);bool can=false;
                    for(int k=0;k*world.Dt<CutInEnd;k++)
                    {
                        double t=k*world.Dt;Place(c,lane,origin,t,other);
                        if(k==(int)Math.Round(CutInStart/world.Dt))can=Survives(c,lane,origin,car,true)&&!Survives(c,lane,origin,car,false);
                        world.Step();
                    }
                    bool hit=world.Collisions>0;if(hit)allHit++;
                    if(can){avoidable++;byKind[c.Kind,0]++;if(!hit){avoided++;byKind[c.Kind,1]++;}}
                    csv.WriteLine(F($"{i},{c.Kind},{c.Speed:F3},{c.Ahead:F3},{c.CutterSpeed:F3},{c.Duration:F3},{c.Brake:F3},{(can?1:0)},{(hit?1:0)},{car.Driver.EmergencyStops}"));
                }
            }
            double rate=avoided/(double)Math.Max(1,avoidable);
            Console.WriteLine(F($"VECTOR LAB TRAFFIC CUT-IN | trials={trials} dangerous but avoidable={avoidable} avoided={avoided} success={rate:P1} | keep going {byKind[0,1]}/{byKind[0,0]}, brake hard {byKind[1,1]}/{byKind[1,0]}, pull out {byKind[2,1]}/{byKind[2,0]} | all collisions={allHit}"));
            Require(avoidable>=200&&trials-avoidable>=10,"the cut-ins are too easy or too hard to mean anything");
            Require(rate>=.9,F($"only {rate:P1} of avoidable cut-ins were avoided"));
        }
    }
}
