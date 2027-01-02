using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Traffic, signals and people of the town. Fixed steps from one seed, so the
    // same drive meets the same town. The player's car takes part as one more car.
    public sealed partial class CityLife
    {
        public const double Dt=.025;
        // Ticks of the car's own simulation for one step here.
        public const int TicksPerStep=3;

        // What the player drives, as a number in the list of cars.
        public int PlayerModel { get; private set; }
        public void PlayerDrives(int model){if(model<0)return;PlayerModel=model;var car=CarCatalog.All[model];Player.Length=car.Length;Player.Width=car.Width;}
        public enum Kind { Saloon, Sedan, Taxi, Van, Bus }
        public sealed partial class Car
        {
            public TrafficVehicle Body;
            public Kind Kind;
            // Number in TownFleet.Models.
            public int Model=TownFleet.Saloon;
            public int Colour;
            public TrafficVector Before;
            public double HeadingBefore;
            // Hit by the player: it slides on its own until it stands.
            public bool Loose;
            // Left at the kerb, facing that way. Nobody in the traffic counts it until it is hit.
            public bool Parked,Owned;
            public TrafficVector Home;
            // The height it stands at, which tells the storey in the car park.
            public double Ground;
            public double HomeHeading;
            public TrafficVector Velocity;
            public double Spin,Rest;
            public float WheelTurn;
            // Knocks in the car's own frame, newest last.
            public readonly List<(Vector3 At,Vector3 Push)> Dents=new List<(Vector3,Vector3)>();
            // Its real body while the player is near, how it looked when it gave that up, and whether it stays bent.
            public TownRig Rig;
            public TownRig.State LastRig;
            public bool Crumpled;
            // How far its ends are pushed in when it gave up its body, m: front, rear.
            public float Nose,Tail;
            public bool LampsGone(bool ahead)=>(ahead?Rig!=null?Rig.Pushed[0]:Nose:Rig!=null?Rig.Pushed[1]:Tail)>.1f;
            // After an accident.
            public Trouble Trouble;
            public double Blow;internal double Since,Patience;
            internal int Tries;
            internal float Away;
            public bool Braking=>!Empty&&(Body.Acceleration<-.6||Body.Speed<.3);
        }
        public enum Doing { Walk, Wait, Cross, Dodge, Down, Rise, Aboard }
        public sealed partial class Person
        {
            public TrafficVector Position,Before,Velocity;
            public double Heading,HeadingBefore,Pace,Stride,StrideBefore,Since;
            public Doing Doing;
            // Seconds left of walking faster after a horn.
            public double Pushed,Hurry;
            public int Look;
            // Where they are: block and which corner they go to next, clockwise or not.
            internal int Block,Corner,Way;
            // How far from the kerb they like to walk, 0 to 1 across the pavement.
            internal double Side;
            internal readonly List<Goal> Path=new List<Goal>();
            internal int Slot=-1;
            // 0 upright, 1 lying.
            public double Lying;
            // Where the head is turned, in radians from straight ahead, positive to the left.
            public double Gaze,GazeBefore;
            // Something loud: they turn their heads there for a while.
            internal TrafficVector Alarm;
            internal double AlarmUntil=-1,DodgeUntil=-1;
            internal int DodgeSide;
            internal void Startle(TrafficVector at,double now){if(AlarmUntil<now){Alarm=at;AlarmUntil=now+1.4+Look%5*.3;}}
            internal double GazeWish;
            internal bool SeenLeft,SeenRight;
            // The crossing they are at or on, since when, when they are ready to decide, and seconds held up on the road.
            internal Crosswalk On;
            internal double Arrived=-1,Ready,NextLook,Held;
            // Seconds they like to have left before a car arrives.
            internal double Margin=1.5;
            // The car they last decided about.
            internal int Mind=-1;
            private readonly Watched[] watched=new Watched[4];
            internal void Forget(){for(int i=0;i<watched.Length;i++)watched[i]=default;Mind=-1;}
            // Keeps an eye on that car and tells how hard it has been slowing down, in m/s2, as seen over half a second and more.
            internal double Seen(TrafficVehicle car,double now)
            {
                int free=0;double oldest=double.PositiveInfinity;
                for(int i=0;i<watched.Length;i++)
                {
                    if(watched[i].Car!=car){if(watched[i].Since<oldest){oldest=watched[i].Since;free=i;}continue;}
                    double past=now-watched[i].Since;if(past<.55)return watched[i].Slowing;
                    watched[i].Slowing=(watched[i].Speed-car.Speed)/past;watched[i].Speed=car.Speed;watched[i].Since=now;return watched[i].Slowing;
                }
                watched[free]=new Watched{Car=car,Speed=car.Speed,Since=now};return 0;
            }
        }
        internal struct Goal{public TrafficVector P;public SpatialCity.Crossing At;public bool Gate,Along,OnRoad,Peek,Board;public double Facing;public Crosswalk Over;public double Bay;public Act Do;public SpatialCityPlaces.Place Place;public double Stay;
            // Through a door (1 in, -1 out), inside a house, the end of an errand; and a chair to sit on.
            public int Into;public bool Inside,Home,Eats,Roam;public TrafficVector Chair;public double Raise;public bool Plain=>!Gate&&Do==Act.None&&Into==0&&!Inside&&!Home&&!OnRoad;}

        public readonly TrafficWorld World;
        public readonly List<Car> Cars=new List<Car>();
        public readonly List<Person> People=new List<Person>();
        public readonly TrafficVehicle Player;
        private readonly TrafficRandom random;
        private const int MaxWalkerSlots=600;
        private readonly TrafficVehicle[] walkers=new TrafficVehicle[MaxWalkerSlots];
        private readonly SpatialObstacleField solids;
        private readonly int[] hits=new int[4];
        public TownPoles Poles{get;private set;}
        // The field the player's car meets, so that broken poles leave it too.
        private SpatialObstacleField met;
        private int tick;
        // The lane model only accepts forward speeds. Walkers also need the reverse component.
        private double reverseSpeed;
        public void SetPlayerSpeed(double signedSpeed)
        {
            double previous=Player.Speed-reverseSpeed;
            Player.Acceleration=TrafficMath.Clamp((signedSpeed-previous)/Dt,-12,12);
            Player.Speed=Math.Max(0,signedSpeed);
            reverseSpeed=Math.Max(0,-signedSpeed);
        }
        public int Knocks { get; private set; }
        public int Fallen { get; private set; }
        // Ticks of the drive since the last step here.
        public int Tick=>tick;
        public float Alpha=>tick/(float)TicksPerStep;

        // The same streets the map draws. Traffic coordinates are x and z in metres.
        public static RoadNetwork Streets()
        {
            // Crossings keep their numbers.
            var b=new RoadNetworkBuilder();
            foreach(var c in SpatialCity.Crossings)
            {
                // Long enough for people to get over the road they cross meanwhile.
                double Green(double half)=>!c.Arrows?20:c.OnRing?26:Math.Max(24,Math.Ceiling(2*half/WalkPace)+11);
                b.Node(c.X,c.Z,c.Signalled?IntersectionControl.Signal:c.Arms==2?IntersectionControl.None:IntersectionControl.Priority,(c.Id*23+7)%50,Green(c.HalfX),Green(c.HalfZ),c.Arrows?12:0);
            }
            int Rank(SpatialCity.Road road)=>road==SpatialCity.Road.Boulevard?6:road==SpatialCity.Road.Main?5:road==SpatialCity.Road.Ring?4:road==SpatialCity.Road.Avenue?3:road==SpatialCity.Road.Lane?0:1;
            void Connect(int from,int to,SpatialCity.Road road,bool rim,TrafficVector[] middle)=>
                b.Connect(from,to,SpatialCity.Limit(road),SpatialCity.Lanes(road),rim?2:Rank(road),SpatialCity.Bay(road),SpatialCity.Width(road),middle);
            foreach(var l in SpatialCity.Links)
            {
                // The streets around the town go before those that end there.
                var ends=l.AlongZ?SpatialCity.RoadX:SpatialCity.RoadZ;
                Connect(l.A.Id,l.B.Id,l.Kind,l.At==ends[0]||l.At==ends[ends.Length-1],null);
            }
            foreach(var l in SpatialCity.Bends)
            {
                var middle=new List<TrafficVector>();
                for(double s=Math.Floor(l.From/7)*7+7;s<l.To;s+=7)
                {
                    if(SpatialCity.RingCurvature(s)==0&&SpatialCity.RingCurvature(s-7)==0&&SpatialCity.RingCurvature(s+7)==0)continue;
                    SpatialCity.RingPoint(s,0,out double x,out double z,out _,out _);middle.Add(new TrafficVector(x,z));
                }
                Connect(l.A.Id,l.B.Id,SpatialCity.Road.Ring,false,middle.Count>0?middle.ToArray():null);
            }
            if(SpatialCityHill.Here)
            {
                // Up the hill, once round the foot of the tower and down again.
                var way=new List<TrafficVector>();var points=SpatialCityHill.Points;var end=points[points.Length-1];int gate=Array.FindIndex(SpatialCity.Crossings,c=>c.OnRing&&c.X==SpatialCityHill.GateX&&c.Z==SpatialCityHill.GateZ);
                for(int i=14;i<points.Length-9;i+=2)way.Add(new TrafficVector(points[i].X,points[i].Z));
                int top=b.Node(end.X,end.Z,IntersectionControl.None);b.Loop(top,30,new TrafficVector(SpatialCityHill.PeakX,SpatialCityHill.PeakZ));b.Connect(gate,top,8.3,1,0,0,SpatialCityHill.Lane,way.ToArray());
            }
            OuterRoads(b);
            return b.Build();
        }
        // As many as the town needs when no number is given.
        public CityLife(int cars=-1,int people=-1,int seed=7,bool parked=true)
        {
            if(cars<0)cars=SpatialCity.Seoul?440:100;if(people<0)people=SpatialCity.Seoul?900:440;
            World=new TrafficWorld(Streets(),seed,Dt);random=new TrafficRandom(seed+100);solids=SpatialCityScenery.CreateField();Poles=new TownPoles(solids);
            if(SpatialCity.Seoul){var to=new List<int>();foreach(var l in World.Network.Lanes){var m=l.PointAt(l.Length*.5);if(!l.IsConnector&&SpatialCity.Downtown(m.X,m.Z))to.Add(l.Id);}World.Draws=to.ToArray();}
            Player=World.AddExternal(new TrafficVector(0,0),Math.PI*.5,0);Player.Length=4.7;Player.Width=1.9;PlayerModel=TownFleet.Saloon;
            for(int i=0;i<walkers.Length;i++){walkers[i]=World.AddExternal(Away(i),0,0);walkers[i].Walker=true;walkers[i].Length=walkers[i].Width=.6;}
            footWaits=World.AddExternal(Away(walkers.Length+100),0,0);footWaits.Walker=footWaits.Waiting=true;footWaits.Length=footWaits.Width=.6;
            Sight=new CitySight(this,standing);World.Sight=Sight;LayCrosswalks();World.Edge=p=>SpatialCity.Curb(p.X,p.Z,out _,out _);World.Standing=Beside_;
            int first=World.Vehicles.Count;World.Populate(cars);
            for(int i=first;i<World.Vehicles.Count;i++)
            {
                var v=World.Vehicles[i];
                // Nobody stands where the player starts.
                if(Math.Abs(v.Position.X)<9&&Math.Abs(v.Position.Z)<16)FarPlace(v,30);
                double t=random.Next();var car=new Car{Body=v,Kind=!SpatialCity.Seoul&&(i==4||i==11)?Kind.Taxi:t<.42?Kind.Saloon:t<.70?Kind.Sedan:t<(SpatialCity.Seoul?.87:.84)?Kind.Taxi:Kind.Van,Colour=random.Index(8),Before=v.Position,HeadingBefore=v.Heading};
                car.Model=TownFleet.Pick(car.Kind,i,car.Colour);var model=TownFleet.Models[car.Model];v.Length=model.Length;v.Width=model.Width;if(car.Kind==Kind.Van)v.Eye=1.6;if(car.Kind==Kind.Taxi&&v.Driver!=null)v.Driver.Drawn=false;
                Cars.Add(car);
            }
            for(int i=0;i<people;i++)People.Add(NewPerson(i));
            foreach(var car in Cars)Suit(car);
            LayPeople(seed);if(!parked){LayErrands(seed);LayDays(seed);LayTrips(false);if(people>0)LayStaff(seed);return;}var dice=new TrafficRandom(seed+200);
            foreach(var bay in SpatialCityScenery.CreateBays())
            {
                if(dice.Next()>(SpatialCity.Seoul?.42:.58)||TaxiStands.Covers(new TrafficVector(bay.Center.x,bay.Center.z)))continue;double t=dice.Next();var kind=t<.40?Kind.Saloon:t<.80?Kind.Sedan:t<.84?Kind.Taxi:Kind.Van;
                var way=new TrafficVector(bay.Way.x,bay.Way.z);var at=new TrafficVector(bay.Center.x,bay.Center.z)+way*dice.Range(-.3,.3)+way.Left*dice.Range(-.08,.14);
                var car=new Car{Kind=kind,Colour=dice.Index(8),Home=at,HomeHeading=way.Angle+dice.Range(-.022,.022),Owned=true};car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);Park(car);Cars.Add(car);
            }
            LayParks(seed);LayPeak(seed);LayErrands(seed);LayStands(seed);LayDays(seed);LayVisitors(seed,people);LayHubs(seed,people);LayTrips(true);LayBuses(seed);LayServices(seed);LayOuterCars(seed);if(people>0)LayStaff(seed);
        }
        private double wetness;
        // Water on the streets, 0 to 1: people drive with more care and slide further.
        public double Wetness{get=>wetness;set{wetness=value;World.Caution=1-.14*value;}}
        public bool Wet{get=>wetness>0;set=>Wetness=value?1:0;}
        private static void Park(Car car)
        {
            car.Body=new TrafficVehicle{External=true,Position=car.Home,Heading=car.HomeHeading,Length=TownFleet.Models[car.Model].Length,Width=TownFleet.Models[car.Model].Width};
            car.Before=car.Home;car.HeadingBefore=car.HomeHeading;car.Loose=car.Parked=true;car.Velocity=default;car.Spin=car.Rest=0;car.Dents.Clear();
        }
        // From now on drivers have to look out for it.
        private void Wake(Car car){if(!car.Parked)return;car.Parked=false;car.Rest=0;World.Join(car.Body);}
        private static TrafficVector Away(int slot)=>new TrafficVector(5000+60*slot,5000);

        // ---- signals ----

        // For drivers in z (along) or x, or for their left turns, and how long this colour has lasted.
        public SignalColor Signal(SpatialCity.Crossing at,bool along,out double since,bool left=false)
        {
            var x=World.Network.Intersections[at.Id];double cycle=0;foreach(var p in x.Phases)cycle+=p.Duration;
            double t=(World.Time+x.SignalOffset)%cycle;since=t;
            foreach(var p in x.Phases)
            {
                bool mine=PhaseAlong(p)==along&&p.Left==left;
                if(t<p.Duration)
                {
                    if(!mine){since=t;return SignalColor.Red;}
                    since=t<p.Green?t:t<p.Green+p.Yellow?t-p.Green:t-p.Green-p.Yellow;
                    return t<p.Green?SignalColor.Green:t<p.Green+p.Yellow?SignalColor.Yellow:SignalColor.Red;
                }
                t-=p.Duration;
            }
            return SignalColor.Red;
        }

        private bool PhaseAlong(SignalPhase p)
        {foreach(int c in p.Connectors)return Math.Abs(World.Network.Lanes[c].StartDirection.Z)>.7;return false;}
        // People start in the first part of the green; then the figure blinks while the last ones finish.
        public enum Walk { Stop, Go, Blink }
        private const double WalkPace=1.15;
        private double GreenFor(SpatialCity.Crossing at,bool along)
        {foreach(var p in World.Network.Intersections[at.Id].Phases)if(!p.Left&&PhaseAlong(p)==along)return p.Green;return 20;}
        public Walk WalkSignal(SpatialCity.Crossing at,bool along)
        {
            if(Signal(at,along,out double t)!=SignalColor.Green)return Walk.Stop;
            // People walk along the green, over the road that waits.
            double cross=2*(along?at.HalfZ:at.HalfX)/WalkPace+1,end=GreenFor(at,along)-1;
            // Wide roads on short greens would otherwise never show Go and leave people waiting forever.
            double go=Math.Max(end-cross,Math.Min(end,6));
            return t<1?Walk.Stop:t<go?Walk.Go:t<end?Walk.Blink:Walk.Stop;
        }

        // Free road in front of the player on the northbound lane, for scripted drives.
        public float RoomAhead()
        {
            double nose=Player.Position.Z+Player.Length*.5,room=double.PositiveInfinity;
            foreach(var v in World.Vehicles)if(v!=Player&&Math.Abs(v.Position.X-Player.Position.X)<2.2&&v.Position.Z>nose-1)room=Math.Min(room,v.Position.Z-v.Length*.5-nose-1);
            foreach(var c in SpatialCity.Crossings)
            {
                if(c.X!=SpatialCity.RoadX[SpatialCity.AvenueX])continue;double line=c.Z-c.Stop-nose;
                // The drive ends where the avenue meets the ring.
                if(c.OnRing){if(c.Z>0)room=Math.Min(room,line-4);continue;}
                if(c.Signalled&&line>-1&&Signal(c,true,out _)!=SignalColor.Green&&!(line<Player.Speed*1.2&&Player.Speed>4))room=Math.Min(room,line);
            }
            return (float)room;
        }

        // ---- the player ----

        public struct Contact{public int Car;public Vector3 Offset;}
        private readonly int[] slotCar=new int[16];
        // Places the nearest cars as moving boxes around the player's car, before its tick.
        public void Before(RefinedSpatialDrivingSession session)
        {
            for(int s=0;s<session.MovingSlots;s++)slotCar[s]=-1;besidePlayer??=car=>true;keepPlayer??=(slot,k)=>slotCar[slot]=k;Surround(session,besidePlayer,keepPlayer);BeginBodies();
        }
        // Of the frame that all cars share. Blows are worked out on it, so what one car gives another is
        // turned from the weight of the one into that of the other: momentum is kept as the real cars have it.
        // What poles bear is measured on the frame itself.
        public const double CarMass=CarSpec.FrameMass,CarInertia=2600;
        public static double Kilograms(Car car)=>Weight(car)*CarMass;
        private static double Weight(Car car)=>TownFleet.Models[car.Model].Spec.MassRatio;
        private static Vector3 Passed(Vector3 push,double from,double to)=>push*(float)(from/to);
        // Reads the pushes of that tick, then moves the town on.
        public void After(RefinedSpatialDrivingSession session)=>After(session,false);
        internal void After(RefinedSpatialDrivingSession session,bool prepared)
        {
            EndBodies(session);driven=session.Rig.SprungMass;
            for(int s=0;s<session.MovingSlots;s++)
            {
                if(slotCar[s]<0)continue;
                var push=session.MovingReceived(s);push.y=0;if(push.sqrMagnitude<.25f)continue;Meet(session,Cars[slotCar[s]],push);
            }
            double angle=Math.Atan2(session.Heading.z,session.Heading.x);
            met=session.ObstacleField;
            if(met!=null)for(int s=0;s<SpatialObstacleField.Slots;s++)if(session.SolidIn(s)>=0&&!met.Removed(session.SolidIn(s)))Poles.Push(session.SolidIn(s),session.SolidReceived(s),1/120.0,met);
            Poles.ClearCars();
            if(Poles.Fallen.Count>0)
            {
                var here=session.Center;var pace=session.Rig.Solver.Momentum()/session.Rig.SprungMass;Poles.Car(new TrafficVector(here.x,here.z),angle,new TrafficVector(pace.x,pace.z),Player.YawRate);
                foreach(var car in Cars){Pose(car,Alpha,out var at,out double way,out var speed);double dx=at.X-here.x,dz=at.Z-here.z;if(dx*dx+dz*dz<3600)Poles.Car(at,way,speed,car.Loose?car.Spin:car.Body.YawRate);}
            }
            Poles.Step();
            foreach(var car in Cars)if(car.Loose&&!car.Parked&&car.Rig==null&&car.On==null&&!car.Hidden)Slide(car,1/120.0);
            if(++tick<TicksPerStep)return;
            tick=0;var c=session.Center;double turned=Math.IEEERemainder(angle-Player.Heading,2*Math.PI);
            Player.YawRate=turned/Dt;Player.Heading=angle;Player.Position=new TrafficVector(c.x,c.z);
            SetPlayerSpeed(session.ForwardSpeed);
            Step(prepared);
        }
        // One blow stays one dent while the cars are still pressed together.
        private void Dent(Car car,Vector3 at,Vector3 push)
        {
            int last=car.Dents.Count-1;
            if(last>=0&&(car.Dents[last].At-at).magnitude<.5f)car.Dents[last]=((car.Dents[last].At),car.Dents[last].Push+push);
            else if(last<11){car.Dents.Add((at,push));Knocks++;}
        }
        // Stands a car somewhere, for pictures of a crash.
        public void Stand(int index,double x,double z,double heading,double speed=0)
        {var car=Cars[index];LetGo(car);car.Velocity=default;car.Spin=0;car.Body.Speed=speed;car.Body.Position=car.Before=new TrafficVector(x,z);car.Body.Heading=car.HeadingBefore=heading;}
        private void LetGo(Car car)
        {
            Pose(car,Alpha,out var p,out double heading,out var v);
            car.Fault=AtFault_(car,v.Length);car.Loose=true;car.Velocity=v;car.Spin=car.Body.YawRate;car.Rest=0;World.Release(car.Body);
            car.Body.Position=car.Before=p;car.Body.Heading=car.HeadingBefore=heading;
        }
        // Locked wheels: friction against the slide and the spin, and walls stop it.
        private void Slide(Car car,double h)
        {
            var b=car.Body;double v=car.Velocity.Length,grip=(7-2*wetness)*h;var was=b.Position;
            car.Velocity=v>grip?car.Velocity*(1-grip/v):new TrafficVector(0,0);
            double turn=6*h;car.Spin=Math.Abs(car.Spin)>turn?car.Spin-Math.Sign(car.Spin)*turn:0;
            b.Position+=car.Velocity*h;b.Heading+=car.Spin*h;
            if(v>.05)
            {
                var f=b.Forward;
                foreach(int a in Ends)foreach(int s in Ends)
                {
                    var corner=b.Position+f*(a*b.Length*.5)+f.Left*(s*b.Width*.5);
                    int met=solids.Select(corner.X,corner.Z,.01f,hits);if(met==0)continue;
                    int stand=SpatialCityScenery.StandOf(hits[0]);
                    if(stand>=0&&v*CarMass>SpatialCityScenery.Stands[stand].Limit*1.5)
                    {
                        // Through it, at the price of the blow it took.
                        double loss=SpatialCityScenery.Stands[stand].Limit/CarMass;Dent(car,new Vector3(-s*(float)b.Width*.45f,.6f,a*(float)b.Length*.45f),new Vector3(0,0,-a*(float)loss*900));
                        Poles.Break(stand,new Vector3((float)car.Velocity.X,0,(float)car.Velocity.Z)*(float)(CarMass*.1),this.met);car.Velocity=car.Velocity*Math.Max(0,1-loss/v);break;
                    }
                    if(v>2)Dent(car,new Vector3(-s*(float)b.Width*.45f,.6f,a*(float)b.Length*.45f),new Vector3(s*(float)v*300,0,-a*(float)v*600));
                    b.Position=was;car.Velocity=car.Velocity*-.12;car.Spin*=.3;break;
                }
                foreach(var other in Cars)
                {
                    if(other==car||!TrafficVehicle.Overlap(b,other.Body)||Math.Abs(other.Ground-car.Ground)>1.7)continue;
                    var to=other.Body.Position-b.Position;to=to.Normalized;
                    var theirs=other.Loose?other.Velocity:other.Body.Velocity;double closing=TrafficVector.Dot(car.Velocity-theirs,to);if(closing<=.3)continue;
                    if(!other.Loose)LetGo(other);Wake(other);
                    // The light one gives way.
                    double share=Weight(car)/(Weight(car)+Weight(other));car.Velocity-=to*(closing*1.1*(1-share));other.Velocity+=to*(closing*1.1*share);
                    var of=other.Body.Forward;Dent(other,new Vector3((float)(TrafficVector.Dot(to,of.Left)*other.Body.Width*.45),.6f,(float)(-TrafficVector.Dot(to,of)*other.Body.Length*.45)),
                        new Vector3((float)-TrafficVector.Dot(to,of.Left),0,(float)TrafficVector.Dot(to,of))*(float)(closing*CarMass*share));
                }
            }
            if(SpatialCityParking.Inside(b.Position.X,b.Position.Z)||SpatialCityScenery.InUnderpass(b.Position.X,b.Position.Z))car.Ground=SpatialCity.TrafficHeight(b.Position.X,car.Ground,b.Position.Z,out _,out _);else car.Ground=SpatialCityHill.Rise(b.Position.X,b.Position.Z);
            b.Speed=car.Velocity.Length;b.YawRate=car.Spin;b.Acceleration=0;car.Before=b.Position;car.HeadingBefore=b.Heading;
        }
        private static readonly int[] Ends={-1,1};
        private static readonly bool[] BothWays={false,true};

        // ---- one step ----

        // The player sounds the horn: people on the road ahead get a move on. Gives back how many.
        public int Honk()
        {
            // Whoever sleeps at a green light before them wakes up.
            var f=TrafficVector.FromAngle(Player.Heading);foreach(var car in Cars)
            {
                if(car.Loose||car.Body.Driver==null)continue;var to=car.Body.Position-Player.Position;double ahead=TrafficVector.Dot(to,f);
                if(ahead>0&&ahead<38&&Math.Abs(TrafficVector.Dot(to,f.Left))<4.5)car.Body.Driver.Hear();
            }
            IndexPeople();return Sounded(Player);
        }
        // Opt-in wall times. Only the simulation thread writes these counters.
        public sealed class StepCosts
        {
            private readonly Dictionary<string,long> elapsed=new Dictionary<string,long>();
            private long from;
            private int samples;
            public void Begin(){samples++;from=System.Diagnostics.Stopwatch.GetTimestamp();}
            public void Mark(string stage)
            {
                long at=System.Diagnostics.Stopwatch.GetTimestamp();
                elapsed.TryGetValue(stage,out long sum);
                elapsed[stage]=sum+(at-from);from=at;
            }
            public string Report()
            {
                var text=new System.Text.StringBuilder();
                double factor=1000.0/System.Diagnostics.Stopwatch.Frequency/Math.Max(1,samples);
                foreach(var pair in elapsed)text.AppendFormat(System.Globalization.CultureInfo.InvariantCulture," {0}={1:F3}",pair.Key,pair.Value*factor);
                return text.ToString();
            }
        }
        public StepCosts ProfileStep;
        private bool crowdDirty;
        private void SnapshotPeople()
        {
            foreach(var person in People){if(person.Staff!=null && person.Act==Act.Away)continue;Glance(person);person.Before=person.Position;person.HeadingBefore=person.Heading;person.StrideBefore=person.Stride;person.SeatBefore=person.Seat;person.BoardingBefore=person.Boarding;person.DepthBefore=person.Depth;}
        }
        private void IndexPeople()
        {
            crowd.Clear();
            foreach(var person in People)crowd.Add(person.Position);
        }
        // While the vehicle solver owns only its chassis, prepare the previous
        // poses and position index. No route choices, RNG or interactions here.
        internal void PreparePeople()
        {
            SnapshotPeople();
            IndexPeople();
        }
        public void Step()=>Step(false);
        private void Step(bool prepared)
        {
            ProfileStep?.Begin();
            foreach(var rig in active)Sync(rig.Car);ChooseBodies();Troubles();ProfileStep?.Mark("bodies");
            foreach(var car in Cars)if(!car.Loose){car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;}
            if(!prepared)SnapshotPeople();
            steps++;crowdDirty=!prepared || steps%40==0;Tides();Follow();Follow();ProfileStep?.Mark("poses");
            // Only people nearby and cars off their lanes matter to somebody on foot.
            // Sight and pedestrian avoidance read the same ordered positions until the next step.
            loose.Clear();standing.Clear();foreach(var car in Cars){standing.Add(car.Body.Position);if(car.Loose&&!car.Parked)loose.Add(car);}
            if(crowdDirty)IndexPeople();
            if(footOut)footPace=(footAt-footLast)*(1/Dt);if(footPace.Length>9)footPace=default;Crashes();Helpers();Turners();ProfileStep?.Mark("grid");
            foreach(var person in People)Move(person);ProfileStep?.Mark("walk");MoveLids();if(Now(4))Drivers();
            GatherCrosswalks();RunErrands();Taxis();Buses();Services();Visitors();StepHubs();ProfileStep?.Mark("services");StepStaff();StepOuterCars();ProfileStep?.Mark("staff");World.Step();ProfileStep?.Mark("traffic");StepPilot();Horns();
            foreach(var car in Cars)
            {
                car.WheelTurn=(float)((car.WheelTurn+(car.Body.Backs||car.On!=null&&car.On.ByRear?-car.Body.Speed:car.Body.Speed)*Dt/.33)%(2*Math.PI));
                if(!car.Loose)continue;
                car.Rest=car.Body.Speed<.1?car.Rest+Dt:0;
                if(car.Owned)
                {
                    // Somebody has it mended and parks it again.
                    if(!car.Parked&&car.Rest>12&&Now(20)&&Unseen(car.Body.Position,90)&&Unseen(car.Home,90)&&OutOfSight(car.Body.Position)&&OutOfSight(car.Home)&&Free(car))
                    {Mend(car);car.Body.Position=Away(60);car.Body.Speed=car.Body.YawRate=0;Park(car);}
                    continue;
                }
                // Towed away once the player has left.
                if(car.Bus==null&&car.Unit==null&&car.On==null&&!car.Called&&car.Rest>12&&Now(20)&&Unseen(car.Body.Position,90)&&OutOfSight(car.Body.Position)&&FarPlace(car.Body,110))
                {Mend(car);Suit(car);car.Loose=car.Left=false;car.Bound=-1;car.Spin=0;car.Velocity=default;car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;}
            }
        }
        private int steps;
        // Costly looks only now and then.
        private bool Now(int every)=>steps%every==0;
        private bool Free(Car car){foreach(var other in World.Vehicles)if(other!=car.Body&&(other.Position-car.Home).Length<6)return false;return true;}
        // A free piece of road at least that far from the player.
        private bool FarPlace(TrafficVehicle car,double far)
        {
            for(int tries=0;tries<60;tries++)
            {
                var lane=World.Network.Lanes[random.Index(World.Network.Lanes.Count)];if(lane.IsConnector||lane.Length<45)continue;
                double s=random.Range(8,lane.Length-25);var p=lane.PointAt(s);if(!Unseen(p,far)||far>=90&&!OutOfSight(p))continue;
                bool free=true;foreach(var other in World.Vehicles)if(other!=car&&(other.Position-p).Length<14)free=false;
                if(!free)continue;
                World.Return(car,lane.Id,s);return true;
            }
            return false;
        }
        public static void Pose(Car car,double alpha,out TrafficVector p,out double heading,out TrafficVector v)
        {
            if(car.Rig!=null){p=new TrafficVector(car.Rig.Center.x,car.Rig.Center.z);heading=car.Rig.Heading;v=new TrafficVector(car.Rig.Velocity.x,car.Rig.Velocity.z);return;}
            if(car.Loose){p=car.Body.Position;heading=car.Body.Heading;v=car.Velocity;return;}
            var step=car.Body.Position-car.Before;p=car.Before+step*alpha;heading=car.HeadingBefore+Math.IEEERemainder(car.Body.Heading-car.HeadingBefore,2*Math.PI)*alpha;v=step*(1/Dt);
        }

        // ---- people ----

        // Corner 0 is at low x and z, then on around the block against the clock seen on a map with z up.
        private static TrafficVector CornerPoint(int block,int corner,double side)
        {
            var b=SpatialCity.Blocks[block];side=Math.Max(1.75,b.Walk*(.2+.6*side));
            return new TrafficVector(corner==0||corner==3?b.X0+side:b.X1-side,corner<2?b.Z0+side:b.Z1-side);
        }
        private static bool Downtown(SpatialCity.Block b)=>SpatialCity.Downtown((b.X0+b.X1)*.5,(b.Z0+b.Z1)*.5);
        private Person NewPerson(int number)
        {
            var p=new Person{Side=random.Next(),Pace=random.Range(1.1,1.65),Look=number,Stride=random.Next(),Margin=random.Range(.9,2.2)};
            // Half of them in the old centre, where the player starts.
            do p.Block=random.Index(SpatialCity.Blocks.Length);while(number%2==0?SpatialCity.Blocks[p.Block].Use!=SpatialCity.District.Centre:number%4==1&&SpatialCity.Seoul&&!Downtown(SpatialCity.Blocks[p.Block]));
            Set(p);return p;
        }
        // Somewhere along the pavement of their block.
        private void Set(Person p)
        {
            p.Corner=random.Index(4);p.Way=random.Next()<.5?1:3;
            var a=CornerPoint(p.Block,(p.Corner+4-p.Way)%4,p.Side);var b=CornerPoint(p.Block,p.Corner,p.Side);
            p.Position=p.Before=TrafficVector.Lerp(a,b,random.Range(.1,.9));p.Path.Clear();p.Path.Add(new Goal{P=b});
            p.Heading=p.HeadingBefore=(b-a).Angle;p.Doing=Doing.Walk;p.Velocity=default;p.Hurry=0;p.On=null;p.Arrived=-1;p.Held=0;p.From=-1;p.Came=p.Stood=null;Well(p);
        }
        // The town is larger than the people it needs: whoever is far out of sight walks on
        // in the streets just beyond sight of the player, so that every district is alive.
        public const double Seen=175,Crowd=135;
        private int next;
        private void Follow()
        {
            var you=You;if(People.Count==0||you.X<SpatialCity.EdgeMinX||you.X>SpatialCity.EdgeMaxX||you.Z<SpatialCity.EdgeMinZ||you.Z>SpatialCity.EdgeMaxZ)return;
            next=(next+1)%People.Count;var p=People[next];if(p.Tours||p.Hub||p.Cab!=null||p.Crew!=null||p.Hired||p.Watches!=null||p.Doing!=Doing.Walk||p.Slot>=0||p.Friend!=null||p.Act!=Act.None||p.With!=null&&(p.With.Doing==Doing.Down||p.With.Doing==Doing.Rise||p.With.Within||p.With.Haunt!=null||(p.With.Position-you).Length<Seen+70)||(p.Position-you).Length<Seen+70)return;
            int near=0;foreach(var q in People)if(!q.Upstairs&&(q.Position-you).SquareLength<(Seen+60)*(Seen+60))near++;
            if(near>=Crowd*(SpatialCity.Downtown(you.X,you.Z)?1.8:1)*Math.Min(1,.03+Abroad*1.7)||Plans(p)!=Aim.None)return;
            for(int tries=0;tries<12;tries++)
            {
                var b=SpatialCity.Blocks[random.Index(SpatialCity.Blocks.Length)];if(b.Walk<3&&random.Next()<.45)continue;
                int corner=random.Index(4);var at=TrafficVector.Lerp(CornerPoint(b.Id,corner,p.Side),CornerPoint(b.Id,(corner+1)%4,p.Side),random.Range(.1,.9));
                double far=(at-you).Length;if(far<Seen+5||far>Seen+55)continue;
                // In the centre they come from there, not from the quiet streets behind it.
                if(SpatialCity.Seoul&&SpatialCity.Downtown(you.X,you.Z)&&tries<8&&!SpatialCity.Downtown(at.X,at.Z))continue;
                crowdDirty=true;
                p.Block=b.Id;p.Corner=corner;p.Way=3;if(random.Next()<.5){p.Corner=(corner+1)%4;p.Way=1;}
                var goal=CornerPoint(b.Id,p.Corner,p.Side);p.On=null;p.Arrived=-1;p.Position=p.Before=at;p.Path.Clear();p.Path.Add(new Goal{P=goal});p.Heading=p.HeadingBefore=(goal-at).Angle;p.Velocity=default;Leave(p);Quit(p);Well(p);if(p.Home!=null)Moves(p);if(p.With!=null)Join(p.With);return;
            }
        }
        private void Plan(Person p)
        {
            // At a corner: go on around the block, or over one of the two streets where there is a signal.
            if(Due(p,true)||Intend(p,true))return;
            var b=SpatialCity.Blocks[p.Block];int sx=p.Corner==1||p.Corner==2?-1:1,sz=p.Corner>=2?-1:1;
            var c=SpatialCity.CrossingAt(sx<0?b.I1:b.I0,sz<0?b.J1:b.J0);bool overX=random.Next()<.5;// walks in x, over the street that runs in z
            int here=p.Block*4+p.Corner;Crosswalk Arm(bool x)=>c==null?null:CrosswalkAt(c,ArmOf(p.Corner,x));if(Fresh(p,Arm(overX)))overX=!overX;double chance=Fresh(p,Arm(overX))?0:.62;
            // On a bicycle where there are fewer people.
            if(p.Bike!=null&&c!=null)
            {
                double least=Crowded(p.Block,p.Corner,(p.Corner+p.Way)%4)*random.Range(.8,1.2);chance=0;foreach(bool x in BothWays)
                {if(Arm(x)==null||Fresh(p,Arm(x)))continue;foreach(var (to_,_,y,back_) in over[here]){if(y!=x||back_)continue;double full=Math.Min(Crowded(to_/4,to_%4,(to_%4+1)%4),Crowded(to_/4,to_%4,(to_%4+3)%4))*random.Range(.85,1.25);if(full<least){least=full;overX=x;chance=1;}}}
            }
            var arm=Arm(overX);if(arm!=null&&random.Next()<chance)
            {
                double middle=c.CrosswalkMiddle+random.Range(-1.3,1.3),hx=c.HalfX+.55,hz=c.HalfZ+.55;
                TrafficVector from=overX?new TrafficVector(c.X+sx*hx,c.Z+sz*middle):new TrafficVector(c.X+sx*middle,c.Z+sz*hz),to=overX?new TrafficVector(c.X-sx*hx,from.Z):new TrafficVector(from.X,c.Z-sz*hz);
                var other=SpatialCity.BlockAt(to.X,to.Z);
                if(other!=null)
                {
                    // Around the rounded corner the kerb lies further back.
                    var back=overX?new TrafficVector(sx*.1,0):new TrafficVector(0,sz*.1);
                    while(SpatialCity.Curb(from.X,from.Z,out _,out _)>-.45)from+=back;while(SpatialCity.Curb(to.X,to.Z,out _,out _)>-.45)to-=back;
                    p.Path.Add(new Goal{P=from,Gate=true,At=c,Along=!overX,Over=arm,Bay=SpatialCity.Bay(overX?c.AlongZ:c.AlongX)});p.Path.Add(new Goal{P=to,OnRoad=true});p.Block=other.Id;
                    // The two corners of the side they arrive at, first the one at low coordinates.
                    int low=overX?sx>0?1:0:sz>0?3:0,high=overX?sx>0?2:3:sz>0?2:1,towards=random.Next()<.5?low:high,start=towards==low?high:low,beside=(from-CornerPoint(p.Block,low,.5)).SquareLength<(from-CornerPoint(p.Block,high,.5)).SquareLength?low:high;
                    if(p.Bike!=null&&Crowded(p.Block,start,towards)>Crowded(p.Block,towards,start)*2)(towards,start)=(start,towards);p.From=towards==beside?here:p.Block*4+beside;
                    p.Corner=towards;p.Way=(towards-start+4)%4;p.Path.Add(new Goal{P=CornerPoint(p.Block,p.Corner,p.Side)});return;
                }
            }
            // Over the crossing in the middle of the side.
            foreach(var way in over[here])
            {
                if(!way.Back||random.Next()>=.4)continue;Over_(here,way,random.Range(-1.3,1.3),out var mid,out var walk,out var a_,out var b_);if(Fresh(p,walk))continue;Cross(p.Path,mid,walk,way.OverX,a_,b_);p.From=here;p.Block=way.To/4;p.Corner=way.To%4;p.Way=random.Next()<.5?1:3;p.Path.Add(new Goal{P=CornerPoint(p.Block,p.Corner,p.Side)});return;
            }
            p.From=here;p.Corner=(p.Corner+p.Way)%4;p.Path.Add(new Goal{P=CornerPoint(p.Block,p.Corner,p.Side)});Whim(p,p.Path[0].P);
        }
        private void Move(Person p)
        {
            TrackCitizenDiagnostics(p);
            if(p.Staff!=null)return;
            Heals(p);if(Ordered(p))return;if(p.Trip!=null){if(Buses(p))return;}else if(p.Cab!=null&&Cabs(p))return;if((p.Tours||p.Hub)&&p.Doing==Doing.Aboard||Rides(p))return;p.Since+=Dt;if(p.Act==Act.Away){if(p.Upstairs){Indoors(p);return;}p.Velocity=default;Register(p,false);if(World.Time>p.ActUntil)Arrives(p);return;}if(p.Doing!=Doing.Wait&&p.Doing!=Doing.Cross)p.GazeWish=0;
            if(p.Body!=null&&(p.Doing==Doing.Down||p.Doing==Doing.Rise)&&Tumbles(p))return;
            if(p.Doing==Doing.Down)
            {
                p.Lying=Math.Min(1,p.Lying+Dt/FootPlayer.FallTime);double v=p.Velocity.Length,brake=5*Dt;p.Velocity=v>brake?p.Velocity*(1-brake/v):default;
                p.Position+=p.Velocity*Dt;
                if(p.Since>(p.Hurt==null?4.5:Wounds.Lies(p.Hurt.Now,4.5))){p.Doing=Doing.Rise;p.Since=0;}
                Register(p,true);return;
            }
            if(p.Doing==Doing.Rise)
            {
                p.Lying=Math.Max(0,p.Lying-Dt/FootPlayer.RiseTime);
                // Off the road by the shortest way, then on as planned.
                if(p.Lying==0){p.Doing=Doing.Walk;p.Arrived=-1;if(p.Tours||p.Hub){p.On=null;p.Path.Clear();}else p.Path.Insert(0,Off(p));}
                Register(p,true);return;
            }
            var before=p.Velocity;if(!p.Within&&Struck(p)){if(p.Act!=Act.None)End(p);if(p.Doing==Doing.Down)Tumble(p,before,p.Blames.SquareLength>0?default:p.Velocity);return;}
            if(p.Act!=Act.None&&Stays(p))return;if(p.Seat>0)p.Seat=Math.Max(0,p.Seat-Dt/.6);if(p.Tours){Strolls(p);return;}if(p.Hub){StepHub(p);return;}
            if((fallen>0||p.Aids!=null)&&Attends(p))return;if(Together(p))return;if(p.Ride==null&&(steps+p.Look)%20==0){Meet(p);if(p.Act!=Act.None)return;}
            Thinks(p);if(p.Path.Count==0)Plan(p);
            if(p.Path.Count>0)CheckDeparture(p);
            if(p.Path.Count==0)return;var goal=p.Path[0];if(goal.Gate&&(goal.P-p.Position).SquareLength<56)Stand(p,ref goal);var to=goal.P-p.Position;double left=to.Length;bool rolls=p.Bike!=null&&p.Bike.On&&p.Hurt==null,swift=rolls||Running(p);
            if(!p.Within)LookRound(p);if(goal.Gate&&p.Arrived>=0&&left<1.4||left<(goal.Inside?.2:goal.Do==Act.Lock?.65:swift&&goal.Plain?rolls?1.1:.7:swift&&goal.Gate?1.15:.35)||!p.Within&&(goal.Plain||goal.Gate||goal.OnRoad&&goal.Do==Act.None&&!goal.Board)&&(left<1.05&&Taken(p,goal)||left<1.6&&(goal.P-p.Nears).SquareLength<.01&&Lost(p)>4)||!p.Within&&(goal.Into!=0||goal.Do==Act.Enter)&&left<1.1&&(goal.P-p.Nears).SquareLength<.01&&Lost(p)>3)
            {
                if(goal.Gate&&!Decide(p,goal))
                {
                    // Braking during a shuffle must not carry a runner past the red light.
                    if(goal.Over.Signalled&&ClosedForEntry(goal.Over))
                    {
                        var axis=goal.Over.Way;
                        if(TrafficVector.Dot(p.Path[1].P-p.Position,axis)<0)axis=axis*-1;
                        p.Velocity-=axis*Math.Max(0,TrafficVector.Dot(p.Velocity,axis));
                    }
                    p.Doing=Doing.Wait;Turn(p,(p.Path[1].P-p.Position).Angle);Shuffle(p);Register(p,true,true);
                    if(!Threat(p,out var step))return;
                    p.Doing=Doing.Dodge;Walkers(p,step);Firm(p,goal);Register(p,true);return;
                }
                if(goal.Gate&&goal.Over.Signalled)
                {
                    var next=p.Path[1];next.Over=goal.Over;next.At=goal.At;next.Along=goal.Along;p.Path[1]=next;
                }
                if(goal.Into!=0)Pass(p,goal.Into);if(goal.Do==Act.Enter){p.Path.RemoveAt(0);Enter(p);return;}if(goal.Home){p.Path.RemoveAt(0);Home(p);return;}if(goal.Roam){p.Path.RemoveAt(0);Roams(p);return;}
                if(goal.Do!=Act.None){if(goal.Do==Act.Stare){p.On=null;p.Doing=Doing.Walk;}p.Path.RemoveAt(0);Begin(p,goal);return;}
                if(goal.OnRoad&&!goal.Peek&&p.On!=null){p.Came=p.On;p.CameAt=World.Time;}p.Stood=null;p.Path.RemoveAt(0);if(!goal.Gate)p.On=null;p.Doing=p.Path.Count>0&&p.Path[0].OnRoad||InStreet(p)?Doing.Cross:Doing.Walk;Register(p,p.Doing==Doing.Cross);
                // Under way to somewhere: what lies along this side may still catch their eye.
                if((p.Aim==Aim.Sight||p.Haunt!=null||p.Cab==null&&p.Ride==null&&!p.Runner)&&!p.Within&&!goal.Gate&&p.Path.Count>0&&p.Path[0].Plain&&SpatialCity.BlockAt(p.Position.X,p.Position.Z) is SpatialCity.Block here){p.Block=here.Id;if(p.Aim==Aim.Sight||p.Cab==null&&p.Ride==null&&!p.Runner)Whim(p,p.Path[0].P);}
                return;
            }
            // Whoever has not reached the kerb yet is still crossing, wherever they mean to go next.
            bool crosses=goal.OnRoad||p.Doing==Doing.Cross&&InStreet(p);p.Doing=crosses?Doing.Cross:Doing.Walk;
            double pace=PaceOf(p);
            // Natural walking cadence variation and ambient glances on sidewalks so citizens do not feel robotic.
            if(!goal.OnRoad&&!rolls&&!p.Within&&p.Doing==Doing.Walk)
            {
                pace*=1+.08*Math.Sin(World.Time*.42+p.Look*1.73);
                if(footOut&&(footAt-p.Position).SquareLength<25&&Math.Abs(Bearing(p,footAt))<1.15)
                    p.GazeWish=Bearing(p,footAt)*.65;
                else if((Player.Position-p.Position).SquareLength<100&&SpatialCity.Curb(Player.Position.X,Player.Position.Z,out _,out _)<.2)
                    p.GazeWish=TrafficMath.Clamp(Bearing(p,Player.Position),-1.1,1.1);
                else
                {
                    double glance=World.Time/4.7+p.Look*.53;int part=(int)Math.Floor(glance);
                    p.GazeWish=glance-part<.38?((part*7+p.Look*3)%5-2)*.26:0;
                }
            }
            // On wheels slower before a corner and before a place to stop.
            if(rolls){double next=goal.Plain&&p.Path.Count>1?Math.Max(1.7,pace*TrafficVector.Dot(to*(1/left),(p.Path[1].P-goal.P).Normalized)):.9;pace=Math.Min(pace,next+left*.8);}
            var wish=to*(1/left)*pace;if(LetsPass(p,goal))wish*=.06;if(p.Within){Inside(p,wish);return;}Spread(p,ref wish,goal,left);if(rolls)Steer(p,ref wish);
            // Drink: from one side to the other, and a stop now and then.
            if(!goal.OnRoad&&Tipsy(p)){double t=World.Time+p.Look*1.7;wish+=wish.Normalized.Left*(Math.Sin(t*1.25)*.42+Math.Sin(t*.47)*.3);if(Math.Sin(t*.31)>.93)wish=wish*.12;}
            // Hurry when the figure blinks, and step around others.
            if(goal.OnRoad)wish=wish*1.18;
            if(goal.Peek)wish=wish*.7;
            if(p.With!=null&&!p.With.Within&&p.With.Haunt==null&&!goal.OnRoad&&(p.With.Position-p.Position).SquareLength>2.6)wish=wish*.55;
            bool held=goal.OnRoad&&!goal.Peek&&p.On!=null&&Hold(p);
            if(p.Hurry>0){p.Hurry-=Dt;if(goal.OnRoad&&!swift)wish=wish*1.45;}
            if(held)wish=default;Nearer(p,goal,left,held);
            // A little further than they react, since some have moved in this step already.
            crowd.Query(p.Position,1.7,close);
            foreach(int id in close)
            {
                var other=People[id];if(other==p||other.Within||other==p.With)continue;
                var gap=p.Position-other.Position;double d=gap.SquareLength;if(d>1.7||d<1e-6)continue;
                // Whoever is stuck behind people who wait for the lights squeezes through between them.
                d=Math.Sqrt(d);if(other.Doing==Doing.Wait&&Lost(p)>Stuck_){wish+=gap*(Math.Max(0,.62-d)*1.1/d);continue;}wish+=gap*((1.3-d)*1.1/d);
                // Two who meet head on both give way to their right.
                if(TrafficVector.Dot(gap,wish)<0)wish+=wish.Normalized.Left*(-.7*(1.3-d));
            }
            GiveWay(p,ref wish);Foresee(p,ref wish);Avoid(p,ref wish);
            if(Threat(p,out var away)){p.Doing=Doing.Dodge;wish=away;}
            p.Pushed=TrafficMath.Clamp(p.Pushed-Dt,0,6);
            bool amid=goal.OnRoad||p.Doing==Doing.Dodge||OnWay(p.Position);// Who gets no further between two that stand close together goes through sideways.
            if(amid){bool tight=Lost(p)>5;/* Between two that stand corner to corner the wish to keep clear of one drives them back to the other: after a while straight on, sliding along whatever they touch, sideways and with the arms in. */bool wedged=Lost(p)>12;Around(Player,p,ref wish);standing.Query(p.Position,Reach_,close);foreach(int id in close)if(!wedged||Cars[id].Body.Speed>.1)Around(Cars[id].Body,p,ref wish,Cars[id]==p.Ride||tight&&Cars[id].Body.Speed<.1?.5:.75);foreach(int id in close)if(!wedged||Cars[id].Body.Speed>.1)Apart(Cars[id].Body,p,ref wish,Cars[id]==p.Ride||tight&&Cars[id].Body.Speed<.1?.46:.62);}
            if(!goal.OnRoad&&p.Doing!=Doing.Dodge)
            {
                // In a crowd nobody is pushed off the kerb.
                // Who wants something close to it, a bicycle stand or a car, gets there.
                double margin=swift?.75:.35;if(!goal.Plain&&!goal.Gate&&left<3)margin=TrafficMath.Clamp(-SpatialCity.Curb(goal.P.X,goal.P.Z,out _,out _)-.55,0,margin);
                double edge=SpatialCity.Curb(p.Position.X,p.Position.Z,out double ox,out double oz)+margin;var road=new TrafficVector(ox,oz);
                if(edge>-.5){double onto=TrafficVector.Dot(wish,road),most=Math.Max(-.7,-edge*2.2);if(onto>most)wish-=road*(onto-most);}
            }
            Round(p,ref wish,goal,left,amid);
            if(rolls&&p.Doing!=Doing.Dodge)
            {
                // A sharp detour requires braking before the next steering correction.
                double limit=pace/(1+1.8*Math.Abs(p.Veer));
                if(wish.Length>limit)wish*=limit/wish.Length;
            }
            LetsBy(p,ref wish);
            if(p.With!=null&&p.Doing==Doing.Walk&&!held)
            {
                p.WalkingIntent+=(wish-p.WalkingIntent)*(6*Dt);
                wish=p.WalkingIntent;
            }
            else p.WalkingIntent=wish;
            Walkers(p,wish);Elbows(p);Firm(p,goal);var moved=p.Position-p.Before;double far=moved.Length,most_=Math.Max(p.Velocity.Length,1)*Dt*1.35;if(far>most_&&far<2)p.Position=p.Before+moved*(most_/far);if(amid)standing.Query(p.Position,Reach_,close);if(amid)foreach(int id in close)Beside(Cars[id].Body,p,.6,Lost(p)>12?.34:.44);// Who comes along on a bicycle is seen before they are on the way into a yard.
            Register(p,crosses||p.Doing==Doing.Dodge||OnWay(p.Position)||rolls&&OnWay(p.Position+p.Velocity*1.3),goal.Peek);
        }
        // Nobody walks through a car that stands on the crossing: along its side to the nearer end.
        // Along their own car they keep close to it, away from the traffic.
        private static void Around(TrafficVehicle car,Person p,ref TrafficVector wish,double room=.75)
        {
            // Who has pushed against it for a while without getting past walks right round it, all of them the same way.
            if(p.Pushed>3&&p.Path.Count>0&&Between(car,p.Position,p.Path[0].P))
            {
                var r=p.Position-car.Position;var h=car.Forward;double x=TrafficVector.Dot(r,h),y=TrafficVector.Dot(r,h.Left),ex=Math.Abs(x)-car.Length*.5-.6,ey=Math.Abs(y)-car.Width*.5-.6;
                if(ex<.5&&ey<.5){p.Pushed+=Dt;var face=ey>ex?h.Left*(y>=0?1:-1):h*(x>=0?1:-1);wish=face.Left*1.2+face*TrafficMath.Clamp(-Math.Max(ex,ey)*2,-.8,.8);return;}
            }
            var d=p.Position-car.Position;if(d.SquareLength>16&&d.SquareLength>car.Length*car.Length*.4)return;
            var f=car.Forward;double a=TrafficVector.Dot(d,f),l=TrafficVector.Dot(d,f.Left),ea=Math.Abs(a)-car.Length*.5-room,el=Math.Abs(l)-car.Width*.5-room;
            if(ea>0||el>0)return;
            bool side=el>ea;var outward=side?f.Left*(l>=0?1:-1):f*(a>=0?1:-1);double into=TrafficVector.Dot(wish,outward);
            if(into>=0)return;
            p.Pushed+=Dt*2;wish-=outward*into;var along=side?f*(a>=0?1:-1):f.Left*(l>=0?1:-1);
            if(wish.Length<.5)wish=along*1.1;
            if(Math.Max(ea,el)<-.3)wish+=outward*.8;
        }
        // A car that stands is as hard as a wall: whoever comes against it slides along it.
        private static void Beside(TrafficVehicle car,Person p,double slow=.6,double body=.44)
        {
            if(car.Speed>slow)return;var d=p.Position-car.Position;var f=car.Forward;double a=TrafficVector.Dot(d,f),l=TrafficVector.Dot(d,f.Left),ea=Math.Abs(a)-car.Length*.5-body,el=Math.Abs(l)-car.Width*.5-body;if(ea>=0||el>=0)return;
            var outward=el>ea?f.Left*(l>=0?1:-1):f*(a>=0?1:-1);p.Position+=outward*Math.Min(-Math.Max(ea,el),2.5*Dt);double into=TrafficVector.Dot(p.Velocity,outward);if(into<0)p.Velocity-=outward*into;
        }
        // On the way round one car nobody walks into the next.
        private static void Apart(TrafficVehicle car,Person p,ref TrafficVector wish,double room=.62)
        {
            var d=p.Position-car.Position;var f=car.Forward;double a=TrafficVector.Dot(d,f),l=TrafficVector.Dot(d,f.Left),ea=Math.Abs(a)-car.Length*.5-room,el=Math.Abs(l)-car.Width*.5-room;if(ea>0||el>0)return;
            var outward=el>ea?f.Left*(l>=0?1:-1):f*(a>=0?1:-1);double into=TrafficVector.Dot(wish,outward);if(into<.25)wish+=outward*(.25-into);
        }
        private static bool Between(TrafficVehicle car,TrafficVector from,TrafficVector to)
        {
            var way=to-from;double l=Math.Min(way.Length,9);way=way.Normalized;
            for(double s=.2;s<l;s+=.3){var d=from+way*s-car.Position;if(Math.Abs(TrafficVector.Dot(d,car.Forward))<car.Length*.5+.35&&Math.Abs(TrafficVector.Cross(car.Forward,d))<car.Width*.5+.35)return true;}
            return false;
        }
        // The body follows the way they go; the slower they are the less it swings about.
        private static void Turn(Person p,double angle,double most=6)
        {double d=Math.IEEERemainder(angle-p.Heading,2*Math.PI);p.Heading+=TrafficMath.Clamp(d*Math.Min(1,9*Dt),-most*Dt,most*Dt);}
        private static void Walkers(Person p,TrafficVector wish,bool turns=true)
        {
            if(p.Hurt!=null)wish=Lame(p,wish);
            // Nobody in the street is an athlete.
            double fast=wish.Length;if(fast>3.7&&(p.Bike==null||!p.Bike.On))wish*=3.7/fast;
            // A body has weight: smooth human acceleration even when dodging, instead of robotic velocity snapping.
            bool dodge=p.Doing==Doing.Dodge;
            var change=wish-p.Velocity;double most=(dodge?4.6:5.5)*Dt;
            change*=Math.Min(1,(dodge?5.2:6.2)*Dt);double c=change.Length;p.Velocity+=c>most?change*(most/c):change;
            // Face sustained travel with natural turning inertia, not instantaneous snapping.
            double v=p.Velocity.Length;
            if(!turns||v<.12)p.TravelDirection=p.Velocity;
            else p.TravelDirection+=(p.Velocity-p.TravelDirection)*((dodge?8.0:6.0)*Dt);
            double travel=p.TravelDirection.Length;
            if(turns&&travel>.24)Turn(p,p.TravelDirection.Angle,TrafficMath.Clamp((travel-.15)*5.5,.6,dodge?4.6:3.8));
            p.Position+=p.Velocity*Dt;
            // Two steps to a stride, longer ones when faster.
            p.Stride+=v*Dt/FootPose.Cycle(v);
        }
        // Between shelves and tables: close by the way that was found, and only a little aside for others.
        private void Inside(Person p,TrafficVector wish)
        {
            var aside=default(TrafficVector);crowd.Query(p.Position,.9,close);foreach(int id in close){var other=People[id];if(other==p||!other.Within||other.Seat>0||other.Act==Act.Away||Math.Abs(other.Depth-p.Depth)>1.5)continue;var gap=p.Position-other.Position;double d=gap.Length;if(d>.62||d<1e-3)continue;aside+=gap*((.62-d)*.9/d);if(TrafficVector.Dot(gap,wish)<0)aside+=wish.Normalized.Left*(-.35*(.62-d));}
            double most=.22,a=aside.Length;if(a>most)aside=aside*(most/a);if(footOut){var gap=p.Position-footAt;double d=gap.Length;if(d<.7&&d>1e-3){if(TrafficVector.Dot(gap,wish)<0)wish=wish*.25;aside+=gap*((.7-d)*.6/d);}}
            p.Doing=Doing.Walk;Walkers(p,wish+aside);Elbowroom(p);Sink(p);Register(p,false);
        }
        // On a bicycle: round those ahead in good time, and slowly past them.
        private void Steer(Person p,ref TrafficVector wish)
        {
            var f=wish.Normalized;crowd.Query(p.Position,5,close);double slow=1;foreach(int id in close){var other=People[id];if(other==p||other.Within)continue;var to=other.Position-p.Position;double ahead=TrafficVector.Dot(to,f),side=TrafficVector.Dot(to,f.Left);if(ahead<-.4||ahead>4.5||Math.Abs(side)>1.15)continue;double near=Math.Max(0,ahead);slow=Math.Min(slow,.24+.14*near+.25*Math.Max(0,Math.Abs(side)-.6));wish+=f.Left*((side>=0?-1:1)*(1.15-Math.Abs(side))*1.5*(1-near/6));}
            wish=wish*slow;
        }
        // A car that comes at them within the next second or so: jump out of its path toward open space (never into a building wall).
        private bool Threat(Person p,out TrafficVector away)
        {
            away=default;
            double playerMin=SpatialCity.Curb(Player.Position.X,Player.Position.Z,out _,out _)<0?.45:1.1;
            if(Comes(Player,Player.Speed-reverseSpeed,p,World.Time,ref away,playerMin))return true;
            foreach(var car in loose)if(Comes(car.Body,car.Body.Speed,p,World.Time,ref away,1.1))return true;
            standing.Query(p.Position,Reach_,close);
            foreach(int id in close)
            {
                var car=Cars[id];
                if(car.Loose||car.Body.Speed<1.2||car==p.Ride)continue;
                double speed=car.Body.Backs?-car.Body.Speed:car.Body.Speed;
                if(Comes(car.Body,speed,p,World.Time,ref away,1.2))return true;
            }
            return false;
        }
        private bool Comes(TrafficVehicle car,double signedSpeed,Person p,double now,ref TrafficVector away,double minSpeed=2.0)
        {
            double speed=Math.Abs(signedSpeed);if(speed<minSpeed)return false;
            TrafficVector way=default;double side=0;bool hazard=false;
            for(int i=0;i<=6;i++)
            {
                double t=i*.25;var heading=car.Heading+car.YawRate*t;
                way=TrafficVector.FromAngle(heading);if(signedSpeed<0)way=way*(-1);
                var at=car.Position+TrafficVector.FromAngle(car.Heading+car.YawRate*t*.5)*(signedSpeed*t);
                var d=p.Position-at;double ahead=TrafficVector.Dot(d,way);side=TrafficVector.Cross(way,d);
                if(Math.Abs(ahead)<=car.Length*.5+.45&&Math.Abs(side)<=car.Width*.5+.45){hazard=true;break;}
            }
            if(!hazard)return false;
            int pref=side>=0?1:-1;
            double prefRoom=EscapeRoom(p,way.Left*pref,2.4),oppRoom=EscapeRoom(p,way.Left*(-pref),2.4);
            // Commit to an open escape side; flip immediately if the committed side is blocked by a storefront wall.
            if(now>p.DodgeUntil||p.DodgeSide==0||EscapeRoom(p,way.Left*p.DodgeSide,1.4)<.65)
            {
                if(prefRoom>=1.0||prefRoom>=oppRoom-.25)p.DodgeSide=pref;
                else p.DodgeSide=-pref;
            }
            p.DodgeUntil=now+.75;
            p.Startle(car.Position,now);
            double dash=TrafficMath.Clamp(p.Pace*1.55+.55,2.0,2.75);
            double chosenRoom=p.DodgeSide==pref?prefRoom:oppRoom;
            if(chosenRoom<.75)
            {
                // Both sides are tight (e.g. car on sidewalk against storefronts): flee along the open corridor ahead or diagonally.
                double fwdRoom=EscapeRoom(p,way,2.6),backRoom=EscapeRoom(p,way*(-1),2.6);
                var flee=fwdRoom>=backRoom?way:way*(-1);
                away=flee*dash+way.Left*(p.DodgeSide*Math.Min(.5,chosenRoom));
                return true;
            }
            away=way.Left*(p.DodgeSide*dash)+way*.45;return true;
        }
        private bool Struck(Person p)
        {
            if(p.Act==Act.Away)return false;
            if(Poles.Fallen.Count>0&&Poles.Hits(p.Position,out var blow))
            {Hurts(p,blow.Length*2,120,default);p.Doing=Doing.Down;p.Since=0;Fallen++;p.Velocity=blow;if(blow.Length>.3)p.Heading=blow.Angle;Register(p,true);return true;}
            TrafficVehicle by=null;double mass=driven;if(Touches(Player,p))by=Player;else{standing.Query(p.Position,Reach_,close);foreach(int id in close){var car=Cars[id];if(car==p.Ride)continue;if((car.Loose||car.Body.Speed>=1.2)&&Touches(car.Body,p)){by=car.Body;mass=Kilograms(car);break;}}}
            if(by==null)return false;
            double signedSpeed=by==Player?Player.Speed-reverseSpeed:by.Speed;
            double speed=Math.Abs(signedSpeed);
            var f=signedSpeed<0?by.Forward*(-1):by.Forward;double side=TrafficVector.Cross(f,p.Position-by.Position);
            if(speed<1.2)
            {
                // Merely in the way: step aside with full walking/dodging motion toward open space and clamp against building walls.
                int pref=side>=0?1:-1;
                double prefRoom=EscapeRoom(p,f.Left*pref,2.0),oppRoom=EscapeRoom(p,f.Left*(-pref),2.0);
                int pick=prefRoom>=.7||prefRoom>=oppRoom-.2?pref:-pref;
                var pushOut=(p.Position-by.Position).Normalized;
                var sidestep=(Math.Max(prefRoom,oppRoom)<.65?(EscapeRoom(p,f,2.0)>=EscapeRoom(p,f*(-1),2.0)?f:f*(-1)):f.Left*pick)*1.85+pushOut*.8;
                p.Doing=Doing.Dodge;p.Startle(by.Position,World.Time);
                Walkers(p,sidestep);Firm(p,default);Register(p,true);return true;
            }
            Hurts(p,speed,mass,by.Position);if(by==Player)Harms(null,p,true);p.Doing=Doing.Down;p.Since=0;Fallen++;p.Velocity=f*Math.Min(7,speed*.75)+f.Left*((side>=0?1:-1)*1.6);
            p.Heading=f.Angle;Register(p,true);return true;
        }
        private static bool Touches(TrafficVehicle car,Person p)
        {
            var d=p.Position-car.Position;if(d.SquareLength>16&&d.SquareLength>car.Length*car.Length*.4)return false;
            if(p.Hub&&p.HubId>=100&&p.Depth>3.8)return false;
            if(SpatialCityScenery.UnderpassHeight(car.Position.X,double.NegativeInfinity,car.Position.Z,out double road,out _,out _)
                &&road< -4&&SpatialCity.Height(p.Position.X,p.Position.Z,out _,out _)-road>4)return false;
            return Math.Abs(TrafficVector.Dot(d,car.Forward))<car.Length*.5+.2&&Math.Abs(TrafficVector.Cross(car.Forward,d))<car.Width*.5+.2;
        }
        private static bool InStreet(Person p)=>!p.Within&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>.02;
        private static TrafficVector Pavement(TrafficVector p)
        {
            double d=SpatialCity.Curb(p.X,p.Z,out double gx,out double gz);
            return d<-1?p:new TrafficVector(p.X-gx*(d+1.4),p.Z-gz*(d+1.4));
        }
        // Drivers only need to know about those on the road.
        private void Register(Person p,bool road,bool waiting=false)
        {
            if(!road){if(p.Slot>=0){walkers[p.Slot].Position=Away(p.Slot);walkers[p.Slot].Speed=0;taken[p.Slot]=false;p.Slot=-1;}return;}
            if(p.Slot<0){p.Slot=Array.IndexOf(taken,false);if(p.Slot<0)return;taken[p.Slot]=true;}
            var w=walkers[p.Slot];w.Waiting=waiting;w.Works=p.Crew!=null;w.Own=(p.Crew?.Car??p.Ride)?.Body;w.Position=p.Position;w.Speed=p.Velocity.Length;if(w.Speed>.1)w.Heading=p.Velocity.Angle;
        }
        private readonly bool[] taken=new bool[MaxWalkerSlots];
        private readonly List<Car> loose=new List<Car>();
        private readonly TrafficSpatialHash crowd=new TrafficSpatialHash(6,8192),standing=new TrafficSpatialHash(12);
        private readonly List<int> close=new List<int>();
    }
}
