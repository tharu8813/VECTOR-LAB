using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // Right of way. A car holds a claim on its connector from the moment it decides
    // to go until its tail has left. Claims on conflicting connectors never coexist
    // while the shared area is still in use, whatever the cars estimate or do.
    public sealed class IntersectionArbiter
    {
        // After standing this long at the line a car is let in by those who can still stop easily.
        private const double CourtesyAfter=40;
        private readonly TrafficWorld world;
        private readonly List<TrafficVehicle> yielding=new List<TrafficVehicle>();
        public IntersectionArbiter(TrafficWorld world){this.world=world;}

        // A bend that nobody crosses needs a claim all the same for somebody long beside another lane, and for all while somebody long holds the one beside theirs.
        public bool Swings(TrafficVehicle car,int connector)
        {
            var lanes=world.Network.Lanes;RoadLane c=lanes[connector];if(c.Turn==TurnKind.Straight)return false;
            if(Long(car)){var from=lanes[c.Predecessors[0]];for(int k=0;k<2;k++){int side=k==0?from.Left:from.Right;if(side>=0)foreach(int next in lanes[side].Successors)if(Beside(c,lanes[next]))return true;}return false;}
            foreach(var other in world.Vehicles)if(other!=car&&!other.External&&!other.Aside&&other.Lane>=0&&Long(other)&&(other.Claim>=0&&Beside(c,lanes[other.Claim])||lanes[other.Lane].IsConnector&&Beside(c,lanes[other.Lane])))return true;
            return false;
        }
        public bool NeedsClaim(int connector)
        {
            RoadLane c=world.Network.Lanes[connector];
            return c.Conflicts.Count>0||Merges(c)||world.Network.Intersections[c.Intersection].Control==IntersectionControl.Signal;
        }
        internal bool Merges(RoadLane c)
            =>c.Turn!=TurnKind.Straight&&c.Successors.Count>0&&world.Network.Lanes[c.Successors[0]].Predecessors.Count>1;

        // Measure both routes to the first point on the shared exit lane.
        private bool UnsafeMerge(TrafficVehicle car,RoadLane c,TrafficVehicle other,double clear)
        {
            var lanes=world.Network.Lanes;
            int exit=c.Successors[0];
            if(other.Lane==exit)
                return other.LaneDistance-other.Length*.5-other.Drags<2+Math.Min(car.Speed,7)*.9;
            var lane=lanes[other.Lane];
            int next=lane.IsConnector?lane.Id:other.NextConnector;
            if(next<0||next==c.Id)return false;
            var through=lanes[next];
            if(through.Turn!=TurnKind.Straight||through.Successors.Count==0||through.Successors[0]!=exit)return false;
            if(!lane.IsConnector&&other.Claim!=next&&(other.Speed<.5||Color(next)!=SignalColor.Green))return false;
            double distance=lane.Length-other.LaneDistance+(lane.IsConnector?0:through.Length);
            return Arrives(other,distance)<clear+1.1+Math.Max(0,other.Speed-7)*.14;
        }
        public SignalColor Color(int connector)
            =>world.Network.Intersections[world.Network.Lanes[connector].Intersection].ColorAt(connector,world.Time);

        // Distance of the car's centre past the start of the connector it claims.
        private double Progress(TrafficVehicle car)
        {
            RoadLane c=world.Network.Lanes[car.Claim];
            if(car.Lane==car.Claim)return car.LaneDistance;
            if(car.Lane==c.Predecessors[0])return car.LaneDistance-world.Network.Lanes[car.Lane].Length;
            return c.Length+car.LaneDistance;
        }

        public void ReleaseCleared()
        {
            foreach(var car in world.Vehicles)
                if(car.Claim>=0&&Progress(car)-car.Length*.5-car.Drags>world.Network.Lanes[car.Claim].Length+.5)car.Claim=-1;
        }

        // Decides whether car may enter; when it may, the caller must take the claim. On refusal says why and who is in the way.
        // around: somebody who stands there and whom the driver means to go round.
        public WaitReason Evaluate(TrafficVehicle car,int connector,double gapMargin,double acceleration,double turnSpeed,out int blocker,TrafficVehicle around=null)
        {
            blocker=-1;
            var lanes=world.Network.Lanes;RoadLane c=lanes[connector];
            var x=world.Network.Intersections[c.Intersection];bool signal=x.Control==IntersectionControl.Signal;
            var color=Color(connector);
            // A left turn that found no gap all through green may clear at yellow, when the other side stops.
            // To the right one may go at red too, after a full stop and when nobody comes (Korea, Road Traffic Act).
            bool against=signal&&color==SignalColor.Red&&(TurnsAtRed(car,c)||Hurries(car,c));if(against&&car.Hurries)gapMargin+=.5;
            if(!against&&(color==SignalColor.Red||color==SignalColor.Yellow&&!((c.Turn==TurnKind.Left||c.Turn==TurnKind.UTurn)&&car.StoppedTime>2)))return WaitReason.Signal;
            yielding.Clear();
            bool granted=car.GrantUntil>world.Time,courtesy=car.StoppedTime>CourtesyAfter;
            double toLine=lanes[car.Lane].Length-car.LaneDistance;
            double mergeClear=Merges(c)?Clears(car,toLine+c.Length,acceleration,turnSpeed):0;
            foreach(var other in world.Vehicles)
            {
                if(other==car||other.Aside||other.Walker||other==around)continue;
                if(other.External)
                {
                    // Somebody at the kerb is not in the way yet; drivers can only heed those they know of.
                    if(other.Waiting||(other.Position-car.Position).SquareLength>110*110)continue;
                    var known=car.Driver.Know(other);if(known==null)continue;
                    if(ExternalInWay(car,known,c,toLine,gapMargin,acceleration,turnSpeed)){blocker=other.Id;return WaitReason.Occupied;}
                    continue;
                }
                if(mergeClear>0&&other.Lane>=0&&UnsafeMerge(car,c,other,mergeClear)){blocker=other.Id;return WaitReason.Priority;}
                if(other.Claim>=0)
                {
                    // Nobody turns side by side with somebody long: its back cuts the corner.
                    if((Long(car)||Long(other))&&Beside(c,lanes[other.Claim])){blocker=other.Id;return WaitReason.Occupied;}
                    if(!Conflict(c,other.Claim,out var held)||Progress(other)>=held.OtherEnd+other.Length*.5+other.Drags+.5)continue;
                    // A claim of a car that is far away may be taken over when the gap in
                    // front of it is long enough and it can still stop without effort.
                    double toGo=-Progress(other)-other.Length*.5-1;
                    if(other.Speed>1&&toGo>other.Speed*other.Speed/4+other.Speed*.7&&
                        (courtesy||Clears(car,toLine+held.End,acceleration,turnSpeed)+gapMargin<=Arrives(other,held.OtherStart-Progress(other))))
                    {yielding.Add(other);continue;}
                    // Deadlock grant: if a standing car still behind its stop line holds a conflicting claim, yield to the granted car.
                    if(granted&&other.Speed<.3&&other.StoppedTime>3&&Progress(other)<0){yielding.Add(other);continue;}
                    blocker=other.Id;return WaitReason.Occupied;
                }
                if(other.Lane<0)continue;
                RoadLane approach=lanes[other.Lane];
                // Bends where no ways cross need no claim: there one goes by where the other is.
                if(approach.IsConnector){if((Long(car)||Long(other))&&Beside(c,approach)){blocker=other.Id;return WaitReason.Occupied;}continue;}
                foreach(int next in approach.Successors)
                {
                    if(other.NextConnector>=0&&other.NextConnector!=next||!Conflict(c,next,out var shared))continue;
                    if(!against&&!GoesFirst(lanes[next],c,signal)||signal&&Color(next)!=SignalColor.Green)continue;
                    // A grant lets one car pass others that are standing and waiting too.
                    if(granted&&other.Speed<.5||courtesy)continue;
                    if(Clears(car,toLine+shared.End,acceleration,turnSpeed)+gapMargin>Arrives(other,approach.Length-other.LaneDistance+shared.OtherStart)){blocker=other.Id;return WaitReason.Priority;}
                }
            }
            blocker=ExitBlocker(car,c);
            if(blocker>=0)return WaitReason.ExitFull;
            foreach(var other in yielding)other.Claim=-1;
            return WaitReason.None;
        }
        public static bool TurnsAtRed(TrafficVehicle car,RoadLane c)
        {
            double pause=car.Driver!=null?1.1+.5*car.Driver.Personality.Politeness:1.4;
            return c.Turn==TurnKind.Right&&car.StoppedTime>pause&&car.Length<7;
        }
        // One that hurries has to stop as well, and nobody on foot may be on the road or have the right to step onto it.
        private static bool Hurries(TrafficVehicle car,RoadLane c)
        {
            if(!car.Hurries||car.StoppedTime<.35)return false;foreach(var span in c.Crosswalks)if(span.At.People.Count>0)return false;return true;
        }
        private double Arrives(TrafficVehicle other,double distance)
            =>TrafficMath.TravelTime(distance-other.Length*.5,other.Speed,Math.Max(2.3,other.Driver?.Personality.Acceleration??0),Math.Max(other.Speed,world.Network.Lanes[other.Lane].SpeedLimit*1.12));
        private static double Clears(TrafficVehicle car,double distance,double acceleration,double turnSpeed)
            =>TrafficMath.TravelTime(distance+car.Length*.5+car.Drags+.5,car.Speed,acceleration,Math.Max(car.Speed,turnSpeed));

        // Does traffic on first go before traffic on second?
        private static bool GoesFirst(RoadLane first,RoadLane second,bool signal)
        {
            if(!signal&&first.RoadPriority!=second.RoadPriority)return first.RoadPriority>second.RoadPriority;
            TrafficVector mine=second.StartDirection,theirs=first.StartDirection;
            double facing=TrafficVector.Dot(mine,theirs);
            if(Math.Abs(facing)>.7)
                return first.Turn!=second.Turn?first.Turn<second.Turn:first.Id<second.Id;
            // Yield to the car that comes from the right, so that drives to my left.
            return TrafficVector.Cross(mine,theirs)>0;
        }

        private static bool Long(TrafficVehicle v)=>v.Length+v.Drags>8;
        private bool Beside(RoadLane c,RoadLane o)
        {
            if(o==c)return false;
            // Nor into neighbouring lanes of the same street from two sides.
            if(c.Successors.Count>0&&o.Successors.Count>0&&(c.Turn!=TurnKind.Straight||o.Turn!=TurnKind.Straight)){var to=world.Network.Lanes[c.Successors[0]];int next=o.Successors[0];if(to.Left==next||to.Right==next)return true;}
            if(c.Turn==TurnKind.Straight||o.Turn!=c.Turn)return false;var from=world.Network.Lanes[c.Predecessors[0]];int other=o.Predecessors[0];return from.Left==other||from.Right==other;
        }
        private static bool Conflict(RoadLane c,int other,out LaneConflict found)
        {
            foreach(var k in c.Conflicts)if(k.Other==other){found=k;return true;}
            found=default;return false;
        }

        // The box must stay free, so there has to be room behind the last slow car.
        private int ExitBlocker(TrafficVehicle car,RoadLane c)
        {
            RoadLane exit=world.Network.Lanes[c.Successors[0]];
            double room=exit.Length,waiting=0;int last=-1;
            // Between two crossings close together there is room for one or two: those who drive on there may have to stop at the next line, so
            // they count as well. Otherwise the tail of the second stands on the crossing, and across from each other they lock up for good.
            bool stub=exit.Length<26;
            foreach(var other in world.Vehicles)
            {
                if(other==car||other.Aside||other.Walker)continue;
                if(other.Lane==exit.Id)
                {
                    double tail=other.LaneDistance-other.Length*.5-other.Drags;
                    if((stub||other.Speed<4)&&tail<room){room=tail;last=other.Id;}
                }
                else if(other.Claim>=0&&world.Network.Lanes[other.Claim].Successors[0]==exit.Id)
                {waiting+=other.Length+other.Drags+3;if(stub&&last<0)last=other.Id;}
            }
            return last>=0&&room-waiting<car.Length+car.Drags+(stub?1:3)?last:-1;
        }

        // A player follows no plan, so look at where the car is heading.
        private static bool ExternalInWay(TrafficVehicle car,TrafficVehicle other,RoadLane c,double toLine,double margin,double acceleration,double turnSpeed)
        {
            TrafficVector offset=other.Position-car.Position;
            if(TrafficVector.Dot(offset,car.Forward)<0&&TrafficVector.Dot(other.Forward,car.Forward)>.7)return false;
            double horizon=TrafficMath.TravelTime(toLine+c.Length+car.Length,car.Speed,acceleration,Math.Max(car.Speed,turnSpeed))+margin;
            // Too far away to get there in time.
            double reach=Math.Max(0,toLine)+car.Length+c.Length+12+other.Speed*horizon;if(offset.SquareLength>reach*reach)return false;
            for(double t=0;t<=horizon;t+=.25)
            {
                TrafficVector p=TrafficWorld.Predict(other,t);
                for(double s=0;s<=c.Length;s+=1.5)
                    if((c.PointAt(s)-p).SquareLength<10)return true;
                if(other.Speed<.3)break;
            }
            return false;
        }
    }
}
