using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // People at the kerb: they stop, turn the head, watch the cars and make up their minds.
    // They know only what they can see. All times and margins here are guesses, not measurements.
    public sealed partial class CityLife
    {
        public const double EyeHeight=1.55,StartsApart=.12;
        // A car somebody keeps an eye on, to tell whether it slows down.
        internal struct Watched{public TrafficVehicle Car;public double Speed,Since,Slowing;}
        public CitySight Sight{get;private set;}
        public StreetRecord Record=>World.Record;
        private readonly Dictionary<int,Crosswalk> crosswalks=new Dictionary<int,Crosswalk>();
        private readonly Dictionary<Crosswalk,int> signalArms=new Dictionary<Crosswalk,int>();
        private TrafficVehicle footWaits;
        private TrafficVector footLast;
        private readonly List<int> coming=new List<int>();

        // One for every arm of a crossing where people cross, from low to high coordinates.
        private void LayCrosswalks()
        {
            foreach(var c in SpatialCity.Crossings)for(int arm=0;arm<4;arm++)
            {
                if(!c.Crossable(arm))continue;bool overX=arm%2==1;double middle=arm<2?c.CrosswalkMiddle:-c.CrosswalkMiddle,h=(overX?c.HalfX:c.HalfZ)+.55;
                TrafficVector a=overX?new TrafficVector(c.X-h,c.Z+middle):new TrafficVector(c.X+middle,c.Z-h),b=overX?new TrafficVector(c.X+h,a.Z):new TrafficVector(a.X,c.Z+h),back=(b-a).Normalized*.1;
                while(SpatialCity.Curb(a.X,a.Z,out _,out _)>-.45)a-=back;while(SpatialCity.Curb(b.X,b.Z,out _,out _)>-.45)b+=back;
                crosswalks.Add(c.Id*4+arm,World.Network.AddCrosswalk(a,b,2,c.Signalled));
                if(c.Signalled)signalArms.Add(crosswalks[c.Id*4+arm],c.Id*4+arm);
            }
        }
        public Crosswalk CrosswalkAt(SpatialCity.Crossing c,int arm)=>crosswalks.TryGetValue(c.Id*4+arm,out var w)?w:null;
        // Who is on which crossing, before the drivers look.
        private void GatherCrosswalks()
        {
            foreach(var pair in crosswalks)
            {
                var w=pair.Value;w.People.Clear();if(!w.Signalled||pair.Key<0)continue;
                w.Open=WalkSignal(SpatialCity.Crossings[pair.Key/4],pair.Key%2==0)!=Walk.Stop;
            }
            foreach(var p in People)if(p.On!=null&&p.Slot>=0)p.On.People.Add(walkers[p.Slot]);
            // The player on foot, at a kerb or on the way across.
            footWaits.Position=Away(walkers.Length+100);footWaits.Speed=0;
            if(!footOut)return;
            var pace=(footAt-footLast)*(1/Dt);footLast=footAt;
            foreach(var w in World.Network.Crosswalks)
            {
                var r=footAt-w.A;if(r.SquareLength>900)continue;var way=w.Way;double u=TrafficVector.Dot(r,way),l=w.Length;
                if(Math.Abs(TrafficVector.Cross(way,r))>w.HalfWidth+.6||u<-1.2||u>l+1.2)continue;
                if(SpatialCity.Curb(footAt.X,footAt.Z,out _,out _)>=-.3){w.People.Add(foot);return;}
                double onto=TrafficVector.Dot(pace,way)*(u<l*.5?1:-1);if(pace.Length>.5&&onto<pace.Length*.5)continue;
                footWaits.Position=footAt;w.People.Add(footWaits);return;
            }
        }
        // Where the eye of the player is, roughly: on foot not where the car stands.
        private TrafficVector You=>footOut?footAt:Player.Position;
        // Nobody sees that place, not in a mirror either: it is too far to be drawn or houses stand before it all.
        // From above the houses, in the view from the sky, this does not hold.
        public bool OutOfSight(TrafficVector p,double half=2.6)
        {
            var you=You;double far=(p-you).Length;if(far>430)return true;if(far<60)return false;
            var back=footOut?new TrafficVector(0,0):Player.Forward*7;
            for(int eye=-1;eye<=1;eye++)
            {
                if(Sight.PastHouses(you+back*eye,3,p,1.7))return false;
                if(half>0)foreach(int a in Ends)foreach(int b in Ends)if(Sight.PastHouses(you+back*eye,3,p+new TrafficVector(a*half,b*half),1.5))return false;
            }
            return true;
        }

        // Somebody who comes up to a crossing to go over it, for checks and pictures.
        public Person Send(SpatialCity.Crossing c,int arm,bool fromA,double away=3)
        {
            var at=CrosswalkAt(c,arm);var a=fromA?at.A:at.B;var b=fromA?at.B:at.A;var way=(b-a).Normalized;var p=NewPerson(People.Count);
            // On the pavement, not behind the wall of a yard.
            bool Shut(TrafficVector spot){int n=solids.Select(spot.X,spot.Z,.6f,stand);for(int i=0;i<n;i++){var box=solids.Box(stand[i]);if(box.Max.y>.45f&&box.Min.y<1.7f&&FootWorld.Touch(box,spot,.3,out _,out _))return true;}return false;}
            double clear=0;while(clear+.1<=away&&!Shut(a-way*(clear+.1)))clear+=.1;away=Math.Max(.4,Math.Min(away,clear+.1));
            p.Position=p.Before=a-way*away;p.Heading=p.HeadingBefore=way.Angle;p.Path.Clear();
            p.Path.Add(new Goal{P=a,Gate=true,At=c,Along=arm%2==0,Over=at,Bay=SpatialCity.Bay(arm%2==1?c.AlongZ:c.AlongX)});p.Path.Add(new Goal{P=b,OnRoad=true});
            p.Block=SpatialCity.BlockAt(b.X,b.Z).Id;p.Corner=0;p.Way=1;People.Add(p);return p;
        }
        // A car on a lane, for checks and pictures.
        public Car SendCar(int lane,double distance,double speed,DriverPersonality who,int destination=-1)
        {
            var v=World.AddCar(lane,distance,speed,who,destination);v.Length=4.85;var car=new Car{Body=v,Kind=Kind.Saloon,Before=v.Position,HeadingBefore=v.Heading};Cars.Add(car);return car;
        }
        // One left at the kerb.
        public Car Leave(Kind kind,TrafficVector at,double heading){var car=new Car{Kind=kind,Home=at,HomeHeading=heading,Owned=true,Model=kind==Kind.Van?TownFleet.Van:kind==Kind.Taxi?TownFleet.Taxi:TownFleet.Saloon};Park(car);Cars.Add(car);return car;}

        // ---- at the kerb ----

        private void Note(Person p,StreetChoice choice,TrafficVehicle seen,double meeting,double distance,bool hidden)=>
            Record.Add(new StreetDecision{Time=World.Time,Who=p.Look,Seen=seen?.Id??-1,Crosswalk=p.On?.Id??-1,Hidden=hidden,Meeting=meeting,Distance=distance,Choice=choice,At=p.Position});
        private bool Later(Person p,double seconds){if(World.Time<p.NextLook)return false;p.NextLook=World.Time+seconds;return true;}
        private bool ClosedForEntry(Crosswalk at)
        {
            return at!=null&&at.Signalled&&signalArms.TryGetValue(at,out int key)
                &&WalkSignal(SpatialCity.Crossings[key/4],key%2==0)!=Walk.Go;
        }

        // A green at the back of a queue can expire before the first step off
        // the pavement. Clear the marker on entry so nobody stops mid-crossing.
        private void CheckDeparture(Person p)
        {
            var next=p.Path[0];
            if(!next.OnRoad||next.Gate||next.Over==null||next.Over!=p.On)return;
            if(SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>=0)
            {
                next.Over=null;p.Path[0]=next;return;
            }
            if(!ClosedForEntry(next.Over))return;
            var at=next.Over;
            var start=(next.P-at.B).SquareLength<(next.P-at.A).SquareLength?at.A:at.B;
            p.Path.Insert(0,new Goal{P=start,At=next.At,Along=next.Along,Over=at,Gate=true});
            p.Stood=null;p.Arrived=-1;p.Held=0;p.Velocity=p.WalkingIntent=default;
        }

        // May they start? Called at the kerb in every step until they do.
        private bool Decide(Person p,Goal goal)
        {
            var at=goal.Over;double now=World.Time;p.On=at;
            bool signal=at.Signalled,go=!signal||WalkSignal(goal.At,goal.Along)==Walk.Go;
            // In the crossing's own direction, and how far along they are.
            bool forward=(p.Position-at.A).SquareLength<(p.Position-at.B).SquareLength;
            if(p.Arrived<0)
            {
                p.Arrived=now;p.SeenLeft=p.SeenRight=false;p.Forget();p.NextLook=now+random.Next()*.2;p.Ready=signal?go?now+random.Range(.35,1):-1:goal.Peek?now+random.Range(.5,1.1):now+random.Range(1.25,2.4);
                if(!signal)Note(p,StreetChoice.Look,null,double.PositiveInfinity,0,false);
            }
            if(!go)
            {
                // Waiting for the figure: a look at the street now and then.
                double turn=now/(2.2+.8*p.Side)+p.Look*.37;int part=(int)Math.Floor(turn);p.GazeWish=turn-part<.45?((part*7+p.Look*3)%5-2)*.32:0;p.Ready=-1;return false;
            }
            if(p.Ready<0)p.Ready=now+random.Range(.3,1.7);
            // First to the left, where the nearer cars come from, then to the right.
            if(now<p.Ready){double part=(now-(signal?p.Ready-1:p.Arrived))/Math.Max(.2,signal?1:p.Ready-p.Arrived);p.GazeWish=part<.55?1.15:-1.05;Watch(p,at);return false;}
            // Something else drew the eyes away, a crash perhaps: they look again before they go.
            if(!signal&&!goal.Peek&&!(p.SeenLeft&&p.SeenRight)&&now<p.Arrived+20){p.GazeWish=p.SeenLeft?-1.05:1.15;Watch(p,at);return false;}
            if(!Later(p,.2))return false;
            double waited=now-p.Arrived,margin=p.Margin*(waited>15?.6:1);
            var worst=Judge(p,at,forward,margin,true,out double meeting,out double distance,out bool hidden,out bool yields);
            if(worst!=null)
            {
                p.GazeWish=Bearing(p,worst.Position);
                if(p.Mind!=worst.Id){p.Mind=worst.Id;Note(p,StreetChoice.WaitForCar,worst,meeting,distance,hidden);}
                return false;
            }
            if(!signal&&hidden)
            {
                // Parked cars in the way: forward to their edge for a look around them.
                double bay=goal.Bay;
                if(!goal.Peek&&bay>0)
                {
                    Note(p,StreetChoice.StepOut,null,double.PositiveInfinity,0,true);
                    var on=p.Path[1].P-p.Position;p.Path[0]=new Goal{P=p.Position+on.Normalized*(bay+.35),Gate=true,Peek=true,OnRoad=true,At=goal.At,Along=goal.Along,Over=at};p.Arrived=-1;return false;
                }
                // No better place to look from: a little longer, then with care.
                if(waited<p.Margin+1.5){p.GazeWish=1.15;return false;}
            }
            // Never two in the same moment.
            if(now<at.LastStart+StartsApart)return false;
            at.LastStart=now;p.Mind=-1;p.Arrived=-1;p.NextLook=now+.3;p.Held=0;
            Note(p,yields?StreetChoice.StartCarYields:double.IsInfinity(meeting)?StreetChoice.StartNothingComes:StreetChoice.StartInGap,null,meeting,distance,hidden);
            return true;
        }
        // On the way across: stop before a lane where a car will not wait, hurry out of one.
        private bool Hold(Person p)
        {
            var at=p.On;bool forward=TrafficVector.Dot(p.Path[0].P-p.Position,at.Way)>0;
            if(p.Held>0)p.Held+=Dt;
            if(!Later(p,.2))return p.Held>0;
            var worst=Judge(p,at,forward,p.Held>0?.7:.25,false,out double meeting,out double distance,out bool hidden,out _,out bool within);
            if(worst==null){p.Held=0;p.Mind=-1;double u=TrafficVector.Dot(p.Position-at.A,at.Way)/at.Length;if(!forward)u=1-u;p.GazeWish=u<.12||u>.88?0:u<.42?.75:-.75;return false;}
            p.GazeWish=Bearing(p,worst.Position);
            if(within||p.Held>8)
            {
                if(p.Mind!=worst.Id){p.Mind=worst.Id;Note(p,StreetChoice.Hurry,worst,meeting,distance,hidden);}
                p.Hurry=Math.Max(p.Hurry,.6);p.Held=0;return false;
            }
            if(p.Mind!=worst.Id||p.Held==0){p.Mind=worst.Id;Note(p,StreetChoice.HoldOnRoad,worst,meeting,distance,hidden);}
            if(p.Held==0)p.Held=Dt;
            return true;
        }
        private static double Bearing(Person p,TrafficVector to)=>TrafficMath.Clamp(Math.IEEERemainder((to-p.Position).Angle-p.Heading,2*Math.PI),-1.3,1.3);
        private void Watch(Person p,Crosswalk at)
        {if(Later(p,.2))Judge(p,at,(p.Position-at.A).SquareLength<(p.Position-at.B).SquareLength,1,true,out _,out _,out _,out _);}
        private TrafficVehicle Judge(Person p,Crosswalk at,bool forward,double margin,bool probe,out double meeting,out double distance,out bool hidden,out bool yields)
            =>Judge(p,at,forward,margin,probe,out meeting,out distance,out hidden,out yields,out _);

        // The car that forbids going now, if there is one. Meeting is the soonest any car arrives,
        // yields says that one is waiting or braking for them, hidden that something may come unseen.
        private TrafficVehicle Judge(Person p,Crosswalk at,bool forward,double margin,bool probe,out double meeting,out double distance,out bool hidden,out bool yields,out bool within)
        {
            meeting=double.PositiveInfinity;distance=0;hidden=yields=within=false;double length=at.Length,now=World.Time,pace=PaceOf(p)*1.18;
            var way=forward?at.Way:at.Way*-1;var from=forward?at.A:at.B;double u=TrafficVector.Dot(p.Position-from,way);
            TrafficVehicle worst=null;double soonest=double.PositiveInfinity;
            coming.Clear();standing.Query(at.Middle,62,close);coming.AddRange(close);
            for(int k=-1;k<coming.Count;k++)
            {
                var body=k<0?Player:Cars[coming[k]].Body;if(k>=0&&Cars[coming[k]].Parked)continue;
                if(!Arrives(body,at,from,way,length,out double d,out double across))continue;
                double gap=d-body.Length*.5-at.HalfWidth,v=body.Speed;
                // Its tail is over the crossing already.
                if(d<-body.Length*.5-at.HalfWidth)continue;
                if(gap>30&&v<1)continue;
                if(!Sight.Clear(p.Position,EyeHeight,body.Position,1.15,null,body)&&!Sight.Clear(p.Position,EyeHeight,body.Position+body.Forward*(body.Length*.45),.85,null,body)){hidden=true;continue;}
                // How it has changed its speed since they first saw it.
                double slowing=p.Seen(body,now);
                double strip=body.Width*.5+.45,enter=(across-strip-u)/pace,leave=(across+strip-u)/pace;if(leave<0)continue;
                bool inside=enter<=.1;enter=Math.Max(0,enter);
                double arrive=Math.Max(0,gap)/Math.Max(v,.3),gone=(Math.Max(0,gap)+2*at.HalfWidth+body.Length)/Math.Max(v,.3);
                // One that gathers speed is here sooner, and a strong car gathers it fast.
                if(body.Acceleration>.4)arrive=Math.Min(arrive,TrafficMath.TravelTime(Math.Max(0,gap),Math.Max(v,.3),body.Acceleration,Math.Max(v,14)));
                if(v<.35)
                {
                    // Standing before the crossing: it waits. Standing on it: around it.
                    if(gap>.2&&gap<14)yields=true;continue;
                }
                if(arrive<meeting){meeting=arrive;distance=gap;}
                if(enter>gone+(p.On!=null&&p.Doing==Doing.Cross?.4:1)||leave<arrive-margin)continue;
                double need=v*v/(2*Math.Max(.4,gap-.5));
                // With a green figure they trust those who come up to the red light, as long as these can still stop.
                if(at.Signalled&&need<4.5&&Math.Abs(body.YawRate)<=.05)continue;
                if(gap>1.2&&v<6.5&&slowing>.5&&slowing>need*.6){yields=true;continue;}
                if(arrive>=soonest)continue;
                soonest=arrive;worst=body;within=inside;
            }
            if(worst!=null){meeting=soonest;return worst;}
            if(!probe||at.Signalled)return null;
            // Can they see far enough up the nearer lane? Its cars come from the left.
            var span=at.Length*.5;double lane=Math.Max(u+.6,span-1.7),time=(lane+1.4-u)/pace+margin,needed=TrafficMath.Clamp(time*9,18,42);
            var up=from+way*lane+way.Left*needed;if(!Sight.Clear(p.Position,EyeHeight,up,1.1,null,null))hidden=true;
            return null;
        }
        // Metres from the middle of a car to the crossing along its way, and where it will cross it, from the near kerb.
        private static bool Arrives(TrafficVehicle car,Crosswalk at,TrafficVector from,TrafficVector way,double length,out double d,out double across)
        {
            d=across=0;var n=way.Left;var r=car.Position-from;double off=TrafficVector.Dot(r,n),toward=TrafficVector.Dot(car.Forward,n);
            if(car.Speed>.5&&Math.Abs(car.YawRate)>.05)
            {
                // In a bend: where it goes if it keeps turning.
                for(double t=0;t<=4;t+=.2)
                {
                    var q=TrafficWorld.Predict(car,t)-from;double side=TrafficVector.Dot(q,n);if(side*off>0&&Math.Abs(side)>at.HalfWidth)continue;
                    across=TrafficVector.Dot(q,way);d=car.Speed*t+(Math.Abs(side)<=at.HalfWidth&&t>0?at.HalfWidth:0);return across>-1&&across<length+1;
                }
                return false;
            }
            if(Math.Abs(toward)<.45)return false;
            d=-off/toward;across=TrafficVector.Dot(r,way)+TrafficVector.Dot(car.Forward,way)*d;
            return d>-car.Length*.5-at.HalfWidth&&d<62&&across>-1&&across<length+1;
        }
        // The head follows the wish as fast as a neck does.
        private void Glance(Person p){p.GazeBefore=p.Gaze;double wish=p.GazeWish;
            if(p.Trip!=null&&(p.Act==Act.Queue||p.Act==Act.Sit)&&World.Time<p.BusLookUntil)
                wish=TrafficMath.Clamp(Bearing(p,p.BusLookAt),-1.2,1.2);
            if(World.Time<p.AlarmUntil)wish=Bearing(p,p.Alarm);
            p.Gaze+=TrafficMath.Clamp(wish-p.Gaze,-3.6*Dt,3.6*Dt);p.SeenLeft|=p.Gaze>.5;p.SeenRight|=p.Gaze<-.4;}
    }
}
