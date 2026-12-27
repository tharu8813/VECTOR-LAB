using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // The people of the underground. They come in from the street, pass the gates, go down, wait at a door, let others off,
    // get on, sit or stand, ride to where they want to go, and walk up and out again.
    public sealed class MetroLife
    {
        public enum State { Gone, Enter, Queue, Board, Ride, Alight, Leave }
        public sealed class Rider
        {
            public int Look;public State Now;
            // In a car of a train, else in a station: on the upper level 0 or below 1.
            public bool Aboard;public int Stop,Level,Train,Car;
            // Metres in the hall from its left corner, or in the car from its middle. The way they look: 0 along x, a quarter turn along z.
            public double X,Z,Heading,Speed,Stride;
            // 0 standing, 1 sitting.
            public double Seat;public int Place=-1;
            // Where they get off, -1 for those who stay on.
            public int Goal;public int Trips;public bool OnStairs;
            internal readonly List<(double X,double Z,double Pace)> Way=new List<(double,double,double)>();
            internal double Rest,Pace,Stuck,Free,Standing;internal int Door,Side,Row;internal long Came;
            public TownPeople.Kind Kind=>Speed>.08||Now==State.Enter||Now==State.Leave||Now==State.Board||Now==State.Alight?TownPeople.Kind.Idle:Now==State.Ride?Look%3==0?TownPeople.Kind.Idle:Look%3==1?TownPeople.Kind.Text:Seat>0?TownPeople.Kind.Idle:TownPeople.Kind.Phone:Look%4==1?TownPeople.Kind.Text:Look%4==2?TownPeople.Kind.Look:TownPeople.Kind.Waiting;
        }
        public readonly MetroTrack Track;public readonly List<Rider> People=new List<Rider>();
        // The player, for whom they make room, and the seat they have taken.
        public bool PlayerIn,PlayerAboard;public int PlayerStop,PlayerLevel,PlayerTrain,PlayerCar,PlayerPlace=-1;public double PlayerX,PlayerZ;
        // Somebody has gone up and out into the street: the stop, where in its numbers, which way they look, and who.
        public Action<int,double,double,double,int> Up;
        // Counts for the checks.
        public int Boarded,Left,Missed;
        private readonly Random dice;private readonly float platform,deep;private long tickets;
        private readonly int[] seats;
        private const double Edge=MetroLine.Edge,StairTop=ShopRooms.StairFrom+ShopRooms.StairLong;
        public MetroLife(MetroTrack track,double time,int seed=5)
        {
            Track=track;dice=new Random(seed);platform=track.Stops[0].PlatformWide;deep=track.Stops[0].HallDeep;seats=new int[track.Trains*MetroLine.Cars*MetroLine.Seats.Length];int look=3;
            for(int t=0;t<track.Trains;t++)for(int c=0;c<MetroLine.Cars;c++)for(int i=0;i<8;i++)
            {
                var p=Make(look+=7);p.Now=State.Ride;p.Aboard=true;p.Train=t;p.Car=c;track.Train(t,time,out int stop,out _,out _);p.X=(dice.NextDouble()-.5)*15;p.Goal=MetroLine.AtPlatform(c,1)||i==0?(stop+1+dice.Next(Track.Stops.Length-1))%Track.Stops.Length:-1;Settle(p,dice.Next(5)>0);p.Way.Clear();var at=Spot(p);p.X=at.X;p.Z=at.Z;p.Heading=Faces(p);p.Seat=p.Place>=0?1:0;
            }
            for(int s=0;s<track.Stops.Length;s++)for(int i=0;i<9;i++)
            {
                var p=Make(look+=7);p.Stop=s;p.Goal=(s+1+dice.Next(Track.Stops.Length-1))%Track.Stops.Length;if(i>5){p.Now=State.Gone;p.Rest=2+dice.NextDouble()*22;continue;}
                p.Level=1;Line(p);p.Now=State.Queue;Await(p,out p.X,out p.Z);p.Heading=Math.PI/2;
            }
        }
        private Rider Make(int look){var p=new Rider{Look=look,Pace=1.12+dice.NextDouble()*.34};People.Add(p);return p;}

        // ---- Places ----

        private int Seat(int train,int car,int place)=>(train*MetroLine.Cars+car)*MetroLine.Seats.Length+place;
        // How high somebody stands in a station over the floor of the platform.
        public float Height(Rider p,double x,double z)
        {
            var s=Track.Stops[p.Stop];float up=s.LevelY(0)-s.LevelY(1);if(p.Level==0&&!p.OnStairs)return z<-.1?up+Climbed(p.Stop,x,z):up;if(!p.OnStairs)return 0;
            return Math.Max(0,Math.Min(1,(float)((z-ShopRooms.StairFrom)/ShopRooms.StairLong)))*up;
        }
        // How far above the hall somebody is on the stairs to the street.
        private float Climbed(int stop,double x,double z)
        {
            var w=Ways(stop);var at=Track.Stops[stop].At((float)x,(float)z);foreach(var e in w.Exits){e.Local(at.x,at.z,out float side,out float ahead);if(Math.Abs(side)<SpatialCityEntrances.Half+.1f&&ahead<SpatialCityEntrances.End&&ahead>-3)return SpatialCityEntrances.Deep-SpatialCityEntrances.Entrance.Down(ahead);}
            return 0;
        }
        private SpatialCityEntrances.Passages[] ways;
        private SpatialCityEntrances.Passages Ways(int stop){if(ways==null){ways=new SpatialCityEntrances.Passages[Track.Stops.Length];for(int i=0;i<ways.Length;i++)ways[i]=SpatialCityEntrances.Of(Track.Stops[i]);}return ways[stop];}
        // Down from the street by one of the exits, from the n-th bend on; some look in at a shop or a machine before they pass the gates.
        private void ComeIn(Rider p,SpatialCityEntrances.Entrance exit,int from)
        {
            void To(double x,double z)=>p.Way.Add((x,z,p.Pace));void Stay(double x,double z,double least,double more){To(x,z);p.Way.Add((x,z,-least-dice.NextDouble()*more));}p.Way.Clear();var way=Ways(p.Stop).WayIn(exit,.62f);for(int i=from;i<way.Count;i++)To(way[i].x,way[i].z);
            int does=dice.Next(10);if(does<2){int m=dice.Next(4);To(7.0,4.6);To(7.0,12.2);Stay(9.0+m*1.2,14.75,4,3);To(7.0,12.2);To(6.6,5);}else if(does<5){Shop(p);To(6.6,4.4);}else To(6.6,4.4+(dice.NextDouble()-.5)*.6);
            double lane=3.475+dice.Next(2)*.95,row=10.25+dice.NextDouble()*.5;To(4.9,lane);To(2.45,lane);To(2.25,8.7);To(1.5,9.35);To(1.06,8.9);To(1.06,1.35);To(1.2,.85);To(2.9,1.1);To(3.1,4);To(3.0,row-.5);To(platform*.5+MetroLine.Door(p.Door)+p.Side*.98,row);
        }
        private static readonly (double X,double Z)[] stalls={(28.1,11.95),(31.6,12.1),(34.2,10.5),(38.4,10.5)};
        private void Shop(Rider p)
        {
            var s=stalls[dice.Next(stalls.Length)];void To(double x,double z)=>p.Way.Add((x,z,p.Pace));To(12,5.6);To(s.X,6.2);To(s.X,s.Z);p.Way.Add((s.X,s.Z,-4-dice.NextDouble()*6));To(s.X-.5,6.0);To(12,5.0);
        }
        private (double X,double Z) Spot(Rider p)
        {
            if(p.Place>=0){var s=MetroLine.Seats[p.Place];return (s.X,s.Z);}
            // Under the straps between the benches.
            int n=(int)(p.Came%12);return ((n%3-1)*MetroLine.Pitch+(n%2==0?-.62:.62),n<6?-.50:.50);
        }
        private double Faces(Rider p){var s=Spot(p);return p.Place>=0?s.Z<0?Math.PI/2:-Math.PI/2:s.Z<0?-Math.PI/2:Math.PI/2;}
        private void Settle(Rider p,bool sit)
        {
            p.Place=-1;p.Came=dice.Next(12);if(!sit)return;double best=99;for(int i=0;i<MetroLine.Seats.Length;i++)
            {
                var s=MetroLine.Seats[i];if(seats[Seat(p.Train,p.Car,i)]!=0||PlayerAboard&&PlayerTrain==p.Train&&PlayerCar==p.Car&&PlayerPlace==i||s.Kept&&p.Look%5!=0)continue;double far=Math.Abs(s.X-p.X)+dice.NextDouble()*3.5;if(far<best){best=far;p.Place=i;}
            }
            if(p.Place>=0)seats[Seat(p.Train,p.Car,p.Place)]=1;
        }
        private void Rise(Rider p){if(p.Place>=0){seats[Seat(p.Train,p.Car,p.Place)]=0;}}
        public bool Taken(int train,int car,int place)=>seats[Seat(train,car,place)]!=0;

        // ---- Lines at the doors ----

        private void Line(Rider p)
        {
            int best=99;for(int i=0;i<4;i++){int k=dice.Next(MetroLine.Doors),side=dice.Next(2)*2-1,n=0;foreach(var q in People)if(q!=p&&!q.Aboard&&q.Stop==p.Stop&&(q.Now==State.Queue||q.Now==State.Enter)&&q.Door==k&&q.Side==side)n++;if(n<best){best=n;p.Door=k;p.Side=side;}}
            p.Came=++tickets;
        }
        private void Await(Rider p,out double x,out double z)
        {
            int row=0;foreach(var q in People)if(q!=p&&!q.Aboard&&q.Stop==p.Stop&&q.Now==State.Queue&&q.Door==p.Door&&q.Side==p.Side&&q.Came<p.Came)row++;p.Row=row;x=platform*.5+MetroLine.Door(p.Door)+p.Side*.98;z=deep-Edge-1.12-row*.78;
        }
        private void Go(Rider p,params (double X,double Z)[] way){p.Way.Clear();foreach(var w in way)p.Way.Add((w.X,w.Z,p.Pace));}

        // Somebody from the street has come to the foot of the first stairs of a stop.
        public void Arrive(int stop,int look)
        {
            foreach(var p in People)
            {
                if(p.Now!=State.Gone||p.Goal<0)continue;p.Look=look;p.Stop=stop;p.Goal=(stop+1+dice.Next(Track.Stops.Length-1))%Track.Stops.Length;p.Aboard=false;p.Level=1;p.OnStairs=false;p.Seat=0;p.Level=0;var exit=Ways(stop).Exits[0];var foot=Ways(stop).WayIn(exit,0)[3];var head=Ways(stop).WayIn(exit,0)[4];p.X=foot.x;p.Z=foot.z;p.Heading=Math.Atan2(head.z-foot.z,head.x-foot.x);p.Speed=p.Pace*.7;p.Now=State.Enter;Line(p);ComeIn(p,exit,4);return;
            }
        }

        // ---- Every step ----

        public void Step(double dt,double time)
        {
            for(int i=0;i<People.Count;i++)
            {
                var p=People[i];if(p.Goal<0)continue;double since;
                switch(p.Now)
                {
                    case State.Gone:
                        if((p.Rest-=dt)>0)break;
                    {
                        // Down one of the stairs from the street, but never out of nothing before the eyes of the player.
                        var exits=Ways(p.Stop).Exits;var exit=exits[dice.Next(exits.Count)];var top=Ways(p.Stop).WayIn(exit,.62f);double ex=top[0].x-PlayerX,ez=top[0].z-PlayerZ;if(PlayerIn&&!PlayerAboard&&PlayerStop==p.Stop&&PlayerLevel==0&&ex*ex+ez*ez<13*13){p.Rest=1.5;break;}
                        p.Aboard=false;p.Level=0;p.OnStairs=false;p.Seat=0;p.X=top[0].x;p.Z=top[0].z;p.Heading=Math.Atan2(top[1].z-top[0].z,top[1].x-top[0].x);p.Speed=p.Pace;p.Now=State.Enter;Line(p);ComeIn(p,exit,1);break;
                    }
                    case State.Enter:
                        if(Walk(p,dt)){p.Now=State.Queue;}break;
                    case State.Queue:
                    {
                        Await(p,out double x,out double z);double dx=x-p.X,dz=z-p.Z;if(dx*dx+dz*dz>.05){p.Way.Clear();p.Way.Add((x,z,.9));Walk(p,dt);}else{p.Way.Clear();Halt(p,dt,Math.PI/2);}
                        since=Track.Since(p.Stop,time);if(!MetroLine.Boards(since)||since>MetroLine.Shuts-4.2)break;int car=MetroLine.CarOf(p.Door),train=Track.Last(p.Stop,time);
                        // First those who get off.
                        bool wait=p.Row>0&&since<4;foreach(var q in People)if(q.Aboard&&q.Now==State.Alight&&q.Train==train&&q.Car==car&&since<7.5)wait=true;foreach(var q in People)if(q!=p&&!q.Aboard&&q.Now==State.Board&&q.Stop==p.Stop&&q.Door==p.Door&&q.Z<deep-Edge-.35&&q.Came<p.Came)wait=true;if(wait)break;
                        p.Now=State.Board;p.Train=train;p.Car=car;double doorX=platform*.5+MetroLine.Door(p.Door)+p.Side*.16;Go(p,(doorX+p.Side*.12,deep-Edge-.55),(doorX,deep-Edge+.5));break;
                    }
                    case State.Board:
                        since=Track.Since(p.Stop,time);
                        // Too late: back into the line.
                        if(!p.Aboard&&p.Z<deep-Edge-.2&&since>MetroLine.Shuts-1.1){Missed++;p.Now=State.Queue;break;}
                        if(!p.Aboard){Walk(p,dt);if(p.Z>deep-Edge+.12){Into(p);Boarded++;Settle(p,true);var at=Spot(p);double front=p.Place>=0?Math.Sign(at.Z)*.62:at.Z;Go(p,(p.X,-.62),(p.X+Math.Sign(at.X-p.X)*.3,-.12),(at.X,-.05*Math.Sign(at.Z)),(at.X,front));}break;}
                        if(Walk(p,dt))p.Now=State.Ride;break;
                    case State.Ride:
                    {
                        var at=Spot(p);if(p.Place>=0){if(Halt(p,dt,Faces(p)))p.Seat=Math.Min(1,p.Seat+dt/1.05);double k=p.Seat*p.Seat*(3-2*p.Seat);if(p.Seat>0){double z=Math.Sign(at.Z)*.62+(at.Z-Math.Sign(at.Z)*.62)*k,ax=at.X-p.X,az=z-p.Z,d=Math.Sqrt(ax*ax+az*az),go=d<1e-9?0:Math.Min(1,1.6*dt/d);p.X+=ax*go;p.Z+=az*go;}}else Halt(p,dt,Faces(p));
                        Track.Train(p.Train,time,out int stop,out since,out _);if(stop==p.Goal&&since>=0&&since<MetroLine.Shuts-3){p.Now=State.Alight;p.Way.Clear();p.Standing=dice.NextDouble()*.8;}break;
                    }
                    case State.Alight:
                        Track.Train(p.Train,time,out int here,out since,out _);
                        if(p.Aboard&&(p.Standing-=dt)>0)break;
                        if(p.Aboard&&p.Seat>0){p.Seat=Math.Max(0,p.Seat-dt/.95);var at=Spot(p);double k=p.Seat*p.Seat*(3-2*p.Seat);p.Z=Math.Sign(at.Z)*.62+(at.Z-Math.Sign(at.Z)*.62)*k;if(p.Seat>0)break;}
                        if(p.Aboard)
                        {
                            if(p.Way.Count==0){int best=-1;for(int k=0;k<MetroLine.CarDoors;k++)if(MetroLine.AtPlatform(p.Car,k)&&(best<0||Math.Abs(MetroLine.DoorAt(k)-p.X)<Math.Abs(MetroLine.DoorAt(best)-p.X)))best=k;double d=MetroLine.DoorAt(best)+(dice.NextDouble()-.5)*.3;Rise(p);p.Place=-1;Go(p,(p.X,-.08),(d+Math.Sign(p.X-d)*.35,-.2),(d,-.85),(d,-MetroLine.Half-.45));}
                            // Too late for this stop: on to the next but one.
                            if(p.Z>-MetroLine.Half+.25&&(since>MetroLine.Shuts-1.1||here!=p.Goal)){Missed++;p.Goal=(p.Goal+1)%Track.Stops.Length;p.Now=State.Board;Settle(p,true);var back=Spot(p);Go(p,(back.X,p.Z*.2),(back.X,p.Place>=0?Math.Sign(back.Z)*.62:back.Z));break;}
                            if(p.Way.Count<=1&&!MetroLine.Boards(since)&&p.Z>-MetroLine.Half+.2){Halt(p,dt,-Math.PI/2);break;}
                            Walk(p,dt);if(p.Z<-MetroLine.Half-.18)Out(p,here);break;
                        }
                        p.Now=State.Leave;p.Trips++;Left++;{double row=9.35-dice.NextDouble()*.5;p.Way.Clear();void To(double x,double z)=>p.Way.Add((x,z,p.Pace));To(p.X,deep-Edge-1.0);To(p.X+(p.X>4?-.5:0),row);To(3.7,row-.3);To(3.75,2.2);To(2.3,.55);To(.55,.6);To(.5,1.5);To(.5,8.9);To(1.1,9.9);To(2.55,9.5);To(2.75,5.375);To(4.9,5.375);To(6.8,3.4);if(dice.Next(6)==0)Shop(p);var exits=Ways(p.Stop).Exits;var way=Ways(p.Stop).WayIn(exits[dice.Next(exits.Count)],-.62f);for(int q=way.Count-1;q>=0;q--)To(way[q].x,way[q].z);}break;
                    case State.Leave:
                        if(Walk(p,dt)){Up?.Invoke(p.Stop,p.X,p.Z,p.Heading,p.Look);p.Now=State.Gone;p.Rest=2+dice.NextDouble()*20;p.Goal=(p.Stop+1+dice.Next(Track.Stops.Length-1))%Track.Stops.Length;p.Look+=11;}break;
                }
            }
        }
        private void Into(Rider p){p.X-=platform*.5+(p.Car-(MetroLine.Cars-1)*.5)*MetroLine.Car;p.Z-=deep-MetroLine.Edge*.5;p.Aboard=true;}
        private void Out(Rider p,int stop){p.X+=platform*.5+(p.Car-(MetroLine.Cars-1)*.5)*MetroLine.Car;p.Z+=deep-MetroLine.Edge*.5;p.Aboard=false;p.Stop=stop;p.Level=1;p.OnStairs=false;p.Way.Clear();}
        // Comes to a stand and turns; true when it is done.
        private static bool Halt(Rider p,double dt,double heading)
        {p.Speed=Math.Max(0,p.Speed-dt*3.5);p.Stride+=p.Speed*dt/TownPeople.Cycle(p.Speed);double off=Math.IEEERemainder(heading-p.Heading,2*Math.PI);p.Heading=Math.IEEERemainder(p.Heading+Math.Max(-3.4*dt,Math.Min(3.4*dt,off)),2*Math.PI);return Math.Abs(off)<.12&&p.Speed<=0;}
        private bool Walk(Rider p,double dt)
        {
            if(p.Way.Count==0)return true;var to=p.Way[0];
            // A pause on the way, as at a machine.
            if(to.Pace<0){Halt(p,dt,Math.PI/2);p.Way[0]=(to.X,to.Z,to.Pace+dt);if(to.Pace+dt>=0)p.Way.RemoveAt(0);return false;}
            double dx=to.X-p.X,dz=to.Z-p.Z,far=Math.Sqrt(dx*dx+dz*dz);bool last=p.Way.Count==1||p.Way[1].Pace<0;if(far<(last?.10:.32)){p.Way.RemoveAt(0);return p.Way.Count==0;}
            double wish=Math.Atan2(dz,dx),off=Math.IEEERemainder(wish-p.Heading,2*Math.PI);p.Heading=Math.IEEERemainder(p.Heading+Math.Max(-5*dt,Math.Min(5*dt,off*Math.Min(1,dt*9))),2*Math.PI);
            double most=to.Pace*Math.Max(0,Math.Cos(off));if(last)most=Math.Min(most,.2+far*2.2);if(p.OnStairs||!p.Aboard&&p.Z<-SpatialCityEntrances.Wide&&Climbed(p.Stop,p.X,p.Z) is var up&&up>.02f&&up<SpatialCityEntrances.Deep-.02f)most*=.72;
            // Behind somebody slower they wait a little, then pass.
            double hx=Math.Cos(p.Heading),hz=Math.Sin(p.Heading),aside=0;bool behind=false;p.Free-=dt;
            void Near(double x,double z,double speed){double ax=x-p.X,az=z-p.Z,d=ax*ax+az*az;if(d>.85*.85||d<1e-6)return;d=Math.Sqrt(d);double front=(ax*hx+az*hz)/d;if(front<.55)return;if(d<.62&&speed<p.Speed+.1&&p.Free<=0)behind=true;aside+=(ax*-hz+az*hx>0?-1:1)*(1-d/.85);}
            foreach(var q in People)if(q!=p&&q.Now!=State.Gone&&q.Aboard==p.Aboard&&(p.Aboard?q.Train==p.Train&&q.Car==p.Car:q.Stop==p.Stop&&q.Level==p.Level&&q.OnStairs==p.OnStairs)&&q.Seat<=0)Near(q.X,q.Z,q.Speed);
            if(PlayerIn&&PlayerAboard==p.Aboard&&(p.Aboard?PlayerTrain==p.Train&&PlayerCar==p.Car:PlayerStop==p.Stop&&PlayerLevel==p.Level)&&PlayerPlace<0)Near(PlayerX,PlayerZ,0);
            if(behind){most=0;p.Stuck+=dt;if(p.Stuck>.9){p.Stuck=0;p.Free=1.6;}}else p.Stuck=Math.Max(0,p.Stuck-dt*.5);
            p.Speed+=Math.Max(-3.2*dt,Math.Min(2.0*dt,most-p.Speed));double go=Math.Min(far,p.Speed*dt);p.X+=dx/far*go;p.Z+=dz/far*go;p.Stride+=p.Speed*dt/TownPeople.Cycle(Math.Max(.3,p.Speed));
            // A step to the side where there is room for it.
            if(aside!=0&&!p.OnStairs&&!p.Aboard&&(p.Z>.5||p.Z<-.6&&p.Z>-2.7&&p.X>4.8&&p.X<29)&&Math.Abs(p.X-3.6)>1.4&&(p.Level==0||p.Z<deep-Edge-.6&&p.X>1.9)){double w=Math.Max(-.5,Math.Min(.5,aside))*dt*Math.Min(1,p.Speed);double x=p.X-hz*w,z=p.Z+hx*w;p.X=x;p.Z=z;}
            if(!p.Aboard){bool was=p.OnStairs;p.OnStairs=p.X<ShopRooms.StairWide&&p.Z>ShopRooms.StairFrom&&p.Z<StairTop&&p.X>0&&(was||p.Now==State.Enter||p.Now==State.Leave);if(was&&!p.OnStairs)p.Level=p.Z>=StairTop?0:1;}
            return false;
        }
        // Somebody is passing a gate: 0 and 1 lead in, 2 leads out.
        public bool AtGate(int stop,int lane){foreach(var p in People)if(!p.Aboard&&p.Now!=State.Gone&&p.Stop==stop&&p.Level==0&&!p.OnStairs&&Math.Abs(p.X-3.6)<1.15&&Math.Abs(p.Z-3.475-lane*.95)<.45)return true;return false;}
    }
}
