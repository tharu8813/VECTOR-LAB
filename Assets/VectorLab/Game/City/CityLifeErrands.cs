using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Drivers with something to do: they pull in at a free space beside the road for a while,
    // or fill up at a petrol station, and drive on.
    public sealed partial class CityLife
    {
        // A space at the kerb, in the order of the lane beside it.
        private sealed class Spot{public int Lane;public double S,Lateral;public bool Owned;public Car By;}
        // A pump, on the far side of the row next to the street.
        private sealed class Stop{public int Site,Lane;public double Z;public Car By;}
        private readonly List<Spot> spots=new List<Spot>();
        private readonly Dictionary<int,List<Spot>> spotsOf=new Dictionary<int,List<Spot>>();
        private readonly List<Stop> stops=new List<Stop>();
        // A place in an open car park for those who only stay a while.
        private sealed class Yard{public int Site,Column,Lane;public Car By;}
        private readonly List<Yard> yards=new List<Yard>();
        private TrafficRandom plans;
        public int Parkings{get;private set;}
        public int Fillings{get;private set;}

        private void LayErrands(int seed)
        {
            plans=new TrafficRandom(seed+300);LayDrivers(seed);
            foreach(var bay in SpatialCityScenery.CreateBays())
            {
                var at=new TrafficVector(bay.Center.x,bay.Center.z);var way=new TrafficVector(bay.Way.x,bay.Way.z);if(!LaneBeside(at,way,5,out int lane,out double s,out double lateral))continue;
                var spot=new Spot{Lane=lane,S=s,Lateral=lateral};foreach(var car in Cars)if(car.Owned&&(car.Home-at).Length<3)spot.Owned=true;
                spots.Add(spot);if(!spotsOf.TryGetValue(lane,out var list))spotsOf.Add(lane,list=new List<Spot>());list.Add(spot);
            }
            foreach(var list in spotsOf.Values)list.Sort((a,b)=>a.S.CompareTo(b.S));
            for(int k=0;k<SpatialCityParking.Sites.Length;k++)
            {
                var site=SpatialCityParking.Sites[k];if(site.Tall||!LaneBeside(new TrafficVector(site.Edge,site.Middle),new TrafficVector(0,-1),4,out int lane,out _,out _))continue;
                foreach(int column in SpatialCityParking.Guests)yards.Add(new Yard{Site=k,Column=column,Lane=lane});
            }
            for(int k=0;k<SpatialCityStation.Sites.Length;k++)
            {
                var site=SpatialCityStation.Sites[k];if(!LaneBeside(new TrafficVector(site.Edge,site.Middle),new TrafficVector(0,-1),4,out int lane,out _,out _))continue;
                // The further pump first, so that the next one can stand behind.
                foreach(double z in new[]{-4.5,4.5})stops.Add(new Stop{Site=k,Lane=lane,Z=site.Middle+z});
            }
        }
        // Cars that stand in the car parks all day, on every storey.
        private void LayParks(int seed)
        {
            var dice=new TrafficRandom(seed+700);
            foreach(var s in SpatialCityParking.Spaces)
            {
                // Fuller below than on the roof.
                double full=SpatialCityParking.Sites[s.Site].Tall?new[]{.72,.6,.42,.2}[s.Level]:.66,want=dice.Next(),t=dice.Next();if(SpatialCityParking.Kept(s)||want>full)continue;
                var kind=t<.44?Kind.Saloon:t<.9?Kind.Sedan:Kind.Van;var way=new TrafficVector(s.Nose.x,s.Nose.z)*(dice.Next()<.45?-1:1);var at=new TrafficVector(s.At.x,s.At.z)+way*dice.Range(-.12,.12)+way.Left*dice.Range(-.1,.1);
                var car=new Car{Kind=kind,Colour=dice.Index(8),Home=at,HomeHeading=way.Angle+dice.Range(-.02,.02),Owned=true,Ground=s.At.y};car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);Park(car);Cars.Add(car);
            }
        }
        // The cars of those who came up to the tower, and taxis that wait for them.
        private void LayPeak(int seed)
        {
            if(!SpatialCityHill.Here)return;var dice=new TrafficRandom(seed+900);void Stand(SpatialCityPeak.Place p,Kind kind,double turned)
            {
                var way=new TrafficVector(p.NoseX,p.NoseZ)*turned;var car=new Car{Kind=kind,Colour=dice.Index(8),Home=new TrafficVector(p.X,p.Z)-new TrafficVector(p.NoseX,p.NoseZ)*(p.Row<4?.12:0)+way.Left*dice.Range(-.08,.08),HomeHeading=way.Angle+dice.Range(-.018,.018),Owned=true,Ground=SpatialCityHill.Top};
                car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);Park(car);Cars.Add(car);
            }
            // Fuller near the way in; there is always room for the player.
            foreach(var p in SpatialCityPeak.Places()){double far=Math.Abs(p.Z-SpatialCityPeak.LotZ)/SpatialCityPeak.LotHalfZ,want=dice.Next(),t=dice.Next();if(want>.74-.10*p.Row-.22*far)continue;Stand(p,t<.42?Kind.Saloon:t<.88?Kind.Sedan:Kind.Van,dice.Next()<.3?-1:1);}
            LayRank(dice);
        }
        // The nearest lane that runs this way.
        private bool LaneBeside(TrafficVector at,TrafficVector way,double reach,out int lane,out double s,out double lateral)
        {
            lane=-1;s=lateral=0;double best=reach;
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||!l.Near(at,reach))continue;double d=l.Project(at,out double off);if(d<=0||d>=l.Length||Math.Abs(off)>=best||TrafficVector.Dot(l.DirectionAt(d),way)<.9)continue;
                best=Math.Abs(off);lane=l.Id;s=d;lateral=off;
            }
            return lane>=0;
        }
        private static bool Busy(Car by)=>by!=null&&!by.Loose&&by.Body.Driver!=null&&by.Body.Driver.Errand!=null;
        private void RunErrands()
        {
            // A quarter of a second apart; one car is asked each time.
            if(!Now(10)||Cars.Count==0)return;
            foreach(var spot in spots)if(spot.By!=null&&!Busy(spot.By))spot.By=null;foreach(var stop in stops)if(stop.By!=null&&!Busy(stop.By))stop.By=null;foreach(var yard in yards)if(yard.By!=null&&!Busy(yard.By))yard.By=null;
            Trips_();if(Now(40))Fetches_();
            // On the way anywhere: a full tank. Taxis without a passenger also rest at the kerb.
            if(plans.Next()>.42)return;
            int city=Cars.Count-outerCars.Count;if(city<=0)return;
            for(int first=plans.Index(city),k=0;k<city;k++)
            {
                var car=Cars[(first+k)%city];if(car.Hired||car.Loose||car.Owned||car.Outer||car.Called||car.Body.External||!car.Body.Driver.Free||car.Body.Speed<3)continue;
                if(ToPump(car)||car.Kind==Kind.Taxi&&ToKerb(car,false))return;
            }
        }
        // Along the lane from s0 to s1 while moving over from one distance beside it to another.
        private TrafficVector[] Over(RoadLane l,double s0,double s1,double from,double to)
        {
            int n=Math.Max(6,(int)((s1-s0)/.9));var p=new TrafficVector[n+1];
            for(int i=0;i<=n;i++){double t=i/(double)n,s=s0+(s1-s0)*t;p[i]=l.PointAt(s)+l.DirectionAt(s).Left*(from+(to-from)*t*t*(3-2*t));}
            return p;
        }
        // Three free spaces in a row from there on, far enough ahead: one to swing in, one to stand, one to swing out.
        private static bool Fits(Car car,RoadLane lane,List<Spot> list,int i)
        {
            Spot a=list[i],b=list[i+1],c=list[i+2];return !(a.Owned||b.Owned||c.Owned||a.By!=null||b.By!=null||c.By!=null||c.S-a.S>13.5)&&a.S-5.6>=car.Body.LaneDistance+7&&c.S+6<=lane.Length-2;
        }
        private TrafficErrand ToSpot(RoadLane lane,List<Spot> list,int i,double stay)
        {
            Spot a=list[i],b=list[i+1],c=list[i+2];double begin=a.S-5.6,end=c.S+6;
            var into=new List<TrafficVector>(Over(lane,begin,b.S-1.2,0,b.Lateral+.2));into.Add(lane.PointAt(b.S)+lane.DirectionAt(b.S).Left*(b.Lateral+.2));
            var from=new List<TrafficVector>{into[into.Count-1]};from.AddRange(Over(lane,b.S+.8,end,b.Lateral+.2,0));
            return new TrafficErrand{Lane=lane.Id,LeaveAt=begin,BackAt=end,Stay=stay,Limit=3.2,In=into.ToArray(),Out=from.ToArray(),Purpose="Kerb"};
        }
        private bool ToKerb(Car car,bool sure)
        {
            if(car.Body.Length>5||!spotsOf.TryGetValue(car.Body.Lane,out var list)||!sure&&plans.Next()>.3)return false;
            var lane=World.Network.Lanes[car.Body.Lane];
            for(int i=0;i+2<list.Count;i++)
            {
                if(!Fits(car,lane,list,i))continue;Spot a=list[i],b=list[i+1],c=list[i+2];if(!car.Body.Driver.Send(ToSpot(lane,list,i,plans.Range(18,85))))continue;
                a.By=b.By=c.By=car;Parkings++;return true;
            }
            return false;
        }
        private static void Bend(List<TrafficVector> list,double cx,double cz,double radius,double a0,double a1){for(int i=0;i<=10;i++){double a=(a0+(a1-a0)*i/10)*Math.PI/180;list.Add(new TrafficVector(cx+radius*Math.Cos(a),cz+radius*Math.Sin(a)));}}
        // Along the far lane of the car park, from behind through the double row to its front place, and out ahead.
        private bool ToYard(Car car,bool sure)
        {
            if(car.Body.Length>5.2)return false;
            foreach(var yard in yards)
            {
                if(yard.Lane!=car.Body.Lane||yard.By!=null||!sure&&plans.Next()>.75)continue;
                var site=SpatialCityParking.Sites[yard.Site];var lane=World.Network.Lanes[yard.Lane];double north=site.Middle+site.Way,south=site.Middle-site.Way,laneX=lane.PointAt(lane.Length*.5).X;
                double z=site.Middle+(yard.Column-3)*SpatialCityParking.Bay,far=site.X1-(SpatialCityParking.LotLane+SpatialCityParking.LotLast)*.5,stand=site.X1-SpatialCityParking.LotRow-2.6;const double r=6.2,q=5.4,e=5;
                var into=new List<TrafficVector>();Bend(into,laneX-r,north+r,r,0,-90);Bend(into,far+q,north-q,q,90,180);Bend(into,far+q,z+q,q,180,270);into.Add(new TrafficVector(stand-1.5,z));into.Add(new TrafficVector(stand,z));
                var from=new List<TrafficVector>{new TrafficVector(stand,z)};Bend(from,stand+.1,z-e,e,90,0);Bend(from,stand+.1+e+e,south+e,e,180,270);Bend(from,Math.Max(stand+.2+e+e,laneX-r),south-r,r,90,0);
                double begin=lane.Project(into[0],out _),end=lane.Project(from[from.Count-1],out _);if(begin<car.Body.LaneDistance+7||end>lane.Length-6)continue;
                if(!car.Body.Driver.Send(new TrafficErrand{Lane=lane.Id,LeaveAt=begin,BackAt=end,Stay=plans.Range(40,120),Limit=2.8,In=into.ToArray(),Out=from.ToArray(),Purpose="Park"}))continue;
                yard.By=car;Yards++;return true;
            }
            return false;
        }
        // How often somebody drove into a car park.
        public int Yards{get;private set;}
        private bool ToPump(Car car)
        {
            foreach(var stop in stops)
            {
                if(stop.Lane!=car.Body.Lane||stop.By!=null||plans.Next()>.7)continue;
                // Nobody drives past somebody who stands at the further pump... the nearer one only when it is behind.
                bool front=stop.Z<SpatialCityStation.Sites[stop.Site].Middle;Stop other=stops.Find(o=>o!=stop&&o.Site==stop.Site);if(front&&other.By!=null)continue;
                var site=SpatialCityStation.Sites[stop.Site];var lane=World.Network.Lanes[stop.Lane];
                double north=SpatialCityStation.Ways[0]+site.DZ,south=SpatialCityStation.Ways[1]+site.DZ,x=276.5+site.DX;
                // The nose of a long car swings out over the end of the pumps, so it keeps further away.
                if(car.Body.Length>5)x+=.3;lane.Project(new TrafficVector(site.Edge,north),out _);
                double laneX=lane.PointAt(lane.Length*.5).X;const double r=6.2,q=5.4;
                var into=new List<TrafficVector>();
                // Round to the right over the kerb, then to the left along the pumps.
                void Arc(List<TrafficVector> list,double cx,double cz,double radius,double a0,double a1){for(int i=0;i<=10;i++){double a=(a0+(a1-a0)*i/10)*Math.PI/180;list.Add(new TrafficVector(cx+radius*Math.Cos(a),cz+radius*Math.Sin(a)));}}
                Arc(into,laneX-r,north+r,r,0,-90);Arc(into,x+q,north-q,q,90,180);into.Add(new TrafficVector(x,stop.Z-.4));
                var from=new List<TrafficVector>{new TrafficVector(x,stop.Z-.4)};Arc(from,x+q,south+q,q,180,270);Arc(from,laneX-r,south-r,r,90,0);
                double begin=lane.Project(into[0],out _),end=lane.Project(from[from.Count-1],out _);if(begin<car.Body.LaneDistance+7||end>lane.Length-6)continue;
                if(!car.Body.Driver.Send(new TrafficErrand{Lane=lane.Id,LeaveAt=begin,BackAt=end,Stay=plans.Range(35,75),Limit=2.8,In=into.ToArray(),Out=from.ToArray(),Purpose="Fuel"}))continue;
                stop.By=car;Fillings++;return true;
            }
            return false;
        }
        // How somebody drives also depends on what they drive.
        // What the car can do in the plain motion of the traffic, from the same numbers as when the player drives it.
        public static VehicleLimits Limits(CarSpec car)
        {
            double grip=BicycleModel.Grip*car.TireGrip;// A slow gearbox costs some of the power.
            return new VehicleLimits{Grip=grip,Brake=Math.Min(grip*.98,car.BrakeForce*.85),Drive=Math.Min(car.PullForce*.8,grip*.75),PowerPerMass=car.PowerPerMass*(.98-.8*car.ShiftSeconds),Drag=.6*car.DragArea/car.Mass,Lag=.05+car.ShiftSeconds*.2};
        }
        public static void Suit(Car car)
        {
            var spec=TownFleet.Models[car.Model].Spec;car.Body.Limits=Limits(spec);var who=car.Body.Driver.Personality;
            // A strong car is driven more briskly, one that sits low and grips well faster round bends, and a heavy tall one with more care.
            double pace=TrafficMath.Clamp(Math.Pow(spec.PowerPerMass/80,.4),.82,1.45),bend=TrafficMath.Clamp(spec.TireGrip*Math.Pow(1.44/TownFleet.Models[car.Model].High,.6),.78,1.3),stops=TrafficMath.Clamp(spec.BrakeForce/10,.85,1.2);
            who.Acceleration*=pace;who.LateralAcceleration=Math.Min(3.5,who.LateralAcceleration*bend);who.Braking*=stops;who.TimeGap*=TrafficMath.Clamp(1/stops,.93,1.15);who.SpeedFactor=Math.Min(1.15,who.SpeedFactor*TrafficMath.Clamp(1+(pace-1)*.12,.98,1.05));
            if(car.Kind==Kind.Taxi){who.SpeedFactor=Math.Min(1.15,who.SpeedFactor*1.06);who.TimeGap*=.88;who.CrossingMargin*=.92;}
            else if(car.Kind==Kind.Bus)Bus_(who);
            else if(car.Kind==Kind.Van){who.SpeedFactor*=.97;who.StandstillGap+=.3;}
        }
        // Those who hear a horn on the road before them look up and get on with it.
        private readonly Dictionary<Car,int> heard=new Dictionary<Car,int>();
        private void Horns()
        {
            foreach(var car in Cars)
            {
                if(car.Body.Horns==0||heard.TryGetValue(car,out int known)&&known==car.Body.Horns)continue;
                heard[car]=car.Body.Horns;Sounded(car.Body);
            }
        }
        private int Sounded(TrafficVehicle by)
        {
            int count=0;var f=by.Forward;crowd.Query(by.Position,24,close);
            foreach(int id in close)
            {
                var p=People[id];var to=p.Position-by.Position;double ahead=TrafficVector.Dot(to,f);p.Startle(by.Position,World.Time);
                if(p.Doing!=Doing.Cross||ahead<0||ahead>22||Math.Abs(TrafficVector.Dot(to,f.Left))>9)continue;
                p.Hurry=2.5;count++;
            }
            return count;
        }
        // Drivers must see those who walk over the way into a station.
        private static bool OnWay(TrafficVector p)=>SpatialCityStation.Driven(p.X,p.Z);
    }
}
