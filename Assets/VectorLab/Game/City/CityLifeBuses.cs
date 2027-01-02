using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The buses of the city and those who ride in them. Two buses go round on each of four lines. A driver stops where somebody
    // waits for this line or has rung the bell to get off, and drives past where nobody does.
    public sealed partial class CityLife
    {
        public sealed class BusRun
        {
            public int Number;public BusStops.Line Line;public Car Car;
            // The stop it comes to next, and whether it is on its way in there or stands at it.
            public int Next;public bool Pulls,Standing,Shuts;public double Since;
            // How far the doors are open, 0 to 1.
            public double Front,FrontBefore,Rear,RearBefore;
            // Somebody has pressed a button since the last stop; how often, and how often the doors have moved.
            public bool Bell;public int Bells,Moves;
            internal double FrontFree,RearFree,Wish=1e3,Pace;
            // How long it waits at a stop because the other one of its line is too close ahead.
            public double Holds;public string Lost="";
            public readonly Person[] Seats=new Person[BusModel.Seats.Length],Stands=new Person[BusModel.Stands.Length];
            public readonly List<Person> Aboard=new List<Person>();
            public readonly List<Person> Stepping=new List<Person>();
            // The player rides in it, and on which seat.
            public bool Player;public int PlayerSeat=-1;
            public BusStops.Stop Stop=>Line.Stops[Next];
            public int Free{get{int n=0;foreach(var s in Seats)if(s==null)n++;foreach(var s in Stands)if(s==null)n++;return PlayerSeat>=0?n-1:n;}}
            public bool Open=>Standing&&!Shuts&&Front>.92;
        }
        public sealed class BusTrip
        {
            public enum Part { Goes, Waits, Steps, Boards, Rides, Alights }
            public Part Now;public int Line,From,To;public BusRun Run;
            // Out of breath to catch it.
            public bool Runs;internal bool Ran;
            internal int Spot=-1,Turn;internal double Since;internal BusStops.Stop Stop;
            // Aboard: a seat, or a place to stand counted down from -1; where in the bus, which way, and how far they sit.
            public int Place;public double X,Z,XBefore,ZBefore,Heading,HeadingBefore,Seat,SeatBefore,Stride,StrideBefore,Speed;
            // The hand on its way to the button.
            public double Press,PressBefore;public bool Rings;internal bool Rang,Up;internal double Asks,Rest;
            internal readonly List<(double X,double Z,double Pause)> Way=new List<(double,double,double)>();
        }
        public sealed partial class Car{public BusRun Bus;}
        public sealed partial class Person{public BusTrip Trip;}
        // Far enough to notice a bus by its middle.
        private const double Reach_=7.1;
        public readonly List<BusRun> BusRuns=new List<BusRun>();
        private TrafficRandom rides;
        private Field[] stopWays;private Person[][] held;
        public int BusStopsMade{get;private set;}
        public int BusStopsSkipped{get;private set;}
        public int BusStopsMissed{get;private set;}
        public int BusRides{get;private set;}
        public int BusSprints{get;private set;}
        public int BusCaught{get;private set;}
        public int BusLost{get;private set;}
        public int BusBells{get;private set;}

        // Classic Seoul city bus style: brisk takeoff and braking with safe margins for 11.5 m buses.
        private static void Bus_(DriverPersonality who){who.Acceleration=1.7;who.Braking=2.4;who.LateralAcceleration=1.9;who.SpeedFactor=.94;who.TimeGap=1.35;who.StandstillGap=2.3;who.Politeness=.25;who.CrossingMargin=1.9;}
        private void LayBuses(int seed)
        {
            var lines=BusStops.Lines;if(lines.Length==0)return;rides=new TrafficRandom(seed+1100);stopWays=new Field[BusStops.All.Length];held=new Person[stopWays.Length][];for(int i=0;i<held.Length;i++)held[i]=new Person[BusStops.All[i].Spots.Count];
            foreach(var line in lines)for(int k=0;k<2;k++)
            {
                var car=new Car{Kind=Kind.Bus,Model=TownFleet.Bus,Colour=line.Id};var run=new BusRun{Number=BusRuns.Count,Line=line,Car=car};car.Bus=run;int n=line.Stops.Count;
                for(int i=0;i<n&&car.Body==null;i++)
                {
                    int at=(k*n/2+i)%n;var stop=line.Stops[at];double s=Math.Max(9.5,stop.S-48);var p=World.Network.Lanes[stop.Lane].PointAt(s);bool free=true;foreach(var o in World.Vehicles)if(!o.Walker&&(o.Position-p).Length<18)free=false;
                    if(!free&&i<n-1)continue;if(!free)foreach(var o in World.Vehicles)if(!o.Walker&&!o.External&&(o.Position-p).Length<18)FarPlace(o,20);
                    var v=car.Body=World.AddCar(stop.Lane,s,0,DriverPersonality.Random(rides));var model=TownFleet.Models[car.Model];v.Length=model.Length;v.Width=model.Width;v.Wheelbase=BusModel.FrontAxle-BusModel.RearAxle;v.MaxSteer=.90;v.Eye=2.2;run.Next=at;
                }
                car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;car.Who=Cars.Count*37+11;Suit(car);Cars.Add(car);BusRuns.Add(run);car.Body.Driver.Head(run.Stop.Lane);
            }
            // As if they had been under way for a while.
            foreach(var run in BusRuns)for(int k=5+rides.Index(7);k>0;k--){var p=Idle_();if(p!=null)Sits_(p,run);}
            foreach(var stop in BusStops.All)if(!stop.Outer)for(int k=rides.Index(4);k>0;k--){var p=Idle_();if(p!=null)Waits_(p,stop);}
        }
        // Somebody the player cannot see who has nothing in mind.
        private Person Idle_()
        {
            for(int first=rides.Index(People.Count),k=0;k<People.Count;k+=7){var p=People[(first+k)%People.Count];if(Hails_(p)&&p.Slot<0&&p.Doing==Doing.Walk&&Unseen(p.Position,World.Time>0?Seen:30)&&(World.Time<=0||OutOfSight(p.Position)))return p;}return null;
        }
        private void Ticket(Person p,BusStops.Stop stop,int line)
        {
            Unplan(p);var l=BusStops.Lines[line];int n=l.Stops.Count,from=l.Index(stop);p.Trip=new BusTrip{Line=line,From=from,To=InTown(l,(from+2+rides.Index(Math.Max(1,n/2)))%n),Stop=stop,Since=World.Time,Asks=rides.Range(85,150)};p.Cab=BusRuns[line*2].Car;
        }
        // Out in the country only the player gets on and off.
        private static int InTown(BusStops.Line l,int stop){for(int k=0;k<l.Stops.Count&&l.Stops[stop].Outer;k++)stop=(stop+1)%l.Stops.Count;return stop;}
        private void Sits_(Person p,BusRun run)
        {
            if(run.Free<=1)return;int n=run.Line.Stops.Count,from=(run.Next+n-1)%n;Ticket(p,run.Line.Stops[from],run.Line.Id);var t=p.Trip;t.To=InTown(run.Line,(run.Next+rides.Index(n-2))%n);t.Now=BusTrip.Part.Rides;t.Run=run;Takes(t,p,run);
            var (x,z)=Placed(t);t.X=t.XBefore=x;t.Z=t.ZBefore=z;t.Seat=t.SeatBefore=t.Place>=0?1:0;t.Heading=t.HeadingBefore=t.Place>=0?Math.PI/2:-Math.PI*.1;Within_(p,run);
        }
        private void Waits_(Person p,BusStops.Stop stop)
        {
            Ticket(p,stop,stop.Lines[rides.Index(stop.Lines.Count)]);int k=Place_(p,stop);if(k<0){Drop_(p);return;}var s=stop.Spots[k];p.Position=p.Before=s.At;p.Block=stop.Block;p.Corner=stop.Side;p.On=null;p.Arrived=-1;p.Velocity=default;p.Heading=p.HeadingBefore=(stop.In*-1).Angle;Stays_(p,s);p.Trip.Since=World.Time-rides.Range(0,60);if(s.Kind==BusStops.Kind.Seat){p.Place=s.At;p.Seat=p.SeatBefore=1;p.Position=p.Before=s.At+stop.In*.58;}
        }
        private void Stays_(Person p,BusStops.Spot s)=>Begin(p,new Goal{P=s.At,Do=s.Kind==BusStops.Kind.Seat?Act.Sit:Act.Queue,Facing=(p.Trip.Stop.In*-1).Angle+(s.Kind==BusStops.Kind.Seat?0:(p.Look%5-2)*.16-.35),Stay=1e9});
        // Under the roof when there is room and they like it there; some rather stand outside, and all do when it is full.
        private int Place_(Person p,BusStops.Stop stop)
        {
            var all=held[stop.Id];int pick=-1;double best=double.MaxValue;bool outside=p.Look%5==0&&wetness<.2,sits=p.Look%3!=0;
            for(int i=0;i<all.Length;i++)
            {
                if(all[i]!=null)continue;var s=stop.Spots[i];if(footOut&&(footAt-s.At).SquareLength<.4)continue;double cost=(s.Kind==BusStops.Kind.Outside?outside?0:4:s.Kind==BusStops.Kind.Seat?sits&&!outside?0:3:outside?2:sits?1.5:0)+(p.Look*13+i*7&15)*.08;
                if(cost<best){best=cost;pick=i;}
            }
            if(pick>=0){all[pick]=p;p.Trip.Spot=pick;}return pick;
        }
        private void Yields(Person p){var t=p.Trip;if(t.Spot>=0){if(held[t.Stop.Id][t.Spot]==p)held[t.Stop.Id][t.Spot]=null;t.Spot=-1;}}
        // Nothing comes of it.
        private void Drop_(Person p){var t=p.Trip;if(t==null)return;Yields(p);if(t.Run!=null){t.Run.Stepping.Remove(p);if(t.Run.Aboard.Remove(p))Frees(t);}p.Trip=null;p.Cab=null;if(p.Act==Act.Queue||p.Act==Act.Sit)End(p);p.NextAim=World.Time+rides.Range(2,20);}
        private static void Frees(BusTrip t){if(t.Run==null)return;if(t.Place>=0)t.Run.Seats[t.Place]=null;else t.Run.Stands[-1-t.Place]=null;}

        // ---- to the stop ----

        // Rather than all the way on foot: to a stop near by, and a few stops along the line.
        private bool ToBus(Person p,bool corner)
        {
            if(BusRuns.Count==0||p.With!=null||p.Tours||p.Hub||p.Within||p.Friend!=null||p.Mate!=null||p.Ride!=null||p.Trip!=null||p.Cab!=null||p.Bike!=null||p.Runner||p.Hurt!=null||p.Load==Load.Box)return false;BusStops.Stop best=null;double least=330;
            foreach(var s in BusStops.All){if(s.Outer||(s.Kerb-p.Position).SquareLength>260*260)continue;int there=0;foreach(var q in held[s.Id])if(q!=null)there++;if(there>=held[s.Id].Length-1)continue;double d=Far_(p,WayTo(s),corner)*rides.Range(.8,1.2);if(d<least){least=d;best=s;}}
            if(best==null)return false;var f=WayTo(best);Ticket(p,best,best.Lines[rides.Index(best.Lines.Count)]);if(Leads(p,f,corner))return true;p.Path.Clear();Drop_(p);return false;
        }
        private Field WayTo(BusStops.Stop s)=>stopWays[s.Id]??=Lay(s.Middle,s.Block,s.Side);
        private BusRun Coming(BusTrip t){BusRun best=null;double least=double.MaxValue;foreach(var r in BusRuns)if(r.Line.Id==t.Line&&r.Next==t.From&&!r.Car.Loose){double d=(r.Car.Body.Position-t.Stop.Kerb).Length;if(d<least){least=d;best=r;}}return best;}
        // One step of somebody with a ticket. False while they walk, stand or sit like everybody else.
        private bool Buses(Person p)
        {
            var t=p.Trip;switch(t.Now)
            {
                case BusTrip.Part.Goes:case BusTrip.Part.Waits:
                {
                    if(p.Doing==Doing.Down||p.Doing==Doing.Rise)return false;double far=(p.Position-t.Stop.Kerb).Length;
                    if(World.Time>t.Since+(t.Now==BusTrip.Part.Goes?500:420)&&(t.Now==BusTrip.Part.Goes||!t.Stop.Holds(You,25))){Drop_(p);Settle(p);return false;}
                    if(t.Now==BusTrip.Part.Goes&&(p.Act==Act.Queue||p.Act==Act.Sit&&t.Spot>=0)){t.Now=BusTrip.Part.Waits;t.Since=World.Time;t.Runs=false;}
                    if(p.Act==Act.Sit&&p.Seat<.3&&t.Spot>=0){var off=t.Stop.Spots[t.Spot].At-p.Place;double d=off.Length;if(d>.02&&d<1)p.Place+=off*(Math.Min(d,.5*Dt)/d);}
                    if((steps+p.Look)%4!=0&&(p.Path.Count>0||t.Now==BusTrip.Part.Waits))return false;var run=Coming(t);double near=run==null?1e9:(run.Car.Body.Position-t.Stop.Kerb).Length;
                    if(t.Now==BusTrip.Part.Goes)
                    {
                        if(p.Act!=Act.None)return false;
                        // It is there already, or will be before them: now they run.
                        bool late=run!=null&&far<95&&far>4&&(run.Standing&&!run.Shuts||!run.Standing&&near<110&&near/7.5<far/p.Pace);
                        if(late&&!t.Runs&&run.Free>0){t.Runs=true;if(!t.Ran)BusSprints++;t.Ran=true;}else if(t.Runs&&(run==null||run.Shuts)){t.Runs=false;BusLost++;}
                        if(run!=null&&(run.Standing&&!run.Shuts||run.Pulls)&&run.Free>0&&far<14&&!InStreet(p)&&OnFoot_(p.Position,t.Stop.At(0,.7))){Steps_(p,run);return true;}
                        if(p.Path.Count==0)
                        {
                            int k=Place_(p,t.Stop);if(k<0||far>45){Drop_(p);Settle(p);return false;}var s=t.Stop.Spots[k];t.Stop.Local(s.At,out double a,out _);if(s.Kind!=BusStops.Kind.Outside)p.Path.Add(new Goal{P=t.Stop.At(a,.85)});
                            p.Path.Add(new Goal{P=s.At,Do=s.Kind==BusStops.Kind.Seat?Act.Sit:Act.Queue,Facing=(t.Stop.In*-1).Angle+(s.Kind==BusStops.Kind.Seat?0:(p.Look%5-2)*.16-.35),Stay=1e9});
                        }
                        return false;
                    }
                    if(run!=null&&near<50+25*p.Side){p.BusLookAt=run.Car.Body.Position;p.BusLookUntil=World.Time+.6;}
                    if(run==null||run.Free<=0||!(run.Pulls&&near<26||run.Standing&&!run.Shuts))return false;
                    if(p.Act==Act.Sit){p.ActUntil=World.Time-.01;return false;}if(p.Act!=Act.None)End(p);Steps_(p,run);return true;
                }
                case BusTrip.Part.Steps:return Steps(p,t);
            }
            Rides_(p,t);return true;
        }
        private int turns;
        private void Steps_(Person p,BusRun run){var t=p.Trip;Yields(p);t.Now=BusTrip.Part.Steps;t.Run=run;if(!run.Stepping.Contains(p))run.Stepping.Add(p);t.Turn=++turns;t.Since=World.Time;p.Path.Clear();p.Doing=Doing.Walk;p.On=null;}
        // To the front door, one behind the other, and in when it is open.
        private bool Steps(Person p,BusTrip t)
        {
            if(p.Doing==Doing.Down||p.Doing==Doing.Rise){t.Run?.Stepping.Remove(p);t.Now=BusTrip.Part.Goes;t.Run=null;t.Runs=false;return false;}var run=t.Run;bool there=run.Next==t.From&&!run.Car.Loose&&(run.Pulls||run.Standing)&&!run.Shuts&&run.Free>0;
            if(!there||World.Time>t.Since+60){run.Stepping.Remove(p);if(t.Runs)BusLost++;t.Runs=false;t.Run=null;t.Now=BusTrip.Part.Goes;t.Since=World.Time;p.Path.Clear();int k=Place_(p,t.Stop);if(k<0){Drop_(p);Settle(p);return false;}var s=t.Stop.Spots[k];p.Path.Add(new Goal{P=s.At,Do=s.Kind==BusStops.Kind.Seat?Act.Sit:Act.Queue,Facing=(t.Stop.In*-1).Angle,Stay=1e9});return false;}
            int ahead=0;foreach(var q in run.Stepping)if(q.Trip!=null&&q.Trip.Now==BusTrip.Part.Steps&&q.Trip.Run==run&&q.Trip.Turn<t.Turn)ahead++;
            bool go=ahead==0&&run.Open&&World.Time>=run.FrontFree;var to=go?At(run.Car,BusModel.Half+.55,BusStops.Front):t.Stop.At(.05-.30*Math.Max(0,ahead-2),.80+.72*Math.Min(ahead,2));var gap=to-p.Position;double d=gap.Length;
            if(go&&d<.35)
            {
                var car=run.Car;var r=p.Position-car.Body.Position;var f=TrafficVector.FromAngle(car.Body.Heading);t.Now=BusTrip.Part.Boards;t.Z=t.ZBefore=TrafficVector.Dot(r,f);t.X=t.XBefore=-TrafficVector.Dot(r,f.Left);t.Heading=t.HeadingBefore=Math.IEEERemainder(p.Heading-car.Body.Heading+Math.PI/2,2*Math.PI);t.Stride=t.StrideBefore=p.Stride;t.Speed=p.Velocity.Length;
                if(t.Runs){BusCaught++;t.Runs=false;}Takes(t,p,run);run.FrontFree=World.Time+rides.Range(.95,1.35);Within_(p,run);t.Way.Clear();t.Way.Add((1.0,BusStops.Front,0));t.Way.Add((.14,BusModel.Entry,.55));ToPlace(t);return true;
            }
            var before=p.Velocity;
            if(!p.Within&&Struck(p))
            {
                if(p.Doing==Doing.Down){run.Stepping.Remove(p);t.Now=BusTrip.Part.Goes;t.Run=null;t.Runs=false;Tumble(p,before,p.Blames.SquareLength>0?default:p.Velocity);}
                return true;
            }
            LookRound(p);
            if(!p.Within&&Threat(p,out var away))
            {
                p.Doing=Doing.Dodge;p.Since+=Dt;Around(Player,p,ref away);Walkers(p,away);Firm(p,default);Beside(Player,p);p.LeastAt=World.Time;Register(p,true);return true;
            }
            p.Doing=Doing.Walk;p.Since+=Dt;double pace=t.Runs&&d>3?3.6:Math.Min(1.35,.25+d*1.6);var wish=d>.06?gap*(pace/d):default;Around(Player,p,ref wish);if(d>1.2)Round(p,ref wish,new Goal{P=to},d,false);Walkers(p,wish);Beside(Player,p);Elbows(p);if(d<.3)Turn(p,(t.Stop.In*-1).Angle);p.LeastAt=World.Time;Register(p,false);return true;
        }
        private void Within_(Person p,BusRun run){run.Stepping.Remove(p);Leave(p);Register(p,false);if(p.Act!=Act.None)End(p);p.Path.Clear();p.Act=Act.None;p.Seat=p.SeatBefore=0;p.Boarding=p.BoardingBefore=-1;p.Doing=Doing.Aboard;p.Velocity=default;p.On=null;p.Position=p.Before=Away(160);run.Aboard.Add(p);}

        // ---- in the bus ----

        // Takes a seat when one is free, or one of the places to stand.
        private void Takes(BusTrip t,Person p,BusRun run)
        {
            int pick=int.MinValue;double best=double.MaxValue;for(int i=0;i<run.Seats.Length;i++){if(run.Seats[i]!=null||i==run.PlayerSeat)continue;double c=rides.Range(0,4)+Math.Abs(BusModel.Seats[i].Z-1)*.25;if(c<best){best=c;pick=i;}}
            if(pick<0||p.Look%9==0)for(int i=0;i<run.Stands.Length;i++)if(run.Stands[i]==null){pick=-1-i;break;}
            t.Place=pick;if(pick>=0)run.Seats[pick]=p;else run.Stands[-1-pick]=p;
        }
        private static (double X,double Z) Placed(BusTrip t){var s=t.Place>=0?BusModel.Seats[t.Place]:BusModel.Stands[-1-t.Place];return(s.X,s.Z);}
        private const double Aisle=BusModel.Aisle;
        private static void ToPlace(BusTrip t)
        {
            var (x,z)=Placed(t);if(t.Place>=0){double front=z+.38;t.Way.Add((Aisle,Math.Min(BusModel.AisleFront,Math.Max(front,BusModel.AisleBack)),0));if(front<BusModel.AisleBack)t.Way.Add((Aisle,front,0));t.Way.Add((x,front,0));}else{t.Way.Add((Aisle,Math.Min(BusModel.AisleFront,z),0));t.Way.Add((x,z,0));}
        }
        private static void ToDoor(BusTrip t){t.Way.Clear();if(t.Z<BusModel.AisleBack)t.Way.Add((Aisle,t.Z,0));if(Math.Abs(t.X-Aisle)>.2&&t.Z>=BusModel.AisleBack)t.Way.Add((Aisle,t.Z+(t.Z<BusStops.Rear?.1:-.1),0));t.Way.Add((Aisle+.1,BusStops.Rear,0));t.Way.Add((.50,BusStops.Rear,0));}
        // Along the way in the bus; true at its end.
        private bool Strides(BusTrip t,double pace)
        {
            if(t.Rest>0){t.Rest-=Dt;t.Speed=Math.Max(0,t.Speed-5*Dt);return false;}if(t.Way.Count==0){t.Speed=Math.Max(0,t.Speed-5*Dt);return true;}
            var (x,z,rest)=t.Way[0];double dx=x-t.X,dz=z-t.Z,d=Math.Sqrt(dx*dx+dz*dz);t.Speed+=TrafficMath.Clamp((t.Way.Count==1?Math.Min(pace,.2+d*2):pace)-t.Speed,-4*Dt,3*Dt);double step=t.Speed*Dt;
            if(d<=Math.Max(step,.03)){t.X=x;t.Z=z;t.Rest=rest;t.Way.RemoveAt(0);return false;}
            t.X+=dx*step/d;t.Z+=dz*step/d;t.Stride+=step/FootPose.Cycle(t.Speed);Faces(t,Math.Atan2(dz,dx));return false;
        }
        private static void Faces(BusTrip t,double angle){double d=Math.IEEERemainder(angle-t.Heading,2*Math.PI);t.Heading+=TrafficMath.Clamp(d*Math.Min(1,9*Dt),-5*Dt,5*Dt);}
        private void Rides_(Person p,BusTrip t)
        {
            var run=t.Run;var car=run.Car;t.XBefore=t.X;t.ZBefore=t.Z;t.HeadingBefore=t.Heading;t.SeatBefore=t.Seat;t.StrideBefore=t.Stride;t.PressBefore=t.Press;p.Position=p.Before=Away(160);
            // After a crash everybody gets out as soon as it stands.
            if(car.Loose&&t.Now!=BusTrip.Part.Alights){t.Now=BusTrip.Part.Alights;t.Up=false;t.Way.Clear();t.Press=0;}
            if(t.Now==BusTrip.Part.Boards)
            {
                if(!Strides(t,1.0))return;var (x,z)=Placed(t);if(t.Place<0){t.Now=BusTrip.Part.Rides;return;}
                Faces(t,Math.PI/2);if(Math.Abs(Math.IEEERemainder(t.Heading-Math.PI/2,2*Math.PI))>.12&&t.Seat<=0)return;t.Seat=Math.Min(1,t.Seat+Dt/1.1);double k=t.Seat*t.Seat*(3-2*t.Seat);t.Z=z+.38*(1-k);if(t.Seat>=1)t.Now=BusTrip.Part.Rides;return;
            }
            if(t.Now==BusTrip.Part.Rides)
            {
                t.Speed=0;if(t.Place<0)Faces(t,t.X>0?-.12+(p.Look%5-2)*.12:Math.PI+.1);
                if(run.Next!=t.To)
                {
                    // Past it already: at the next one then.
                    if(t.Rang&&!run.Standing){t.To=run.Next;t.Rang=false;}else{t.Press=Math.Max(0,t.Press-Dt/.4);return;}
                }
                var stop=run.Stop;double far=(car.Body.Position-stop.Kerb).Length;
                if(!run.Standing&&!run.Bell&&!t.Rang&&far<t.Asks)
                {
                    // One of them reaches for the button; the others see that somebody does.
                    bool other=false;foreach(var q in run.Aboard)other|=q!=p&&q.Trip.Rings;if(!other){t.Rang=t.Rings=true;}
                }
                if(t.Rings){t.Press=Math.Min(1.25,t.Press+Dt/.45);if(t.Press>=1.25){t.Rings=false;Rings(run);}}else t.Press=Math.Min(1,Math.Max(0,t.Press-Dt/.4));
                if(!run.Bell&&far<108&&!run.Standing)Rings(run);
                // Some are at the door before it stops, the others get up then.
                if(run.Standing||run.Bell&&t.Press<=0&&!t.Rings&&p.Look%5<2&&far<t.Asks*.6){t.Now=BusTrip.Part.Alights;t.Up=false;t.Way.Clear();}return;
            }
            // Up from the seat, to the rear door, and out.
            t.Press=Math.Max(0,t.Press-Dt/.4);if(t.Seat>0){t.Seat=Math.Max(0,t.Seat-Dt/1.0);double k=t.Seat*t.Seat*(3-2*t.Seat);t.Z=Placed(t).Z+.38*(1-k);return;}
            if(!t.Up){t.Up=true;ToDoor(t);}
            bool gate=(run.Standing&&run.Next==t.To||car.Loose&&car.Rest>1.5)&&!run.Shuts&&run.Rear>.92;
            // Not through whoever stands there already.
            if(t.Way.Count<=1&&t.X<.62&&!gate){double line=0;foreach(var q in run.Aboard)if(q!=p&&q.Trip.Up&&q.Trip.Way.Count==0&&q.Trip.X>.2)line+=.42;if(t.X>=.42-line*.6&&t.Way.Count<=1){t.Way.Clear();t.Speed=0;Faces(t,0);
                // Never came to the door: it has driven on.
                if(!run.Standing&&run.Next!=t.To&&!car.Loose)t.To=run.Next;return;}}
            if(t.Way.Count==0&&t.X<1.2&&gate&&World.Time>=run.RearFree){run.RearFree=World.Time+rides.Range(.8,1.15);t.Way.Add((1.05,BusStops.Rear,0));t.Way.Add((BusModel.Half+.72,BusStops.Rear+rides.Range(-.25,.25),0));}
            if(Strides(t,1.0)&&t.X>BusModel.Half+.5)SetDown(p,run);else if(t.Way.Count==0&&t.X<1.2){t.Speed=0;Faces(t,0);}
        }
        private void Rings(BusRun run){if(run.Bell)return;run.Bell=true;run.Bells++;BusBells++;}
        private void SetDown(Person p,BusRun run)
        {
            var t=p.Trip;var car=run.Car;Frees(t);run.Aboard.Remove(p);p.Trip=null;p.Cab=null;p.Doing=Doing.Walk;p.Position=p.Before=At(car,t.X,t.Z);p.Heading=p.HeadingBefore=Math.IEEERemainder(t.Heading+car.Body.Heading-Math.PI/2,2*Math.PI);p.Stride=p.StrideBefore=t.Stride;p.Velocity=TrafficVector.FromAngle(p.Heading)*t.Speed;p.Since=0;p.Seat=p.SeatBefore=0;p.Arrived=-1;p.Stood=null;p.Came=null;p.From=-1;p.NextAim=World.Time+rides.Range(0,8);
            BusRides++;if(p.Home!=null)Moves(p);Settle(p);
        }

        // ---- the bus ----

        // The player stands at that stop and looks as if they would like to ride.
        private bool Asks(BusStops.Stop s)=>footOut&&s.Holds(footAt,footPace.Length>2.5?9:0);
        // Snapshot references on first demand in this dispatch pass. Keep People
        // order and re-read each trip when the next driver makes a decision.
        private readonly List<Person> busTravellers=new List<Person>();
        private bool busListReady;
        private List<Person> BusTravellers()
        {
            if(!busListReady)
            {
                busTravellers.Clear();
                foreach(var person in People)if(person.Trip!=null)busTravellers.Add(person);
                busListReady=true;
            }
            return busTravellers;
        }
        private bool Calls(BusRun run,BusStops.Stop stop)
        {
            if(run.Bell)return true;if(run.Free<=0)return false;if(Asks(stop))return true;
            foreach(var p in BusTravellers()){var t=p.Trip;if(t==null||t.Line!=run.Line.Id||t.From!=run.Next||t.Now>BusTrip.Part.Steps||t.Run!=null&&t.Run!=run)continue;if(t.Now==BusTrip.Part.Waits||t.Now==BusTrip.Part.Steps||t.Runs&&(p.Position-stop.Kerb).Length<60)return true;}
            return false;
        }
        private TrafficErrand Into(BusStops.Stop s,double ahead,double on=0)
        {
            var l=World.Network.Lanes[s.Lane];var into=new List<TrafficVector>(Over(l,s.S-ahead,s.S-1.5,0,s.Off));into.Add(l.PointAt(s.S+on)+l.DirectionAt(s.S+on).Left*s.Off);var from=new List<TrafficVector>{into[into.Count-1]};from.AddRange(Over(l,s.S+on+.8,s.S+on+13,s.Off,0));
            return new TrafficErrand{Lane=l.Id,LeaveAt=s.S-ahead,BackAt=s.S+on+13,Stay=double.PositiveInfinity,Limit=7.5,In=into.ToArray(),Out=from.ToArray(),Purpose="Stop",Asked=true};
        }
        // How far its nose comes over the kerb on that way in: posts and people stand there.
        private double Swings(TrafficVector[] line,TrafficVehicle b)
        {
            // It turns back straight some metres later than the line does.
            const int late=9;var facing=new List<TrafficVector>();double most=-9,rest=0;for(int i=0;i+1<line.Length;i++)
            {
                var way=line[i+1]-line[i];double l=way.Length;if(l<1e-6)continue;way*=1/l;double s=rest;for(;s<l;s+=.5){facing.Add(way);var f=facing.Count>late?facing[facing.Count-1-late]:b.Forward;var p=line[i]+way*s+f*(b.Length*.5)-f.Left*(b.Width*.5);double over=-SpatialCity.Curb(p.X,p.Z,out _,out _);if(over>.42&&!Unposted(p))return 9;most=Math.Max(most,over);}rest=s-l;
            }
            return most;
        }
        private TrafficErrand Curves(BusStops.Stop s,TrafficVehicle b,double end)
        {
            double on=end<0?.4-end:0;var e=Into(s,9,on);var l=World.Network.Lanes[s.Lane];double at=b.LaneDistance,side=TrafficVector.Dot(b.Position-l.PointAt(at),l.DirectionAt(at).Left);var into=new List<TrafficVector>{b.Position};
            // On from the way it points already, and flatter and flatter to the kerb.
            var ahead=l.DirectionAt(at);double long_=s.S-end-at,slope=TrafficMath.Clamp(TrafficVector.Dot(b.Forward,ahead.Left)/Math.Max(.5,TrafficVector.Dot(b.Forward,ahead)),-.6,.1)*long_;for(int i=1;i<=14;i++){double u=i/14.0,v=1-u,w=side*(v*v*(1+2*u))+s.Off*(u*u*(3-2*u))+slope*(u*v*v);double q=at+long_*u;into.Add(l.PointAt(q)+l.DirectionAt(q).Left*w);}into.Add(l.PointAt(s.S+on)+l.DirectionAt(s.S+on).Left*s.Off);e.In=into.ToArray();e.LeaveAt=at;return e;
        }
        private void On(BusRun run){run.Next=(run.Next+1)%run.Line.Stops.Count;run.Bell=run.Pulls=run.Standing=run.Shuts=false;run.Car.Body.Driver?.Head(run.Stop.Lane);}
        private void Buses()
        {
            busListReady=false;
            foreach(var run in BusRuns)Drives(run);if(BusRuns.Count==0||!Now(40))return;
            foreach(var run in BusRuns)if(run.Aboard.Count<2+(int)(5*Abroad)&&!run.Standing&&!run.Pulls&&(run.Car.Body.Position-You).Length>Seen+60&&rides.Next()<.2){var p=Idle_();if(p!=null)Sits_(p,run);}
        }
        private void Drives(BusRun run)
        {
            var car=run.Car;var body=car.Body;run.FrontBefore=run.Front;run.RearBefore=run.Rear;
            void Door(ref double at,bool open,double seconds){double was=at;at=TrafficMath.Clamp(at+(open?Dt:-Dt)/seconds,0,1);if(was==0&&at>0||was==1&&at<1)run.Moves++;}
            if(car.Loose)
            {
                run.Standing=run.Pulls=run.Shuts=false;bool open=car.Rest>1&&(run.Aboard.Count>0||run.Player);Door(ref run.Front,open,1.1);Door(ref run.Rear,open,1.1);if(open||run.Rear>0||car.Rest<8)return;
                // Only a scratch: on with it. Otherwise it is taken away when nobody looks.
                double blow=0;foreach(var d in car.Dents)blow+=d.Push.magnitude;if(blow<9000&&(Player.Position-body.Position).Length>9&&World.Resume(body)){car.Loose=false;car.Rest=0;car.Spin=0;Again(run);return;}
                if(car.Rest>14&&Now(20)&&Unseen(body.Position,90)&&OutOfSight(body.Position))foreach(var s in run.Line.Stops)
                {
                    double at=Math.Max(9,s.S-48);var p=World.Network.Lanes[s.Lane].PointAt(at);if(!Unseen(p,110)||!OutOfSight(p)||!Vacant_(car,p))continue;Mend(car);World.Return(body,s.Lane,at);Suit(car);car.Loose=false;car.Spin=0;car.Velocity=default;car.Before=body.Position;car.HeadingBefore=body.Heading;Again(run);return;
                }
                return;
            }
            var driver=body.Driver;var e=driver.Errand;var stop=run.Stop;
            // Aggressive Seoul bus pacing: fast cruise & late hard braking, while still slowing in time to never overshoot a called stop.
            if(Now(10)){double near=(body.Position-stop.Kerb).Length;run.Wish=e==null&&driver.Changing&&body.Lane==stop.Lane&&near<42&&Calls(run,stop)?1.8:e==null&&near<54&&Beside_(body,stop)&&Calls(run,stop)?1.5:e==null&&near<85&&Calls(run,stop)?(body.Lane==stop.Lane?6.4:near<60?2.4:4.2):driver.ChangesWithin(130)?5.0:1e3;}
            double limit=World.Network.Lanes[body.Lane].SpeedLimit,want=Math.Min(run.Wish,limit*.94);run.Pace=want<run.Pace?Math.Max(want,Math.Min(run.Pace,Math.Max(body.Speed,want)+.4)-2.4*Dt):want;driver.Personality.SpeedFactor=run.Pace/limit;
            driver.Onward=run.Line.Stops[(run.Next+1)%run.Line.Stops.Count].Lane;
            if(e==null)
            {
                if(run.Standing||run.Pulls){run.Standing=run.Pulls=run.Shuts=false;}
                if(run.Front>0)Door(ref run.Front,false,1);if(run.Rear>0)Door(ref run.Rear,false,1);
                if(body.Lane==stop.Lane)
                {
                    double left=stop.S-13-body.LaneDistance,brake=body.Speed*body.Speed/6.2+4;
                    // Late over to the kerb and slow: in on a shorter curve.
                    double ahead=13;if(left<brake&&(body.Speed<3.2||driver.Changing)){ahead=9;left=stop.S-9-body.LaneDistance;brake=body.Speed*body.Speed/5+1.4;}else if(left<brake){ahead=9;left=stop.S-9-body.LaneDistance;}
                    // Still coming over to it: straight on to the kerb from here.
                    double rest=stop.S-body.LaneDistance;if(e==null&&driver.Changing&&rest<21&&rest>11+body.Speed&&body.Speed<5&&Calls(run,stop)){TrafficErrand curve=null;/* The last chance: wider out over the kerb, as long as no post is there. */double least=rest<17+body.Speed?.75:.42;foreach(double end in new[]{4.0,2.5,1.2,.2,-2,-4}){/* Late: it halts a little further on. */if(end<0&&(curve!=null||rest>17+body.Speed))break;var c=Curves(stop,body,end);double over=Swings(c.In,body);if(over<least){least=over;curve=c;}}if(curve!=null&&driver.Joins(curve)){run.Pulls=true;return;}}
                    if(Calls(run,stop)&&left>0&&driver.Send(Into(stop,ahead))){run.Pulls=true;return;}
                    // Nobody there and nobody rang, or no way in any more.
                    if(left<brake-1&&driver.Errand==null){if(Calls(run,stop)){if(left>-13&&body.Speed<2)return;BusStopsMissed++;run.Lost+=FormattableString.Invariant($" [late left {left:F0} brake {brake:F0} v {body.Speed:F1} free {driver.Free} changing {driver.Changing} {driver.State}]");}else BusStopsSkipped++;On(run);}
                    return;
                }
                if(Now(10))
                {
                    // Along the same street, but on the wrong side of it, or gone past.
                    int l=body.Lane;if(l>=0&&!World.Network.Lanes[l].IsConnector){while(World.Network.Lanes[l].Right>=0)l=World.Network.Lanes[l].Right;if(l==stop.Lane&&body.LaneDistance>stop.S-16){if(Calls(run,stop)){BusStopsMissed++;run.Lost+=FormattableString.Invariant($" [lane {body.Lane} for {stop.Lane}]");}else BusStopsSkipped++;On(run);return;}}
                    if(driver.FixedDestination!=stop.Lane)driver.Head(stop.Lane);
                }
                return;
            }
            if(e.Now!=TrafficErrand.Phase.Stay||body.Speed>.05){if(e.Now==TrafficErrand.Phase.Out&&run.Standing)On(run);return;}
            if(!run.Standing){run.Standing=true;run.Pulls=false;run.Since=World.Time;BusStopsMade++;double part=Share_(run);run.Holds=part<.35?Math.Min(14,(.4-part)*50):0;}
            double stood=World.Time-run.Since;if(!run.Shuts)
            {
                if(stood>.25){Door(ref run.Front,true,.75);Door(ref run.Rear,true,.75);}
                bool busy=stood<2.5||run.Player&&PlayerLeaves;if(!busy&&stood<48)foreach(var p in BusTravellers())
                {
                    var t=p.Trip;if(t==null)continue;if(t.Run==run&&(t.Now==BusTrip.Part.Alights||t.Now==BusTrip.Part.Rides&&t.To==run.Next||t.Now==BusTrip.Part.Boards&&t.X>.5||t.Now==BusTrip.Part.Steps)){busy=true;break;}
                    // The driver sees whoever comes running, and has some patience.
                    if(t.Line==run.Line.Id&&t.From==run.Next&&run.Free>0&&(t.Now==BusTrip.Part.Waits||t.Runs&&stood<25&&(p.Position-stop.Kerb).Length<55)){busy=true;break;}
                }
                if(!busy&&footOut&&!run.Player&&stood<22){var d=footAt-At(car,BusModel.Half,BusStops.Front);busy=d.Length<(footPace.Length>2.5?16:2.2);}
                if(!busy&&stood<run.Holds)busy=true;if(!busy)run.Shuts=true;return;
            }
            Door(ref run.Front,false,.75);Door(ref run.Rear,false,.75);if(run.Front>0||run.Rear>0)return;
            if(double.IsPositiveInfinity(e.Until)){e.Until=World.Time+.4;driver.Head(run.Line.Stops[(run.Next+1)%run.Line.Stops.Count].Lane);}
        }
        // In the lane next to the one at the kerb, and no gap yet: slowly along with the signal on until somebody lets it in.
        private bool Beside_(TrafficVehicle b,BusStops.Stop s)=>b.Lane>=0&&b.Lane!=s.Lane&&World.Network.Lanes[b.Lane].Right==s.Lane&&b.LaneDistance>s.S-46&&b.LaneDistance<s.S-14;
        // How far the other bus of its line is ahead, as a part of the whole way round: half of it is best.
        private double Share_(BusRun run)
        {
            foreach(var o in BusRuns)if(o!=run&&o.Line==run.Line&&!o.Car.Loose)
            {
                if(o.Next==run.Next)return (o.Car.Body.Position-o.Stop.Kerb).Length<=(run.Car.Body.Position-run.Stop.Kerb).Length?0:1;double d=run.Line.Between(run.Next,o.Next)-(o.Standing?0:(o.Car.Body.Position-o.Stop.Kerb).Length);double all=0;for(int i=0;i<run.Line.Stops.Count;i++)all+=run.Line.Between(i,(i+1)%run.Line.Stops.Count);return TrafficMath.Clamp(d/all,0,1);
            }
            return .5;
        }
        // Back in the traffic somewhere on its way: to the stop that is nearest ahead.
        private void Again(BusRun run)
        {
            double least=double.MaxValue;for(int i=0;i<run.Line.Stops.Count;i++){var s=run.Line.Stops[i];double d=run.Car.Body.Lane==s.Lane?(run.Car.Body.LaneDistance<s.S-20?0:1e6):World.Router.Find(run.Car.Body.Lane,s.Lane,way_,true);if(d<least){least=d;run.Next=i;}}
            run.Bell=run.Pulls=run.Standing=run.Shuts=false;run.Car.Body.Driver.Head(run.Stop.Lane);
        }

        // ---- the player ----

        // On their way out of the bus: the doors stay open.
        public bool PlayerLeaves;
        // Presses the button beside them. False when somebody has already.
        public bool Ring(BusRun run){if(run.Bell||run.Standing)return false;Rings(run);return true;}
        // Seconds until a bus of that line comes to a stop, as the board there tells; negative when it stands there.
        public double Due(BusStops.Line line,int stop,out BusRun which)
        {
            which=null;double best=double.PositiveInfinity;foreach(var r in BusRuns)
            {
                if(r.Line!=line||r.Car.Loose)continue;if(r.Next==stop&&r.Standing){which=r;return r.Shuts?1e9:-1;}
                double near=(r.Car.Body.Position-r.Stop.Kerb).Length,far=r.Next==stop?near:near+line.Between(r.Next,stop);if(r.Next==stop&&r.Standing)far=0;double t=far/line.Pace;if(t<best){best=t;which=r;}
            }
            return best;
        }
        // Metres a second with lights and stops.
        public const double BusPace=5.4;
    }
}
