using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // The people of the underground, in the stations and in the trains. What they do in a station lies in MetroErrands.cs.
    public sealed partial class MetroLife
    {
        public enum State { Gone, Enter, Wait, Queue, Board, Ride, Alight, Leave }
        public sealed class Rider
        {
            public int Look;public State Now;
            // In a car of a train, else in a station: in the hall 0 or on one of its platforms 1 and 2. Trains count through all lines.
            public bool Aboard;public int Stop,Level,Train,Car;
            // The edge they get on at, or got off at.
            public MetroCall Call;
            // Metres in the hall from its left corner, or in the car from its middle. The way they look: 0 along x, a quarter turn along z.
            public double X,Z,Heading,Speed,Stride;
            // 0 standing, 1 sitting.
            public double Seat;public int Place=-1;
            // Where they get off, in the numbers of the track, -1 for those who stay on. The lower storey of the stairs they are on.
            public int Goal;public int Trips,Flight;public bool OnStairs;
            // What they are at, once they have come to it; with whom they are out, and whether they talk and who has the word.
            public Does At;public Rider Lead;public bool Chats,Speaks;public Holds Hand;
            // Behind the shut door of a closet. For those who draw them: how far the hand is out, and to what.
            public bool Shut,Hidden;public float Reach;public UnityEngine.Vector3 Touch;
            internal readonly List<Leg> Way=new List<Leg>();internal readonly List<Task> Tasks=new List<Task>();internal readonly List<Rider> Friends=new List<Rider>();
            internal MetroWays.Place Claim;internal SpatialCityEntrances.Entrance Exit;
            internal double Rest,Pace,Stuck,Free,Standing,Lean,Patience,HoldX,HoldZ,Until;internal int Door,Side,Row,Tries;internal long Came;internal bool Routed;
            public TownPeople.Kind Kind
            {
                get
                {
                    if(Chats&&Speed<=.08)return Speaks?TownPeople.Kind.Talk:TownPeople.Kind.Listen;bool laden=Hand!=Holds.Nothing;
                    if(Speed>.08||Now==State.Board||Now==State.Alight)return TownPeople.Kind.Idle;
                    switch(At)
                    {
                        case Does.Ask:return Speaks?TownPeople.Kind.Talk:TownPeople.Kind.Listen;case Does.Browse:case Does.Map:return TownPeople.Kind.Look;
                        case Does.Ticket:case Does.TopUp:case Does.Order:case Does.Pay:case Does.Cash:case Does.Locker:case Does.Tap:case Does.Meal:case Does.Coffee:case Does.Wash:return TownPeople.Kind.Idle;
                        case Does.Fetch:return TownPeople.Kind.Waiting;case Does.Bench:return laden||Look%3==0?TownPeople.Kind.Idle:Look%3==1?TownPeople.Kind.Text:TownPeople.Kind.Phone;
                    }
                    if(Now==State.Ride)return laden||Look%3==0?TownPeople.Kind.Idle:Look%3==1?TownPeople.Kind.Text:Seat>0?TownPeople.Kind.Idle:TownPeople.Kind.Phone;
                    if(Now==State.Enter||Now==State.Leave)return Look%2==0?TownPeople.Kind.Waiting:TownPeople.Kind.Look;
                    return laden?TownPeople.Kind.Waiting:Look%4==1?TownPeople.Kind.Text:Look%4==2?TownPeople.Kind.Look:Look%4==3?TownPeople.Kind.Phone:TownPeople.Kind.Waiting;
                }
            }
        }
        public readonly MetroTrack Track;public readonly MetroTrack[] Tracks;
        // The stations by their number, and the edges of each.
        public readonly SpatialCityVenues.Site[] Stations;public readonly List<MetroCall>[] Calls;public readonly List<Rider> People=new List<Rider>();
        // The player, for whom they make room, and the seat they have taken.
        public bool PlayerIn,PlayerAboard,PlayerOnStreet;public int PlayerStop,PlayerLevel,PlayerTrain,PlayerCar,PlayerPlace=-1;public double PlayerX,PlayerZ,PlayerWorldX,PlayerWorldZ;
        // Somebody has gone up and out into the street: the stop, where in its numbers, which way they look, and who.
        public Action<int,double,double,double,int> Up;
        // Is that a woman? They go to toilets of their own.
        public readonly Func<int,bool> Woman;
        // Counts for the checks.
        public int Boarded,Left,Missed,Changed;
        private readonly Random dice;private readonly float platform,deep;private long tickets;private double clock;
        private readonly int[] seats;private readonly List<Rider>[] here,aboard;
        private const double Edge=MetroLine.Edge,StairTop=ShopRooms.StairFrom+ShopRooms.StairLong;
        // Balanced station population consistent with the street above ground (no sudden swarm underground).
        public const int PerStop=12,Busy=16,Most=14;
        public MetroLife(MetroTrack[] tracks,double time,int seed=5,Func<int,bool> woman=null,int first=-1)
        {
            Woman=woman??(look=>look%2==0);Tracks=tracks;var track=Track=tracks[0];clock=time;dice=new Random(seed);platform=track.Stops[0].PlatformWide;deep=track.Stops[0].HallDeep;int trains=0,look=3;foreach(var t in tracks)trains+=t.Trains;seats=new int[trains*MetroLine.Cars*MetroLine.Seats.Length];
            Stations=new SpatialCityVenues.Site[MetroLine.Here];Calls=new List<MetroCall>[Stations.Length];for(int i=0;i<Calls.Length;i++)Calls[i]=new List<MetroCall>();foreach(var t in tracks)foreach(var c in t.Calls){Stations[c.Station]=c.Site;Calls[c.Station].Add(c);}
            here=new List<Rider>[Stations.Length*Storeys];for(int i=0;i<here.Length;i++)here[i]=new List<Rider>();aboard=new List<Rider>[trains*MetroLine.Cars];for(int i=0;i<aboard.Length;i++)aboard[i]=new List<Rider>();
            storeys=new MetroWays[here.Length];System.Threading.Tasks.Parallel.For(0,storeys.Length,i=>{if(i%Storeys<Stations[i/Storeys].Halls.Length)storeys[i]=new MetroWays(Stations[i/Storeys],i%Storeys);});
            foreach(var on in tracks)for(int t=0;t<on.Trains;t++)for(int c=0;c<MetroLine.Cars;c++)for(int i=0;i<Aboard;i++)
            {
                var p=Make(look+=7);p.Now=State.Ride;p.Aboard=true;p.Train=on.First+t;p.Car=c;on.Train(t,time,out int stop,out _,out _);p.Call=on.Calls[stop];p.X=(dice.NextDouble()-.5)*15;p.Goal=i<Aboard-2?(stop+1+dice.Next(on.Stops.Length-1))%on.Stops.Length:-1;Settle(p,dice.Next(5)>0);p.Way.Clear();var at=Spot(p);p.X=at.X;p.Z=at.Z;p.Heading=Faces(p);p.Seat=p.Place>=0?1:0;
            }
            for(int s=0;s<Stations.Length;s++)for(int i=0;i<(s==first&&s!=MetroLine.Airport?Busy:PerStop);i++)
            {
                var p=Make(look+=7);p.Stop=s;Choose(p);p.Now=State.Gone;p.Rest=1+dice.NextDouble()*30;
            }
            Fill(time);
        }
        private Rider Make(int look){var p=new Rider{Look=look,Pace=1.08+dice.NextDouble()*.40,Lean=(dice.NextDouble()-.5)*.7};People.Add(p);return p;}
        // A train to take from the station they are at, and where to.
        private void Choose(Rider p){var calls=Calls[p.Stop];p.Call=calls[dice.Next(calls.Count)];p.Goal=Other(p.Call);}
        private int Other(MetroCall c)
        {
            int n=c.Track.Calls.Length;
            for(int t=0;t<12;t++){int g=(c.Index+1+dice.Next(n-1))%n;if(c.Track.Calls[g].Station!=c.Station)return g;}
            return (c.Index+1)%n;
        }
        // Storeys a station has at the most, and how many sit in a car at the beginning.
        public const int Storeys=4,Aboard=6;
        private static MetroTrack On(int train)=>MetroTrack.OfTrain(train);
        // Where a place in the numbers of an edge lies in the room, and the other way round.
        private static void Turn(Rider p,double x,double z,out double a,out double b)=>p.Call.Turn(x,z,out a,out b);
        private static void Own(Rider p,out double x,out double z)=>p.Call.Turn(p.X,p.Z,out x,out z);

        // ---- Places ----

        private int Seat(int train,int car,int place)=>(train*MetroLine.Cars+car)*MetroLine.Seats.Length+place;
        // How high somebody stands in a station, on the map.
        public float Height(Rider p,double x,double z)
        {
            var s=Stations[p.Stop];float own=s.LevelY(p.OnStairs?p.Flight:p.Level);if(p.OnStairs)return own+Math.Max(0,Math.Min(1,(float)((z-ShopRooms.StairFrom)/ShopRooms.StairLong)))*(s.LevelY(p.Flight-1)-own);
            return p.Level==0&&z<-.1?own+Climbed(p.Stop,x,z):own;
        }
        // How far above the hall somebody is on the stairs to the street.
        private float Climbed(int stop,double x,double z)
        {
            var w=Ways(stop);var at=Stations[stop].At((float)x,(float)z);foreach(var e in w.Exits){e.Local(at.x,at.z,out float side,out float ahead);if(Math.Abs(side)<SpatialCityEntrances.Half+.1f&&ahead<SpatialCityEntrances.End&&ahead>-3)return SpatialCityEntrances.Deep-SpatialCityEntrances.Entrance.Down(ahead);}
            return 0;
        }
        private SpatialCityEntrances.Passages[] ways;
        private SpatialCityEntrances.Passages Ways(int stop){if(ways==null){ways=new SpatialCityEntrances.Passages[Stations.Length];for(int i=0;i<ways.Length;i++)ways[i]=SpatialCityEntrances.Of(Stations[i]);}return ways[stop];}
        private (double X,double Z) Spot(Rider p)
        {
            if(p.Place>=0){var s=MetroLine.Seats[p.Place];return (s.X,s.Z);}
            // Under the straps between the benches.
            int n=(int)(p.Came%12);return ((n%3-1)*MetroLine.Pitch+(n%2==0?-.62:.62),n<6?-.50:.50);
        }
        private double Faces(Rider p){var s=Spot(p);return p.Place>=0?s.Z<0?Math.PI/2:-Math.PI/2:s.Z<0?-Math.PI/2:Math.PI/2;}
        private void Settle(Rider p,bool sit)
        {
            // Friends sit side by side where they can.
            double near=p.X;foreach(var q in aboard[p.Train*MetroLine.Cars+p.Car])if(q!=p&&Friends(p,q)&&q.Place>=0)near=MetroLine.Seats[q.Place].X;
            p.Place=-1;p.Came=dice.Next(12);if(!sit)return;double best=99;for(int i=0;i<MetroLine.Seats.Length;i++)
            {
                var s=MetroLine.Seats[i];if(seats[Seat(p.Train,p.Car,i)]!=0||PlayerAboard&&PlayerTrain==p.Train&&PlayerCar==p.Car&&PlayerPlace==i||s.Kept&&p.Look%5!=0)continue;double far=Math.Abs(s.X-near)*(near!=p.X?3:1)+dice.NextDouble()*3.5;if(far<best){best=far;p.Place=i;}
            }
            if(p.Place>=0)seats[Seat(p.Train,p.Car,p.Place)]=1;
        }
        private void Rise(Rider p){if(p.Place>=0){seats[Seat(p.Train,p.Car,p.Place)]=0;}}
        public bool Taken(int train,int car,int place)=>seats[Seat(train,car,place)]!=0;
        // Does somebody of theirs sit there, or stand at it? The place counts from the first one of its room.
        public bool Used(int stop,int level,int point){foreach(var p in here[stop*Storeys+level])if(p.Claim!=null&&p.Claim.Point==point&&p.At!=Does.Nothing)return true;return false;}
        private static bool Friends(Rider p,Rider q)=>p.Lead==q||q.Lead==p||p.Lead!=null&&p.Lead==q.Lead;

        // ---- Lines at the doors ----

        private double DoorX(int k)=>platform*.5+MetroLine.Door(k);
        private void Line(Rider p)
        {
            p.Came=++tickets;if(p.Lead!=null&&p.Lead.Now==State.Queue&&p.Lead.Stop==p.Stop){p.Door=p.Lead.Door;p.Side=p.Lead.Side;return;}
            Own(p,out double at,out _);double best=1e9;for(int k=0;k<MetroLine.Doors;k++)foreach(int side in new[]{-1,1}){int n=0;foreach(var q in here[p.Stop*Storeys+p.Call.Level])if(q!=p&&q.Now==State.Queue&&q.Call==p.Call&&q.Door==k&&q.Side==side)n++;double cost=n*2.4+Math.Abs(DoorX(k)+side*.98-at)*.45+dice.NextDouble()*1.5;if(cost<best){best=cost;p.Door=k;p.Side=side;}}
        }
        private void Await(Rider p,out double x,out double z)
        {
            int row=0;foreach(var q in here[p.Stop*Storeys+p.Call.Level])if(q!=p&&q.Now==State.Queue&&q.Call==p.Call&&q.Door==p.Door&&q.Side==p.Side&&q.Came<p.Came)row++;p.Row=row;Turn(p,DoorX(p.Door)+p.Side*.98,deep-Edge-1.12-row*.78,out x,out z);
        }
        private void Go(Rider p,params (double X,double Z)[] way){p.Way.Clear();foreach(var w in way)p.Way.Add(new Leg(w.X,w.Z,p.Pace));}

        // ---- Every step ----

        public void Step(double dt,double time)
        {
            clock=time;foreach(var l in here)l.Clear();foreach(var l in aboard)l.Clear();foreach(var p in People)if(p.Aboard)aboard[p.Train*MetroLine.Cars+p.Car].Add(p);else if(p.Now!=State.Gone)here[p.Stop*Storeys+(p.OnStairs?p.Flight:p.Level)].Add(p);
            for(int i=0;i<People.Count;i++)
            {
                var p=People[i];Talk(p,time);if(p.Goal<0)continue;double since;
                switch(p.Now)
                {
                    case State.Gone:Appear(p,dt);break;
                    case State.Enter:case State.Leave:Errands(p,dt);break;
                    case State.Wait:Wait(p,dt,time);break;
                    case State.Queue:
                    {
                        Await(p,out double x,out double z);double dx=x-p.X,dz=z-p.Z,far=Math.Sqrt(dx*dx+dz*dz);
                        if(p.Seat>0)Walk(p,dt);else if(far>1.6){if(!p.Routed||p.Way.Count==0){Routed(p,x,z);p.Routed=true;}Walk(p,dt);}else if(far>.22){p.Way.Clear();p.Way.Add(new Leg(x,z,.9));Walk(p,dt);}else{p.Way.Clear();Halt(p,dt,p.Call.Turn(Math.PI/2));}
                        since=p.Call.Since(time);
                        // The next one takes a while: time to sit down again.
                        if(since>MetroLine.Shuts+1&&since<MetroLine.Stands+2&&MetroLine.Wait(since,p.Call.Track.Round)>26){Pause(p);break;}
                        if(far>1.6||!MetroLine.Boards(since)||since>MetroLine.Shuts-4.2)break;int car=MetroLine.CarOf(p.Door),train=p.Call.Track.First+p.Call.Track.Last(p.Call.Index,time);
                        // First those who get off.
                        bool wait=p.Row>0&&since<4;foreach(var q in aboard[train*MetroLine.Cars+car])if(q.Now==State.Alight&&since<7.5)wait=true;foreach(var q in here[p.Stop*Storeys+p.Call.Level])if(q!=p&&!q.Aboard&&q.Now==State.Board&&q.Call==p.Call&&q.Door==p.Door&&q.Came<p.Came){Own(q,out _,out double qz);if(qz<deep-Edge-.35)wait=true;}if(wait)break;
                        p.Now=State.Board;p.Train=train;p.Car=car;double doorX=DoorX(p.Door)+p.Side*.16;Turn(p,doorX+p.Side*.12,deep-Edge-.55,out double ax_,out double az_);Turn(p,doorX,deep-Edge+.5,out double bx_,out double bz_);Go(p,(ax_,az_),(bx_,bz_));break;
                    }
                    case State.Board:
                    {
                        double own=0;if(!p.Aboard)Own(p,out _,out own);                        since=p.Call.Since(time);
                        // Too late: back into the line.
                        if(!p.Aboard&&own<deep-Edge-.2&&since>MetroLine.Shuts-1.1){Missed++;p.Now=State.Queue;p.Routed=false;break;}
                        if(!p.Aboard){Walk(p,dt);Own(p,out _,out own);if(own>deep-Edge+.12){Into(p);Boarded++;Settle(p,true);var at=Spot(p);double front=p.Place>=0?Math.Sign(at.Z)*.62:at.Z;Go(p,(p.X,-.62),(p.X+Math.Sign(at.X-p.X)*.3,-.12),(at.X,-.05*Math.Sign(at.Z)),(at.X,front));}break;}
                        if(Walk(p,dt))p.Now=State.Ride;break;
                    }
                    case State.Ride:
                    {
                        var at=Spot(p);if(p.Place>=0){if(Halt(p,dt,Faces(p)))p.Seat=Math.Min(1,p.Seat+dt/1.05);double k=p.Seat*p.Seat*(3-2*p.Seat);if(p.Seat>0){double z=Math.Sign(at.Z)*.62+(at.Z-Math.Sign(at.Z)*.62)*k,ax=at.X-p.X,az=z-p.Z,d=Math.Sqrt(ax*ax+az*az),go=d<1e-9?0:Math.Min(1,1.6*dt/d);p.X+=ax*go;p.Z+=az*go;}}else Halt(p,dt,Faces(p));
                        var on=On(p.Train);on.Train(p.Train-on.First,time,out int stop,out since,out _);if(stop==p.Goal&&since>=0&&since<MetroLine.Shuts-3){p.Now=State.Alight;p.Way.Clear();p.Standing=dice.NextDouble()*.8;}break;
                    }
                    case State.Alight:
                    {
                        var from=On(p.Train);from.Train(p.Train-from.First,time,out int there,out since,out _);
                        if((p.Standing-=dt)>0)break;
                        if(p.Seat>0){p.Seat=Math.Max(0,p.Seat-dt/.95);var at=Spot(p);double k=p.Seat*p.Seat*(3-2*p.Seat);p.Z=Math.Sign(at.Z)*.62+(at.Z-Math.Sign(at.Z)*.62)*k;if(p.Seat>0)break;}
                        if(p.Way.Count==0){int best=-1;for(int k=0;k<MetroLine.CarDoors;k++)if(MetroLine.AtPlatform(p.Car,k)&&(best<0||Math.Abs(MetroLine.DoorAt(k)-p.X)<Math.Abs(MetroLine.DoorAt(best)-p.X)))best=k;double d=MetroLine.DoorAt(best)+(dice.NextDouble()-.5)*.3;Rise(p);p.Place=-1;Go(p,(p.X,-.08),(d+Math.Sign(p.X-d)*.35,-.2),(d,-.85),(d,-MetroLine.Half-.45));}
                        // Too late for this stop: on to the next but one.
                        if(p.Z>-MetroLine.Half+.25&&(since>MetroLine.Shuts-1.1||there!=p.Goal)){Missed++;Part(p);p.Goal=(p.Goal+1)%from.Calls.Length;p.Now=State.Board;Settle(p,true);var back=Spot(p);Go(p,(back.X,p.Z*.2),(back.X,p.Place>=0?Math.Sign(back.Z)*.62:back.Z));break;}
                        if(p.Way.Count<=1&&!MetroLine.Boards(since)&&p.Z>-MetroLine.Half+.2){Halt(p,dt,-Math.PI/2);break;}
                        Walk(p,dt);if(p.Z<-MetroLine.Half-.18){Out(p,from.Calls[there]);p.Trips++;Left++;if(!Change(p)){p.Now=State.Leave;Homeward(p);}}break;
                    }
                }
            }
        }
        private void Into(Rider p){Own(p,out p.X,out p.Z);p.Heading=p.Call.Turn(p.Heading);p.X-=platform*.5+(p.Car-(MetroLine.Cars-1)*.5)*MetroLine.Car;p.Z-=deep-MetroLine.Edge*.5;p.Aboard=true;aboard[p.Train*MetroLine.Cars+p.Car].Add(p);}
        private void Out(Rider p,MetroCall at){p.Call=at;Turn(p,p.X+platform*.5+(p.Car-(MetroLine.Cars-1)*.5)*MetroLine.Car,p.Z+deep-MetroLine.Edge*.5,out p.X,out p.Z);p.Heading=at.Turn(p.Heading);p.Aboard=false;p.Stop=at.Station;p.Level=at.Level;p.OnStairs=false;p.Way.Clear();}
        // Comes to a stand and turns; true when it is done.
        private static bool Halt(Rider p,double dt,double heading)
        {p.Speed=Math.Max(0,p.Speed-dt*3.5);p.Stride+=p.Speed*dt/TownPeople.Cycle(p.Speed);double off=Math.IEEERemainder(heading-p.Heading,2*Math.PI);p.Heading=Math.IEEERemainder(p.Heading+Math.Max(-3.4*dt,Math.Min(3.4*dt,off)),2*Math.PI);return Math.Abs(off)<.12&&p.Speed<=0;}
        // On along the way; true when it is done.
        private bool Walk(Rider p,double dt)
        {
            if(p.Way.Count==0)return true;var to=p.Way[0];
            if(to.Stay>0||p.Seat>0){Stay(p,to,dt);return false;}
            double dx=to.X-p.X,dz=to.Z-p.Z,far=Math.Sqrt(dx*dx+dz*dz);bool last=p.Way.Count==1||p.Way[1].Stay>0;if(far<(last?.06:.30)){p.Way.RemoveAt(0);return p.Way.Count==0;}
            double wish=Math.Atan2(dz,dx),off=Math.IEEERemainder(wish-p.Heading,2*Math.PI);p.Heading=Math.IEEERemainder(p.Heading+Math.Max(-5*dt,Math.Min(5*dt,off*Math.Min(1,dt*9))),2*Math.PI);
            double most=to.Pace*Math.Max(0,Math.Cos(off));if(last)most=Math.Min(most,.2+far*2.2);if(p.OnStairs||!p.Aboard&&p.Z<-SpatialCityEntrances.Wide&&Climbed(p.Stop,p.X,p.Z) is var up&&up>.02f&&up<SpatialCityEntrances.Deep-.02f)most*=.72;
            // Behind somebody slower they wait a little, then pass.
            double hx=Math.Cos(p.Heading),hz=Math.Sin(p.Heading),aside=0,with=0;bool behind=false;p.Free-=dt;var others=p.Aboard?aboard[p.Train*MetroLine.Cars+p.Car]:here[p.Stop*Storeys+(p.OnStairs?p.Flight:p.Level)];
            void Near(double x,double z,double speed,bool friend){double ax=x-p.X,az=z-p.Z,d=ax*ax+az*az;if(friend&&d<49&&speed>.3)with=ax*hx+az*hz;if(d>.85*.85||d<1e-6)return;d=Math.Sqrt(d);double front=(ax*hx+az*hz)/d;if(front<.55)return;if(d<.62&&speed<p.Speed+.1&&p.Free<=0)behind=true;aside+=(ax*-hz+az*hx>0?-1:1)*(1-d/.85);}
            foreach(var q in others)if(q!=p&&q.Aboard==p.Aboard&&q.Now!=State.Gone&&q.OnStairs==p.OnStairs&&q.Seat<=0&&!q.Hidden)Near(q.X,q.Z,q.Speed,!p.Aboard&&Friends(p,q));
            if(PlayerIn&&PlayerAboard==p.Aboard&&(p.Aboard?PlayerTrain==p.Train&&PlayerCar==p.Car:PlayerStop==p.Stop&&PlayerLevel==p.Level)&&PlayerPlace<0)Near(PlayerX,PlayerZ,0,false);
            // Those who are out together keep together.
            if(with!=0)most*=Math.Max(.72,Math.Min(1.22,1+with*.22));
            if(behind){most=0;p.Stuck+=dt;if(p.Stuck>.9){p.Stuck=0;p.Free=1.6;}}else p.Stuck=Math.Max(0,p.Stuck-dt*.5);
            p.Speed+=Math.Max(-3.2*dt,Math.Min(2.0*dt,most-p.Speed));double go=Math.Min(far,p.Speed*dt);p.X+=dx/far*go;p.Z+=dz/far*go;p.Stride+=p.Speed*dt/TownPeople.Cycle(Math.Max(.3,p.Speed));
            // A step to the side where there is room for it.
            if(aside!=0&&!p.OnStairs&&!p.Aboard){double w=Math.Max(-.5,Math.Min(.5,aside))*dt*Math.Min(1,p.Speed),x=p.X-hz*w,z=p.Z+hx*w;var room=Storey(p);if(room.Free(x,z)&&room.Free(p.X-hz*Math.Sign(w)*.2,p.Z+hx*Math.Sign(w)*.2)){p.X=x;p.Z=z;}}
            if(!p.Aboard){bool was=p.OnStairs;p.OnStairs=p.X<ShopRooms.StairWide&&p.Z>ShopRooms.StairFrom&&p.Z<StairTop&&p.X>0&&(was||p.Now==State.Enter||p.Now==State.Leave);bool upper=p.Z>ShopRooms.StairFrom+ShopRooms.StairLong*.5;if(!was&&p.OnStairs)p.Flight=upper?p.Level+1:p.Level;if(was&&!p.OnStairs)p.Level=upper?p.Flight-1:p.Flight;}
            return false;
        }
        // Somebody is passing a gate, or holds the card to it: 1 inwards, -1 outwards, 0 for nobody.
        public int AtGate(int stop,int lane)
        {
            double z=ShopRooms.GateLane(lane);foreach(var p in People)
            {
                if(p.Aboard||p.Now!=State.Enter&&p.Now!=State.Leave||p.Stop!=stop||p.Level!=0||p.OnStairs||Math.Abs(p.Z-z)>.45)continue;int way=p.Now==State.Enter?1:-1;double before=(p.X-ShopRooms.GateX)*way;if(before<.95&&before>-.85)return way;
            }
            return 0;
        }
        // Somebody is in there with the door shut. The closets count from the left.
        public bool Closed(int stop,int closet){int n=0;foreach(var c in storeys[stop*Storeys].Places)if(c.What==ShopRooms.Use.Toilet&&n++==closet)return c.By is Rider p&&p.Shut;return false;}
    }
}
