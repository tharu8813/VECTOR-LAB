using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The tow trucks. Each has its place at the kerb before the garage and stands there until somebody calls. Then it drives
    // through the town like everybody else, only that it may pass a red light when nobody comes, goes for the car it was
    // called for (CityLifeTowing), and drives home again. Here is also how somebody who is called finds a place to stop at.
    public sealed partial class CityLife
    {
        // Something they were called for. What it is they find out there.
        public sealed class Case
        {
            public int Id;public TrafficVector At;public double Since;
            // The player wants their own car fetched.
            public bool OwnCar;
            // Those who are on their way or at work, and how many more are to come.
            public readonly List<Unit> Units=new List<Unit>();internal int Wanted;internal bool Reached;internal double Looked;public int Towed;
            public bool Open=>Units.Count>0||Wanted>0;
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
            public int Number;public Part Now;public Case Case;public Person Crew;
            // The car behind the truck, by which end it hangs there, and how far it is up. The hook: 0 up at the boom, 1 at the car.
            public Car Load;public bool ByRear,Hitched;public double Lift,LiftBefore,Hook_,Hook_Before;
            // The one they are after, how the truck gets at it, and where on its way there it is.
            internal Car Hook;internal bool Own;internal double Asks_;internal Approach Plan;internal double Along;internal Halt Base;internal bool Past;
            internal TrafficVector Home;internal SpatialCityVenues.Site House;public double Away=>(Home-new TrafficVector(House.Door.x,House.Door.z)).Length;internal IEnumerator<int> Job;internal double Pace;internal bool Eases;
            // The winch or the lift runs.
            public bool Winds=>Load!=null&&Now!=Part.Back&&(Hook_>0&&Hook_<1||Lift>0&&Lift<1||Load.Body.Position.X!=Load.Before.X);
            public bool Lights=>Now==Part.Out||Now==Part.Works||Load!=null;
            public bool Free=>(Now==Part.Base||Now==Part.Back)&&Load==null&&Case==null&&!Car.Loose&&Crew.Doing==Doing.Aboard;
        }
        // What the control room hears from them, for whoever called.
        public enum Word { Sent, Busy, Arrived, Nothing, TakesOwn, Loaded, TooFar, OwnReady, Over, Calling, Protests, Settled, Refused, StepBack, Cares, Sorry, Thanks, GetIn, Escapes, Insured }
        public readonly struct Report{public readonly Word Word;public readonly Case Case;public readonly Unit Unit;public readonly Person Who;public Report(Word word,Case about,Unit unit,Person who=null){Who=who;Word=word;Case=about;Unit=unit;}}
        public readonly Queue<Report> Notes=new Queue<Report>();
        private void Say(Unit u,Word word){if(Notes.Count<64)Notes.Enqueue(new Report(word,u.Case,u));}
        public sealed partial class Car
        {
            public Unit Unit;
            // On that truck, or on its way up there or down.
            public Unit On;
            // Called by the player, or driven for them.
            internal bool Called;
            // Not in the town now; towed since it was wrecked.
            public bool Hidden,Shifted;
            // So many trucks could not get at it.
            internal int Refused;
        }
        public readonly List<Unit> Units=new List<Unit>();
        public readonly List<Case> Cases=new List<Case>();
        private TrafficRandom duty;private int caseNumber;
        // A wreck that far from where somebody called belongs to it.
        public const double Near_=45;

        private void LayServices(int seed)
        {
            duty=new TrafficRandom(seed+1300);if(!SpatialCity.Seoul||SpatialCityVenues.All==null)return;if(corners==null)Corners();
            SpatialCityVenues.Site house=null;foreach(var s in SpatialCityVenues.All)if(s.Sort==SpatialCityVenues.Sort.Garage){house=s;break;}if(house!=null)for(int k=0;k<2;k++)Stage(house);
            LayOwn();nextRow=duty.Range(240,420);
        }
        private void Stage(SpatialCityVenues.Site house)
        {
            int model=TownFleet.Pickup;var kind=TownFleet.Models[model];var car=new Car{Kind=Kind.Van,Model=model,Colour=0};
            var u=new Unit{Number=Units.Count,Car=car,House=house,Home=new TrafficVector(house.Door.x,house.Door.z)};car.Unit=u;var trial=new TrafficVehicle{Length=kind.Length,Width=kind.Width};car.Body=trial;
            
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
                var v_=World.AddCar(at.Id,Math.Max(4,u.S-8),0,new DriverPersonality{SpeedFactor=1.22,TimeGap=.9,Reaction=.2,Acceleration=2.3,Braking=2.8,Politeness=.12,CrossingMargin=1.4});v_.Length=kind.Length;v_.Width=kind.Width;v_.Eye=1.9;v_.Wheelbase=TruckBase;
                car.Body=v_;var stop=WayTo(h);stop.Asked=true;v_.Driver.Stands(stop);u.Base=h;u.Lane=at.Id;u.Home=h.Stop;
            }
            if(car.Body==trial)return;
            // Nobody at the wheel of one wears a suit.
            car.Who=133+Units.Count*37;while(CityLooks.Suit(car.Who))car.Who++;
            car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;Suit(car);u.Pace=car.Body.Driver.Personality.SpeedFactor;Cars.Add(car);
            var p=new Person{Side=.5,Pace=1.5,Look=car.Who,Stride=0,Margin=1.5,Doing=Doing.Aboard,Even=true,Crew=u};p.Position=p.Before=Away(150+Units.Count);u.Crew=p;People.Add(p);Units.Add(u);
        }

        // The house stands on the other side of a street: whoever is brought there would have to cross it.
        private static bool Beyond_(Halt h,TrafficVector door)
        {var over=door-h.Stop;if(TrafficVector.Dot(over,h.Along.Left)>1)return true;double far=over.Length;for(double s=4;s<far;s+=1){var p=h.Stop+over*(s/far);if(SpatialCity.Curb(p.X,p.Z,out _,out _)>.2)return true;}return false;}
        // Where a bus has to get by nobody stands all day.
        private static double OnBusWay(RoadLane l,TrafficVector at)
        {
            foreach(var stop in BusStops.All)if(stop.Lane==l.Id||(stop.Kerb-at).Length<26)return 3000;if(TaxiStands.Covers(at,9))return 3000;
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
        public Case Call(TrafficVector at,bool ownCar=false)
        {
            if(Units.Count==0)return null;Case c=null;foreach(var o in Cases)if(o.Open&&(o.At-at).Length<60){c=o;break;}
            if(c==null){c=new Case{Id=++caseNumber,At=at,Since=World.Time};Cases.Add(c);if(Cases.Count>40)Cases.RemoveAll(o=>!o.Open&&o!=c);}
            c.OwnCar|=ownCar;Wants(c);Assigns();return c;
        }
        private int Wrecks(Case c){int n=0;foreach(var car in Cars)if(Wrecked(car,c.At,Near_))n++;return n;}
        // One truck for every wreck, as far as there are any.
        private void Wants(Case c,int least=1){int n=c.Wanted;foreach(var u in c.Units)if(u.Load==null)n++;for(int all=Math.Max(least,Math.Min(Units.Count,Wrecks(c)+(c.OwnCar?1:0)));n<all;n++)c.Wanted++;}
        // Nobody is needed any more.
        public void CallOff(Case c){if(c==null)return;c.Wanted=0;foreach(var u in new List<Unit>(c.Units))if(u.Now==Unit.Part.Out)TurnsHome(u);}
        private void Assigns()
        {
            foreach(var c in Cases)while(c.Wanted>0)
            {
                Unit best=null;double least=double.MaxValue;foreach(var u in Units){if(!u.Free)continue;double d=(u.Car.Body.Position-c.At).Length;if(d<least){least=d;best=u;}}
                if(best==null)break;c.Wanted--;best.Case=c;c.Units.Add(best);best.Now=Unit.Part.Out;best.Since=World.Time;best.Lane=-1;best.Plan=null;best.Hook=null;best.Shut.Clear();best.Misses=0;
                Nearer_(best.Car,c.At);best.Car.Body.Hurries=true;var e=best.Car.Body.Driver.Errand;if(e!=null)e.Until=World.Time+1.4;Say(best,Word.Sent);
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
            if(pick<0)return false;Retire(car);double pace=b.Driver.Personality.SpeedFactor,haste=b.Driver.Personality.Acceleration,bend=b.Driver.Personality.LateralAcceleration;World.Return(b,pick,22);var who=b.Driver.Personality;who.SpeedFactor=pace;who.Acceleration=haste;who.LateralAcceleration=bend;who.TimeGap=.9;who.Reaction=.2;who.Politeness=.12;who.CrossingMargin=1.4;b.Aside=false;car.Before=b.Position;car.HeadingBefore=b.Heading;return true;
        }
        // Straight into its own place, while the picture is dark or nobody can see either place.
        private void Bases(Unit u){if(u.Car.Loose)return;Retire(u.Car);var way=WayTo(u.Base);way.Asked=true;way.Purpose="Base";u.Car.Body.Driver.Stands(way);u.Car.Before=u.Car.Body.Position;u.Car.HeadingBefore=u.Car.Body.Heading;if(u.Load!=null)u.Load.Body.Position=Hitch(u)-u.Car.Body.Forward*(u.Load.Body.Length*.5);}
        private bool Vacant_(Unit u){foreach(var o in World.Vehicles)if(o!=u.Car.Body&&!o.Walker&&o!=u.Load?.Body&&(o.Position-u.Base.Stop).Length<7)return false;return true;}
        // Seconds until it is there, by the way it has to drive; 0 once it is.
        public double Arrives(Unit u)=>u.Now!=Unit.Part.Out||u.Case==null?0:Arrives(u,u.Case.At);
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
        private bool StopsHere(Bound b,double room=15)
        {
            var body=b.Car.Body;var d=body.Driver;if(d==null||body.Lane<0||body.Speed>.4||d.Changing||d.Passing)return false;var l=World.Network.Lanes[body.Lane];if(l.IsConnector||l.Length-body.LaneDistance<room)return false;d.GiveUp();if(d.Errand!=null&&d.Errand.Now!=TrafficErrand.Phase.In)return false;
            var at=body.Position;var from=new List<TrafficVector>{at};from.AddRange(Over(l,body.LaneDistance+2,body.LaneDistance+11,body.LaneOffset,0));d.Stands(new TrafficErrand{Lane=l.Id,LeaveAt=body.LaneDistance-1,BackAt=Math.Min(body.LaneDistance+11,l.Length-1),Stay=double.PositiveInfinity,Limit=4,In=new[]{at-body.Forward*.5,at},Out=from.ToArray(),Purpose="Stop",Asked=true});return true;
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
            Trips__();if(Units.Count==0)return;if(Now(20)){foreach(var car in Cars)car.Body.Bound=car.Unit!=null||car.Called||car==Own;
                // One that was not to be seen before, or that the first truck had to leave.
                if(Now(200))foreach(var c in Cases)if(c.Reached&&World.Time<c.Since+1500)Wants(c,0);Assigns();}
            foreach(var u in Units)
            {
                u.LiftBefore=u.Lift;u.Hook_Before=u.Hook_;if(u.Load!=null){u.Load.Rest=0;u.Load.Velocity=default;if(u.Hitched)Trails(u);}var body=u.Car.Body;
                if(u.Car.Loose&&(u.Job==null||u.Crew.Doing==Doing.Aboard&&u.Crew.Boarding<0)){Recovers(u);if(u.Car.Loose||u.Job==null)continue;}if(u.Now!=Unit.Part.Out&&u.Now!=Unit.Part.Back)body.Works=!body.Aside;
                if(u.Job!=null){if(!u.Job.MoveNext()){u.Job=null;if(u.Now==Unit.Part.Works)TurnsHome(u);else{u.Now=Unit.Part.Base;u.Case=null;}}continue;}
                if(!Now(10))continue;if(u.Now==Unit.Part.Out)Comes_(u);else if(u.Now==Unit.Part.Back)
                {
                    body.Driver.Personality.SpeedFactor=u.Pace*((body.Position-u.Home).Length<120?body.Lane==u.Base.Lane.Id?.6:.75:Slows(u)?.5:u.Load!=null?.85:1);
                    if(Now(40)&&World.Time>u.Since+25&&body.Driver.Errand==null&&Unseen(body.Position,190)&&Unseen(u.Home,190)&&OutOfSight(body.Position)&&OutOfSight(u.Home)&&Vacant_(u))Bases(u);
                    if(GoesHome(u)){u.Lane=u.Base.Lane.Id;u.S=u.Base.S;body.Works=!body.Aside;body.Hurries=false;body.Drags=0;if(u.Load!=null){u.Now=Unit.Part.Unloads;u.Job=SetsDownLoad(u).GetEnumerator();}else u.Now=Unit.Part.Base;}
                }
            }
        }
        // Looked at twice a second: slowly before a lane they have to leave.
        private bool Slows(Unit u){if(u.Car.Body.Driver.Changing)return u.Eases;return u.Eases=u.Car.Body.Driver.GetsOver(170);}
        // Done here, or not needed: home.
        private void TurnsHome(Unit u)
        {
            var c=u.Case;if(c!=null&&u.Now==Unit.Part.Works&&u.Load==null&&c.Units.Count==1&&c.Wanted==0)Say(u,Word.Over);c?.Units.Remove(u);if(u.Load==null){u.Case=null;u.Hook=null;}
            u.Now=Unit.Part.Back;u.Lane=-1;u.Plan=null;u.Shut.Clear();u.Misses=0;u.Since=World.Time;var b=u.Car.Body;b.Room=0;b.Halts=false;b.Works=false;b.Hurries=u.Load!=null;b.Drags=u.Load!=null?u.Load.Body.Length+.5:0;b.Driver.Head(u.Base.Lane.Id);Sets_(u.Car,1.2);
        }
        // Run into on the way: on as soon as it stands, or home by another way when it cannot.
        private void Recovers(Unit u)
        {
            var car=u.Car;if(car.Rest<4||!Now(20))return;bool on=(Player.Position-car.Body.Position).Length>4+car.Body.Length*.5&&World.Resume(car.Body);
            if(!on&&!(car.Rest>30&&Unseen(car.Body.Position,90)&&OutOfSight(car.Body.Position)&&FarPlace(car.Body,110)))return;Mend(car);car.Loose=false;car.Rest=car.Spin=0;car.Velocity=default;car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;
            car.Body.Bodied=false;car.Body.Driver.Personality.SpeedFactor=u.Pace;car.Body.Hurries=u.Now==Unit.Part.Out||u.Load!=null;u.Lane=-1;u.Plan=null;
        }
    }
}
