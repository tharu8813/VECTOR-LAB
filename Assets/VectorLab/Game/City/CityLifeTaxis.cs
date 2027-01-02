using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Taxis: somebody at the kerb puts an arm up, one pulls in, they get in behind, and where they wanted to go they get out
    // and the taxi drives on without them. At the top of Namsan taxis wait in a row for those who come from the tower.
    public sealed partial class CityLife
    {
        // One ride, from the arm that goes up to the door that falls shut.
        public sealed class Ride_
        {
            public enum Part { Comes, Boards, Rides, Alights }
            public Person Who;public Part Now;internal int To=-1;internal bool Top;
            // The lane and the place on it where they wait, and whether the taxi is on its way in there.
            internal int Lane=-1;internal double At;internal bool Sent;internal double Since;internal int Missed;
        }
        public sealed partial class Car
        {
            public Ride_ Fare;
            // On the way up to wait there; and which place in the row it has, 0 in front.
            internal bool Up;internal int Rank=-1;
            internal bool Hired=>Fare!=null||Up||Rank>=0||Bus!=null||Unit!=null||Called||Stand!=null;
        }
        public sealed partial class Person{public Car Cab;}
        // The seat behind the one beside the driver, from that one.
        public const float RearSeat=-.98f;
        // With a bench behind the front seats and a door to it.
        public static bool TakesGuests(int model)=>model!=TownFleet.Sport&&model!=TownFleet.Coupe&&model!=TownFleet.Pickup&&model!=TownFleet.Van&&model!=TownFleet.Offroad&&model!=TownFleet.Bus;
        public int Hails{get;private set;}
        public int Fares{get;private set;}
        private TrafficRandom calls;
        private int loop=-1;
        private readonly Car[] rank=new Car[4];
        private double[] rankAt;
        private double rankOut;

        // Beside the rear door on the side of the kerb.
        public static TrafficVector Rear(Car car){var s=TownFleet.Seat(car.Model);return At(car,-CarBoarding.Beside.x-s.x,CarBoarding.Beside.z+s.z+RearSeat);}
        private void LayRank(TrafficRandom dice)
        {
            // The one before the tower: there are others outside of the city.
            var places=SpatialCityPeak.Rank();double near=60;foreach(var l in World.Network.Lanes)if(l.Loops){var p=new TrafficVector(places[0].X,places[0].Z);double far=(l.PointAt(l.Project(p,out _))-p).Length;if(far<near){near=far;loop=l.Id;}}
            if(loop<0)return;var round=World.Network.Lanes[loop];rankAt=new double[rank.Length];
            for(int i=0;i<rank.Length;i++){rankAt[i]=round.Project(new TrafficVector(places[i].X,places[i].Z),out double lateral);rankOut+=lateral/rank.Length;}
            int start=round.Successors[0];for(int i=0;i<3;i++)
            {
                var v=World.AddCar(start,20+i*20,0,DriverPersonality.Random(dice));var car=new Car{Body=v,Kind=Kind.Taxi,Model=TownFleet.Taxi,Colour=dice.Index(8)};v.Length=TownFleet.Models[car.Model].Length;v.Width=TownFleet.Models[car.Model].Width;
                v.Driver.Stands(ToRank(i,true));car.Before=v.Position;car.HeadingBefore=v.Heading;car.Rank=i;rank[i]=car;Cars.Add(car);Suit(car);
            }
        }
        // Into that place: from the lane, or from the place behind it.
        private TrafficErrand ToRank(int i,bool near)
        {
            var l=World.Network.Lanes[loop];double s=rankAt[i],begin=near?s-3:s-17,end=s+17;var into=new List<TrafficVector>(Over(l,begin,s-1,near?rankOut:0,rankOut));into.Add(l.PointAt(s)+l.DirectionAt(s).Left*rankOut);
            var from=new List<TrafficVector>{into[into.Count-1]};from.AddRange(Over(l,s+.8,end,rankOut,0));return new TrafficErrand{Lane=loop,LeaveAt=begin,BackAt=end,Stay=1e9,Limit=3.2,In=into.ToArray(),Out=from.ToArray(),Purpose="Rank",Asked=true};
        }
        private static bool Stands(Car car)=>car.Body.Driver?.Errand!=null&&car.Body.Driver.Errand.Now==TrafficErrand.Phase.Stay&&car.Body.Speed<.05;
        private bool Vacant(Car car)=>car.Kind==Kind.Taxi&&!car.Owned&&!car.Loose&&!car.Hired&&car.Out==null&&!car.Crumpled&&car.Body.Driver!=null;

        private void Taxis()
        {
            if(Now(40)&&calls!=null)Call();if(!Now(10)||calls==null)return;int busy=0,waits=0,up=0;foreach(var car in Cars)
            {
                if(car.Unit!=null||car.Called||car.Owned||car.Kind!=Kind.Taxi&&car.Fare==null)continue;if(car.Kind!=Kind.Taxi){if(!car.Loose)Drives(car);continue;}if(car.Loose){car.Up=false;if(car.Rank>=0){rank[car.Rank]=null;car.Rank=-1;}}
                if(car.Fare!=null){busy++;if(car.Fare.Now==Ride_.Part.Comes)waits++;if(car.Fare.Top)up++;}else if(car.Up)up++;if(!car.Loose)Drives(car);
            }
            int full=0;foreach(var car in rank)if(car!=null)full++;
            if(loop>=0)Row();Rows_();
            int most=SpatialCity.Seoul?24:7;if(busy>=most||waits>=5)return;
            int city=Cars.Count-outerCars.Count;
            for(int first=calls.Index(Math.Max(1,city)),k=0;k<city;k++)
            {
                var car=Cars[(first+k)%city];if(!Vacant(car)||!car.Body.Driver.Free||car.Body.Speed<2.5)continue;
                // Too few wait at the tower: up there without anybody.
                if(loop>=0&&full+up<2){car.Up=true;car.Body.Driver.Head(World.Network.Lanes[loop].Successors[0]);return;}
                if(Hailed(car,full+up))return;
            }
        }
        // Where a taxi can stop ahead on its lane: three free bays in a row, or close to the kerb where nobody may park.
        // The way in and out is laid only for the one that is chosen.
        internal struct Halt{public RoadLane Lane;public double S,Off,Middle;public TrafficVector Stop,Along;public int Bay;}
        private readonly List<Halt> halts=new List<Halt>();
        private bool Kerbed(RoadLane l)=>!l.IsConnector&&l.Right<0&&l.Left>=0&&l.Length>62&&!spotsOf.ContainsKey(l.Id);
        private List<Halt> Halts(Car car,RoadLane lane)
        {
            halts.Clear();if(lane.Id==loop&&car.Called)
            {
                int at=rank.Length;while(at>0&&rank[at-1]==null)at--;if(at<rank.Length&&car.Rank<0){double s=rankAt[at];var way=lane.DirectionAt(s);halts.Add(new Halt{Lane=lane,S=s,Off=rankOut,Middle=s,Stop=lane.PointAt(s)+way.Left*rankOut,Along=way,Bay=AtRank-at});}return halts;
            }
            if(spotsOf.TryGetValue(lane.Id,out var list))
            {
                for(int i=0;i+2<list.Count;i++)if(Fits(car,lane,list,i)){var s=list[i+1];var way=lane.DirectionAt(s.S);halts.Add(new Halt{Lane=lane,Middle=((list[i].S-5.6)+(list[i+2].S+6))*.5,Stop=lane.PointAt(s.S)+way.Left*(s.Lateral+.2),Along=way,Bay=i});}
                return halts;
            }
            bool called=car.Called;if(called?!Sided(lane):!Kerbed(lane))return halts;double v=car.Body.Speed;
            for(double s=Math.Max(24,car.Body.LaneDistance+v*v/5+15);s<lane.Length-(called?17:28);s+=called?2.5:5)
            {
                var way=lane.DirectionAt(s);var at=lane.PointAt(s);double room=SpatialCity.Curb(at.X,at.Z,out _,out _),half=car.Body.Width*.5;if(room<half+.2||room>3.4||Claimed(car,lane.Id,s))continue;double off=-Math.Max(0,room-half-.32);
                halts.Add(new Halt{Lane=lane,S=s,Off=off,Middle=((s-9)+(s+10))*.5,Stop=at+way.Left*off,Along=way,Bay=-1});
            }
            return halts;
        }
        // Somebody else stands there already, or is about to.
        private bool Claimed(Car car,int lane,double s)
        {foreach(var o in Cars){var e=o==car||o.Loose?null:o.Body.Driver?.Errand;if(e!=null&&e.Lane==lane&&Math.Abs((e.LeaveAt+e.BackAt)*.5-s)<19)return true;}return false;}
        private TrafficErrand WayTo(Halt h)
        {
            if(h.Bay<=AtRank)return ToRank(AtRank-h.Bay,false);if(h.Bay>=0)return ToSpot(h.Lane,spotsOf[h.Lane.Id],h.Bay,double.PositiveInfinity);
            var into=new List<TrafficVector>(Over(h.Lane,h.S-9,h.S-1,0,h.Off));into.Add(h.Stop);var from=new List<TrafficVector>{h.Stop};from.AddRange(Over(h.Lane,h.S+.8,h.S+10,h.Off,0));
            return new TrafficErrand{Lane=h.Lane.Id,LeaveAt=h.S-9,BackAt=h.S+10,Stay=double.PositiveInfinity,Limit=4,In=into.ToArray(),Out=from.ToArray(),Purpose="Stop"};
        }
        private bool Goes(Car car,Halt h)
        {
            var way=WayTo(h);way.Asked=true;if(!car.Body.Driver.Send(way))return false;if(h.Bay<=AtRank)Ranks_(car,AtRank-h.Bay);if(h.Bay>=0){var list=spotsOf[h.Lane.Id];list[h.Bay].By=list[h.Bay+1].By=list[h.Bay+2].By=car;}return true;
        }
        // All open kerbs, and the bays nobody has for good, as places to wait at.
        private List<(int Lane,double S,TrafficVector At)> corners;private readonly Dictionary<(int,int),List<int>> cornersOf=new Dictionary<(int,int),List<int>>();
        private const double Wide_=30;
        private void Corners()
        {
            corners=new List<(int,double,TrafficVector)>();void Add(RoadLane l,double s)
            {
                // Only beside a pavement with nothing in the way.
                var at=l.PointAt(s);var way=l.DirectionAt(s);var door=at-way*.9;double out_=SpatialCity.Curb(door.X,door.Z,out _,out _);if(out_>4)return;var wait=Pavement(door);if(!Stands(wait)||SpatialCity.BlockAt(wait.X,wait.Z)==null)return;var key=((int)Math.Floor(at.X/Wide_),(int)Math.Floor(at.Z/Wide_));if(!cornersOf.TryGetValue(key,out var list))cornersOf.Add(key,list=new List<int>());list.Add(corners.Count);corners.Add((l.Id,s,at));}
            foreach(var l in World.Network.Lanes)
            {
                if(spotsOf.TryGetValue(l.Id,out var list)){for(int i=0;i+2<list.Count;i++)if(!list[i].Owned&&!list[i+1].Owned&&!list[i+2].Owned&&list[i+2].S-list[i].S<=13.5&&list[i].S>58&&list[i+2].S+6<l.Length-2)Add(l,list[i+1].S);}
                else if(Kerbed(l))for(double s=66;s<l.Length-30;s+=6)Add(l,s);
            }
        }
        // Where they stand to get in behind at that stop, on the pavement; false when something is in the way.
        private bool Waits_(Car car,TrafficVector stop,TrafficVector way,out TrafficVector wait)
        {
            var s=TownFleet.Seat(car.Model);var door=stop+way*(CarBoarding.Beside.z+s.z+RearSeat)-way.Left*(-CarBoarding.Beside.x-s.x);wait=Pavement(door);return(wait-door).Length<=3&&Stands(wait)&&Unposted(door)&&Unposted(door+way*.75)&&Unposted((door+wait)*.5);
        }
        // No post or box where they step in or out, nor where the door swings.
        private bool Unposted(TrafficVector at){if(solids==null)return true;int n=solids.Select((float)at.X,(float)at.Z,.34f,solid_);for(int k=0;k<n;k++)if(solids.Box(solid_[k]).Max.y>.4f+SpatialCityHill.Rise(at.X,at.Z))return false;return true;}
        // Somebody has had enough of walking: to the kerb, and the nearest free taxi comes.
        private void Call()
        {
            if(calls.Next()>.6||People.Count==0)return;int asked=0,waits=0,busy=0;foreach(var c in Cars)if(c.Fare!=null&&c.Kind==Kind.Taxi){busy++;if(c.Fare.Now==Ride_.Part.Comes)waits++;}if(waits>=(SpatialCity.Seoul?7:3)||busy>=(SpatialCity.Seoul?24:7))return;if(corners==null)Corners();
            // More often than not somebody the player may see.
            for(int first=calls.Index(People.Count),k=calls.Next()<.6?-People.Count:0;k<People.Count;k++)
            {
                var p=People[(first+k+People.Count)%People.Count];if(!Hails_(p)||k<0&&(p.Position-Player.Position).SquareLength>150*150)continue;int found=-1;double best=26;int gx=(int)Math.Floor(p.Position.X/Wide_),gz=(int)Math.Floor(p.Position.Z/Wide_);
                for(int a=gx-1;a<=gx+1;a++)for(int b=gz-1;b<=gz+1;b++)if(cornersOf.TryGetValue((a,b),out var list))foreach(int i in list){double d=(corners[i].At-p.Position).Length;if(d<best){best=d;found=i;}}
                if(found<0)continue;var c=corners[found];var lane=World.Network.Lanes[c.Lane];
                var taxi=Nearest(c.Lane,c.S,c.At);
                if(taxi==null){if(++asked>=3)return;continue;}var way=lane.DirectionAt(c.S);double room=SpatialCity.Curb(c.At.X,c.At.Z,out _,out _);var stop=c.At-way.Left*Math.Max(0,room-taxi.Body.Width*.5-.32);
                if(!Waits_(taxi,stop,way,out var wait)||(wait-p.Position).Length>30||!OnFoot_(p.Position,wait))continue;var block=SpatialCity.BlockAt(wait.X,wait.Z);if(block==null||block.Id!=p.Block)continue;
                bool other=false;foreach(var q in Cars)other|=q.Fare!=null&&q.Fare.Lane==c.Lane&&Math.Abs(q.Fare.At-c.S)<16;if(other)continue;
                int to=-1;bool top=false;if(loop>=0&&Guests<Wanted&&Above()<rank.Length&&calls.Next()<.25){top=true;to=World.Network.Lanes[loop].Successors[0];}else to=Somewhere(wait,220,900,c.Lane);if(to<0)return;
                taxi.Fare=new Ride_{Who=p,To=to,Top=top,Since=World.Time,Lane=c.Lane,At=c.S};p.Cab=taxi;Hail_(p,wait,stop,way);Hails++;taxi.Body.Driver.Head(c.Lane);return;
            }
        }
        // The free taxi that is there first by the way it has to drive, not as the crow flies.
        private readonly List<int> way_=new List<int>();private readonly List<(double D,Car Car)> free_=new List<(double,Car)>();
        private Car Nearest(int lane,double s,TrafficVector at)
        {
            free_.Clear();foreach(var q in Cars){if(!Vacant(q)||q.Body.Driver.Errand!=null||q.Body.Lane<0)continue;double d=(q.Body.Position-at).Length;if(d<420&&(q.Body.Lane!=lane||q.Body.LaneDistance<s-45))free_.Add((d,q));}
            free_.Sort((a,b)=>a.D!=b.D?a.D.CompareTo(b.D):a.Car.Body.Id.CompareTo(b.Car.Body.Id));Car best=null;double least=26;
            for(int i=0;i<free_.Count&&i<10;i++){var q=free_[i].Car;var l=World.Network.Lanes[q.Body.Lane];double t=q.Body.Lane==lane?(s-q.Body.LaneDistance)/10:World.Router.Find(q.Body.Lane,lane,way_,true)-(q.Body.LaneDistance-s)/Math.Max(5,l.SpeedLimit);if(t<least){least=t;best=q;}}
            return best;
        }
        private int Above(){int n=0;foreach(var c in rank)if(c!=null)n++;foreach(var c in Cars)if(c.Up||c.Fare!=null&&c.Fare.Top)n++;return n;}
        private void Hail_(Person p,TrafficVector wait,TrafficVector stop,TrafficVector way){Unplan(p);p.Path.Add(new Goal{P=wait,Do=Act.Hail,Facing=(stop-way*9-wait).Angle,Stay=1e9});}
        // A taxi on its way to somebody: into the place nearest to them as soon as it is in reach.
        private void Fetches(Car car)
        {
            var f=car.Fare;var driver=car.Body.Driver;if(car.Body.Lane!=f.Lane){if(driver.FixedDestination!=f.Lane)driver.Head(f.Lane);return;}
            if(car.Body.LaneDistance>f.At-6){if(!f.Sent)Release(car);return;}if(!driver.Free)return;
            Halt best=default;double off=9;bool any=false;foreach(var h in Halts(car,World.Network.Lanes[f.Lane])){double d=Math.Abs(h.Middle-f.At);if(d<off&&Waits_(car,h.Stop,h.Along,out _)){off=d;best=h;any=true;}}
            if(!any||!Goes(car,best))return;f.Sent=true;Waits_(car,best.Stop,best.Along,out var wait);var p=f.Who;if((wait-p.Position).Length>.8){if(p.Act==Act.Hail)End(p);Hail_(p,wait,best.Stop,best.Along);}
        }
        // Carried off by the traffic and far away again: another taxi that is nearer by now takes the call.
        private bool HandsOver(Car car)
        {
            var f=car.Fare;var body=car.Body;if(!Now(200)||World.Time<f.Since+40||body.Lane<0||body.Lane==f.Lane||World.Router.Find(body.Lane,f.Lane,way_,true)<32)return false;var at=World.Network.Lanes[f.Lane].PointAt(f.At);
            var other=Nearest(f.Lane,f.At,at);if(other==null||other==car)return false;car.Fare=null;body.Driver.Head(-1);other.Fare=f;f.Who.Cab=other;f.Missed=0;other.Body.Driver.Head(f.Lane);return true;
        }
        // Somebody near such a place who would rather ride.
        private bool Hailed(Car car,int above)
        {
            var lane=World.Network.Lanes[car.Body.Lane];foreach(var h in Halts(car,lane))
            {
                if(calls.Next()<.35)continue;var way=h.Along;var stop=h.Stop;var s=TownFleet.Seat(car.Model);
                var door=stop+way*(CarBoarding.Beside.z+s.z+RearSeat)-way.Left*(-CarBoarding.Beside.x-s.x);var wait=Pavement(door);
                if(!Waits_(car,stop,way,out _))continue;var block=SpatialCity.BlockAt(wait.X,wait.Z);if(block==null)continue;
                Person who=null;double best=26;crowd.Query(wait,26,close);foreach(int id in close){var p=People[id];double d=(p.Position-wait).Length;if(d<best&&d>2&&p.Block==block.Id&&Hails_(p)&&OnFoot_(p.Position,wait)){best=d;who=p;}}
                if(who==null)continue;int to=-1;bool top=false;
                if(loop>=0&&above<rank.Length&&Guests<Wanted&&calls.Next()<.4){top=true;to=World.Network.Lanes[loop].Successors[0];}else to=Somewhere(wait,220,900,lane.Id);if(to<0)return false;
                if(!Goes(car,h))continue;
                car.Fare=new Ride_{Who=who,To=to,Top=top,Since=World.Time};who.Cab=car;Hail_(who,wait,stop,way);Hails++;return true;
            }
            return false;
        }
        private static bool Hails_(Person p)=>p.Cab==null&&!p.Tours&&!p.Hub&&!p.Within&&p.Doing==Doing.Walk&&p.Act==Act.None&&p.Friend==null&&p.With==null&&p.Mate==null&&p.Bike==null&&!p.Runner&&p.Hurt==null&&p.Ride==null&&p.Load==Load.None&&Willing(p);
        // Along the pavement without a street between.
        private static bool OnFoot_(TrafficVector a,TrafficVector b){for(int i=0;i<=8;i++){var p=TrafficVector.Lerp(a,b,i/8.0);if(SpatialCity.Curb(p.X,p.Z,out _,out _)>-.3)return false;}return true;}
        private List<int> kerbs;
        // A lane that far away with room to stand beside it.
        private int Somewhere(TrafficVector from,double least,double most,int lane=-1)
        {
            if(kerbs==null)
            {
                if(corners==null)Corners();var room=new Dictionary<int,int>();foreach(var c in corners){room.TryGetValue(c.Lane,out int n);room[c.Lane]=n+1;}kerbs=new List<int>();
                foreach(var l in World.Network.Lanes)if(room.TryGetValue(l.Id,out int n)&&n>=(Kerbed(l)?4:2)&&Math.Abs(SpatialCity.Height(l.PointAt(l.Length*.5).X,l.PointAt(l.Length*.5).Z,out _,out _))<1)kerbs.Add(l.Id);
            }
            if(kerbs.Count==0)return -1;
            for(int tries=0;tries<60;tries++)
            {
                var l=World.Network.Lanes[kerbs[calls.Index(kerbs.Count)]];double d=(l.PointAt(l.Length*.5)-from).Length;if(d<least||d>most||lane>=0&&(l.Id==lane||World.Router.Find(lane,l.Id,way_,true)>58))continue;if(!spotsOf.TryGetValue(l.Id,out var list))return l.Id;
                for(int i=0;i+2<list.Count;i++)if(!list[i].Owned&&!list[i+1].Owned&&!list[i+2].Owned&&list[i+2].S-list[i].S<=13.5&&list[i].S>24)return l.Id;
            }
            return -1;
        }
        // With somebody in it: to where they want to go, and in at the kerb there.
        private void Drives(Car car)
        {
            var f=car.Fare;var driver=car.Body.Driver;if(driver==null)return;
            if(f!=null&&f.Now==Ride_.Part.Comes&&driver.Errand==null){if(f.Lane<0||f.Sent)Release(car);else if(!HandsOver(car))Fetches(car);return;}
            bool top=f!=null?f.Top&&f.Now==Ride_.Part.Rides:car.Up;if(f!=null&&f.Now!=Ride_.Part.Rides)return;
            if(f!=null&&Stands(car)&&World.Time>f.Since+1&&driver.Errand.Until>World.Time+60)
            {f.Now=Ride_.Part.Alights;f.Who.Leaving=true;f.Who.Boarding=f.Who.BoardingBefore=0;f.Since=World.Time;return;}
            if(car.Rank>=0||driver.Errand!=null)return;if(f==null&&car.Stand!=null){Joins_(car);return;}
            if(top)
            {
                if(car.Body.Lane!=loop){if(driver.FixedDestination!=World.Network.Lanes[loop].Successors[0])driver.Head(World.Network.Lanes[loop].Successors[0]);return;}
                int at=rank.Length;while(at>0&&rank[at-1]==null)at--;if(at>=rank.Length||!driver.Free){return;}
                if(driver.Send(ToRank(at,false))){rank[at]=car;car.Rank=at;car.Up=false;}return;
            }
            if(f==null)return;
            var lane=World.Network.Lanes[car.Body.Lane];bool there=car.Body.Lane==f.To||f.Missed>1&&(lane.PointAt(lane.Length*.5)-World.Network.Lanes[f.To].PointAt(20)).Length<260;
            // Only where there is a pavement to step out on.
            if(there&&driver.Free)foreach(var h in Halts(car,lane))if(Waits_(car,h.Stop,h.Along,out var on)&&SpatialCity.BlockAt(on.X,on.Z)!=null&&Goes(car,h))return;if(there&&car.Body.LaneDistance<lane.Length*.6)return;
            if(car.Body.Lane==f.To)f.Missed|=1<<8;else{if(f.Missed>=1<<8){f.Missed=(f.Missed&255)+1;int next=Somewhere(car.Body.Position,60,420,lane.IsConnector?-1:lane.Id);if(next>=0)f.To=next;driver.Head(f.To);}else if(driver.FixedDestination!=f.To)driver.Head(f.To);}
        }
        // Those behind move up as soon as the first has gone.
        private void Row()
        {
            // The player comes up and every place is taken: the first drives off and leaves them one.
            if(NoRoomAtTop){var front=Front();if(front!=null){var out_=front.Body.Driver.Errand;out_.Until=Math.Min(out_.Until,World.Time+1);}}
            for(int i=0;i<rank.Length;i++)
            {
                var car=rank[i];if(car==null)continue;var e=car.Body.Driver?.Errand;if(e==null||e.Now==TrafficErrand.Phase.Out){car.Rank=-1;rank[i]=null;continue;}
                if(i==0||rank[i-1]!=null||!Stands(car)||car.Fare!=null||car.Called)continue;var to=ToRank(i-1,true);var line=new List<TrafficVector>{car.Body.Position};line.AddRange(Over(World.Network.Lanes[loop],rankAt[i]+1,rankAt[i-1]-1,rankOut,rankOut));line.Add(to.In[to.In.Length-1]);
                e.Out=to.Out;e.BackAt=to.BackAt;car.Body.Driver.MovesUp(line.ToArray());car.Rank=i-1;rank[i-1]=car;rank[i]=null;
            }
        }
        // The first in the row, when it is free.
        private Car Front(){var car=loop>=0?rank[0]:null;return car!=null&&car.Fare==null&&!car.Called&&Stands(car)?car:null;}
        private void Take(Person p,Car car,int to){car.Fare=new Ride_{Who=p,To=to,Since=World.Time};p.Cab=car;}
        // Nothing comes of it: both go their own ways.
        private void Release(Car car)
        {
            var f=car.Fare;if(f==null)return;var p=f.Who;car.Fare=null;var e=car.Body.Driver?.Errand;if(car.Rank<0&&car.Stand==null&&e!=null)e.Until=World.Time+1;car.Body.Driver?.Head(-1);p.Cab=null;
            if(p.Doing==Doing.Aboard)SetDown(p,car);else if(p.Tours){p.Path.Clear();p.Spot=null;}else{if(p.Act==Act.Hail)End(p);Settle(p);}
        }
        // On their feet beside the car, and on along the street, or up to the tower.
        private void SetDown(Person p,Car car)
        {
            p.Boarding=p.BoardingBefore=-1;p.Leaving=false;p.Doing=Doing.Walk;p.Position=p.Before=Rear(car);p.Heading=p.HeadingBefore=car.Body.Heading;p.Velocity=default;p.Path.Clear();p.Act=Act.None;p.On=null;p.Arrived=-1;p.Stood=null;p.Came=null;p.From=-1;
            if(SpatialCityHill.Here&&(p.Position-Peak).Length<120){Joins(p);return;}
            var on=Pavement(p.Position);var b=SpatialCity.BlockAt(on.X,on.Z);if(b==null){Set(p);return;}
            p.Block=b.Id;double best=double.MaxValue;for(int c=0;c<4;c++){double d=(CornerPoint(b.Id,c,p.Side)-on).Length;if(d<best){best=d;p.Corner=c;}}p.Way=1;p.NextAim=World.Time+calls.Range(4,30);
            var f=TrafficVector.FromAngle(car.Body.Heading);p.Path.Add(new Goal{P=on-f.Left*.5,OnRoad=SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>-.3});p.Path.Add(new Goal{P=CornerPoint(b.Id,p.Corner,p.Side)});if(p.Home!=null)Moves(p);
        }
        // One step of somebody with a taxi. False while they still walk like everybody.
        private bool Cabs(Person p)
        {
            var car=p.Cab;var f=car.Fare;if(f==null||f.Who!=p){p.Cab=null;return false;}var e=car.Body.Driver?.Errand;
            if(f.Now==Ride_.Part.Comes)
            {
                if(car.Loose||e==null&&(f.Lane<0||f.Sent)||e?.Now==TrafficErrand.Phase.Out||p.Doing==Doing.Down||p.Doing==Doing.Rise||World.Time>f.Since+(f.Lane>=0?240:120)||!f.Sent&&f.Lane>=0&&f.Missed>40){Release(car);return false;}
                if(!Stands(car))return false;var door=Rear(car);var to=door-p.Position;double d=to.Length;if(p.Tours?p.Spot==null||p.Zone!=0||p.Path.Count>1||d>2.6:d>3.4)return false;
                var before=p.Velocity;
                if(!p.Within&&Struck(p))
                {
                    if(p.Doing==Doing.Down){Release(car);Tumble(p,before,p.Blames.SquareLength>0?default:p.Velocity);}
                    return true;
                }
                if(!p.Within&&Threat(p,out var away))
                {
                    p.Doing=Doing.Dodge;p.Since+=Dt;Around(Player,p,ref away);Walkers(p,away);Firm(p,default);Beside(Player,p);Register(p,true);return true;
                }
                if(p.Act!=Act.None)End(p);p.Path.Clear();p.Doing=Doing.Walk;p.Since+=Dt;Register(p,false);
                if(d>.3){var wish=to*(1.15/d);Around(Player,p,ref wish);Walkers(p,wish);Beside(Player,p);return true;}
                p.Velocity=default;p.Position+=d>Dt*.9?to*(Dt*.9/d):to;Turn(p,car.Body.Heading);if(d>.02||Math.Abs(Math.IEEERemainder(p.Heading-car.Body.Heading,2*Math.PI))>.03)return true;
                Leaves(p);p.Doing=Doing.Aboard;p.Leaving=false;p.Boarding=p.BoardingBefore=CarBoarding.End;p.Position=p.Before=Away(120);p.On=null;f.Now=Ride_.Part.Boards;return true;
            }
            p.Position=p.Before=Away(120);if(car.Loose)
            {
                // After a crash they get out as soon as it stands.
                if(car.Rest>3||f.Now!=Ride_.Part.Rides)Release(car);return true;
            }
            if(f.Now==Ride_.Part.Boards)
            {
                p.Boarding-=Dt*CarBoarding.Pace(p.Boarding);if(p.Boarding>0)return true;p.Boarding=p.BoardingBefore=0;f.Now=Ride_.Part.Rides;f.Since=World.Time;if(e!=null)e.Until=World.Time+calls.Range(1.4,3);car.Body.Driver?.Head(f.To);
            }
            else if(f.Now==Ride_.Part.Alights)
            {
                p.Boarding+=Dt*CarBoarding.Pace(p.Boarding);if(p.Boarding<CarBoarding.End)return true;car.Fare=null;p.Cab=null;if(p.Home==null)Lives(p,car.Body.Position);SetDown(p,car);if(car.Kind==Kind.Taxi)Fares++;else{Brought++;Arrivals++;}if(car.Rank<0){if(e!=null)e.Until=World.Time+calls.Range(1.5,4);car.Body.Driver?.Head(-1);}
            }
            return true;
        }
        // For checks and pictures: what goes on with that taxi.
        public bool Waits(Car car)=>car.Rank>=0&&Stands(car);
        // The arm is up while the taxi is still on its way and not too far.
        public bool Waves(Person p)=>p.Act==Act.Hail&&p.Cab!=null&&!Stands(p.Cab)&&(p.Cab.Body.Position-p.Position).Length<60;
    }
}
