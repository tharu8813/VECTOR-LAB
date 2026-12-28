using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Police, ambulance, fire engine and tow truck. Each has its place at the kerb before its house and stands there until
    // somebody calls. Then it drives through the town like everybody else, only with siren and blue light, stops near the
    // place, its crew gets out and sees to what they find there (CityLifeScenes), and it drives home again.
    public sealed partial class CityLife
    {
        public enum Service { Police, Ambulance, Fire, Tow }
        // Something they were called for. What it is they find out there.
        public sealed class Case
        {
            public int Id;public TrafficVector At;public double Since;
            // The player wants their own car fetched, or is hurt themselves.
            public bool OwnCar,OwnHurt;
            public readonly List<Unit> Units=new List<Unit>();internal readonly List<Service> Wanted=new List<Service>();internal readonly HashSet<Service> Asked=new HashSet<Service>();
            internal bool Directed,Reached;
            public int Helped,Towed,Taken,Secured;
            public bool Open=>Units.Count>0||Wanted.Count>0;
        }
        // Somebody on the way to a place at the kerb.
        public class Bound
        {
            public Car Car;internal int Lane=-1;internal double S,Since;public string Place=>Lane+":"+(int)S;public int Misses{get;internal set;}
            internal readonly HashSet<(int,int)> Shut=new HashSet<(int,int)>();
        }
        public sealed class Unit:Bound
        {
            public enum Part { Base, Out, Works, Back, Unloads }
            public Service Service;public int Number;public Part Now;public Case Case;public Person Crew;
            // Whom they take along; the back doors, 0 to 1; the stretcher; the car on the truck and how far the crane has it up.
            public Person Rider;public double Rear,RearBefore;public readonly Cot Cot=new Cot();public Car Load;public double Lift,LiftBefore;
            // The one they are after, whether it hangs on the truck, and how much of the cable is still out.
            internal Car Hook;public bool Hitched;public double Pulled=1;
            // Whoever directs the traffic: past what, which way is free, and whether the others have to wait.
            internal TrafficVector FlagAt,FlagWay;internal bool Directs,Holds,Past;internal Halt Base;internal Harm Chase;public bool Hunts=>Chase!=null;internal double ChaseUntil;
            internal TrafficVector Home;internal SpatialCityVenues.Site House;public double Away=>(Home-new TrafficVector(House.Door.x,House.Door.z)).Length;internal IEnumerator<int> Job;internal double Pace,Haste,Bend;internal bool Eases;
            public bool Lights=>Now==Part.Out||Now==Part.Works||Now==Part.Back&&Rider!=null&&Service==Service.Ambulance;
            public bool Free=>(Now==Part.Base||Now==Part.Back)&&Rider==null&&Load==null&&Case==null&&!Car.Loose&&Crew.Doing==Doing.Aboard;
        }
        public sealed class Cot{public bool Out;public TrafficVector At,Before;public double Heading,HeadingBefore;}
        // What the control room hears from them, for whoever called.
        public enum Word { Sent, Busy, Arrived, Nothing, Arrested, Fled, HoldsPlayer, StepOut, Doctor, Truck, Directs, Treated, TreatsPlayer, Carries, Secured, TakesOwn, Loaded, TooFar, OwnReady, Delivered, Over, Chases, Calling, Witness, Protests, Settled }
        public readonly struct Report{public readonly Service From;public readonly Word Word;public readonly Case Case;public readonly Unit Unit;public readonly Person Who;public Report(Service from,Word word,Case about,Unit unit,Person who=null){Who=who;From=from;Word=word;Case=about;Unit=unit;}}
        public readonly Queue<Report> Notes=new Queue<Report>();
        private void Say(Unit u,Word word){if(Notes.Count<64)Notes.Enqueue(new Report(u.Service,word,u.Case,u));}
        public sealed partial class Car
        {
            public Unit Unit;
            // On that truck, or on its way up there or down.
            public Unit On;
            // Called by the player, or driven for them.
            internal bool Called;
            // Not in the town now; towed since it was wrecked; made safe by the fire brigade.
            public bool Hidden,Shifted,Secured;
        }
        public sealed partial class Person{public double Raised;}
        public readonly List<Unit> Units=new List<Unit>();
        public readonly List<Case> Cases=new List<Case>();
        private TrafficRandom duty;private int caseNumber;
        public const double Near_=45;
        // So far they walk where no street leads any nearer, as into the grounds of a palace.
        public const double Onfoot=175;

        private void LayServices(int seed)
        {
            if(!SpatialCity.Seoul||SpatialCityVenues.All==null)return;duty=new TrafficRandom(seed+1300);if(corners==null)Corners();
            foreach(var (service,sort,count) in new[]{(Service.Police,SpatialCityVenues.Sort.Police,2),(Service.Ambulance,SpatialCityVenues.Sort.Hospital,2),(Service.Fire,SpatialCityVenues.Sort.Fire,1),(Service.Tow,SpatialCityVenues.Sort.Garage,2)})
            {
                SpatialCityVenues.Site house=null;foreach(var s in SpatialCityVenues.All)if(s.Sort==sort){house=s;break;}if(house==null)continue;
                for(int k=0;k<count;k++)Stage(service,house);
            }
            LayOwn();nextRow=duty.Range(240,420);
        }
        private static int ModelOf(Service s)=>s==Service.Police?TownFleet.Sedan:s==Service.Tow?TownFleet.Pickup:TownFleet.Van;
        private void Stage(Service service,SpatialCityVenues.Site house)
        {
            int model=ModelOf(service);var kind=TownFleet.Models[model];var car=new Car{Kind=service==Service.Police?Kind.Sedan:Kind.Van,Model=model,Colour=0};
            var u=new Unit{Service=service,Number=Units.Count,Car=car,House=house,Home=new TrafficVector(house.Door.x,house.Door.z)};car.Unit=u;var trial=new TrafficVehicle{Length=kind.Length,Width=kind.Width};car.Body=trial;
            
            // The kerb before the door is theirs: nobody else parks there.
            // It has to be on the way: where one gets to only by a long way round, they would come home late.
            RoadLane at=null,middle=null;double best=1e9,near=1e9;foreach(var l in World.Network.Lanes)if(!l.IsConnector&&!l.Loops&&l.Length>50){double d=l.PointAt(l.Length*.5).SquareLength;if(d<near){near=d;middle=l;}}
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Right>=0||l.Length<58||!l.Near(u.Home,120))continue;double drive=World.Router.Find(middle.Id,l.Id,way_,true);if(double.IsInfinity(drive))continue;for(double s=28;s<=l.Length-17;s+=1.5)
                {
                    var h=OwnKerb(l,s,trial.Width);double d=(h.Stop-u.Home).Length;if(d>120)continue;d+=drive;if(d<best)d+=OnBusWay(l,h.Stop)+(Beyond_(h,u.Home)?400:0)+(-h.Off<trial.Width*.5+1.35?700:0);if(d>=best||h.Off>0||Math.Abs(SpatialCity.Height(h.Stop.X,h.Stop.Z,out _,out _))>.5)continue;bool other=false;foreach(var o in Units)other|=(o.Home-h.Stop).Length<16;if(other)continue;best=d;at=l;u.S=s;
                }
            }
            if(at!=null)
            {
                var h=OwnKerb(at,u.S,trial.Width);if(spotsOf.TryGetValue(at.Id,out var list))foreach(var q in list)if(Math.Abs(q.S-u.S)<15)q.Owned=true;Cars.RemoveAll(o=>o.Owned&&o.Parked&&(o.Home-h.Stop).Length<13.5);
                // Whoever happens to drive or stand there begins somewhere else.
                foreach(var o in Cars)if(!o.Parked&&!o.Loose&&!o.Hired&&(o.Body.Position-h.Stop).Length<15&&FarPlace(o.Body,30)){o.Before=o.Body.Position;o.HeadingBefore=o.Body.Heading;}
                var v_=World.AddCar(at.Id,Math.Max(4,u.S-8),0,new DriverPersonality{SpeedFactor=1.02,TimeGap=1.2,Reaction=.25,Acceleration=1.9,Braking=2.3,CrossingMargin=1.9});v_.Length=kind.Length;v_.Width=kind.Width;v_.Eye=service==Service.Police?1.2:1.9;if(service!=Service.Police)v_.Wheelbase=3.1;
                car.Body=v_;var stop=WayTo(h);stop.Asked=true;v_.Driver.Stands(stop);u.Base=h;u.Lane=at.Id;u.Home=h.Stop;
            }
            if(car.Body==trial)return;
            // Two in a patrol car; nobody at the wheel of the others wears a suit.
            car.Who=service==Service.Police?35+Units.Count*5:22+Units.Count*37;while(service!=Service.Police&&CityLooks.Suit(car.Who))car.Who++;
            car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;Suit(car);var who=car.Body.Driver.Personality;u.Pace=who.SpeedFactor;u.Haste=who.Acceleration;u.Bend=who.LateralAcceleration;Cars.Add(car);
            var p=new Person{Side=.5,Pace=1.5,Look=car.Who,Stride=0,Margin=1.5,Doing=Doing.Aboard,Even=true,Crew=u};p.Position=p.Before=Away(150+Units.Count);u.Crew=p;People.Add(p);Units.Add(u);
        }

        // The house stands on the other side of a street: whoever is brought there would have to cross it.
        private static bool Beyond_(Halt h,TrafficVector door)
        {var over=door-h.Stop;if(TrafficVector.Dot(over,h.Along.Left)>1)return true;double far=over.Length;for(double s=4;s<far;s+=1){var p=h.Stop+over*(s/far);if(SpatialCity.Curb(p.X,p.Z,out _,out _)>.2)return true;}return false;}
        // Where a bus has to get by nobody stands all day.
        private static double OnBusWay(RoadLane l,TrafficVector at)
        {
            foreach(var stop in BusStops.All)if(stop.Lane==l.Id||(stop.Kerb-at).Length<26)return 3000;
            foreach(var line in BusStops.Lines)for(int i=0;i<line.Path.Count;i++){var a=line.Path[i];var b=line.Path[(i+1)%line.Path.Count]-a;double k=b.SquareLength<1e-6?0:TrafficMath.Clamp(TrafficVector.Dot(at-a,b)/b.SquareLength,0,1);if((a+b*k-at).SquareLength<6*6)return 900;}return 0;
        }
        // As close to the kerb as that car gets there.
        private static Halt OwnKerb(RoadLane l,double s,double width)
        {var way=l.DirectionAt(s);var at=l.PointAt(s);double room=SpatialCity.Curb(at.X,at.Z,out _,out _),off=room>5||room<width*.5+.2?1:-Math.Max(0,room-width*.5-.32);return new Halt{Lane=l,S=s,Off=off,Middle=s,Stop=at+way.Left*Math.Min(0,off),Along=way,Bay=-1};}
        // Home, into its own place. False while it is under way.
        private bool GoesHome(Unit u)
        {
            var car=u.Car;var d=car.Body.Driver;var h=u.Base;if(d.Errand!=null)return Stands(car)&&d.Errand.Until>World.Time+60;
            if(car.Body.Lane!=h.Lane.Id){if(d.FixedDestination!=h.Lane.Id)d.Head(h.Lane.Id);return false;}if(!d.Free)return false;
            if(car.Body.LaneDistance>h.S-9){if(!u.Past){u.Past=true;u.Misses++;d.Head(-1);}return false;}u.Past=false;
            // Somebody stands in it: beside it then, until that one has gone.
            foreach(var o in World.Vehicles)if(o!=car.Body&&!o.Walker&&!o.Towed&&o.Speed<.5&&(o.Position-h.Stop).Length<5.5)return false;
            Goes(car,h);return false;
        }

        // ---- calls ----

        // The nearest one that is free comes; when all are out the first that has done its work. Gives back what it belongs to.
        public Case Call(Service service,TrafficVector at,bool ownCar=false,bool ownHurt=false)
        {
            if(Units.Count==0)return null;Case c=null;foreach(var o in Cases)if(o.Open&&(o.At-at).Length<60){c=o;break;}
            if(c==null){c=new Case{Id=++caseNumber,At=at,Since=World.Time};Cases.Add(c);if(Cases.Count>40)Cases.RemoveAll(o=>!o.Open&&o!=c);}
            c.OwnCar|=ownCar;c.OwnHurt|=ownHurt;Keeps_(c);Wants(c,service);
            // Several hurt: a second ambulance at once.
            if(service==Service.Ambulance){int lie=0;foreach(var p in People)if(Injured(p,c.At))lie++;if(lie>1)Wants(c,service);}
            Assigns();return c;
        }
        private int Wrecks(Case c){int n=0;foreach(var car in Cars)if(Wrecked(car,c.At,Near_))n++;return n;}
        private void Wants(Case c,Service s){int n=0;foreach(var u in c.Units)if(u.Service==s&&u.Now==Unit.Part.Out)n++;foreach(var w in c.Wanted)if(w==s)n++;if(n>=(s==Service.Ambulance?2:s==Service.Tow?Math.Max(1,Math.Min(2,Wrecks(c))):1))return;c.Asked.Add(s);c.Wanted.Add(s);}
        // Whoever called has walked on: they come to where that is, as long as nobody is there yet.
        public void Follows(Case c,TrafficVector at){if(c==null||c.Reached||!c.Open)return;c.At=at;}
        // Nobody is needed any more.
        public void CallOff(Case c,Service s){if(c==null)return;c.Wanted.RemoveAll(w=>w==s);foreach(var u in new List<Unit>(c.Units))if(u.Service==s&&u.Now==Unit.Part.Out)TurnsHome(u);}
        private void Assigns()
        {
            foreach(var c in Cases)for(int i=0;i<c.Wanted.Count;i++)
            {
                Unit best=null;double least=double.MaxValue;foreach(var u in Units){if(u.Service!=c.Wanted[i]||!u.Free)continue;double d=(u.Car.Body.Position-c.At).Length;if(d<least){least=d;best=u;}}
                if(best==null)continue;c.Wanted.RemoveAt(i--);best.Case=c;c.Units.Add(best);best.Now=Unit.Part.Out;best.Since=World.Time;best.Lane=-1;best.Shut.Clear();best.Misses=0;Hastes(best,true);
                if(Nearer_(best.Car,c.At))Hastes(best,true);var e=best.Car.Body.Driver.Errand;if(e!=null)e.Until=World.Time+1.4;Say(best,Word.Sent);
            }
        }
        // Nobody watches: whoever is called is on patrol in the streets just beyond what the player sees. False when there is no such place, or the car is seen.
        private bool Nearer_(Car car,TrafficVector to,int lane=-1,double under=1e9,double far=230)
        {
            var b=car.Body;if(car.Loose||(b.Position-to).Length<far||!Unseen(b.Position,Math.Min(170,far*.8))||!OutOfSight(b.Position)||b.Driver==null)return false;int goal=lane;double near=1e9;if(goal<0)foreach(var l in World.Network.Lanes){if(l.IsConnector||l.Loops||l.Length<50||!l.Near(to,70))continue;double d=(l.PointAt(l.Length*.6)-to).Length;if(d<near){near=d;goal=l.Id;}}if(goal<0)return false;
            int pick=-1;double best=under;foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<55||Math.Abs(SpatialCity.Height(l.PointAt(22).X,l.PointAt(22).Z,out _,out _))>.5)continue;var p=l.PointAt(22);double d=(p-to).Length;if(d<120||d>320||d>best*9||!Unseen(p,120)||!OutOfSight(p))continue;bool free=true;foreach(var o in World.Vehicles)if(!o.Walker&&o!=b&&(o.Position-p).SquareLength<15*15){free=false;break;}if(!free)continue;
                double t=World.Router.Find(l.Id,goal,way_,true);
                // Rather a way without having to get over to another lane.
                for(int i=1;i<way_.Count;i++){var c=World.Network.Lanes[way_[i-1]];if(c.Left==way_[i]||c.Right==way_[i])t+=9;}if(t<best){best=t;pick=l.Id;}
            }
            if(pick<0)return false;Retire(car);double pace=b.Driver.Personality.SpeedFactor,haste=b.Driver.Personality.Acceleration,bend=b.Driver.Personality.LateralAcceleration;World.Return(b,pick,22);var who=b.Driver.Personality;who.SpeedFactor=pace;who.Acceleration=haste;who.LateralAcceleration=bend;who.TimeGap=1.2;who.Reaction=.25;who.CrossingMargin=1.9;b.Aside=false;car.Before=b.Position;car.HeadingBefore=b.Heading;return true;
        }
        // Straight into its own place, while the picture is dark or nobody can see either place.
        private void Bases(Unit u){if(u.Car.Loose)return;Retire(u.Car);var way=WayTo(u.Base);way.Asked=true;way.Purpose="Base";u.Car.Body.Driver.Stands(way);u.Car.Before=u.Car.Body.Position;u.Car.HeadingBefore=u.Car.Body.Heading;if(u.Load!=null)u.Load.Body.Position=Hitch(u)-u.Car.Body.Forward*(u.Load.Body.Length*.5);}
        private bool Vacant_(Unit u){foreach(var o in World.Vehicles)if(o!=u.Car.Body&&!o.Walker&&o!=u.Load?.Body&&(o.Position-u.Base.Stop).Length<7)return false;return true;}
        // The player would rather not sit through all of the way to the station.
        public void Hurry(Unit u){if(u!=null&&u.Now==Unit.Part.Back&&Vacant_(u))Bases(u);}
        private const double Rush=1.45;
        private static void Hastes(Unit u,bool on)
        {
            var who=u.Car.Body.Driver?.Personality;u.Car.Body.Siren=on&&u.Service!=Service.Tow;if(who==null)return;bool fast=u.Car.Body.Siren;
            who.SpeedFactor=u.Pace*(fast?Rush:1);who.Acceleration=u.Haste*(fast?1.35:1);who.LateralAcceleration=u.Bend*(fast?1.15:1);
        }
        // Seconds until it is there, by the way it has to drive; 0 once it is.
        public double Arrives(Unit u)=>u.Now!=Unit.Part.Out?0:Arrives(u,u.Case.At);
        public double Arrives(Trip_ t)=>t.Now==Ride.Waits||t.Now==Ride.There?0:Arrives(t,t.Now==Ride.Rides?t.Goal:t.At);
        private double Arrives(Bound u,TrafficVector at)
        {
            var b=u.Car.Body;if(u.Lane<0||b.Lane<0)return (b.Position-at).Length/8+10;
            if(b.Lane==u.Lane)return Math.Max(1,(u.S-b.LaneDistance)/9);double t=World.Router.Find(b.Lane,u.Lane,way_,true)-b.LaneDistance/Math.Max(5,World.Network.Lanes[b.Lane].SpeedLimit)+u.S/12;return double.IsInfinity(t)?120:Math.Max(3,t*1.15);
        }

        // ---- on the way ----

        // Nobody else of those who are called has that place.
        private bool FreeOf(Bound b,int lane,double s,double room)
        {
            foreach(var u in Units)if(u!=b&&u.Lane==lane&&Math.Abs(u.S-s)<room+u.Car.Body.Length*.5-2)return false;foreach(var o in new Bound[]{Cab,Valet})if(o!=null&&o!=b&&o.Lane==lane&&Math.Abs(o.S-s)<room)return false;return true;
        }
        // The place at a kerb from which it is not far to walk and which is soon reached. Haste: how many metres on foot a second on the way there is worth.
        private bool Finds(Bound b,TrafficVector at,double reach,double haste=.7)
        {
            if(corners==null)Corners();var body=b.Car.Body;double best=double.MaxValue;int pick=-1;var near=new List<(double D,int I)>();
            for(int i=0;i<corners.Count;i++){double d=(corners[i].At-at).Length;if(d<reach&&!b.Shut.Contains((corners[i].Lane,(int)(corners[i].S/8))))near.Add((d,i));}
            near.Sort((x,y)=>x.D!=y.D?x.D.CompareTo(y.D):x.I.CompareTo(y.I));int asked=0,lastLane=-1;double drive=0;
            foreach(var (d,i) in near)
            {
                if(asked>40||d>best)break;var c=corners[i];var lane=World.Network.Lanes[c.Lane];
                if(!FreeOf(b,c.Lane,c.S,10)||Claimed(b.Car,c.Lane,c.S))continue;
                if(c.Lane!=lastLane){asked++;lastLane=c.Lane;drive=body.Lane<0?0:body.Lane==c.Lane?0:World.Router.Find(body.Lane,c.Lane,way_,true);}
                if(double.IsInfinity(drive))continue;double cost=d+drive*haste+(body.Lane==c.Lane&&c.S<body.LaneDistance+30?70:0);if(cost<best){best=cost;pick=i;}
            }
            if(pick<0){b.Lane=-1;return false;}b.Lane=corners[pick].Lane;b.S=corners[pick].S;return true;
        }
        // In the lane itself beside that place, where there is no kerb to stand at.
        private bool FindsRoad(Bound b,TrafficVector at,double reach,double before)
        {
            var body=b.Car.Body;double best=double.MaxValue;foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<56||!l.Near(at,reach))continue;double s=l.Project(at,out _)-before;s=TrafficMath.Clamp(s,body.Lane==l.Id?20:36,l.Length-15);if(b.Shut.Contains((l.Id,(int)(s/8))))continue;double d=(l.PointAt(s)-at).Length;if(d>reach||d>=best+4)continue;
                double drive=body.Lane<0?0:body.Lane==l.Id?body.LaneDistance<s-12?0:400:World.Router.Find(body.Lane,l.Id,way_,true);if(double.IsInfinity(drive))continue;double cost=d+drive*.5;if(cost<best){best=cost;b.Lane=l.Id;b.S=s;}
            }
            return best<double.MaxValue;
        }
        private TrafficErrand InLane(RoadLane l,double s)
        {
            var into=new List<TrafficVector>(Over(l,s-9,s-1,0,0)){l.PointAt(s)};var from=new List<TrafficVector>{l.PointAt(s)};from.AddRange(Over(l,s+.8,s+10,0,0));
            return new TrafficErrand{Lane=l.Id,LeaveAt=s-9,BackAt=s+10,Stay=double.PositiveInfinity,Limit=4,In=into.ToArray(),Out=from.ToArray(),Purpose="Stop",Asked=true};
        }
        private void Sets_(Car car,double delay){var d=car.Body.Driver;if(d==null)return;d.GiveUp();if(d.Errand!=null&&!(!car.Loose&&d.SetsOff()))d.Errand.Until=World.Time+delay;}
        // Where it stands right now, because it gets no nearer.
        private bool StopsHere(Bound b)
        {
            var body=b.Car.Body;var d=body.Driver;if(d==null||body.Lane<0||body.Speed>.4||d.Changing||d.Passing)return false;var l=World.Network.Lanes[body.Lane];if(l.IsConnector||l.Length-body.LaneDistance<15)return false;d.GiveUp();if(d.Errand!=null&&d.Errand.Now!=TrafficErrand.Phase.In)return false;
            var at=body.Position;var from=new List<TrafficVector>{at};from.AddRange(Over(l,body.LaneDistance+2,body.LaneDistance+11,body.LaneOffset,0));d.Stands(new TrafficErrand{Lane=l.Id,LeaveAt=body.LaneDistance-1,BackAt=body.LaneDistance+11,Stay=double.PositiveInfinity,Limit=4,In=new[]{at-body.Forward*.5,at},Out=from.ToArray(),Purpose="Stop",Asked=true});return true;
        }
        // A quarter of a second of somebody bound for a kerb. True once it stands; missed: another place has to be found.
        private bool PullsIn(Bound b,bool kerb,out bool missed)
        {
            missed=false;var car=b.Car;var d=car.Body.Driver;if(d==null)return false;if(d.Errand!=null)return Stands(car)&&d.Errand.Until>World.Time+60;if(b.Lane<0){missed=true;return false;}
            if(car.Body.Lane!=b.Lane){if(d.FixedDestination!=b.Lane||d.Destination!=b.Lane)d.Head(b.Lane);return false;}
            if(car.Body.LaneDistance>b.S-3){b.Shut.Add((b.Lane,(int)(b.S/8)));b.Misses++;missed=true;return false;}
            if(!d.Free)return false;var lane=World.Network.Lanes[b.Lane];double v=car.Body.Speed;
            if(kerb)
            {
                Halt best=default;double off=17;bool any=false;foreach(var h in Halts(car,lane)){if(h.Bay>=0&&car.Body.Length>5.5)continue;double w=Math.Abs(h.Middle-b.S);if(w<off){off=w;best=h;any=true;}}
                if(any&&Goes(car,best))return false;
            }
            double room=v*v/5+15.5;if(b.S-car.Body.LaneDistance>room+22)return false;double s=Math.Max(b.S,car.Body.LaneDistance+room);if(s<lane.Length-13)d.Send(InLane(lane,s));return false;
        }

        // ---- every step ----

        private void Services()
        {
            if(Units.Count==0)return;Trips__();if(Now(20)){foreach(var car in Cars)car.Body.Bound=car.Unit!=null||car.Called||car==Own;Assigns();foreach(var c in Cases)if(c.Open)Keeps_(c);Harmed.RemoveAll(h=>World.Time>h.When+900);}
            foreach(var u in Units)
            {
                u.RearBefore=u.Rear;u.LiftBefore=u.Lift;u.Cot.Before=u.Cot.At;u.Cot.HeadingBefore=u.Cot.Heading;if(u.Load!=null)u.Load.Rest=0;
                if(u.Car.Loose&&(u.Job==null||u.Crew.Doing==Doing.Aboard&&u.Crew.Boarding<0)){Recovers(u);if(u.Car.Loose||u.Job==null)continue;}if(u.Now!=Unit.Part.Out&&u.Now!=Unit.Part.Back)u.Car.Body.Works=!u.Car.Body.Aside;if(u.Job!=null){if(!u.Job.MoveNext()){u.Job=null;Finished(u);}continue;}
                if(!Now(10))continue;var body=u.Car.Body;switch(u.Now)
                {
                    case Unit.Part.Out:
                    {
                        // The caller is somewhere else by now.
                        var c=u.Case;if(u.Lane>=0&&body.Driver.Errand==null&&(!c.Reached||u.Chase!=null)&&u.Service!=Service.Tow&&(World.Network.Lanes[u.Lane].PointAt(u.S)-Scene(u)).Length>75&&Now(80)){u.Lane=-1;u.Shut.Clear();}
                        if(u.Lane<0){Aims(u);if(u.Lane>=0)body.Driver.Head(u.Lane);}
                        if(Now(20)&&u.Chase==null)Beside(u);
                        if(u.Chase!=null&&(World.Time>u.ChaseUntil||u.Chase.Done)&&body.Driver.Errand==null){if(!u.Chase.Done){u.Chase.Done=true;if(u.Chase.By==null)foreach(var h in Harmed)if(h.By==null)h.Done=true;Say(u,Word.Fled);}TurnsHome(u);break;}double far=(body.Position-Scene(u)).Length;
                        // Slowly over the last bit, so that nobody shoots past.
                        if(u.Chase==null)body.Driver.Personality.SpeedFactor=u.Pace*(Slows(u)?.5:far<95?.62:body.Siren?Rush:1);
                        body.Room=u.Service==Service.Tow&&far<80?6.5:0;
                        // Near enough, and not on the way to a better place: here.
                        if(far<38&&body.Driver.Free&&(body.Lane!=u.Lane||body.LaneDistance>u.S-14)){var here=World.Network.Lanes[body.Lane];double s=body.LaneDistance+body.Speed*body.Speed/5+15.5;if(s<here.Length-13&&(u.Service!=Service.Tow||(here.PointAt(s)-Scene(u)).Length<Crane-3))body.Driver.Send(InLane(here,s));}
                        bool there=PullsIn(u,u.Service!=Service.Tow,out bool missed);if(missed)u.Lane=-1;
                        if(!there&&far<(u.Service==Service.Tow?Crane:Near_)&&body.Speed<.2&&(body.StoppedTime>9||World.Time>u.Since+200))there=StopsHere(u);
                        // Behind one of their own, who got there before them and stands in the lane: no nearer than that either.
                        if(!there&&u.Service!=Service.Tow&&body.Speed<.2&&body.StoppedTime>9&&body.WaitFor>=0&&World.Vehicles[body.WaitFor].Works&&u.Lane>=0&&far<Math.Min(Onfoot-10,(World.Network.Lanes[u.Lane].PointAt(u.S)-Scene(u)).Length+30))there=StopsHere(u);
                        if(!there)break;u.Now=Unit.Part.Works;c.Reached=true;body.Works=!body.Aside;Hastes(u,false);Say(u,Word.Arrived);u.Job=(u.Service==Service.Police?Police(u):u.Service==Service.Ambulance?Medic(u):u.Service==Service.Fire?FireCrew(u):Tows(u)).GetEnumerator();break;
                    }
                    case Unit.Part.Back:
                    {
                        if((body.Position-u.Home).Length<120)body.Driver.Personality.SpeedFactor=u.Pace*(body.Lane==u.Base.Lane.Id?.6:.75);else if(body.Driver!=null)body.Driver.Personality.SpeedFactor=u.Pace*(Slows(u)?.5:body.Siren?Rush:1);
                        if(Now(40)&&PlayerHeld!=u&&World.Time>u.Since+25&&body.Driver.Errand==null&&Unseen(body.Position,190)&&Unseen(u.Home,190)&&OutOfSight(body.Position)&&OutOfSight(u.Home)&&Vacant_(u))Bases(u);
                        if(GoesHome(u)){u.Lane=u.Base.Lane.Id;u.S=u.Base.S;body.Works=!body.Aside;Hastes(u,false);if(u.Rider!=null||u.Load!=null||PlayerHeld==u){u.Now=Unit.Part.Unloads;u.Job=(u.Load!=null?SetsDownLoad(u):Delivers(u)).GetEnumerator();}else u.Now=Unit.Part.Base;}
                        break;
                    }
                }
            }
            Flags_();
        }
        // They would come into the street in one lane and have to be in another at once: they would miss it and drive round the block for
        // ever. The same place in the lane they come in by does as well, as long as it is near enough.
        private void Beside(Unit u)
        {
            var b=u.Car.Body;if(u.Lane<0||b.Lane<0||b.Lane==u.Lane||double.IsInfinity(World.Router.Find(b.Lane,u.Lane,way_,true)))return;var lanes=World.Network.Lanes;int i=way_.Count-1;while(i>0&&(lanes[way_[i-1]].Left==way_[i]||lanes[way_[i-1]].Right==way_[i]))i--;
            int over=way_.Count-1-i;if(i==0||over==0||u.S>45*over+20)return;var into=lanes[way_[i]];var at=lanes[u.Lane].PointAt(u.S);double s=into.Project(at,out _);if(s>into.Length-13||(into.PointAt(s)-Scene(u)).Length>(u.Service==Service.Tow?Crane-1:36)||!FreeOf(u,into.Id,s,10))return;
            u.Lane=into.Id;u.S=s;b.Driver.Head(u.Lane);
        }
        // Looked at twice a second: slowly before a lane they have to leave.
        private bool Slows(Unit u){if(u.Car.Body.Driver.Changing)return u.Eases;return u.Eases=u.Car.Body.Driver.GetsOver(170);}
        private void Aims(Unit u)
        {
            u.Lane=-1;var at=Scene(u);if(u.Service==Service.Tow){if(!FindsRoad(u,at,Crane,9)){u.Shut.Clear();if(!FindsRoad(u,at,34,0))FindsRoad(u,at,200,0);}}
            else if(!Finds(u,at,Near_)&&!FindsRoad(u,at,40,4)&&!Finds(u,at,150)){u.Shut.Clear();FindsRoad(u,at,400,0);}
        }
        private TrafficVector Scene(Unit u)=>u.Chase!=null?(u.Chase.By==null?You:u.Chase.By.Position):u.Service==Service.Tow&&u.Case!=null&&!u.Case.OwnCar&&Wreck_(u) is Car w?w.Body.Position:u.Case?.At??u.Home;
        private void Finished(Unit u)
        {
            // Not here any more, but not far: after them.
            if(u.Now==Unit.Part.Works&&u.Service==Service.Police&&u.Rider==null&&PlayerHeld!=u&&u.Chase==null&&Runaway(u.Case) is Harm h){u.Chase=h;u.ChaseUntil=World.Time+240;u.Now=Unit.Part.Out;u.Since=World.Time;u.Lane=-1;u.Shut.Clear();u.Misses=0;u.Car.Body.Works=false;Hastes(u,true);Sets_(u.Car,1);Say(u,Word.Chases);return;}
            if(u.Now==Unit.Part.Works){TurnsHome(u);return;}u.Now=Unit.Part.Base;u.Case=null;
        }
        // Done here, or not needed: home.
        private void TurnsHome(Unit u)
        {
            var c=u.Case;if(c!=null&&u.Now==Unit.Part.Works&&u.Rider==null&&u.Load==null&&PlayerHeld!=u&&c.Units.Count==1&&c.Wanted.Count==0)Say(u,Word.Over);c?.Units.Remove(u);if(u.Rider==null&&u.Load==null)u.Case=null;
            u.Now=Unit.Part.Back;u.Car.Body.Room=0;u.Lane=-1;u.Shut.Clear();u.Misses=0;u.Since=World.Time;u.Chase=null;u.Car.Body.Works=false;Hastes(u,u.Rider!=null&&u.Service==Service.Ambulance);u.Car.Body.Driver.Head(u.Base.Lane.Id);Sets_(u.Car,1.2);
        }
        // Run into on the way: on as soon as it stands, or home by another way when it cannot.
        private void Recovers(Unit u)
        {
            var car=u.Car;if(car.Rest<4||!Now(20))return;bool on=(Player.Position-car.Body.Position).Length>4+car.Body.Length*.5&&World.Resume(car.Body);
            if(!on&&!(car.Rest>30&&Unseen(car.Body.Position,90)&&OutOfSight(car.Body.Position)&&FarPlace(car.Body,110)))return;Mend(car);car.Loose=false;car.Rest=car.Spin=0;car.Velocity=default;car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;
            var who=car.Body.Driver.Personality;who.SpeedFactor=u.Pace;who.Acceleration=u.Haste;who.LateralAcceleration=u.Bend;Hastes(u,u.Now==Unit.Part.Out||u.Rider!=null&&u.Service==Service.Ambulance);u.Lane=-1;
        }
    }
}
