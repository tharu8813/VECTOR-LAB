using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The taxi somebody has called. It lets nobody in or out in the middle of the road: it looks for a free piece of kerb, on the
    // side where they want to be when that is not much farther, and goes on to the next one when that is taken. When the way back is
    // a long one it turns in the street, over the middle line, once nobody comes. It drives like somebody who earns money by it.
    public sealed partial class CityLife
    {
        public sealed partial class Trip_
        {
            // They want to get out as soon as there is room; how often it has turned in the street.
            internal bool Early;
            // It is the driver who has had enough; and how far it was when they got in.
            internal bool Tired;internal double Whole;
            // Somebody drives them for nothing, out of a bad conscience.
            public bool Free;
            // Taken at a stand, where it stays if they change their mind.
            public bool Took;
            public int Rounds;internal int Turned;internal double Spurt,SpurtEnds,NoTurn,Inner,NoInner;internal int Inners,InnerAt;internal bool Over;
        }
        // The player as a guest behind: on the way in, in the seat, on the way out, like anybody else who takes a taxi.
        public sealed partial class Car{public Person Guest;}
        public sealed partial class Person{/* One of the figures by its number, instead of one by the looks. */public int Figure=-1;}
        private Car guestIn;
        // The door at the kerb is one they can use: the car stands and is whole.
        public static bool Receives(Car car)=>car!=null&&TakesGuests(car.Model)&&!car.Loose&&!car.Crumpled&&car.Body.Speed<.05&&car.Fare==null;
        public void GuestGetsIn(Car car,int figure){GuestGone();guestIn=car;car.Guest=new Person{Figure=figure,Even=true,Doing=Doing.Aboard,Leaving=false,Boarding=CarBoarding.End,BoardingBefore=CarBoarding.End};}
        public void GuestSits(Car car,int figure){GuestGone();guestIn=car;car.Guest=new Person{Figure=figure,Even=true,Doing=Doing.Aboard,Boarding=0,BoardingBefore=0};}
        public void GuestGetsOut(){if(guestIn?.Guest!=null)guestIn.Guest.Leaving=true;}
        public void GuestGone(){if(guestIn!=null)guestIn.Guest=null;guestIn=null;}
        // Sat down and the door shut; or outside and the door shut.
        public bool GuestSeated=>guestIn?.Guest!=null&&!guestIn.Guest.Leaving&&guestIn.Guest.Boarding<=0;
        public bool GuestOut=>guestIn?.Guest==null||guestIn.Guest.Leaving&&guestIn.Guest.Boarding>=CarBoarding.End;
        public double GuestTime=>guestIn?.Guest?.Boarding??0;
        private void Guests_(){var p=guestIn?.Guest;if(p==null)return;p.BoardingBefore=p.Boarding;p.Boarding=TrafficMath.Clamp(p.Boarding+(p.Leaving?1:-1)*Dt*CarBoarding.Pace(p.Boarding),0,CarBoarding.End);}
        // Whether a car may stand there to let somebody in or out: not at a bus stop and not across a way in.
        private static bool Fair(TrafficVector at)
        {
            foreach(var stop in BusStops.All)if((stop.Kerb-at).SquareLength<16*16)return false;if(TaxiStands.Covers(at,2))return false;
            foreach(var s in SpatialCityParking.Sites)if(Math.Abs(at.X-s.Edge)<9&&(Math.Abs(at.Z-s.Middle-s.Way)<7||Math.Abs(at.Z-s.Middle+s.Way)<7))return false;return true;
        }
        // Where the called taxi may stop: also on short streets and on those with one lane each way, unlike those who are only hailed.
        private List<(int Lane,double S,TrafficVector At)> sides_;
        private static bool Sided(RoadLane l)=>!l.IsConnector&&!l.Loops&&l.Right<0&&l.Length>=42;
        private void Sides_()
        {
            sides_=new List<(int,double,TrafficVector)>();foreach(var l in World.Network.Lanes)
            {
                // Up at the tower it stops at the rank.
                if(l.Id==loop&&rankAt!=null){sides_.Add((l.Id,rankAt[0],l.PointAt(rankAt[0])));continue;}
                if(!Sided(l))continue;void Add(double s){var at=l.PointAt(s);var door=at-l.DirectionAt(s)*.9;if(SpatialCity.Curb(door.X,door.Z,out _,out _)>5||!Fair(at))return;var wait=Pavement(door);if(Stands(wait)&&(SpatialCity.BlockAt(wait.X,wait.Z)!=null||OuterLand.Beyond(wait.X,wait.Z)))sides_.Add((l.Id,s,at));}
                if(spotsOf.TryGetValue(l.Id,out var list)){for(int i=0;i+2<list.Count;i++)if(!list[i].Owned&&!list[i+1].Owned&&!list[i+2].Owned&&list[i+2].S-list[i].S<=13.5&&list[i].S>20&&list[i+2].S+6<l.Length-2)Add(list[i+1].S);}
                else for(double s=24;s<l.Length-18;s+=5)Add(s);
            }
        }
        // Seconds from a place on one lane to a place on another.
        private double Drive_(int lane,double s,int to,double at)
        {
            int a=lane,b=to,over=0;while(World.Network.Lanes[a].Right>=0){a=World.Network.Lanes[a].Right;over++;}while(World.Network.Lanes[b].Right>=0)b=World.Network.Lanes[b].Right;var l=World.Network.Lanes[lane];
            // Along the same street, or once round the block when it is behind them.
            if(a==b&&!l.IsConnector)return at>s+24+over*22?(at-s)/9+over*3:70;
            World.Router.Ahead=Math.Max(0,l.Length-s);double t=World.Router.Find(lane,to,way_,true);World.Router.Ahead=-1;return t-s/Math.Max(5,l.SpeedLimit)+at/12;
        }
        // The lane that leads back beside a place on this one.
        private RoadLane Back_(RoadLane lane,double s,out double at)
        {
            at=0;RoadLane best=null;double least=4.6;var p=lane.PointAt(s);var way=lane.DirectionAt(s);foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Id==lane.Id||!l.Near(p,13))continue;double t=l.Project(p,out _);if(t<4||l.Length-t<8)continue;var q=l.PointAt(t);if(TrafficVector.Dot(l.DirectionAt(t),way)>-.95)continue;double side=TrafficVector.Cross(way,q-p);if(side<2)continue;double off=Math.Abs(side-8);if(off<least){least=off;best=l;at=t;}
            }
            return best;
        }
        // The way there in seconds, straight on or after a turn in the street, whichever is shorter.
        private double Reaches(TrafficVehicle b,int lane,double s,out bool back)
        {
            back=false;if(b.Lane<0)return double.PositiveInfinity;double on=Drive_(b.Lane,b.LaneDistance,lane,s);var l=World.Network.Lanes[b.Lane];if(l.IsConnector||l.Loops||b.LaneDistance<4||l.Length-b.LaneDistance<24)return on;
            var other=Back_(l,b.LaneDistance+4,out double at);if(other==null)return on;double round=12+Drive_(other.Id,at,lane,s);if(round<on-8){back=true;return round;}return on;
        }
        public string Tells_(TrafficVector g){Sides_();string t=FormattableString.Invariant($"goal {g.X}:{g.Z}");foreach(var l in World.Network.Lanes){if(l.IsConnector||l.Right>=0||!l.Near(g,150))continue;int n=0,bays=0,own=0;foreach(var q in sides_)if(q.Lane==l.Id)n++;if(spotsOf.TryGetValue(l.Id,out var s)){bays=s.Count;foreach(var q in s)if(q.Owned)own++;}var a=l.PointAt(0);var b=l.PointAt(l.Length);int post=0,all=0;for(double k=24;k<l.Length-18;k+=5){all++;var at=l.PointAt(k);var door=at-l.DirectionAt(k)*.9;if(SpatialCity.Curb(door.X,door.Z,out _,out _)>5||!Fair(at)||!Stands(Pavement(door)))post++;}t+=FormattableString.Invariant($"\n lane {l.Id} {a.X:F0}:{a.Z:F0} to {b.X:F0}:{b.Z:F0} long {l.Length:F0} sides {n} bays {bays} owned {own} bad {post}/{all}");}return t;}
        private bool Inner_(TrafficVehicle b,Trip_ t,double way)
        {
            var l=World.Network.Lanes[b.Lane];int over=0;while(l.Left>=0){l=World.Network.Lanes[l.Left];over++;}double at=b.LaneDistance+over*24;if(over>2||l.Length-at<34)return false;var other=Back_(l,at,out double s);if(other==null||15+over*3+Drive_(other.Id,s,t.Lane,t.S)>way-18)return false;b.Driver.Head(l.Id);return true;
        }
        // Does one have to cross a street from the kerb there to where they want to be?
        private static bool Crosses_(TrafficVector stop,TrafficVector along,TrafficVector to)
        {
            var from=Pavement(stop-along.Left*1.6);var way=to-from;double far=way.Length,road=0;if(far>160)return true;for(double s=0;s<far;s+=1){var p=from+way*(s/Math.Max(far,.1));if(SpatialCity.Curb(p.X,p.Z,out _,out _)>.2&&++road>3)return true;}return false;
        }
        // On the street they are on already: too near to get over to it.
        private double Along_(TrafficVehicle b,int lane,double at){if(b.Lane<0||World.Network.Lanes[b.Lane].IsConnector)return 0;int a=lane;while(World.Network.Lanes[a].Left>=0&&a!=b.Lane)a=World.Network.Lanes[a].Left;return a==b.Lane?Drive_(b.Lane,b.LaneDistance,lane,at):0;}
        // A free piece of kerb for them, near the goal; or, for whoever wants to get out, the one that is reached first.
        private double KerbFor(Trip_ t,TrafficVector goal)
        {
            if(sides_==null)Sides_();var body=t.Car.Body;double best=double.MaxValue;int pick=-1;
            foreach(double reach in t.Early?new[]{230.0,600}:new[]{65.0,130,260,600})
            {
                if(!t.Early&&reach<200&&reach<65*Math.Min(3,t.Misses))continue;
                var near=new List<(double D,int I)>();for(int i=0;i<sides_.Count;i++){double d=(sides_[i].At-goal).Length;if(d<reach&&!t.Shut.Contains((sides_[i].Lane,(int)(sides_[i].S/8))))near.Add((d,i));}
                near.Sort((x,y)=>x.D!=y.D?x.D.CompareTo(y.D):x.I.CompareTo(y.I));int asked=0,last=-1;double drive=0,on=0;
                foreach(var (d,i) in near)
                {
                    if(asked>40||(t.Early?d*.08:d)>best)break;var c=sides_[i];if(c.Lane==loop?!RankFree:!Fair(c.At)||!FreeOf(t,c.Lane,c.S,10)||Claimed(t.Car,c.Lane,c.S))continue;
                    if(c.Lane!=last){asked++;last=c.Lane;on=c.S;drive=Reaches(body,c.Lane,c.S,out _);}if(double.IsInfinity(drive))continue;double sec=drive+(c.S-on)/11;if(on!=c.S)sec=Math.Max(sec,Along_(body,c.Lane,c.S));
                    double cost=t.Early?sec+d*.08:d+sec*2.1;if(cost<best&&!t.Early&&Crosses_(c.At,World.Network.Lanes[c.Lane].DirectionAt(c.S),goal))cost+=34;if(cost<best){best=cost;pick=i;}
                }
                if(pick>=0)break;
            }
            if(pick<0){t.Lane=-1;return double.PositiveInfinity;}t.Lane=sides_[pick].Lane;t.S=sides_[pick].S;return best;
        }
        // Into a free place ahead on the lane it is on: the one nearest to the goal, within that many metres of it.
        // The player wants to go up to the tower, and the rank there is full.
        public bool NoRoomAtTop=>Cab!=null&&Cab.Now==Ride.Rides&&!RankFree&&rankAt!=null&&(World.Network.Lanes[loop].PointAt(rankAt[0])-Cab.Goal).Length<200;
        private const int AtRank=-2;private bool RankFree=>loop>=0&&rank[rank.Length-1]==null;private void Ranks_(Car car,int i){rank[i]=car;car.Rank=i;}
        // People can get in and out there: at the rank there is always a pavement.
        private bool Lets_(Car car,Halt h)=>h.Bay<=AtRank||Waits_(car,h.Stop,h.Along,out _);
        private bool KerbHere(Trip_ t,TrafficVector goal,double walk)
        {
            var car=t.Car;Halt best=default;double least=walk;foreach(var h in Halts(car,World.Network.Lanes[car.Body.Lane])){double d=t.Early?h.Middle-car.Body.LaneDistance:(h.Stop-goal).Length+(Crosses_(h.Stop,h.Along,goal)?34:0);if(d<least&&Fair(h.Stop)&&Lets_(car,h)){least=d;best=h;}}return least<walk&&Goes(car,best);
        }
        // Whoever drives for money is a little fast, and now and then a good deal, when the road is free; and slow over the last bit, to get over to the kerb in time.
        private void Paces(Trip_ t)
        {
            var b=t.Car.Body;var who=b.Driver.Personality;if(t.Pace<0)t.Pace=who.SpeedFactor;double usual=TrafficMath.Clamp(t.Pace,1.02,1.12);if(World.Time>t.SpurtEnds+14&&b.Wait==WaitReason.None&&b.Speed>7&&calls.Next()<.12){t.Spurt=calls.Range(1.2,1.36);t.SpurtEnds=World.Time+calls.Range(7,14);}
            if(b.Wait!=WaitReason.None)t.SpurtEnds=Math.Min(t.SpurtEnds,World.Time);double near=(World.Network.Lanes[t.Lane].PointAt(t.S)-b.Position).Length;
            // On a wide street a fast one would never get over to the lane it needs.
            bool over=b.Driver.Changing?t.Over:t.Over=b.Driver.GetsOver(150);
            who.SpeedFactor=over?.58:near<(b.Lane==t.Lane?55:90)?.64:World.Time<t.SpurtEnds?t.Spurt:usual;b.Driver.Early=true;who.Politeness=.12;who.Acceleration=Math.Max(who.Acceleration,1.9);
        }
        // Everything the called taxi does, four times a second.
        private void Drives(Trip_ t)
        {
            var car=t.Car;var b=car.Body;var d=b.Driver;if(car.Loose){Cab=null;t.Now=Ride.Gone;car.Called=false;return;}
            if(t.Now==Ride.Rides){t.Metres+=(b.Position-t.Last).Length;t.Last=b.Position;}
            if(t.Now==Ride.Waits){if(t.Took){if((b.Position-You).Length>12)LeaveCab();return;}if((b.Position-You).Length<45)t.Until=Math.Max(t.Until,World.Time+90);else if(World.Time>t.Until)LeaveCab();return;}if(t.Now==Ride.There)return;
            // Given up near the goal, but carried off by the traffic before there was a kerb: back to it after all, not out somewhere on the way.
            if(t.Tired&&t.Early&&(b.Position-t.Goal).Length>190){t.Early=t.Tired=false;t.Lane=-1;t.Shut.Clear();t.Misses=0;}
            var goal=t.Now==Ride.Rides?t.Goal:t.At;b.Works=false;if(d.WishesRound||d.TurnsRound)return;
            if(d.Turned!=t.Turned){t.Turned=d.Turned;t.Rounds++;t.Lane=-1;t.Shut.Clear();}
            if(t.Lane<0){if(double.IsInfinity(KerbFor(t,goal))){t.Shut.Clear();d.Head(-1);return;}d.Head(t.Lane);t.Closest=t.Way=1e9;t.Asks=World.Time;}
            var lane=b.Lane<0?null:World.Network.Lanes[b.Lane];
            if(d.Errand==null&&lane!=null)
            {
                Paces(t);
                if(World.Time>=t.Asks&&!lane.IsConnector)
                {
                    t.Asks=World.Time+1.5;double way=Reaches(b,t.Lane,t.S,out bool back);
                    // Back in the street when that is shorter, or when it stands in a queue that does not move.
                    if(World.Time>t.NoTurn&&d.Free&&(back||b.StoppedTime>25&&Back_(lane,b.LaneDistance+2,out _)!=null)){t.NoTurn=World.Time+4;if(d.TurnsBack())return;}
                    // On a wide street that works from the lane in the middle only: over there first.
                    if(!back&&way>45&&d.Free&&lane.Left>=0&&World.Time>t.NoInner&&Inner_(b,t,way))
                    {
                        // Twice in vain: round by the crossings, instead of on and on in the middle lane past every turn.
                        if(t.Rounds!=t.InnerAt){t.InnerAt=t.Rounds;t.Inners=0;}if(++t.Inners>=2){t.Inners=0;t.NoInner=World.Time+150;}t.Asks=World.Time+1.5;t.Inner=World.Time+7;return;
                    }
                    // It does not work out: out at the next kerb, before they drive about for ever.
                    if(t.Now==Ride.Rides&&!t.Early&&(t.Misses>5||World.Time>t.Since+Math.Max(420,300+t.Whole*.4))&&(b.Position-goal).Length<150){t.Early=t.Tired=true;t.Lane=-1;t.Shut.Clear();return;}
                    // Near enough already, and still a good way to drive round to the very place.
                    if(way>32&&d.Free&&(b.Position-goal).Length<130&&KerbHere(t,goal,Math.Min(90,38+way*.6)))return;
                    if(t.Now==Ride.Comes&&way>40&&Nearer_(car,goal,t.Lane,way*.7,130)){t.Lane=-1;return;}
                    // The turn is missed and it is a long way round: another place may be nearer now.
                    if(way>t.Way+30){if(t.Misses>0)Missed_(t);t.Misses++;t.Lane=-1;return;}t.Way=Math.Min(t.Way,way);
                }
                // Driven past in another lane: from here another place is nearer than once round the block.
                double off=(World.Network.Lanes[t.Lane].PointAt(t.S)-b.Position).Length;t.Closest=Math.Min(t.Closest,off);if(t.Closest<60&&off>t.Closest+45){if(!OuterLand.Beyond(b.Position.X,b.Position.Z))Missed_(t);t.Misses++;t.Lane=-1;return;}
                // Beside a free kerb that will do as well.
                if(d.Free&&(b.Lane!=t.Lane||b.LaneDistance>t.S-14)&&(t.Early||t.Misses>0||World.Time>t.Since+90)&&(t.Early||(b.Position-goal).Length<150)&&KerbHere(t,goal,t.Early?1e9:55+Math.Min(t.Misses,3)*25))return;
            }
            // Behind something that does not move, such as the car of the player in the street, and near enough to be seen: they come to it.
            if(t.Now==Ride.Comes&&d.Errand?.Now!=TrafficErrand.Phase.Stay&&b.Speed<.2&&b.StoppedTime>25&&(b.Position-goal).Length<45)StopsHere(t);
            if(d.Errand!=null){if(!Stands(car)||d.Errand.Until<World.Time+60)return;b.Works=!b.Aside;t.Now=t.Now==Ride.Rides?Ride.There:Ride.Waits;t.Until=World.Time+240;return;}
            if(b.Lane!=t.Lane){if(World.Time<t.Inner)return;if(d.FixedDestination!=t.Lane||d.Destination!=t.Lane)d.Head(t.Lane);return;}
            if(b.LaneDistance>t.S-3){Missed_(t);t.Misses++;t.Lane=-1;return;}if(!d.Free)return;
            // The place itself, or the next free one before or after it.
            Halt best=default;double least=t.S-b.LaneDistance<45?48:15;bool any=false;foreach(var h in Halts(car,lane)){double w=Math.Abs(h.Middle-t.S);if(w<least&&Fair(h.Stop)&&Lets_(car,h)){least=w;best=h;any=true;}}if(any)Goes(car,best);
        }
        // It could not get over there in time: nor would it to a place nearer to the beginning of that street.
        private static void Missed_(Trip_ t){for(int k=0;k<=(int)(t.S/8);k++)t.Shut.Add((t.Lane,k));}
        // The player would rather be there at once: the picture is dark meanwhile. It stands at a kerb then as well.
        public bool HurryCab()
        {
            var c=Cab;if(c?.Now!=Ride.Rides||c.Car.Loose||c.Car.Body.Driver==null||NoRoomAtTop)return false;var b=c.Car.Body;c.Shut.Clear();c.Early=false;
            bool Room(TrafficVector at){foreach(var o in World.Vehicles)if(o!=b&&!o.Walker&&(o.Position-at).Length<6.3+(TrafficVector.Dot(at-o.Position,o.Forward)>0?o.Speed*3.2:0))return false;return true;}
            // At the rank they stand close behind each other.
            bool Empty(TrafficVector at){foreach(var o in World.Vehicles)if(o!=b&&!o.Walker&&(o.Position-at).Length<5)return false;return true;}
            if(sides_==null)Sides_();var near=new List<(double D,int I)>();for(int i=0;i<sides_.Count;i++){double d=(sides_[i].At-c.Goal).Length;if(d<700)near.Add((d+(d<200&&Crosses_(sides_[i].At,World.Network.Lanes[sides_[i].Lane].DirectionAt(sides_[i].S),c.Goal)?34:0),i));}near.Sort((x,y)=>x.D!=y.D?x.D.CompareTo(y.D):x.I.CompareTo(y.I));
            for(int k=0;k<near.Count&&k<400;k++)
            {
                var q=sides_[near[k].I];if(q.Lane!=loop&&(!Fair(q.At)||!FreeOf(c,q.Lane,q.S,10)))continue;var l=World.Network.Lanes[q.Lane];TrafficErrand way=null;int place=-1;double was=b.LaneDistance,pace=b.Speed,off=12;b.LaneDistance=b.Speed=0;
                if(q.Lane==loop){for(int i=rank.Length-1;i>=0&&rank[i]==null;i--)if(Empty(l.PointAt(rankAt[i])+l.DirectionAt(rankAt[i]).Left*rankOut)){place=AtRank-i;way=ToRank(i,false);}}
                else foreach(var h in Halts(c.Car,l)){double d=Math.Abs(h.Middle-q.S);if(d<off&&Fair(h.Stop)&&Room(h.Stop)&&Lets_(c.Car,h)){off=d;way=WayTo(h);}}b.LaneDistance=was;b.Speed=pace;if(way==null)continue;
                /* A body would pull it back to where it was. */Retire(c.Car);way.Asked=true;b.Driver.Stands(way);if(place<=AtRank)Ranks_(c.Car,AtRank-place);c.Car.Before=b.Position;c.Car.HeadingBefore=b.Heading;c.Lane=q.Lane;c.S=q.S;return true;
            }
            return false;
        }
        // Stops at the next free kerb.
        public void StopCab(){var c=Cab;if(c?.Now!=Ride.Rides||c.Early&&!c.Tired)return;c.Early=true;c.Tired=false;c.Goal=c.Car.Body.Position+c.Car.Body.Forward*30;c.Shut.Clear();c.Misses=0;c.Lane=-1;}
    }
}
