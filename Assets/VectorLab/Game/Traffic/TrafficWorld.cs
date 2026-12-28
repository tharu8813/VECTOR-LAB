using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // All cars on one network. Same seed and same calls give the same result.
    public sealed class TrafficWorld
    {
        private const double UnresolvedAfter=20,CycleConfirm=1.5,GrantTime=8;
        private sealed class Standoff{public int Key;public double Since,LastSeen;public bool Counted,Failed;public int Grants;}

        public readonly RoadNetwork Network;
        public readonly LaneRouter Router;
        public readonly IntersectionArbiter Arbiter;
        public readonly List<TrafficVehicle> Vehicles=new List<TrafficVehicle>();
        public readonly double Dt;
        public double Time=>tick*Dt;
        private readonly TrafficSpatialHash hash=new TrafficSpatialHash();
        private readonly TrafficRandom random;
        private readonly List<Standoff> standoffs=new List<Standoff>();
        private readonly HashSet<long> touching=new HashSet<long>();
        private readonly List<int> pairs=new List<int>(),chain=new List<int>();
        private long tick;

        public int Collisions{get;private set;}
        public string FirstCollision{get;private set;}
        public int DeadlocksFound{get;private set;}
        public int DeadlocksUnresolved{get;private set;}
        public double LongestStop{get;private set;}
        public string LongestStopDetail{get;private set;}
        public double WorstLaneError{get;private set;}
        public string WorstLaneDetail{get;private set;}
        public double DistanceDriven{get;private set;}
        public double CarSeconds{get;private set;}
        public double MeanSpeed=>CarSeconds>0?DistanceDriven/CarSeconds:0;

        public TrafficWorld(RoadNetwork network,int seed,double dt=.02)
        {
            if(!(dt>0)||dt>.05)throw new ArgumentOutOfRangeException(nameof(dt));
            Network=network;Dt=dt;random=new TrafficRandom(seed);
            Router=new LaneRouter(network);Arbiter=new IntersectionArbiter(this);
        }

        public TrafficVehicle AddCar(int lane,double distance,double speed,DriverPersonality personality,int destination=-1)
        {
            RoadLane l=Network.Lanes[lane];
            if(l.IsConnector)throw new ArgumentException("Cars start on a road, not inside an intersection.");
            var car=new TrafficVehicle{Id=Vehicles.Count,Position=l.PointAt(distance),Heading=l.DirectionAt(distance).Angle,Speed=speed,Lane=lane,LaneDistance=distance};
            car.Driver=new TrafficDriver(this,car,personality,unchecked((int)random.NextBits())){FixedDestination=destination};
            Vehicles.Add(car);car.Driver.Plan(true);return car;
        }

        // A car somebody else moves. Set its Position, Heading, Speed, YawRate and Acceleration before each Step.
        public TrafficVehicle AddExternal(TrafficVector position,double heading,double speed)
        {
            var car=new TrafficVehicle{Id=Vehicles.Count,External=true,Position=position,Heading=heading,Speed=speed};
            Vehicles.Add(car);return car;
        }

        // What hides one from the other; null when everybody sees everything.
        public ITrafficSight Sight;
        // Lanes that many want to go to, such as those of a busy centre; none by default.
        public int[] Draws;
        // Metres to the kerb at a place: positive on the road. Null where nobody knows, and then nobody turns round or leaves the lanes to the right.
        public Func<TrafficVector,double> Edge;
        // Would that car touch something that stands beside the traffic, such as a parked one?
        public Func<TrafficVehicle,bool> Standing;
        public readonly StreetRecord Record=new StreetRecord();
        // Share of their usual speed that drivers dare; below one in the rain.
        public double Caution=1;
        // Somebody who directs the traffic past a place: those who come against that way wait before it for now.
        public sealed class Flag{public TrafficVector At,Way;public double Room=13;}
        public readonly List<Flag> Flags=new List<Flag>();
        // A car that stood outside the traffic so far.
        public void Join(TrafficVehicle car){car.Id=Vehicles.Count;car.External=true;Vehicles.Add(car);}
        // Puts a car that had left the traffic back on a lane, with a fresh driver.
        public void Return(TrafficVehicle car,int lane,double distance)
        {
            RoadLane l=Network.Lanes[lane];
            car.External=false;car.Position=l.PointAt(distance);car.Heading=l.DirectionAt(distance).Angle;car.Lane=lane;car.LaneDistance=distance;
            car.Speed=car.Acceleration=car.YawRate=car.SteerAngle=car.LaneOffset=0;car.Backs=false;car.Claim=car.NextConnector=car.WaitFor=-1;car.StoppedTime=0;car.Indicator=0;car.GrantUntil=-1;car.Aside=false;
            car.Driver=new TrafficDriver(this,car,DriverPersonality.Random(random),unchecked((int)random.NextBits()));car.Driver.Plan(true);
        }
        // Back into the traffic where it stands, with the same driver. False when it is on no lane.
        public bool Resume(TrafficVehicle car)
        {
            LocateExternal(car);if(car.Lane<0||Network.Lanes[car.Lane].IsConnector||Network.Lanes[car.Lane].Length-car.LaneDistance<9)return false;
            car.External=car.Aside=car.Backs=false;car.Claim=car.NextConnector=car.WaitFor=-1;car.StoppedTime=0;car.Indicator=0;car.GrantUntil=-1;car.Driver.Restart();return true;
        }
        // Out of the traffic: from now on somebody else moves it.
        public void Release(TrafficVehicle car){car.Aside=false;car.External=true;car.Claim=car.NextConnector=-1;car.Indicator=0;}

        public void Populate(int count)
        {
            var roads=new List<int>();foreach(var l in Network.Lanes)if(!l.IsConnector&&l.Length>40)roads.Add(l.Id);
            for(int attempts=0;count>0;attempts++)
            {
                if(attempts>20000)throw new InvalidOperationException("Not enough road for that many cars.");
                RoadLane l=Network.Lanes[roads[random.Index(roads.Count)]];double s=random.Range(6,l.Length-25);
                TrafficVector p=l.PointAt(s);bool free=true;
                foreach(var other in Vehicles)if(other.Lane==l.Id&&(other.Position-p).Length<14)free=false;
                if(!free)continue;
                AddCar(l.Id,s,random.Range(0,5),DriverPersonality.Random(random));count--;
            }
        }

        internal void Near(TrafficVector center,double radius,List<int> result)=>hash.Query(center,radius,result);

        // Position after t seconds at the present speed and turn rate.
        public static TrafficVector Predict(TrafficVehicle car,double t)
            =>car.Position+TrafficVector.FromAngle(car.Heading+car.YawRate*t*.5)*((car.Backs?-car.Speed:car.Speed)*t);

        public void Step()
        {
            hash.Clear();
            foreach(var car in Vehicles){if(car.External&&!car.Walker)LocateExternal(car);hash.Add(car.Position);}
            Arbiter.ReleaseCleared();
            // Bodies stand still while everybody decides, so only claims and lanes depend
            // on the order. Start with another car each tick to favour nobody.
            int count=Vehicles.Count,first=(int)(tick%Math.Max(1,count));
            for(int i=0;i<count;i++){var car=Vehicles[(first+i)%count];if(!car.External)car.Driver.Step();}
            foreach(var car in Vehicles)
            {
                if(car.External)continue;
                if(!car.Bodied)BicycleModel.Step(car,Dt);Track(car);
                DistanceDriven+=car.Speed*Dt;CarSeconds+=Dt;
                car.StoppedTime=car.Speed<.3?car.StoppedTime+Dt:0;
                if(car.StoppedTime>LongestStop&&car.Wait!=WaitReason.None)
                {LongestStop=car.StoppedTime;LongestStopDetail=FormattableString.Invariant($"car {car.Id} lane {car.Lane} at {car.LaneDistance:F1} m, {car.Wait} {car.WaitFor}, t={Time:F1}");}
            }
            tick++;
            FindCollisions();
            if(tick%(long)Math.Round(.5/Dt)==0)WatchStandoffs();
        }

        private void Track(TrafficVehicle car)
        {
            if(car.Driver.TrackErrand())return;
            RoadLane lane=Network.Lanes[car.Lane];
            car.LaneDistance=lane.Project(car.Position,car.LaneDistance,6,out car.LaneOffset);
            while(car.LaneDistance>=lane.Length)
            {
                double over=car.LaneDistance-lane.Length;lane=Network.Lanes[car.Driver.Advance()];
                car.LaneDistance=lane.Project(car.Position,over,6,out car.LaneOffset);
                if(car.LaneDistance<0)car.LaneDistance=0;
            }
            if(!car.Driver.Changing&&!car.Driver.Passing&&Math.Abs(car.LaneOffset)>WorstLaneError)
            {
                WorstLaneError=Math.Abs(car.LaneOffset);
                WorstLaneDetail=FormattableString.Invariant($"car {car.Id} lane {car.Lane} at {car.LaneDistance:F1} m, {car.Speed:F1} m/s, t={Time:F1}");
            }
        }

        private void LocateExternal(TrafficVehicle car)
        {
            car.Lane=-1;double best=2.2;
            foreach(var lane in Network.Lanes)
            {
                if(!lane.Near(car.Position,best))continue;double s=lane.Project(car.Position,out double lateral);
                if(s<0||s>lane.Length||Math.Abs(lateral)>=best||TrafficVector.Dot(lane.DirectionAt(s),car.Forward)<.7)continue;
                best=Math.Abs(lateral);car.Lane=lane.Id;car.LaneDistance=s;car.LaneOffset=lateral;
            }
        }

        private static string About(TrafficVehicle v)=>FormattableString.Invariant($"{v.Position.X:F1} {v.Position.Z:F1} heading {v.Heading*57.3:F0}{(v.Driver==null?"":v.Driver.Passing?" passing":v.Driver.Errand!=null?" errand "+v.Driver.Errand.Now:"")}");
        private void FindCollisions()
        {
            hash.Clear();foreach(var car in Vehicles)hash.Add(car.Position);
            foreach(var a in Vehicles)
            {
                hash.Query(a.Position,8,pairs);
                foreach(int id in pairs)
                {
                    if(id<=a.Id)continue;
                    // Neither somebody at the door of their own car nor a wreck on the cable beside a car that stands is an accident.
                    var b=Vehicles[id];if((a.Towed||b.Towed)&&a.Speed<.1&&b.Speed<.1||a.External&&b.External||a.Own==b&&b.Speed<.1||b.Own==a&&a.Speed<.1)continue;long key=((long)a.Id<<32)|(uint)id;
                    if(!TrafficVehicle.Overlap(a,b)){touching.Remove(key);continue;}
                    if(!touching.Add(key))continue;
                    Collisions++;
                    if(FirstCollision==null)FirstCollision=FormattableString.Invariant(
                        $"t={Time:F2} cars {a.Id}/{b.Id} lanes {a.Lane}/{b.Lane} at {a.LaneDistance:F1}/{b.LaneDistance:F1} m, speeds {a.Speed:F1}/{b.Speed:F1}, claims {a.Claim}/{b.Claim}, {About(a)} / {About(b)}");
                }
            }
        }

        // ---- deadlocks ----

        // Every standing car names the one it waits for. A closed ring of such cars can
        // never move by itself, so one of them gets permission to go first.
        private void WatchStandoffs()
        {
            foreach(var start in Vehicles)
            {
                chain.Clear();var car=start;
                while(car!=null&&!car.External&&car.StoppedTime>1&&car.WaitFor>=0&&!chain.Contains(car.Id))
                {chain.Add(car.Id);car=Vehicles[car.WaitFor];}
                if(car!=start||chain.Count<2)continue;
                int key=int.MaxValue;foreach(int id in chain)key=Math.Min(key,id);
                if(key!=start.Id)continue;
                var found=standoffs.Find(x=>x.Key==key);
                if(found==null){found=new Standoff{Key=key,Since=Time};standoffs.Add(found);}
                found.LastSeen=Time;
                if(Time-found.Since<CycleConfirm)continue;
                if(!found.Counted){found.Counted=true;DeadlocksFound++;}
                if(Time-found.Since>UnresolvedAfter&&!found.Failed){found.Failed=true;DeadlocksUnresolved++;}
                Release(found);
            }
            standoffs.RemoveAll(x=>Time-x.LastSeen>2);
        }

        private void Release(Standoff standoff)
        {
            foreach(int id in chain)if(Vehicles[id].GrantUntil>Time)return;
            // Longest wait first; later attempts go round the ring.
            chain.Sort((a,b)=>
            {
                int order=Rank(Vehicles[a]).CompareTo(Rank(Vehicles[b]));
                if(order==0)order=Vehicles[b].StoppedTime.CompareTo(Vehicles[a].StoppedTime);
                return order!=0?order:a.CompareTo(b);
            });
            var chosen=Vehicles[chain[standoff.Grants++%chain.Count]];
            chosen.GrantUntil=Time+GrantTime;
            if(chosen.Wait==WaitReason.ExitFull)chosen.Driver.TryOtherExit();
        }
        private static int Rank(TrafficVehicle car)=>car.Wait==WaitReason.Priority?0:car.Wait==WaitReason.ExitFull?1:2;
    }
}
