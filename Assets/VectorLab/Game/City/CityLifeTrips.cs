using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Nobody drives round and round: every trip goes to a street or a car park where there is room, and ends there. Some
    // see to something and come back to the wheel. Others leave the car for good and are people of the street from then on,
    // and later somebody else out of the street gets into it and drives off.
    public sealed partial class CityLife
    {
        public sealed partial class Car
        {
            // It stands there without a driver until somebody comes for it, from when on; and nobody sits beside the wheel.
            public bool Left;internal double LeftUntil;
            internal bool Alone;
            // The lane they are on their way to, since when, whether there should be a place, and how often there was none.
            internal int Bound=-1,Looked;internal double BoundAt;internal bool Stops;
        }
        public sealed partial class Person
        {
            // Will not come back to the car.
            internal bool Quits;
        }
        // Lanes with places beside them.
        private readonly List<int> quays=new List<int>();
        public int Arrivals{get;private set;}
        public int LeftCars{get;private set;}
        public int Quays=>quays.Count;
        public int Fetched{get;private set;}
        // So many of those who drive may stand somewhere at once.
        private const double MostStanding=.42;
        private static bool Row_(List<Spot> list,int i,double length)
        {Spot a=list[i],b=list[i+1],c=list[i+2];return !(a.Owned||b.Owned||c.Owned||a.By!=null||b.By!=null||c.By!=null||c.S-a.S>13.5)&&a.S-5.6>=14&&c.S+6<=length-2;}
        private bool Room_(int lane)
        {
            if(spotsOf.TryGetValue(lane,out var list)){double l=World.Network.Lanes[lane].Length;for(int i=0;i+2<list.Count;i++)if(Row_(list,i,l))return true;}
            foreach(var y in yards)if(y.Lane==lane&&y.By==null)return true;return false;
        }
        private void LayTrips(bool stand)
        {
            quays.Clear();foreach(var l in World.Network.Lanes)if(!l.IsConnector&&Room_(l.Id))quays.Add(l.Id);if(!stand||quays.Count==0)return;
            // Some stand somewhere from the start.
            int cars=0,want=0;foreach(var c in Cars)if(Drives_(c))cars++;want=(int)(cars*.2);
            foreach(var car in Cars)
            {
                if(want<=0)break;if(!Drives_(car)||car.Body.Length>5||car.Body.Position.Length<60)continue;
                for(int tries=0;tries<6;tries++)
                {
                    int id=quays[plans.Index(quays.Count)];if(!spotsOf.TryGetValue(id,out var list)||list.Count<3)continue;var lane=World.Network.Lanes[id];int i=plans.Index(list.Count-2);if(!Row_(list,i,lane.Length))continue;
                    var at=lane.PointAt(list[i+1].S);if(at.Length<40||!Vacant_(car,at))continue;var way=ToSpot(lane,list,i,1e9);way.Asked=true;car.Body.Driver.Stands(way);list[i].By=list[i+1].By=list[i+2].By=car;
                    car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;Leaves_(car,plans.Range(5,240));want--;break;
                }
            }
        }
        private bool Vacant_(Car car,TrafficVector at){foreach(var o in World.Vehicles)if(o!=car.Body&&!o.Walker&&(o.Position-at).SquareLength<81)return false;return true;}
        private static bool Drives_(Car car)=>!car.Owned&&!car.Loose&&!car.Outer&&!car.Called&&car.Kind!=Kind.Taxi&&!car.Hired&&!car.Body.External&&car.Body.Driver!=null;
        private void Leaves_(Car car,double seconds){car.Left=car.Alone=true;car.LeftUntil=World.Time+seconds;car.Bound=-1;LeftCars++;}

        // ---- on the way ----

        // Every quarter of a second: where each of them is going.
        private void Trips_()
        {
            if(steps%80==0)Refills();int cars=0,stand=0;foreach(var car in Cars){if(car.Kind==Kind.Taxi||car.Kind==Kind.Bus||car.Owned||car.Outer||car.Unit!=null||car.Called)continue;cars++;if(car.Left||car.Body.Driver?.Errand!=null)stand++;}
            bool full=quays.Count==0||stand>=cars*MostStanding;int asked=0;
            foreach(var car in Cars)
            {
                if(car.Left)
                {
                    // Run into while nobody was in it: it stays there until it is taken away.
                    if(car.Loose){if(car.Trouble!=Trouble.None){car.Trouble=Trouble.None;car.Rig?.Off();}}else if(car.Body.Driver.Errand==null)car.Left=false;continue;
                }
                if(!Drives_(car))continue;var d=car.Body.Driver;if(d.Errand!=null)continue;
                if(car.Bound<0||d.FixedDestination!=car.Bound||World.Time>car.BoundAt+600){if(asked++<4&&!(plans.Next()<.4&&Brings(car)))Sets(car,full,null);continue;}
                if(car.Body.Lane!=car.Bound)continue;var lane=World.Network.Lanes[car.Bound];
                if(car.Stops&&d.Free&&(ToYard(car,true)||ToKerb(car,true))){Arrivals++;car.Bound=-1;car.Looked=0;d.Head(-1);continue;}
                // There, or past the last place: the next street then, and after a few of them another part of the town.
                if(car.Body.LaneDistance<Math.Min(lane.Length*.5,lane.Length-30)&&car.Stops||asked>=4)continue;asked++;
                if(!car.Stops){Arrivals++;car.Looked=0;Sets(car,full,null);}else if(++car.Looked<3)Sets(car,full,car.Body.Position);else{car.Looked=0;Sets(car,true,null);}
            }
        }
        // A new way to go: near that place, or somewhere else in the town.
        private void Sets(Car car,bool full,TrafficVector? near)
        {
            var at=car.Body.Position;int pick=-1;double best=double.MaxValue;bool stops=!full;
            for(int tries=0;tries<16;tries++)
            {
                int id=stops&&tries<12?quays[plans.Index(quays.Count)]:plans.Index(World.Network.Lanes.Count);var lane=World.Network.Lanes[id];if(lane.IsConnector||lane.Loops||id==car.Body.Lane||lane.Length<40)continue;
                var to=lane.PointAt(lane.Length*.5);double d=(to-at).Length;if(d<90||SpatialCityHill.Here&&(to-Peak).Length<400)continue;bool room=stops&&Room_(id);if(stops&&tries<12&&!room)continue;
                // Far enough to be worth the drive; those who look for a place take the nearest one.
                double cost=near.HasValue?d:Math.Abs(d-(car.BoundAt==0?plans.Range(90,520):plans.Range(260,760)));// The middle of the town draws them.
                if(!near.HasValue)cost+=to.Length*.35;if(!room&&stops)cost+=5000;if(cost<best){best=cost;pick=id;}
            }
            if(pick<0)return;if(car.Alone&&Unseen(at,200))car.Alone=false;car.Stops=stops&&Room_(pick);car.Bound=pick;car.BoundAt=World.Time+1e-3;car.Body.Driver.Head(pick);
        }

        // ---- out of the car for good, and into one ----

        // Someone in the back who wants to be somewhere: set down there at the kerb.
        public int Brought{get;private set;}
        private bool Brings(Car car)
        {
            var at=car.Body.Position;if(calls==null||!housed||homes.Count==0||car.Body.Length>5||car.Body.Lane<0||World.Network.Lanes[car.Body.Lane].IsConnector||!Unseen(at,120)||!OutOfSight(at))return false;int n=0,free=0;Person who=null;
            foreach(var c in Cars)if(c.Fare!=null&&c.Kind!=Kind.Taxi)n++;if(n>=(Cars.Count-outerCars.Count)/8)return false;foreach(var p in People)if(Spare(p)){free++;who=p;}if(free<MostOut/3)return false;
            int to=Somewhere(at,200,800,car.Body.Lane);if(to<0)return false;who.Look=plans.Index(4000);car.Fare=new Ride_{Who=who,Now=Ride_.Part.Rides,To=to,Since=World.Time};who.Cab=car;who.Boarding=who.BoardingBefore=0;car.Bound=-1;return true;
        }
        private static bool Spare(Person p)=>p.Doing==Doing.Aboard&&p.Ride==null&&p.Cab==null&&!p.Tours&&!p.Hub&&p.Crew==null&&!p.Hired;
        // Far from the player some of those on foot have driven off, so that there is always somebody at the wheel to get out.
        private void Refills()
        {
            int free=0;foreach(var p in People)if(Spare(p))free++;if(free>=MostOut/2)return;
            for(int first=plans.Index(People.Count),k=0;k<People.Count;k++)
            {
                var p=People[(first+k)%People.Count];if(!Easy(p)||!Alone_(p)||!Unseen(p.Position,Seen+40)||!OutOfSight(p.Position))continue;p.Even=true;Aboard(p);return;
            }
        }
        private bool Alone_(Person p)=>!p.Within&&!p.Tours&&!p.Hub&&p.Cab==null&&p.Ride==null&&p.Doing==Doing.Walk&&p.With==null&&p.Friend==null&&p.Bike==null&&!p.Runner&&p.Hurt==null&&p.Aids==null&&!Tipsy(p);
        private void Lives(Person p,TrafficVector at){p.Home=Near(homes,at,30,320)??p.Home;p.Work=null;if(p.Back==0)Hours(p);}
        private int Left_(){int n=0;foreach(var c in Cars)if(c.Left)n++;return n;}
        private bool MayLeave(Car car,TrafficErrand e)=>housed&&car.Kind!=Kind.Taxi&&!car.Company&&!car.Crumpled&&!Equals(e.Purpose,"Fuel")&&homes.Count>0&&Left_()<(Cars.Count-outerCars.Count)/4;
        // From the door to the pavement, and no way back.
        private bool WalksOff(Person p,TrafficErrand e)
        {
            var car=p.Ride;double wide=car.Body.Width*.5;int lot=Equals(e.Purpose,"Park")?SpatialCityParking.Of(car.Body.Position.X,car.Body.Position.Z):-1;TrafficVector kerb;
            if(lot>=0){var s=SpatialCityParking.Sites[lot];p.Path.Add(new Goal{P=At(car,-wide-.45,car.Body.Length*.5+.9),OnRoad=true});p.Path.Add(new Goal{P=new TrafficVector(s.X1-3.6,s.Middle),OnRoad=true});kerb=new TrafficVector(s.X1+1.2,s.Middle);}
            else{kerb=Pavement(At(car,wide+1.8,-car.Body.Length*.5));if(Opens(car)&&trips.Next()<.15&&FreeAhead(car))UnderBonnet(p,car,true);int first=p.Path.Count;Round(p,car,wide+.95,false);if(Opens(car)&&trips.Next()<.35){p.Fetches=true;car.Load=true;p.Path.Insert(first+1,AtBoot(car,trips.Range(5,8)));}}
            if(SpatialCity.BlockAt(kerb.X,kerb.Z)==null){p.Path.Clear();p.Fetches=false;return false;}p.Path.Add(new Goal{P=kerb,OnRoad=true});p.Quits=true;return true;
        }
        // On the pavement: somebody of the street from now on.
        private void Gone(Person p)
        {
            var car=p.Ride;car.Out=null;p.Ride=null;p.Quits=false;p.AtDoor=false;p.Doing=InStreet(p)?Doing.Cross:Doing.Walk;p.On=null;p.Arrived=-1;p.Stood=p.Came=null;p.From=-1;Leaves_(car,plans.Range(45,240));Register(p,false);
            if(p.Carries){p.Load=Load.Bag;p.Drop=World.Time+600;}Lives(p,p.Position);p.NextAim=World.Time;p.NextDue=p.Carries?0:World.Time+60;Home(p);
        }
        private void Hours(Person p){double early=hours.Next(),late=hours.Next();p.Starts=6.4+4*early*Math.Sqrt(early);p.Back=late>.87?hours.Range(24.5,28.6):18.4+5.6*late;p.Rest=hours.Range(10,20);}
        // Somebody who is out has had enough of walking and goes to a car that stands near by.
        private void Fetches_()
        {
            if(!housed)return;foreach(var car in Cars)
            {
                if(!car.Left||car.Out!=null||car.Loose||World.Time<car.LeftUntil||!Stands(car))continue;car.LeftUntil=World.Time+plans.Range(6,14);
                double wide=car.Body.Width*.5;int lot=SpatialCityParking.Of(car.Body.Position.X,car.Body.Position.Z);TrafficVector kerb,aisle=default;if(lot>=0){var s=SpatialCityParking.Sites[lot];kerb=new TrafficVector(s.X1+1.2,s.Middle);aisle=new TrafficVector(s.X1-3.6,s.Middle);}else kerb=Pavement(At(car,wide+1.8,-car.Body.Length*.5));
                var b=SpatialCity.BlockAt(kerb.X,kerb.Z);if(b==null||!SideOf(b.Id,kerb,9,out int side))continue;Person who=null;Field way=null;double best=110;
                crowd.Query(kerb,best,close);foreach(int id in close)
                {
                    var p=People[id];double d=(p.Position-kerb).Length;if(d>=best||!Willing(p)||!Alone_(p))continue;
                    if(Far_(p,way??=Lay(Line(b.Id,side,kerb,.5),b.Id,side),false)>190)continue;best=d;who=p;
                }
                if(who==null)continue;Unplan(who);if(!Leads(who,way,false)){Settle(who);continue;}
                who.Path.Add(new Goal{P=kerb});if(lot>=0){who.Path.Add(new Goal{P=aisle,OnRoad=true});who.Path.Add(new Goal{P=At(car,-wide-.45,car.Body.Length*.5+.9),OnRoad=true});who.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});}else
                {
                    int first=who.Path.Count;Round(who,car,wide+.95,true);if(who.Carries&&Opens(car))who.Path.Insert(first+1,AtBoot(car,trips.Range(5.5,9)));
                }
                who.Aim=Aim.Car;who.Ride=car;car.Out=who;who.Left=car.Body.Position;who.Roams=320;who.Lost=0;who.Boarding=who.BoardingBefore=-1;who.Handled=who.Leaving=who.Returning=who.Buys=who.Fetches=who.Quits=who.AtDoor=false;return;
            }
        }
        // Whoever gets in drives it from now on.
        private void Takes_(Person p,Car car){if(!car.Left)return;car.Left=false;car.Alone=true;car.Who=p.Look;p.Even=true;car.Bound=-1;Fetched++;}
    }
}
