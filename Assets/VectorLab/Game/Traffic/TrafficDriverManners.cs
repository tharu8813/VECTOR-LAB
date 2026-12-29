using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // A short trip off the lane and back: into a space at the kerb or to a pump. The car leaves
    // its lane at LeaveAt, stands at the end of In and is back on the lane at BackAt.
    public sealed class TrafficErrand
    {
        // Whether the driver has thought about getting out.
        public bool Asked;
        public int Lane;
        public double LeaveAt,BackAt,Stay,Limit=4;
        public TrafficVector[] In,Out;
        // What it is for, for whoever planned it.
        public object Purpose;
        public enum Phase { Ahead, In, Stay, Out }
        public Phase Now{get;internal set;}
        internal double At,Until;
    }

    // What makes drivers look like people: they start late when the light changes, sound the horn,
    // drive around whoever blocks the lane, keep their own line, and stop somewhere on their way.
    // All times are guesses.
    public sealed partial class TrafficDriver
    {
        // Choices that have nothing to do with the way they take have dice of their own.
        private readonly TrafficRandom mood;
        private double wakeAt=-1,blocked,nextHorn,sway;
        private int horns;
        private TrafficVehicle blocker;
        // Around something: from, to and how far to the left, on the lane where it stands.
        private int passLane=-1;
        private double passFrom,passTo,passOffset,nextPass;
        private double passRamp;
        private const double PassBack=10,PassSpeed=4.6;
        public bool Passing=>passLane>=0;
        public int Passes{get;private set;}
        public TrafficErrand Errand{get;private set;}
        private bool OffLane=>Errand!=null&&Errand.Now!=TrafficErrand.Phase.Ahead;

        // ---- at the light ----

        // Standing first at a light that has just changed: it takes a moment, now and then a long one.
        private bool Drowsy(int connector)
        {
            var color=world.Arbiter.Color(connector);if(world.Network.Intersections[world.Network.Lanes[connector].Intersection].Control!=IntersectionControl.Signal)return false;
            if(color!=SignalColor.Green||Car.StoppedTime<1){if(color==SignalColor.Red)wakeAt=-1;else if(Car.Speed>.5)wakeAt=0;return false;}
            if(wakeAt<0)wakeAt=world.Time+(mood.Next()<.07?mood.Range(3,6.5):mood.Range(.35,1.15)+Personality.Reaction*.8);
            return world.Time<wakeAt;
        }
        public bool Dreaming=>wakeAt>world.Time+.2&&Car.Speed<.1;
        // Somebody sounds the horn behind them.
        public void Hear(){if(wakeAt>world.Time+.5)wakeAt=world.Time+.5;}

        // ---- the horn ----

        internal void Horn(double seconds){if(world.Time<nextHorn)return;Car.HornUntil=world.Time+seconds;Car.Horns++;horns++;nextHorn=world.Time+mood.Range(4,10)+horns*3;}

        // Why does the one in front not move? True when there is no reason for it.
        private bool Idle(TrafficVehicle other)
        {
            if(other.Speed>.3)return false;
            // A bus at its stop has every reason.
            if(other.Driver!=null&&!other.External)return other.Driver.Dreaming||other.Driver.OffLane&&other.Driver.Onward<0;
            // It may wait at a red light, or somebody before it does.
            for(int i=routeIndex;i<route.Count&&i<routeIndex+3;i++)
            {
                var l=world.Network.Lanes[route[i]];if(!l.IsConnector)continue;
                if(world.Network.Intersections[l.Intersection].Control==IntersectionControl.Signal&&world.Arbiter.Color(l.Id)!=SignalColor.Green&&(other.Position-l.Start).Length<30+other.Length)return false;
                break;
            }
            foreach(int id in near)
            {
                // Another one right in front of it that has its reasons.
                var third=world.Vehicles[id];if(third==other||third==Car||third.External||third.Aside||third.Lane!=Car.Lane)continue;
                double gap=TrafficVector.Dot(third.Position-other.Position,other.Forward);if(gap>0&&gap<12&&Math.Abs(TrafficVector.Cross(other.Forward,third.Position-other.Position))<2)return false;
            }
            return true;
        }
        private void MindBlocker()
        {
            var other=Car.Wait==WaitReason.Leader&&Car.WaitFor>=0&&Car.WaitFor<world.Vehicles.Count?world.Vehicles[Car.WaitFor]:null;
            if(other==null||Car.Speed>.6||!Idle(other)){if(Car.Speed>2){horns=0;blocker=null;}blocked=Math.Max(0,blocked-world.Dt*2);return;}
            if(other!=blocker){blocker=other;blocked=0;horns=0;}
            blocked+=world.Dt;double patience=(other.Driver!=null&&!other.External?1.2:2.2)+4*Personality.Politeness+Car.Id%7*.25;
            if(other.Works||Car.Siren)patience=Math.Min(patience,.8);if(!other.Works&&!Car.Siren&&blocked>patience&&horns<4&&world.Time>=nextHorn){Horn(mood.Range(.18,.35)+(horns>1?mood.Range(.3,.9):0));other.Driver?.Hear();}
            if(blocked>patience+1.5&&(other.External&&!other.Towed||other.Works)&&!other.Walker&&world.Time>nextPass){nextPass=world.Time+.7;TryPass(other);}
        }

        // ---- sirens, and somebody who directs the traffic ----

        // One with a siren comes up behind them in the same lane: over to the lane beside it, rather to the right.
        private int OutOfWay(RoadLane lane)
        {
            if(Car.Siren||lane.Right<0&&lane.Left<0)return 0;bool comes=false;
            foreach(int id in near){var o=world.Vehicles[id];if(!o.Siren||o.Lane!=Car.Lane||o.Aside||o.Driver?.Errand!=null)continue;double back=Car.LaneDistance-o.LaneDistance;comes|=back>0&&back<60;}
            if(!comes)return 0;if(lane.Right>=0&&KeepsRoute(world.Network.Lanes[lane.Right]))return -1;return lane.Left>=0&&KeepsRoute(world.Network.Lanes[lane.Left])?1:0;
        }
        // How far to the place where a hand holds them up; those who are too near to stop drive on.
        private double Flagged()
        {
            double stop=double.PositiveInfinity;if(world.Flags.Count==0||Car.Siren)return stop;
            foreach(var f in world.Flags)
            {
                var to=f.At-Car.Position;double ahead=TrafficVector.Dot(to,Car.Forward);if(ahead<0||ahead>70||Math.Abs(TrafficVector.Cross(Car.Forward,to))>8||TrafficVector.Dot(Car.Forward,f.Way)>-.5)continue;
                double left=ahead-f.Room-Car.Length*.5;if(left>Car.Speed*Car.Speed/7-.3)stop=Math.Min(stop,Math.Max(0,left));
            }
            return stop;
        }
        private bool HeldBack(TrafficVehicle o)
        {
            if(o.Speed>.5||o.Walker||o.External)return false;foreach(var f in world.Flags){var to=f.At-o.Position;double ahead=TrafficVector.Dot(to,o.Forward);if(ahead>0&&ahead<70&&TrafficVector.Dot(o.Forward,f.Way)<-.5)return true;}return false;
        }

        // ---- around it ----

        private void TryPass(TrafficVehicle other)
        {
            var lane=CurrentLane;if(lane.IsConnector||changing||Passing||Errand!=null)return;
            // A lane beside this one is the better way.
            foreach(int side in new[]{1,-1})
            {
                int id=side>0?lane.Left:lane.Right;if(id<0||Remaining<16)continue;
                if(!Room(world.Network.Lanes[id],Car.LaneDistance-2,Car.LaneDistance+16,0,true))continue;
                BeginChange(world.Network.Lanes[id],side);changeLength=Math.Min(changeLength,9);Passes++;return;
            }
            if(lane.Left>=0||lane.Right>=0)return;
            double from=Car.LaneDistance,to=0,offset=0,rear=double.PositiveInfinity;
            // All that stand there one behind the other.
            for(double reach=from+14;;)
            {
                bool more=false;
                foreach(int id in near)
                {
                    var o=world.Vehicles[id];if(o==Car||o.Walker||o.Aside||o.Speed>.3)continue;
                    double s=lane.Project(o.Position,out double lateral);if(s<=from||s>reach)continue;
                    o.HalfExtents(lane.DirectionAt(s),out double along,out double across);if(Math.Abs(lateral)-across>Car.Width*.5+.3||s+along<=to)continue;
                    to=s+along;reach=to+13;rear=Math.Min(rear,s-along);offset=Math.Max(offset,lateral+across+Car.Width*.5+.85);more=true;
                }
                if(!more)break;
            }
            if(to<=from||offset<.8||offset>4.4||other.Works&&rear-from-Car.Length*.5<2.3)return;
            to+=Car.Length*.5+.6;if(to+PassBack*.7>lane.Length-3)return;
            double needed=(to+PassBack-from)/3.6+2.5;if(!Oncoming(lane,from,to+PassBack,offset,needed))return;
            passLane=lane.Id;passFrom=from;passTo=to;passOffset=offset;passRamp=TrafficMath.Clamp(rear-from-.6,3.2,7);Passes++;Car.Indicator=1;blocked=0;
        }
        // Nobody on that stretch of a lane, nor about to be there.
        private bool Room(RoadLane lane,double from,double to,double lateralTo,bool behind)
        {
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car)continue;double s=lane.Project(o.Position,out double lateral);var way=lane.DirectionAt(s);
                o.HalfExtents(way,out double along,out double across);if(Math.Abs(lateral-lateralTo)-across>Car.Width*.5+.4)continue;
                if(s+along>from-Car.Length*.5-1&&s-along<to)return false;
                double speed=TrafficVector.Dot(o.Velocity,way);if(behind&&s<from&&speed>.5&&(from-Car.Length*.5-s-along)/speed<3.2)return false;
            }
            return true;
        }
        private readonly List<int> wide=new List<int>();
        // Enough time before anybody comes the other way.
        private bool Oncoming(RoadLane lane,double from,double to,double offset,double seconds)
        {
            var end=lane.PointAt(to);var way=lane.DirectionAt(to);world.Near(end,150,wide);
            foreach(int id in wide)
            {
                var o=world.Vehicles[id];if(o==Car||o==blocker||o.Aside)continue;
                double s=lane.Project(o.Position,out double lateral);o.HalfExtents(lane.DirectionAt(s),out double along,out double across);
                bool strip=Math.Abs(lateral-offset)-across<Car.Width*.5+.4;
                if(strip&&s+along>from+1&&s-along<to+4&&s>0&&s<lane.Length)return false;
                if(o.Walker||o.Speed<.5&&o.External||HeldBack(o))continue;
                double facing=TrafficVector.Dot(o.Forward,way),far=(o.Position-end).Length;
                // On the other side, or able to turn into it.
                if(facing<-.5&&(!strip||TrafficVector.Dot(o.Position-end,way)<0)&&TrafficVector.Dot(o.Position-end,way)<4)continue;
                if(facing>.5&&s<from)continue;
                // Behind something that will not go away nobody waits for ever: those who are still far off have to slow down for them.
                if(blocked>18&&far>(facing<-.5?14+o.Speed*3.2:24))continue;
                double speed=Math.Max(o.Speed,o.External?o.Speed:7);if(TrafficVector.Dot(end-o.Position,o.Forward)>-6&&far<speed*seconds+8)return false;
            }
            return true;
        }
        private static double Smooth(double t){t=TrafficMath.Clamp(t,0,1);return t*t*(3-2*t);}
        // How far from the middle of the lane they mean to drive.
        private double Aside(RoadLane l,double s)
        {
            double aside=0;
            if(l.Id==passLane)aside=passOffset*Math.Min(Smooth((s-passFrom)/passRamp),1-Smooth((s-passTo)/PassBack));
            // Everybody has a line of their own, and nobody holds it exactly.
            if(!l.IsConnector&&l.Length>50&&world.Sight!=null)
            {
                double fade=Math.Min(1,Math.Min(s-8,l.Length-s-14)/14);if(fade>0)aside+=fade*(sway*.14+.07*Math.Sin(s*.045+Car.Id*1.7));
            }
            return aside;
        }
        private void EndPass(){if(passLane>=0&&(Car.Lane!=passLane||Car.LaneDistance>passTo+PassBack)){passLane=-1;Car.Indicator=0;}else if(passLane>=0)Car.Indicator=Car.LaneDistance>passTo-2?-1:1;}

        // ---- a stop on the way ----

        public bool Free=>Errand==null&&!changing&&!Passing&&wantedSide==0&&(CurrentLane.Loops||Car.Claim<0&&(!NextIsNeighbour||Keeps)&&!CurrentLane.IsConnector);
        // On the lane they were told to go to they stay beside the kerb, for whoever waits there, as long as there is room to stop.
        private bool Keeps=>FixedDestination>=0&&FixedDestination==Car.Lane&&!CurrentLane.IsConnector&&Remaining>ChangeDistance+DecisionDistance+8;
        // From now on to that lane, whatever they had in mind; -1: wherever they like.
        public void Head(int lane)
        {
            FixedDestination=lane;anew=false;if(lane<0||lane==Car.Lane)return;Destination=lane;anew=true;Anew();
        }
        // Does the way to where they are expected lead over to another lane soon? Whoever is fast needs more road for that than a block is
        // long, and would drive straight on for ever along a wide street.
        public bool GetsOver(double within)
        {
            if(FixedDestination<0||Car.Lane<0||Car.Lane==FixedDestination)return false;if(double.IsInfinity(world.Router.Find(Car.Lane,FixedDestination,other_,true)))return false;double far=-Car.LaneDistance;
            for(int i=1;i<other_.Count&&far<within;i++){var l=world.Network.Lanes[other_[i-1]];if(l.Left==other_[i]||l.Right==other_[i])return true;far+=l.Length;}return false;
        }
        // Too close to a crossing they first take it as they meant to, and look for the way after it.
        private bool anew;
        private void Anew()
        {
            if(!anew||Errand!=null||Passing||OffLane||changing||CurrentLane.IsConnector||Car.Claim>=0)return;
            // A bus at least does not turn off by a way that was meant for something else.
            if(Remaining<ChangeDistance+DecisionDistance+8&&(!Car.Bound||Car.LaneDistance>24||CurrentLane.Length<30)){if(Onward>=0&&!NextIsNeighbour&&Remaining>DecisionDistance&&NextLane>=0&&world.Network.Lanes[NextLane].Turn==TurnKind.Right){Plan(false);}return;}anew=false;if(Car.Lane!=Destination)Plan(true);
        }
        // Has been standing at the end of that way for a while.
        public void Stands(TrafficErrand errand)
        {
            errand.Now=TrafficErrand.Phase.Stay;errand.Until=world.Time+errand.Stay;Errand=errand;var at=errand.In[errand.In.Length-1];Car.Position=at;Car.Heading=(at-errand.In[errand.In.Length-2]).Angle;Car.Speed=Car.Acceleration=Car.YawRate=Car.SteerAngle=0;
            Car.Lane=errand.Lane;Car.Claim=Car.NextConnector=-1;Car.LaneDistance=world.Network.Lanes[errand.Lane].Project(at,out double lateral);Car.LaneOffset=lateral;Car.Aside=true;route.Clear();route.Add(errand.Lane);routeIndex=0;
        }
        // Up to the next place in a row of those who wait.
        public void MovesUp(TrafficVector[] line){Errand.In=line;Errand.At=0;Errand.Now=TrafficErrand.Phase.In;}
        public bool Send(TrafficErrand errand)
        {
            if(!Free||errand.Lane!=Car.Lane||errand.LeaveAt<Car.LaneDistance+Car.Speed*Car.Speed/(errand.Asked?5:3.4)+(errand.Asked?5:7))return false;
            errand.Now=TrafficErrand.Phase.Ahead;Errand=errand;return true;
        }
        // From a stop in the lane itself they simply drive on, or round what stands before them. False when they have to pull out first.
        public bool SetsOff()
        {
            if(Errand==null||Errand.Now!=TrafficErrand.Phase.Stay||Math.Abs(Car.LaneOffset)>.7||TrafficVector.Dot(Car.Forward,CurrentLane.DirectionAt(Car.LaneDistance))<.97)return false;
            Errand=null;Car.Aside=false;Car.Claim=Car.NextConnector=-1;blocked=0;Plan(true);return true;
        }
        // Changes their mind while still on the lane.
        public void GiveUp(){if(Errand!=null&&!OffLane)Errand=null;}
        private static double Length(TrafficVector[] p){double l=0;for(int i=0;i+1<p.Length;i++)l+=(p[i+1]-p[i]).Length;return l;}
        private void Follow(TrafficVector[] line,double from,double limit,ref double offset)
        {
            double s=0;for(int i=0;i+1<line.Length;i++)
            {
                double l=(line[i+1]-line[i]).Length;if(s+l>from){double a=Math.Max(0,from-s);path.Add(new PathPoint{P=TrafficVector.Lerp(line[i],line[i+1],a/l),S=offset,Cap=limit});offset+=l-a;}
                s+=l;
            }
        }
        // The way while there is an errand. Gives back how far the middle of the car is from where it has to stop.
        private double ErrandPath()
        {
            var e=Errand;path.Clear();measured=false;double offset=0;
            if(e.Now==TrafficErrand.Phase.Ahead||e.Now==TrafficErrand.Phase.In)
            {
                if(e.Now==TrafficErrand.Phase.Ahead)
                {
                    var l=CurrentLane;for(double s=Car.LaneDistance;s<e.LeaveAt;s+=4)
                    {path.Add(new PathPoint{P=l.PointAt(s),S=offset,Cap=l.SpeedLimit*Personality.SpeedFactor*world.Caution});offset+=Math.Min(4,e.LeaveAt-s);}
                    offset=Math.Max(0,e.LeaveAt-Car.LaneDistance);
                }
                Follow(e.In,e.Now==TrafficErrand.Phase.In?e.At:0,e.Limit,ref offset);
                path.Add(new PathPoint{P=e.In[e.In.Length-1],S=offset,Cap=double.PositiveInfinity});return offset;
            }
            Follow(e.Out,e.Now==TrafficErrand.Phase.Out?e.At:0,e.Limit+1,ref offset);
            var lane=world.Network.Lanes[e.Lane];for(double s=e.BackAt;s<lane.Length&&offset<Horizon;s+=4){path.Add(new PathPoint{P=lane.PointAt(s),S=offset,Cap=lane.SpeedLimit*Personality.SpeedFactor});offset+=4;}
            path.Add(new PathPoint{P=lane.End,S=offset,Cap=double.PositiveInfinity});return double.PositiveInfinity;
        }
        // Time to pull out into the traffic again?
        private bool Gap()
        {
            var e=Errand;var lane=world.Network.Lanes[e.Lane];
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||o.Aside)continue;double s=lane.Project(o.Position,out double lateral);var way=lane.DirectionAt(s);o.HalfExtents(way,out double along,out double across);
                if(Math.Abs(lateral)-across>1.6||s<=0||s>=lane.Length)continue;double speed=TrafficVector.Dot(o.Velocity,way),start=e.BackAt-14;
                if(s+along>start&&s-along<e.BackAt+5)return false;
                if(s<start&&speed>.4&&(start-s-along)/speed<4.5||s<start&&speed<=.4&&start-s-along<2)return false;
            }
            return true;
        }
        private bool ErrandStep()
        {
            var e=Errand;if(e==null)return false;
            if(e.Now==TrafficErrand.Phase.Ahead)
            {
                if(Car.Lane!=e.Lane){Errand=null;return false;}
                if(Car.LaneDistance>e.LeaveAt){e.Now=TrafficErrand.Phase.In;e.At=0;}
                Car.Indicator=e.LeaveAt-Car.LaneDistance<34?-1:0;
            }
            if(e.Now==TrafficErrand.Phase.Stay)
            {
                Car.StoppedTime=0;Car.Indicator=e.Until-world.Time<2.5?1:0;Car.Control=new TrafficControl(0,0,.5);
                // Who stopped in the lane itself holds up those behind: they wait for it, not the other way round.
                if(world.Time<e.Until||Car.Aside&&!Gap())return true;
                e.Now=TrafficErrand.Phase.Out;e.At=0;
            }
            double stop=ErrandPath();
            // From deep inside a yard: once more at the street, before the nose is in the way.
            if(e.Now==TrafficErrand.Phase.Out&&Length(e.Out)>20){double hold=Length(e.Out)-10-e.At;if(hold>-.4&&hold<9&&!Gap())stop=Math.Max(0,hold);}
            // Who stops in the lane itself heeds the queue in front of their nose as well, not only as far as their middle goes.
            double wish=FollowPath(stop),follow=FollowCars(stop-StopBeforeLine-Car.Length*(e.Now==TrafficErrand.Phase.In&&Equals(e.Purpose,"Stop")?0:.5),out double need);
            if(e.Now==TrafficErrand.Phase.In&&stop<.5&&Car.Speed<.25){e.Now=TrafficErrand.Phase.Stay;e.Until=world.Time+e.Stay;}
            // Whoever waits before the last metres stays there.
            if(e.Now==TrafficErrand.Phase.Out)Car.Indicator=1;
            if(Car.Wait==WaitReason.Leader&&OffLane&&Car.Aside)Car.StoppedTime=Math.Min(Car.StoppedTime,20);
            danger=need>EmergencyNeed;Car.Control=Pedals(danger?-20:Math.Min(wish,follow));Car.Control.Steer=Steer();MindBlocker();return true;
        }
        // Would somebody who goes on like that be touched by this car on its way, within so many seconds?
        internal bool Meets(TrafficVector at,TrafficVector velocity,double room,double seconds)
        {
            if(!measured)MeasurePath();double pace=Math.Max(Car.Speed,1.2);
            for(double t=0;t<=seconds;t+=.2)
            {
                double s=pace*t;var middle=Car.Position;var way=Car.Forward;
                for(int i=0;i<pieceCount;i++){ref var q=ref pieces[i];if(q.Length<1e-6||t<=0)continue;double along=TrafficMath.Clamp(s-q.S,0,q.Length);middle=q.From+q.Way*along;way=q.Way;if(s<=q.S+q.Length)break;}
                var r=at+velocity*t-middle;if(Math.Abs(TrafficVector.Dot(r,way))<Car.Length*.5+room&&Math.Abs(TrafficVector.Cross(way,r))<Car.Width*.5+room)return true;
            }
            return false;
        }
        // Do they stand where it is about to drive, and which way is out of there?
        internal bool InWay(TrafficVector at,double room,out TrafficVector away)
        {
            away=default;if(!ProjectOnPath(at,out double s,out double lateral,out var way)||s>Car.Length*.5+9||Math.Abs(lateral)>=Car.Width*.5+room)return false;
            away=way.Left*(lateral>=0?1:-1);return true;
        }
        // Called by the world after the car has moved; true while the lane does not count.
        internal bool TrackErrand()
        {
            var e=Errand;if(e==null||e.Now==TrafficErrand.Phase.Ahead){Car.Aside=false;return false;}
            var lane=world.Network.Lanes[e.Lane];Car.LaneDistance=lane.Project(Car.Position,out double lateral);Car.LaneOffset=lateral;Car.Aside=Math.Abs(lateral)>1.9;
            if(e.Now==TrafficErrand.Phase.Stay)return true;
            var line=e.Now==TrafficErrand.Phase.In?e.In:e.Out;double at=0,best=double.PositiveInfinity,where=e.At;
            for(int i=0;i+1<line.Length;i++)
            {
                var d=line[i+1]-line[i];double l=d.Length;if(l<1e-9)continue;double t=TrafficMath.Clamp(TrafficVector.Dot(Car.Position-line[i],d)/(l*l),0,1),s=at+t*l;at+=l;
                if(s<e.At-1||s>e.At+4)continue;double off=(Car.Position-line[i]-d*t).SquareLength;if(off<best){best=off;where=s;}
            }
            e.At=Math.Max(e.At,where);
            if(e.Now==TrafficErrand.Phase.Out&&(e.At>Length(e.Out)-.6||TrafficVector.Dot(Car.Position-lane.PointAt(e.BackAt),lane.DirectionAt(e.BackAt))>0&&Math.Abs(lateral)<.6))
            {
                Errand=null;Car.Aside=false;Car.Lane=e.Lane;Car.Indicator=0;Plan(true);return false;
            }
            return true;
        }
    }
}
