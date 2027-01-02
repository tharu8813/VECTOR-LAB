using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // A car is towed away. The truck stops in the lane past it, backs up until its boom hangs over one end of the car, the driver
    // gets out and hooks it on, the end goes up, and only then they leave, with the car on its other wheels behind them. Where the
    // truck can stand is tried out first: straight before the car or askew, before the front or the back, out of one lane or
    // another, so that it finds a way to one that is parked between others, stands across the street or with its nose to a wall.
    public sealed partial class CityLife
    {
        public const double TruckBase=3.1,TruckLock=.58;public const double Boom=1;private const double Reach__=Boom,Gap__=.18,Beat=.2;
        // Where the truck stands in the lane, and the way from the car out to there. It is taken backwards first, and forwards with the load.
        internal sealed class Approach{public int Lane;public double S,Cost;public bool ByRear;public TrafficVector Before,End;public double Facing;internal readonly List<(TrafficVector At,double Heading)> Way=new List<(TrafficVector,double)>();}

        private bool Wrecked(Car car,TrafficVector at,double reach)=>car.Loose&&!car.Parked&&car.Unit==null&&car.On==null&&car.Bus==null&&!car.Called&&car!=Own&&!car.Hidden&&car.Refused<4&&car.Rest>1.5&&(car.Crumpled||car.Rig!=null&&car.Rig.Bent||car.Trouble==Trouble.Waiting||car.Dents.Count>0)&&(car.Body.Position-at).Length<reach&&car.Trouble!=Trouble.Backing;
        // The one of the wrecks this truck sees to: the nearest that nobody else is after.
        private Car Wreck_(Unit u)
        {
            if(u.Case==null)return null;if(u.Hook!=null&&u.Hook.On==null&&Wrecked(u.Hook,u.Case.At,Near_+20))return u.Hook;Car best=null;double least=1e9;
            foreach(var car in Cars){if(!Wrecked(car,u.Case.At,Near_+15))continue;double d=(car.Body.Position-u.Case.At).Length;if(d>=least)continue;bool other=false;foreach(var o in Units)other|=o!=u&&o.Hook==car;if(other)continue;least=d;best=car;}u.Hook=best;return best;
        }

        // ---- on the way there ----

        // What has to be fetched, as it stands now: the car of the player, or a wreck. Null when there is nothing.
        private TrafficVehicle Fetches(Unit u){var c=u.Case;if(c==null)return null;if(c.OwnCar){bool other=false;foreach(var o in c.Units)other|=o!=u&&o.Own;if(!other){u.Own=true;return Player;}}u.Own=false;return Wreck_(u)?.Body;}
        // A quarter of a second of a truck that was called.
        private void Comes_(Unit u)
        {
            var c=u.Case;var body=u.Car.Body;var driver=body.Driver;var it=Fetches(u);var at=it?.Position??c.At;double far=(body.Position-at).Length;
            // It has been moved since, or this lane does not lead there.
            if(u.Plan!=null&&(it==null||(it.Position-u.Plan.Before).Length>.6||Math.Abs(Math.IEEERemainder(it.Heading-u.Plan.Facing,2*Math.PI))>.12)&&driver.Errand==null){u.Plan=null;u.Lane=-1;}
            if(u.Lane<0&&(u.Asks_<=World.Time||far<60))
            {
                u.Asks_=World.Time+4;u.Plan=it==null?null:Plans_(u,it,-1,body.Lane);if(u.Plan==null&&u.Shut.Count>0){u.Shut.Clear();if(it!=null)u.Plan=Plans_(u,it,-1,body.Lane);}if(u.Plan!=null){u.Lane=u.Plan.Lane;u.S=u.Plan.S;}
                else{if(!FindsRoad(u,at,30,2)){u.Shut.Clear();FindsRoad(u,at,220,0);}}if(u.Lane>=0)driver.Head(u.Lane);
            }
            // Past it, but in the lane beside the one that was meant: from there it may do as well.
            if(u.Plan!=null&&driver.Free&&far<70&&body.Lane>=0&&body.Lane!=u.Lane&&Now(20)&&!World.Network.Lanes[body.Lane].IsConnector&&Plans_(u,it,body.Lane,body.Lane) is Approach here&&here.S>body.LaneDistance+16){u.Plan=here;u.Lane=here.Lane;u.S=here.S;driver.Head(u.Lane);}
            if(u.Plan==null&&u.Lane>=0&&(World.Network.Lanes[u.Lane].PointAt(u.S)-at).Length>75&&driver.Errand==null&&Now(80))u.Lane=-1;
            driver.Personality.SpeedFactor=u.Pace*(Slows(u)?.55:far<55?.72:1);
            // Those behind leave the place free it is going to back into.
            body.Room=far<70&&body.Lane==u.Lane?11:0;bool missed=false,there=false;body.Halts=false;
            if(u.Plan==null||body.Lane!=u.Lane||driver.Errand!=null)there=PullsIn(u,false,out missed);
            else
            {
                // Past the car it stops as soon as it is back in its lane, while there is lane enough to come back from.
                double left=u.S-body.LaneDistance,room=World.Network.Lanes[u.Lane].Length-7.2-body.LaneDistance;if(left<45)driver.Personality.SpeedFactor=u.Pace*.45;
                if(room<0){if(++u.Misses%2==0)u.Shut.Add((u.Lane,-1));missed=true;}else if(!driver.Passing&&!driver.Changing&&driver.Errand==null&&Math.Abs(body.LaneOffset)<.35&&left<body.Speed*body.Speed/4.4+.4){body.Halts=true;if(body.Speed<.15){body.Halts=false;there=StopsHere(u,6);}}
            }
            // Nor past it when they stand beside it in the street.
            if(footOut&&u.Own&&far<30&&body.Speed<.3&&body.StoppedTime>5&&Now(400)&&(footAt-at).Length<4&&SpatialCity.Curb(footAt.X,footAt.Z,out _,out _)>-.3)Say(u,Word.StepBack);
            if(missed){u.Lane=-1;u.Plan=null;u.Asks_=0;}
            // It stands behind the car and gets no further: from another side then.
            if(!there&&u.Plan!=null&&body.Speed<.2&&far<34&&body.StoppedTime>18&&body.Lane==u.Lane&&u.S>body.LaneDistance&&body.Wait!=WaitReason.Signal&&u.Shut.Add((u.Lane,-1))){u.Misses++;u.Plan=null;u.Lane=-1;u.Asks_=0;}
            // Stuck near by, or on its way for too long: from here on foot, to see.
            if(!there&&body.Speed<.2&&far<34&&(body.StoppedTime>70||World.Time>u.Since+420)&&StopsHere(u)){u.Plan=null;there=true;}
            if(!there)return;u.Now=Unit.Part.Works;c.Reached=true;body.Halts=false;body.Works=!body.Aside;body.Hurries=false;Say(u,Word.Arrived);u.Job=Tows(u).GetEnumerator();
        }

        // ---- how to get at it ----

        private readonly TrafficVehicle print=new TrafficVehicle{External=true};private readonly List<TrafficVehicle> blocks=new List<TrafficVehicle>();private readonly int[] solid_=new int[24];
        // What stands about there and will not move by itself.
        private void Gathers_(TrafficVehicle truck,TrafficVector at,double reach)
        {
            blocks.Clear();foreach(var car in Cars){var b=car.Body;if(b==truck||car.Hidden||!(car.Parked||car.Loose)&&!(b.External&&!b.Walker))continue;if((b.Position-at).SquareLength<reach*reach)blocks.Add(b);}
            if((Player.Position-at).SquareLength<reach*reach&&!blocks.Contains(Player)&&!OwnBusy)blocks.Add(Player);
        }
        // 0 on the road, more on a pavement, below 0 where the truck cannot stand.
        private double Stands_(TrafficVector at,double heading,double length,double width,double margin)
        {
            print.Position=at;print.Heading=heading;print.Length=length+margin*2;print.Width=width+margin*2;foreach(var b in blocks)if(TrafficVehicle.Overlap(print,b))return -1;
            var f=TrafficVector.FromAngle(heading);double off=0;for(int i=-2;i<=2;i++)foreach(int side in new[]{-1,1})
            {
                var p=at+f*(i*length*.25)+f.Left*(side*width*.5);double edge=SpatialCity.Curb(p.X,p.Z,out _,out _);if(edge>=.02)continue;if(edge<-28)return -1;off=Math.Max(off,-edge);
                int n=solids.Select((float)p.X,(float)p.Z,.12f,solid_);for(int k=0;k<n;k++)if(solids.Box(solid_[k]).Max.y>.35f)return -1;
            }
            return off;
        }
        // How the truck may stand to the end of the car: turned so far, its boom that far off, in that direction. The dearest last.
        // A car that stands across the street with others about it is drawn round on the cable over the last two metres.
        private static readonly List<(double Turn,double Gap,double Way,double Cost)> Poses__=Poses_();
        private static List<(double Turn,double Gap,double Way,double Cost)> Poses_()
        {
            var all=new List<(double Turn,double Gap,double Way,double Cost)>();foreach(double turn in new[]{0,18.0,-18,30,-30,42,-42,54,-54,70,-70,84,-84})foreach(double gap in new[]{Gap__,1.2,2.4,3.6})foreach(double way in new[]{0,40.0,-40,75,-75})
                if((way==0||gap>1)&&(gap<1||Math.Abs(turn)>25||gap>2.2))all.Add((turn*Math.PI/180,gap,way*Math.PI/180,Math.Abs(turn)*.09+gap*2.4+Math.Abs(way)*.01));
            all.Sort((a,b)=>a.Cost!=b.Cost?a.Cost.CompareTo(b.Cost):a.Turn!=b.Turn?b.Turn.CompareTo(a.Turn):b.Way.CompareTo(a.Way));return all;
        }
        // One end of a car is drawn that far; its other wheels follow.
        private static void Draws(ref TrafficVector at,ref double heading,double length,bool rear,TrafficVector tip)
        {
            double half=length*.5,lever=length-.85;var out_=TrafficVector.FromAngle(heading)*(rear?-1:1);var axle=at+out_*(half-lever);var to=tip-axle;double l=to.Length;var way=l>1e-3?to*(1/l):out_;at=tip-way*half;heading=rear?Math.IEEERemainder(way.Angle+Math.PI,2*Math.PI):way.Angle;
        }
        // Whether it comes to the boom without touching anything.
        private bool Drawn(TrafficVehicle car,bool rear,TrafficVector end,TrafficVector hitch)
        {
            var at=car.Position;double heading=car.Heading;var way=hitch-end;int n=(int)Math.Ceiling(way.Length/.25);for(int i=1;i<=n;i++)
            {
                Draws(ref at,ref heading,car.Length,rear,end+way*(i/(double)n));print.Position=at;print.Heading=heading;print.Length=car.Length;print.Width=car.Width;foreach(var b in blocks)if(b!=car&&TrafficVehicle.Overlap(print,b)&&!TrafficVehicle.Overlap(car,b))return false;
                var f=TrafficVector.FromAngle(heading);for(int k=-1;k<=1;k++)foreach(int side in new[]{-1,1}){var p=at+f*(k*car.Length*.5)+f.Left*(side*car.Width*.5);int m=solids.Select((float)p.X,(float)p.Z,.05f,solid_);for(int j=0;j<m;j++)if(solids.Box(solid_[j]).Max.y>.32f&&(p-car.Position).Length>car.Length*.5)return false;}
            }
            return true;
        }
                // The best place for that truck. only: in that lane; -1: in any one near by.
        private Approach Plans_(Unit u,TrafficVehicle car,int only,int from)
        {
            Gathers_(u.Car.Body,car.Position,65);double length=u.Car.Body.Length,width=u.Car.Body.Width;Approach best=null;
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<24||only>=0&&l.Id!=only||!l.Near(car.Position,42))continue;double beside=l.Project(car.Position,out double lateral);if(Math.Abs(lateral)>(only>=0?40:38)||beside<-3&&(l.PointAt(0)-car.Position).Length>42||beside>l.Length+3||u.Shut.Contains((l.Id,-1)))continue;
                double drive=from<0||from==l.Id?0:World.Router.Find(from,l.Id,way_,true);if(double.IsInfinity(drive))continue;var along=l.DirectionAt(TrafficMath.Clamp(beside,0,l.Length));
                // One that stands in the lane itself has to be driven round before.
                double least=drive*.6+(Math.Abs(lateral)<2.4?14:0)+Math.Abs(lateral)*.5;if(best!=null&&least>=best.Cost)continue;
                foreach(bool rear in new[]{false,true})
                {
                    var way=TrafficVector.FromAngle(car.Heading)*(rear?-1:1);if(TrafficVector.Dot(way,along)<-.35)continue;
                    var end=car.Position+way*(car.Length*.5);foreach(var pose in Poses__)
                    {
                        double cost=least+pose.Cost+(rear?.8:0);if(best!=null&&cost>=best.Cost)break;double heading=way.Angle+pose.Turn;var f=TrafficVector.FromAngle(heading);if(TrafficVector.Dot(f,along)<.1)continue;
                        var hitch=end+TrafficVector.FromAngle(way.Angle+pose.Way)*pose.Gap;if(Leaves__(hitch+f*(length*.5+Reach__),heading,l,length,width) is not Approach a||pose.Gap>1&&!Drawn(car,rear,end,hitch))continue;
                        a.Cost+=cost;if(best!=null&&a.Cost>=best.Cost)continue;a.ByRear=rear;a.Before=car.Position;a.Facing=car.Heading;a.End=end;best=a;
                    }
                }
            }
            return best;
        }
        // From there forwards into the lane, as somebody would drive it; null when that does not go. Taken backwards it leads to the same place.
        private Approach Leaves__(TrafficVector at,double heading,RoadLane l,double length,double width)
        {
            double off=Stands_(at,heading,length,width,.02),angle=0,done=0;if(off<0)return null;var a=new Approach{Lane=l.Id};double cost=off*.45;a.Way.Add((at,heading));
            for(;done<68;done+=Beat)
            {
                var rear=at-TrafficVector.FromAngle(heading)*(TruckBase*.5);double s=l.Project(at,out double lateral),off_=Math.IEEERemainder(heading-l.DirectionAt(TrafficMath.Clamp(s,0,l.Length)).Angle,2*Math.PI);if(s>l.Length-8.8)return null;
                if(Math.Abs(lateral)<.14&&Math.Abs(off_)<.035&&s>13)
                {
                    // A few metres more, straight on: it stops there and comes back.
                    for(double more=Beat;more<=6&&s+more<l.Length-8.8;more+=Beat){var p=l.PointAt(s+more);double facing=l.DirectionAt(s+more).Angle;if(Stands_(p,facing,length,width,.05)<0)break;a.Way.Add((p,facing));a.S=s+more;}
                    if(a.Way.Count<8)return null;a.Cost=cost+done*.6;return a;
                }
                var gap=l.PointAt(l.Project(rear,out _)+4.6)-rear;double far=Math.Max(1,gap.Length),wanted=TrafficMath.Clamp(Math.Atan(2*TruckBase*TrafficVector.Cross(TrafficVector.FromAngle(heading),gap)/(far*far)),-TruckLock,TruckLock);
                angle=done==0?wanted:angle+TrafficMath.Clamp(wanted-angle,-.17,.17);TrafficDriver.Moves(ref at,ref heading,angle,TruckBase,Beat);off=Stands_(at,heading,length,width,.05);if(off<0)return null;cost+=off*Beat;a.Way.Add((at,heading));
            }
            return null;
        }
        // From the end of that way along the lane to where the truck really stands.
        private bool Joins(Unit u)
        {
            var a=u.Plan;var b=u.Car.Body;if(a==null)return false;var l=World.Network.Lanes[a.Lane];double s=l.Project(b.Position,out _);if(s<a.S-5||s>a.S+46)return false;
            for(double t=a.S;t>s+.05&&a.Way.Count>8;t-=Beat)a.Way.RemoveAt(a.Way.Count-1);if(s<a.S)a.S=s;
            for(double t=a.S+Beat;t<s-.05;t+=Beat)a.Way.Add((l.PointAt(t),l.DirectionAt(t).Angle));int n=a.Way.Count,over=Math.Min(n-1,30);var last=a.Way[n-1];var gap=b.Position-last.At;double turn=Math.IEEERemainder(b.Heading-last.Heading,2*Math.PI);
            // It never stands quite where it meant to: the difference goes over the last metres.
            for(int i=n-over;i<n;i++){double k=(i-(n-over)+1.0)/over;k=k*k*(3-2*k);var w=a.Way[i];a.Way[i]=(w.At+gap*k,w.Heading+turn*k);}
            if(n-over<6&&(gap.Length>.8))return false;a.S=s;return true;
        }

        // ---- backwards to it, and away again ----

        // Somebody or something in the way of the next metre or two.
        private TrafficVehicle holds_;
        private bool Held_(Unit u,double from,bool back,Car load,out bool lasting)
        {
            lasting=false;holds_=null;var way=u.Plan.Way;var b=u.Car.Body;for(double d=.3;d<=1.6;d+=.45)
            {
                double k=from+(back?-d:d)/Beat;if(k<0||k>way.Count-1)break;var p=At_(way,k);print.Position=p.At;print.Heading=p.Heading;print.Length=b.Length+.1;print.Width=b.Width+.2;
                if(load!=null&&Swings_(load,u.ByRear,p.At-TrafficVector.FromAngle(p.Heading)*(b.Length*.5+Reach__),b)){lasting=false;return true;}print.Position=p.At;print.Heading=p.Heading;print.Length=b.Length+.1;print.Width=b.Width+.2;
                foreach(var o in World.Vehicles)
                {
                    if(o==b||o==load?.Body||o==u.Hook?.Body||u.Own&&(o==Player||o==Own?.Body)||(o.Position-p.At).SquareLength>90)continue;if(TrafficVehicle.Overlap(print,o)){lasting=!o.Walker&&o.External;holds_=o;return true;}
                    if(o.Speed>.5&&!o.Walker){var was=o.Position;o.Position=TrafficWorld.Predict(o,1.1);bool hit=TrafficVehicle.Overlap(print,o);o.Position=was;if(hit)return true;}
                }
                var f=TrafficVector.FromAngle(p.Heading);bool Near__(TrafficVector q){var r=q-p.At;return Math.Abs(TrafficVector.Dot(r,f))<b.Length*.5+.45&&Math.Abs(TrafficVector.Dot(r,f.Left))<b.Width*.5+.45;}
                if(footOut&&Near__(footAt))return true;foreach(var q in People)if(q!=u.Crew&&!q.Within&&q.Doing!=Doing.Aboard&&(q.Position-p.At).SquareLength<30&&Near__(q.Position))return true;
            }
            return false;
        }
        // From somebody to the side of a car that stands like that.
        private static double Beside__(TrafficVector at,double heading,TrafficVehicle size,TrafficVector p)
        {
            var f=TrafficVector.FromAngle(heading);var gap=p-at;double x=Math.Abs(TrafficVector.Dot(gap,f))-size.Length*.5,y=Math.Abs(TrafficVector.Cross(f,gap))-size.Width*.5;return x>0&&y>0?Math.Sqrt(x*x+y*y):Math.Max(x,y);
        }
        // The player is where the truck or the car behind it has to go.
        private bool Blocks_(Unit u)=>footOut&&(Beside__(u.Car.Body.Position,u.Car.Body.Heading,u.Car.Body,footAt)<1.6||u.Load!=null&&Beside__(u.Load.Body.Position,u.Load.Body.Heading,u.Load.Body,footAt)<1.2);
        // What hangs behind swings into somebody when it is drawn there.
        private bool Swings_(Car load,bool rear,TrafficVector tip,TrafficVehicle truck)
        {
            var at=load.Body.Position;double heading=load.Body.Heading;Draws(ref at,ref heading,load.Body.Length,rear,tip);print.Position=at;print.Heading=heading;print.Length=load.Body.Length+.1;print.Width=load.Body.Width+.2;
            foreach(var o in World.Vehicles)
            {
                if(o==truck||o==load.Body||OwnBusy&&o==Player||(o.Position-at).SquareLength>90)continue;
                // Whoever stands beside it may stay there as long as it does not come nearer than a hand.
                if(o.Walker){double near=Beside__(at,heading,load.Body,o.Position);if(near<.32&&near<Beside__(load.Body.Position,load.Body.Heading,load.Body,o.Position)-1e-3){holds_=o;return true;}}
                else if(TrafficVehicle.Overlap(print,o)&&!TrafficVehicle.Overlap(load.Body,o)){holds_=o;return true;}
            }
            return false;
        }
        private static (TrafficVector At,double Heading) At_(List<(TrafficVector At,double Heading)> way,double k)
        {
            int i=(int)TrafficMath.Clamp(Math.Floor(k),0,way.Count-1);if(i>=way.Count-1)return way[way.Count-1];double t=k-i;var a=way[i];var b=way[i+1];return(TrafficVector.Lerp(a.At,b.At,t),a.Heading+Math.IEEERemainder(b.Heading-a.Heading,2*Math.PI)*t);
        }
        // Along the way from one end of it to the other, at a walking pace. False when something stands there for good.
        private IEnumerable<int> Rolls_(Unit u,bool back,Action<bool> done)
        {
            var b=u.Car.Body;var way=u.Plan.Way;double k=back?way.Count-1:Math.Min(u.Along,way.Count-1),v=0,stuck=0;b.Bodied=true;b.Backs=back;b.Speed=0;
            for(;;)
            {
                double left=(back?k:way.Count-1-k)*Beat;if(left<=.02)break;bool held=Held_(u,k,back,u.Load,out bool lasting);double most=held?0:Math.Min(back?2.2:u.Load!=null?2.6:3.2,Math.Sqrt(1.4*left)+.05);
                v+=TrafficMath.Clamp(most-v,-3*Dt,.9*Dt);v=Math.Max(0,v);if(held&&v<.05){stuck+=Dt;if(stuck>3&&Now(400)&&Blocks_(u))Say(u,Word.StepBack);if(stuck>5&&Now(120)&&holds_?.Driver!=null)holds_.Driver.MakesRoom();if(stuck>12&&Now(200))b.HornUntil=World.Time+.4;if(stuck>(lasting?14:75)){b.Speed=0;b.YawRate=0;done(false);yield break;}}else if(!held)stuck=0;
                double was=b.Heading;k=back?Math.Max(0,k-v*Dt/Beat):Math.Min(way.Count-1,k+v*Dt/Beat);u.Along=k;var p=At_(way,k);b.Acceleration=0;b.Position=p.At;b.Heading=Math.IEEERemainder(p.Heading,2*Math.PI);b.YawRate=Math.IEEERemainder(b.Heading-was,2*Math.PI)/Dt;b.Speed=v;b.SteerAngle=v>.05?Math.Atan(b.YawRate/v*TruckBase)*(back?-1:1):b.SteerAngle;yield return 0;
            }
            b.Speed=0;b.YawRate=0;b.Backs=false;done(true);
        }
        private void Lands(Unit u){var b=u.Car.Body;b.Bodied=false;b.Backs=false;b.Speed=b.Acceleration=b.YawRate=b.SteerAngle=0;}

        // ---- the hook ----

        // Where the fork of the truck takes hold.
        private static TrafficVector Hitch(Unit u)=>At(u.Car,0,-u.Car.Body.Length*.5-Reach__);
        // The end of the car by which it hangs, or is about to.
        public static TrafficVector Held(Car car,bool byRear)=>car.Body.Position+TrafficVector.FromAngle(car.Body.Heading)*(car.Body.Length*(byRear?-.5:.5));
        // On the wheels of its other end it follows the truck.
        private static void Trails(Unit u)
        {
            var w=u.Load;var b=w.Body;w.Before=b.Position;w.HeadingBefore=b.Heading;Draws(ref b.Position,ref b.Heading,b.Length,u.ByRear,Hitch(u));b.Speed=u.Car.Body.Speed;w.Ground=SpatialCityHill.Rise(b.Position.X,b.Position.Z);
        }
        private IEnumerable<int> Tows(Unit u)
        {
            var p=u.Crew;var c=u.Case;var truck=u.Car;var it=Fetches(u);bool back=false,gone=false;
            // From where it stands now it may be another way than the one that was meant.
            if(it!=null&&(u.Plan==null||!Joins(u))){u.Plan=truck.Body.Lane<0?null:Plans_(u,it,truck.Body.Lane,truck.Body.Lane);if(u.Plan!=null&&!Joins(u))u.Plan=null;}
            if(it!=null&&u.Plan!=null)foreach(var _ in Rolls_(u,true,ok=>back=ok))yield return 0;
            Car w=null;if(back&&u.Own&&Own!=null&&(Held(Own,u.Plan.ByRear)-Hitch(u)).Length<=4.2){Say(u,Word.TakesOwn);for(double t=World.Time+30;World.Time<t&&u.Hook!=Own;){if(Now(400))Say(u,Word.TakesOwn);yield return 0;}if(u.Hook==Own){w=Own;c.OwnCar=false;}}else if(back&&!u.Own)w=u.Hook;
            if(w!=null&&(w.On!=null||w!=Own&&!Cars.Contains(w)||(Held(w,u.Plan.ByRear)-Hitch(u)).Length>4.2))w=null;
            if(w==null)
            {
                // Nothing here, or no way to get at it: a look round, and home.
                if(u.Plan!=null&&u.Along<u.Plan.Way.Count-1){foreach(var _ in Rolls_(u,false,ok=>gone=ok))yield return 0;}Lands(u);bool near=it!=null;foreach(var _ in Exits(p,truck))yield return 0;
                foreach(var _ in Goes_(p,Beside_(it?.Position??c.At,p.Position,2.6),1.9,.8,25))yield return 0;foreach(var _ in Pause(3))yield return 0;Say(u,near?Word.TooFar:Word.Nothing);if(near&&u.Own){c.OwnCar=false;Say(u,Word.OwnReady);}if(!u.Own){if(u.Hook!=null)u.Hook.Refused++;}u.Hook=null;foreach(var _ in Enters(p,truck))yield return 0;yield break;
            }
            // Out, to the back of the truck; nobody may lie there.
            foreach(var _ in Exits(p,truck))yield return 0;for(double t=World.Time+90;World.Time<t;){bool hurt=false;foreach(var q in People)hurt|=Lies(q)&&(q.Position-w.Body.Position).Length<4;if(!hurt)break;yield return 0;}
            var hitch=Hitch(u);double side=1;foreach(double s in new[]{1.0,-1.0}){var place=At(truck,s*(truck.Body.Width*.5+.45),-truck.Body.Length*.5-.35);if(Free__(place,w)){side=s;break;}}
            foreach(var _ in Goes_(p,At(truck,side*(truck.Body.Width*.5+.45),-truck.Body.Length*.5-.35),1.6,.3,14))yield return 0;p.Facing=(hitch-p.Position).Angle;p.Duty=Duty.Works;
            // The hook comes down from the boom and is made fast to the car.
            Retire(w);w.Trouble=Trouble.None;w.On=u;w.Shifted=true;w.Loose=true;w.Velocity=default;w.Spin=0;w.Body.Towed=true;w.Body.Behind=truck.Body;w.Left=true;u.Load=w;u.ByRear=u.Plan.ByRear;for(;u.Hook_<1;u.Hook_=Math.Min(1,u.Hook_+Dt/2.6))yield return 0;foreach(var _ in Pause(1.8))yield return 0;
            // The cable draws it to the boom, slowly, on its own wheels; then up it goes.
            var end=Held(w,u.ByRear);var over=hitch-end;for(double done=0,v=0;done<1;)
            {
                v=Math.Min(v+Dt*.5,Math.Min(.4,.08+(1-done)*over.Length));done=Math.Min(1,done+v*Dt/Math.Max(over.Length,.01));w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;Draws(ref w.Body.Position,ref w.Body.Heading,w.Body.Length,u.ByRear,end+over*done);w.Rest=0;yield return 0;
            }
            w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;for(;u.Lift<1;u.Lift=Math.Min(1,u.Lift+Dt/3.2))yield return 0;
            w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;u.Hitched=true;p.Duty=Duty.None;c.Towed++;Say(u,Word.Loaded);foreach(var _ in Enters(p,truck))yield return 0;
            // Out into the lane when nobody is about to pass.
            for(double t=World.Time+40;World.Time<t&&!Clear(truck,4);)yield return 0;while(!gone){foreach(var _ in Rolls_(u,false,ok=>gone=ok))yield return 0;if(!gone)foreach(var _ in Pause(2))yield return 0;if(!gone&&u.Along>0)Shortens(u);}Lands(u);
        }
        // The rest of the way from where it had to stop.
        private static void Shortens(Unit u){int n=(int)Math.Min(u.Along,u.Plan.Way.Count-2);u.Plan.Way.RemoveRange(0,n);u.Along-=n;}
        private bool Free__(TrafficVector at,Car w){int n=solids.Select((float)at.X,(float)at.Z,.3f,solid_);for(int k=0;k<n;k++)if(solids.Box(solid_[k]).Max.y>.4f)return false;print.Position=at;print.Heading=0;print.Length=print.Width=.6;foreach(var b in blocks)if(b!=w.Body&&TrafficVehicle.Overlap(print,b))return false;return !TrafficVehicle.Overlap(print,w.Body);}
        private IEnumerable<int> SetsDownLoad(Unit u)
        {
            var p=u.Crew;var w=u.Load;foreach(var _ in Exits(p,u.Car))yield return 0;foreach(var _ in Goes_(p,At(u.Car,u.Car.Body.Width*.5+.5,-u.Car.Body.Length*.5-.35),1.6,.4,20))yield return 0;p.Facing=(w.Body.Position-p.Position).Angle;p.Duty=Duty.Works;
            for(;u.Lift>0;u.Lift=Math.Max(0,u.Lift-Dt/3))yield return 0;for(;u.Hook_>0;u.Hook_=Math.Max(0,u.Hook_-Dt/2))yield return 0;p.Duty=Duty.None;w.On=null;w.Body.Towed=false;w.Body.Behind=null;w.Rest=0;w.Body.Speed=0;w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;u.Load=null;u.Hook=null;u.Hitched=false;if(w==Own)Say(u,Word.OwnReady);foreach(var _ in Enters(p,u.Car))yield return 0;
        }

        // ---- the car of the player ----

        // As the town sees it while somebody else has it: behind the truck, or on its way with a driver.
        public Car Own{get;private set;}
        public bool OwnBusy{get;private set;}
        private void LayOwn()
        {
            int lane=-1;foreach(var l in World.Network.Lanes)if(!l.IsConnector&&!l.Loops&&l.Length>60){lane=l.Id;break;}var v=World.AddCar(lane,20,0,new DriverPersonality{SpeedFactor=.98,CrossingMargin=2.2});Own=new Car{Body=v,Kind=Kind.Saloon,Model=TownFleet.Saloon,Who=211,Alone=true,Called=true};while(CityLooks.Suit(Own.Who))Own.Who++;Cars.Add(Own);Hides_();
            valet=new Person{Side=.5,Pace=1.5,Look=Own.Who,Margin=1.5,Doing=Doing.Aboard,Even=true,Hired=true,Ride=Own};valet.Position=valet.Before=Away(158);People.Add(valet);
        }
        private Person valet;
        private void Hides_(){OwnBusy=false;World.Release(Own.Body);Own.Loose=true;Own.Hidden=true;Own.On=null;Own.Body.Speed=0;Own.Velocity=default;Own.Body.Position=Own.Before=Away(157);Own.Rest=0;Own.Fare=null;Own.Body.Towed=false;Own.Body.Behind=null;}
        // The truck stands before the car of the player, which stands like that. False when somebody else has it.
        public bool Hands(Unit u,int model,TrafficVector at,double heading)
        {
            if(Own==null||OwnBusy)return false;Mend(Own);OwnBusy=true;Own.Model=model;var k=TownFleet.Models[model];Own.Body.Length=k.Length;Own.Body.Width=k.Width;Own.Hidden=false;Own.Loose=true;Own.Rest=0;Own.Ground=SpatialCityHill.Rise(at.X,at.Z);Own.Body.Position=Own.Before=at;Own.Body.Heading=Own.HeadingBefore=heading;Own.Velocity=default;Own.Left=true;u.Hook=Own;return true;
        }
        // The game has it back.
        public void Returned(){if(Own!=null)Hides_();}
    }
}
