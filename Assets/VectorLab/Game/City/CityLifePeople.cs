using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What people do beside walking: they drop into shops, look at windows, sit down, buy a drink,
    // meet somebody they know, walk in twos, and stop to stare when cars crash.
    public sealed partial class CityLife
    {
        public enum Act { None, Shop, Window, Sit, Drink, Chat, Stare, Boot, Bonnet,
            // Inside a house: looking at goods, at a counter, at a table; gone below; waiting for somebody; at the lock of a bicycle; through a door.
            Browse, Serve, Table, Away, Await, Lock, Enter,
            // At the kerb with an arm up for a taxi; at a window or a railing with something to look at.
            Hail, View,
            // At a bus stop.
            Queue }
        public sealed partial class Person
        {
            public Act Act;
            // On a seat: 0 standing, 1 sitting.
            public double Seat,SeatBefore;
            // Walks beside that one; and who walks beside them.
            public Person Friend,With;
            // The other one of a talk.
            public Person Partner;
            internal double ActUntil,Facing,NextWhim;
            internal TrafficVector Place;
            internal int Taken=-1;
            // While the player talks to them, and while they answer.
            public double SpeaksUntil,HearsUntil;
            internal double BusLookUntil;
            internal TrafficVector BusLookAt;
            // Whose turn to talk it is, by the clock.
            public bool Speaks(double now)
            {
                var q=Partner??(Act==Act.Table?Friend??With:null);
                if(q==null)return (int)Math.Floor(now/4.3)%2==0;
                // Both partners derive the same rhythm, independent of update order.
                int key=unchecked(Math.Min(Look,q.Look)*31+Math.Max(Look,q.Look)*17)&255;
                double cycle=5.6+(key%11)*.32;
                double phase=(now+key*.37)%cycle;
                bool first=Look<q.Look||Look==q.Look&&Side<q.Side;
                return first ? phase<cycle*.46 : phase>=cycle*.5&&phase<cycle*.96;
            }
            public bool Settled=>Act!=Act.None&&Velocity.SquareLength<.02;
        }
        private TrafficRandom whims;
        private readonly HashSet<int> occupied=new HashSet<int>();
        private readonly Dictionary<int,List<SpatialCityPlaces.Place>> placesOf=new Dictionary<int,List<SpatialCityPlaces.Place>>();
        private int seenKnocks;
        public int Visits{get;private set;}
        public int Sittings{get;private set;}
        public int Chats{get;private set;}
        public int Drinks{get;private set;}

        private void LayPeople(int seed)
        {
            whims=new TrafficRandom(seed+400);
            foreach(var p in SpatialCityPlaces.All)
            {
                if(p.Kind==SpatialCityPlaces.Kind.Workshop||p.Block<0||p.Kind==SpatialCityPlaces.Kind.Shop&&(p.Room==null||p.Room.Fit==ShopRooms.Fit.Lobby||p.Room.Fit==ShopRooms.Fit.Vacant))continue;
                if(!placesOf.TryGetValue(p.Block,out var list))placesOf.Add(p.Block,list=new List<SpatialCityPlaces.Place>());list.Add(p);
            }
            // Every sixth one is out with somebody.
            for(int i=1;i<People.Count;i+=6)
            {
                var p=People[i];var lead=People[i-1];p.Friend=lead;lead.With=p;Join(p);
            }
            foreach(var p in People)p.NextWhim=World.Time+whims.Range(0,40);
        }
        private void Join(Person p)
        {
            Quit(p);p.Flank=double.NaN;p.Rests=false;
            p.Position=p.Before=Beside(p);p.Heading=p.HeadingBefore=p.Friend.Heading;p.Path.Clear();p.Doing=Doing.Walk;p.On=null;p.Velocity=default;p.Act=Act.None;p.Seat=p.SeatBefore=0;
        }

        // ---- wishes on the way ----

        // Before the walk along one side of a block: is there something they feel like on this side?
        private void Whim(Person p,TrafficVector to)
        {
            // Nor does anybody who rides: not on a bench or at a machine with the bicycle under them.
            if(p.Friend!=null||p.Bike!=null||World.Time<p.NextWhim||!placesOf.TryGetValue(p.Block,out var list))return;
            var from=p.Position;double l=(to-from).Length;if(l<14)return;var way=(to-from)*(1/l);
            SpatialCityPlaces.Place pick=null;Act act=Act.None;int seen=0;
            foreach(var q in list)
            {
                var r=new TrafficVector(q.At.x,q.At.z)-from;double s=TrafficVector.Dot(r,way);if(s<4||s>l-4||Math.Abs(TrafficVector.Cross(way,r))>4)continue;
                if(occupied.Contains(q.Id))continue;
                // In the rain nobody sits, and with a friend at their side they only look at windows.
                Act what=q.Kind==SpatialCityPlaces.Kind.Bench?Act.Sit:q.Kind==SpatialCityPlaces.Kind.Vending?Act.Drink:p.With!=null||q.Id%5==0?Act.Window:Act.Shop;
                if(what==Act.Sit&&(wetness>.15||p.With!=null)||p.With!=null&&what!=Act.Window)continue;
                int w=what==Act.Drink?5:what==Act.Sit?3:1;seen+=w;if(whims.Next()*seen<w){pick=q;act=what;}
            }
            p.NextWhim=World.Time+whims.Range(6,20);if(pick==null||whims.Next()>.78)return;
            var at=new TrafficVector(pick.At.x,pick.At.z);double along=TrafficVector.Dot(at-from,way);var line=from+way*along;
            // Beside the door, before the glass.
            if(act==Act.Window)at+=new TrafficVector(pick.Way.x,pick.Way.z).Left*(whims.Next()<.5?1.7:-1.7);
            // A shop with a room: in they go, and look at what there is. Nobody stands about in its door.
            if(act==Act.Shop&&haunts.Find(x=>x.Shop==pick) is Haunt h){if(Drops(p,h,line-way*1.4))return;act=Act.Window;at+=new TrafficVector(pick.Way.x,pick.Way.z).Left*(whims.Next()<.5?1.7:-1.7);}
            // Nor before the door of the shop beside it.
            if(act==Act.Window&&AtDoor(at,p.Block))return;
            double stay=act==Act.Shop?whims.Range(14,50):act==Act.Sit?whims.Range(25,90):act==Act.Drink?whims.Range(7,13):whims.Range(4,12);
            // Optional stops fit the time available; leave scheduled appointments untouched.
            double leisure=p.Aim==Aim.Stroll||p.Aim==Aim.Sight?1.2:p.Aim==Aim.Work||p.Aim==Aim.Metro?.65:1;
            stay*=leisure*(.85+.3*p.Side);
            p.Path.Insert(0,new Goal{P=line-way*1.4});p.Path.Insert(1,new Goal{P=at,Do=act==Act.Shop?Act.None:act,Place=pick,Stay=stay});int n=2;
            if(act==Act.Shop){p.Path.Insert(n++,new Goal{P=new TrafficVector(pick.In.x,pick.In.z),Do=act,Place=pick,Stay=stay});p.Path.Insert(n++,new Goal{P=at});}
            p.Path.Insert(n,new Goal{P=line+way*1.2});if(act!=Act.Window){occupied.Add(pick.Id);p.Taken=pick.Id;}
        }
        private void Begin(Person p,in Goal goal)
        {
            p.Handled=false;p.Eats=goal.Eats;p.Act=goal.Do;p.ActUntil=World.Time+goal.Stay;p.Facing=goal.Place==null?goal.Facing:Math.Atan2(goal.Place.Way.z,goal.Place.Way.x);
            if(goal.Do==Act.Shop){p.Facing+=whims.Range(-1,1);Visits++;}else if(goal.Do==Act.Sit){p.Place=p.Position;Sittings++;}else if(goal.Do==Act.Drink)Drinks++;else if(goal.Do==Act.Bonnet)Looks++;else if(goal.Do==Act.Stare)p.SpeaksUntil=p.ActUntil-.7;
            else if(goal.Do==Act.Table){p.Chair=goal.Chair;p.Raise=goal.Raise;}else if(goal.Do==Act.Await)Meets(p);else if(goal.Do==Act.Away&&p.Upstairs){p.Load=Load.None;p.Carries=false;if(p.Aim==Aim.Visit){Done[(int)Aim.Visit]++;Calls_++;p.Guest=World.Time+days.Range(35,120);}else{Done[(int)p.Haunt.Aim]++;if(p.Drop>World.Time)p.Drop=World.Time+days.Range(12,45);}}else if(goal.Do==Act.Away){if(WentDown.Count>40)WentDown.RemoveAt(0);WentDown.Add((p.Haunt?.Site,p.Look));}
        }
        private void Leave(Person p){if(p.Taken>=0){occupied.Remove(p.Taken);p.Taken=-1;}}
        private void End(Person p)
        {
            var other=p.Partner;p.Nook=null;if(p.Partner!=null){var q=p.Partner;p.Partner=null;q.Nook=null;if(q.Partner==p){q.Partner=null;q.Act=Act.None;q.NextWhim=World.Time+20;}}
            bool lid=AtLid(p.Act);if(p.Act==Act.Shop&&p.Buys){p.Buys=false;p.Carries=true;}var was=p.Act;p.Act=Act.None;p.Eats=false;p.NextWhim=World.Time+whims.Range(25,80);if(!lid)Leave(p);if(was==Act.Table){p.Seat=0;p.Depth=0;}
            if(was==Act.Lock&&p.Bike!=null){p.Bike.On=!p.Bike.On;p.Bike.At=p.Position;p.Bike.Heading=p.Facing;}
            if(was==Act.Chat&&p.Mate!=null)Pair(p);else if(was==Act.Chat&&other!=null&&World.Time>=p.ActUntil&&days!=null&&whims.Next()<.35&&Join_(p,other)){}else if(was==Act.Await){if(p.Mate!=null){p.Mate.Mate=null;p.Mate=null;}p.Goes=null;if(p.Path.Count==0)Home(p);}
        }
        // One step of standing or sitting somewhere. False when they have to move at once.
        private bool Stays(Person p)
        {
            if(!p.Within&&Threat(p,out _)){End(p);return false;}
            // The rain drives them off a bench.
            p.GazeWish=0;bool over=World.Time>p.ActUntil||p.Act==Act.Sit&&wetness>.15&&!p.Within&&p.Trip==null;if(footOut&&!p.Within&&(p.Act==Act.Chat||p.Act==Act.Window||p.Act==Act.Stare||p.Act==Act.Await)&&(footAt-p.Position).SquareLength<.6)Elbows(p);
            if(AtLid(p.Act)){Works(p,over);Register(p,true);return true;}
            if(p.Act==Act.Table){AtTable(p,over);Register(p,false);return true;}
            if(p.Act==Act.Sit)
            {
                Walkers(p,default);Turn(p,p.Facing);bool turned=Math.Abs(Math.IEEERemainder(p.Facing-p.Heading,2*Math.PI))<.1;
                if(turned||p.Seat>0)p.Seat=TrafficMath.Clamp(p.Seat+(over?-Dt/1.3:Dt/1.1),0,1);
                double k=p.Seat*p.Seat*(3-2*p.Seat);p.Position=p.Place-TrafficVector.FromAngle(p.Facing)*(.58*k);
                // Looks after those who walk by.
                double look=World.Time/3.7+p.Look*.61;int part=(int)Math.Floor(look);if(look-part<.6)p.GazeWish=((part*5+p.Look)%5-2)*.42;
                if(over&&p.Seat<=0)End(p);Register(p,false);return true;
            }
            if(p.Act==Act.Chat)
            {
                var q=p.Partner;if(q==null||q.Doing==Doing.Down||(q.Position-p.Position).Length>4){End(p);return true;}
                p.Facing=(q.Position-p.Position).Angle;var gap=q.Position-p.Position;double off=gap.Length-1.02;var step=Math.Abs(off)>.08?gap.Normalized*TrafficMath.Clamp(off*1.4,-.5,.8):default;double left=0;
                // First out of the way, both together.
                if(p.Nook is TrafficVector nook){var to=nook-(p.Position+q.Position)*.5;left=to.Length;if(left>.2)step+=to*(Math.Min(.95,left*1.5)/left);LookRound(p);}
                double glance=World.Time/(2.8+p.Side)+p.Look*.37;
                p.GazeWish=p.Speaks(World.Time)&&glance-Math.Floor(glance)<.22?(p.Side<.5?-.32:.32):Bearing(p,q.Position);
                Walkers(p,step,left>.7);if(p.Nook!=null)Firm(p,new Goal{P=p.Position});if(left<=.7)Turn(p,p.Facing);if(over){End(p);return true;}
            }
            else
            {
                Walkers(p,default);Turn(p,p.Facing);
                if(p.Act==Act.Shop||p.Act==Act.Browse||p.Act==Act.Await||p.Act==Act.View){double t=World.Time/(4.6+p.Side*3.0)+p.Look*.37;int part=(int)Math.Floor(t);p.GazeWish=((part*3+p.Look)%5-2)*.3;}
                if(over){End(p);return true;}if(p.Within&&!p.Tours&&!p.Hub)Elbowroom(p);else if(p.Tours&&p.Act!=Act.Sit)SeparateTower(p);
            }
            Register(p,false);return true;
        }
        // Now and then two who meet know each other.
        private void Meet(Person p)
        {
            if(p.Cab!=null||p.Friend!=null||p.With!=null||p.Doing!=Doing.Walk||p.Within||p.Mate!=null||p.Path.Count==0||!p.Path[0].Plain||wetness>.3||World.Time<p.NextWhim)return;
            crowd.Query(p.Position,2.6,close);
            foreach(int id in close)
            {
                var q=People[id];if(q==p||q.Within||q.Tours||q.Hub||q.Cab!=null||q.Bike!=null||q.Runner||p.Bike!=null||p.Runner||q.Ride!=null||q.Friend!=null||q.With!=null||q.Doing!=Doing.Walk||q.Act!=Act.None||q.Mate!=null||q.Path.Count==0||!q.Path[0].Plain||World.Time<q.NextWhim)continue;
                if(TrafficVector.Dot(p.Velocity,q.Velocity)>-.5)continue;p.NextWhim=q.NextWhim=World.Time+whims.Range(10,30);if(whims.Next()>.5)return;
                if(SpatialCityStation.Beside(p.Position.X,p.Position.Z,2)||AtDoor(p.Position,p.Block)||AtDoor(q.Position,q.Block)||SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>-.95||SpatialCity.Curb(q.Position.X,q.Position.Z,out _,out _)>-.95)return;
                p.Act=q.Act=Act.Chat;p.Partner=q;q.Partner=p;p.ActUntil=q.ActUntil=World.Time+whims.Range(12,38);Aside(p,q);if(p.Nook==null)p.ActUntil=q.ActUntil=World.Time+whims.Range(4,8);Chats++;return;
            }
        }
        // A crash nearby: they turn to it, and some stop and look for a while.
        private void Crashes()
        {
            if(Knocks==seenKnocks)return;seenKnocks=Knocks;var at=Player.Position;double hardest=0;
            foreach(var car in loose)if(car.Body.Speed>hardest){hardest=car.Body.Speed;at=car.Body.Position;}
            foreach(var p in People)
            {
                double d=(p.Position-at).Length;if(d>38||p.Within||p.Act==Act.Away||p.Doing==Doing.Aboard||p.Doing==Doing.Down||p.Doing==Doing.Rise)continue;
                p.Alarm=at;p.AlarmUntil=World.Time+4+p.Look%7;
                if(p.Doing!=Doing.Walk||p.Act!=Act.None||p.Friend!=null||p.Ride!=null||p.Cab!=null||p.Look%5>2||OnWay(p.Position)||SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>-.4)continue;
                p.Act=Act.Stare;p.Facing=(at-p.Position).Angle;p.ActUntil=World.Time+4+p.Look%8;
            }
        }

        // ---- in twos ----

        private bool Together(Person p)
        {
            var f=p.Friend;if(f==null||p.Haunt!=null&&p.Path.Count>0)return false;
            // The other one is still in the house: they wait at the door.
            if(f.Within){Waits(p,f);return true;}LookRound(p);Flanks(p,f.Doing==Doing.Cross);var gap=Beside(p)-p.Position;double off=gap.Length;
            if(off>14){Part(p);return false;}
            if(Threat(p,out var away)){p.Doing=Doing.Dodge;Around(Player,p,ref away);Walkers(p,away);Firm(p,default);Register(p,true);return true;}
            double most=Math.Max(PaceOf(f)*1.35,f.Velocity.Length*1.25);var wish=f.Velocity+gap*1.5;double v=wish.Length;if(v>most)wish*=most/v;// While the other one stands they find their place once and stay there.
            if(f.Velocity.Length<.2){if(p.Rests?off>.5:off<.14)p.Rests=!p.Rests;if(p.Rests)wish=default;}else p.Rests=false;
            {var between=p.Position-f.Position;double d=between.Length;if(d<.6&&d>1e-3)wish+=between*((.6-d)*3/d);}
            crowd.Query(p.Position,1.7,close);foreach(int id in close)
            {
                var other=People[id];if(other==p||other==f)continue;var apart=p.Position-other.Position;double d=apart.Length;if(d>1.1||d<1e-3)continue;wish+=apart*((1.1-d)*.9/d);
            }
            GiveWay(p,ref wish);Foresee(p,ref wish);Avoid(p,ref wish);double edge=SpatialCity.Curb(p.Position.X,p.Position.Z,out double ox,out double oz);bool road=edge>-.3;
            bool crossing=f.Doing==Doing.Cross||f.Doing==Doing.Dodge;p.On=crossing||road?f.On??p.On:null;
            // A companion still on the pavement must not follow a late crossing.
            if(edge<0&&f.Doing==Doing.Cross&&ClosedForEntry(f.On))
            {
                Part(p);p.Velocity=p.WalkingIntent=default;p.Doing=Doing.Walk;Register(p,false);return true;
            }
            if(!road&&!crossing&&edge+.95>0){var out_=new TrafficVector(ox,oz);double onto=TrafficVector.Dot(wish,out_),bound=Math.Max(-.6,-(edge+.45)*2.2);if(onto>bound)wish-=out_*(onto-bound);}
            // As the first of the two does, where cars drive over the pavement as well.
            bool amid=road||crossing||OnWay(p.Position);if(amid){Around(Player,p,ref wish);standing.Query(p.Position,Reach_,close);foreach(int id in close)Around(Cars[id].Body,p,ref wish);}
            var beside=new Goal{P=Beside(p)};if(off>.3){Nearer(p,new Goal{P=f.Path.Count>0?f.Path[0].P:beside.P},off,off<1.5);Round(p,ref wish,beside,Math.Max(off,1.4),amid);}else p.LeastAt=World.Time;LetsBy(p,ref wish);
            // Do not chase every lateral correction of the leader around a corner.
            p.WalkingIntent+=(wish-p.WalkingIntent)*(4*Dt);
            bool align=off<1.1&&p.Velocity.Length<.85;
            Walkers(p,p.WalkingIntent,!align);Elbows(p);Firm(p,beside);if(amid){standing.Query(p.Position,Reach_,close);foreach(int id in close)Beside(Cars[id].Body,p);}p.Doing=road?Doing.Cross:Doing.Walk;
            if(align)Turn(p,f.Act==Act.Window?f.Facing:p.Flank,2.4);
            // A glance at each other while they talk.
            double t=World.Time/3.1+f.Look*.77;p.GazeWish=t-Math.Floor(t)<.45?Bearing(p,f.Position):0;Register(p,road||OnWay(p.Position));return true;
        }
        private static SpatialCity.Block NearBlock(TrafficVector at)
        {
            SpatialCity.Block near=null;double least=double.MaxValue;
            foreach(var b in SpatialCity.Blocks){double x=at.X-TrafficMath.Clamp(at.X,b.X0,b.X1),z=at.Z-TrafficMath.Clamp(at.Z,b.Z0,b.Z1),d=x*x+z*z;if(d<least){least=d;near=b;}}
            return near;
        }
        private void Part(Person p)
        {
            p.Friend.With=null;p.Friend=null;p.Flank=double.NaN;p.From=-1;Free(p);p.Aim=Aim.None;var on=Pavement(p.Position);var b=SpatialCity.BlockAt(on.X,on.Z);
            // On the far side of the last street, where there is no block: over to the nearest one, on foot.
            if(b==null){b=NearBlock(on);on=new TrafficVector(TrafficMath.Clamp(on.X,b.X0+1.4,b.X1-1.4),TrafficMath.Clamp(on.Z,b.Z0+1.4,b.Z1-1.4));}
            p.Block=b.Id;p.On=null;p.Path.Clear();double best=double.MaxValue;for(int c=0;c<4;c++){double d=(CornerPoint(b.Id,c,p.Side)-on).Length;if(d<best){best=d;p.Corner=c;}}
            p.Way=1;if((on-p.Position).Length>.5)p.Path.Add(new Goal{P=on,OnRoad=true});p.Path.Add(new Goal{P=CornerPoint(b.Id,p.Corner,p.Side)});
        }
        // Where the player on foot could talk to somebody: within reach, awake and upright.
        public Person Nearest(TrafficVector at,double reach)
        {
            Person found=null;foreach(var p in People){double d=(p.Position-at).Length;if(d<reach&&(!p.Tours||p.Cab==null&&!p.InLift&&Math.Abs(p.High-FootHigh)<1.2)&&p.Doing==Doing.Walk&&p.Act!=Act.Shop&&p.Act!=Act.Away){reach=d;found=p;}}
            return found;
        }
        // The player speaks to them: they stop and turn.
        public void Address(Person p,TrafficVector from,double seconds)
        {
            if(p.Friend!=null)p=p.Friend;if(p.Act==Act.Sit||p.Act==Act.Table||p.Act==Act.Await||p.Act==Act.Lock||p.Mate!=null&&p.Act==Act.Chat){p.Alarm=from;p.AlarmUntil=World.Time+seconds;p.ActUntil=Math.Max(p.ActUntil,World.Time+seconds);return;}
            if(p.Act!=Act.None&&p.Act!=Act.Stare)End(p);p.Act=Act.Stare;p.Facing=(from-p.Position).Angle;p.ActUntil=p.HearsUntil=World.Time+seconds;
        }
    }
}
