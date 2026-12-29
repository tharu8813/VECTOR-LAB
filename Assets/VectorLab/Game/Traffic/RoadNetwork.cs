using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    public enum TurnKind { Straight, Right, Left, UTurn }
    public enum IntersectionControl { None, Signal, Priority, Equal }
    public enum SignalColor { Green, Yellow, Red }

    // One driving lane or one path through an intersection (a connector).
    public sealed class RoadLane
    {
        public int Id;
        public TrafficVector[] Points;
        public double[] Distances;
        // Curvature (1/m) of the segment that starts at each point.
        public double[] SegmentCurvature;
        // Its direction as well: of length one, and as Project works it out from the distances.
        private TrafficVector[] ways,steps;
        public double Length,Width=3.5,SpeedLimit;
        public readonly List<int> Successors=new List<int>();
        public readonly List<int> Predecessors=new List<int>();
        // Same-direction neighbours, -1 when there is none.
        public int Left=-1,Right=-1;
        // Connectors only.
        public int Intersection=-1;
        public TurnKind Turn;
        public int RoadPriority;
        public readonly List<LaneConflict> Conflicts=new List<LaneConflict>();
        // In the order in which cars meet them.
        public readonly List<CrosswalkSpan> Crosswalks=new List<CrosswalkSpan>();
        public bool IsConnector=>Intersection>=0;
        // The way round something at the end of a road: long, with room to stand beside it.
        public bool Loops;
        public TrafficVector Start=>Points[0];
        public TrafficVector End=>Points[Points.Length-1];
        public TrafficVector StartDirection=>ways[0];
        public TrafficVector EndDirection=>ways[ways.Length-1];

        internal void Measure()
        {
            int n=Points.Length;Distances=new double[n];SegmentCurvature=new double[n];
            for(int i=1;i<n;i++)Distances[i]=Distances[i-1]+(Points[i]-Points[i-1]).Length;
            Length=Distances[n-1];ways=new TrafficVector[n-1];steps=new TrafficVector[n-1];
            for(int i=0;i<n-1;i++){ways[i]=(Points[i+1]-Points[i]).Normalized;steps[i]=(Points[i+1]-Points[i])*(1/(Distances[i+1]-Distances[i]));}
            var vertex=new double[n];
            for(int i=1;i<n-1;i++)
            {
                TrafficVector a=Points[i]-Points[i-1],b=Points[i+1]-Points[i];
                double angle=Math.Abs(Math.Atan2(TrafficVector.Cross(a,b),TrafficVector.Dot(a,b)));
                vertex[i]=angle/Math.Max(.1,(a.Length+b.Length)*.5);
            }
            for(int i=0;i<n-1;i++)SegmentCurvature[i]=Math.Max(vertex[i],vertex[i+1]);
        }

        private double x0=double.NaN,x1,z0,z1;
        // Could it lie on this lane, give or take some metres?
        public bool Near(TrafficVector p,double room)
        {
            if(double.IsNaN(x0)){x0=x1=Points[0].X;z0=z1=Points[0].Z;foreach(var q in Points){x0=Math.Min(x0,q.X);x1=Math.Max(x1,q.X);z0=Math.Min(z0,q.Z);z1=Math.Max(z1,q.Z);}}
            return p.X>x0-room&&p.X<x1+room&&p.Z>z0-room&&p.Z<z1+room;
        }
        public int SegmentAt(double s)
        {
            int low=0,high=Points.Length-2;
            while(low<high){int mid=(low+high+1)/2;if(Distances[mid]<=s)low=mid;else high=mid-1;}
            return low;
        }

        // The same for somebody who has a good idea which it is.
        public int SegmentAt(double s,int guess)=>Distances[guess]<=s&&(guess==Points.Length-2||Distances[guess+1]>s)?guess:SegmentAt(s);

        // Positions beyond either end continue in a straight line.
        public TrafficVector PointAt(double s)=>PointIn(SegmentAt(s),s);
        public TrafficVector PointIn(int i,double s)=>Points[i]+ways[i]*(s-Distances[i]);
        public TrafficVector DirectionAt(double s)=>ways[SegmentAt(s)];
        public TrafficVector DirectionIn(int i)=>ways[i];

        // Nearest place on the lane. lateral is positive to the left.
        public double Project(TrafficVector p,out double lateral)=>Project(p,0,double.PositiveInfinity,out lateral);

        // Same, but only looks within window metres of a known place. A lane that turns
        // back on itself would otherwise make a car jump between its two arms.
        public double Project(TrafficVector p,double near,double window,out double lateral)
        {
            double best=double.PositiveInfinity,result=0;lateral=0;
            for(int i=0;i<Points.Length-1;i++)
            {
                double segment=Distances[i+1]-Distances[i];if(segment<1e-9||Distances[i]>near+window&&i>0||Distances[i+1]<near-window&&i<Points.Length-2)continue;
                TrafficVector d=steps[i],r=p-Points[i];
                double along=TrafficVector.Dot(r,d);
                double low=i==0?double.NegativeInfinity:0,high=i==Points.Length-2?double.PositiveInfinity:segment;
                double clamped=TrafficMath.Clamp(along,low,high),side=TrafficVector.Cross(d,r);
                double distance=(r-d*clamped).SquareLength;
                if(distance<best-1e-12){best=distance;result=Distances[i]+clamped;lateral=side;}
            }
            return result;
        }
    }

    // Two connectors whose car-wide paths touch, as intervals of centre distance on each.
    public readonly struct LaneConflict
    {
        public readonly int Other;
        public readonly double Start,End,OtherStart,OtherEnd;
        public LaneConflict(int other,double start,double end,double otherStart,double otherEnd)
        {Other=other;Start=start;End=end;OtherStart=otherStart;OtherEnd=otherEnd;}
    }

    public sealed class SignalPhase
    {
        public double Green=20,Yellow=3,AllRed=2;
        // Only for those who turn left, while everybody they would cross waits.
        public bool Left;
        public readonly HashSet<int> Connectors=new HashSet<int>();
        public double Duration=>Green+Yellow+AllRed;
    }

    public sealed class RoadIntersection
    {
        public int Id;
        public TrafficVector Center;
        public double Radius,SignalOffset;
        public IntersectionControl Control;
        public readonly List<int> Connectors=new List<int>();
        public readonly List<SignalPhase> Phases=new List<SignalPhase>();

        public SignalColor ColorAt(int connector,double time)
        {
            if(Control!=IntersectionControl.Signal||Phases.Count==0)return SignalColor.Green;
            double cycle=0;foreach(var p in Phases)cycle+=p.Duration;
            double t=(time+SignalOffset)%cycle;if(t<0)t+=cycle;
            foreach(var p in Phases)
            {
                if(t<p.Duration)
                    return !p.Connectors.Contains(connector)?SignalColor.Red:t<p.Green?SignalColor.Green:t<p.Green+p.Yellow?SignalColor.Yellow:SignalColor.Red;
                t-=p.Duration;
            }
            return SignalColor.Red;
        }
    }

    // Plain data. Any map can fill it: add lanes, link them, group connectors
    // into intersections, then call Complete once.
    public sealed class RoadNetwork
    {
        // Centre lines closer than this cannot be used by two cars side by side.
        // Two that both turn and come from different sides swing their corners towards each other.
        public const double ConflictWidth=2.7,TurningWidth=3.3;
        public readonly List<RoadLane> Lanes=new List<RoadLane>();
        public readonly List<RoadIntersection> Intersections=new List<RoadIntersection>();
        public readonly List<Crosswalk> Crosswalks=new List<Crosswalk>();
        public double TopSpeedLimit{get;private set;}

        // After the lanes are there. Finds out itself which of them it crosses.
        public Crosswalk AddCrosswalk(TrafficVector a,TrafficVector b,double halfWidth,bool signalled)
        {
            var c=new Crosswalk{Id=Crosswalks.Count,A=a,B=b,HalfWidth=halfWidth,Signalled=signalled};Crosswalks.Add(c);
            var way=c.Way;double length=c.Length,room=length*.5+halfWidth;
            foreach(var lane in Lanes)
            {
                if(!lane.Near(c.Middle,room))continue;double from=-1,to=-1,across=0;int n=0;
                for(double s=0;s<=lane.Length;s+=.25)
                {
                    var r=lane.PointAt(s)-a;double u=TrafficVector.Dot(r,way);
                    if(u<0||u>length||Math.Abs(TrafficVector.Cross(way,r))>halfWidth)continue;
                    if(from<0)from=s;to=s;across+=u;n++;
                }
                if(n==0)continue;
                lane.Crosswalks.Add(new CrosswalkSpan(c,from,to,across/n));lane.Crosswalks.Sort((x,y)=>x.From.CompareTo(y.From));
            }
            return c;
        }

        public RoadLane AddLane(double speedLimit,params TrafficVector[] points)
        {
            if(points==null||points.Length<2)throw new ArgumentException("A lane needs two points or more.");
            var lane=new RoadLane{Id=Lanes.Count,Points=points,SpeedLimit=speedLimit};
            lane.Measure();Lanes.Add(lane);return lane;
        }
        public RoadIntersection AddIntersection(TrafficVector center,double radius,IntersectionControl control)
        {
            var x=new RoadIntersection{Id=Intersections.Count,Center=center,Radius=radius,Control=control};
            Intersections.Add(x);return x;
        }
        public void Link(RoadLane from,RoadLane to){from.Successors.Add(to.Id);to.Predecessors.Add(from.Id);}

        public void Complete()
        {
            foreach(var lane in Lanes){lane.Conflicts.Clear();TopSpeedLimit=Math.Max(TopSpeedLimit,lane.SpeedLimit);}
            foreach(var x in Intersections)
                for(int i=0;i<x.Connectors.Count;i++)for(int j=i+1;j<x.Connectors.Count;j++)
                    FindConflict(Lanes[x.Connectors[i]],Lanes[x.Connectors[j]]);
            Validate();
        }

        private static void FindConflict(RoadLane a,RoadLane b)
        {
            double wide=a.Turn!=TurnKind.Straight&&b.Turn!=TurnKind.Straight&&TrafficVector.Dot(a.StartDirection,b.StartDirection)<.7?TurningWidth:ConflictWidth;
            // Cars from one lane follow each other, so that is no conflict.
            if(a.Predecessors.Count>0&&b.Predecessors.Count>0&&a.Predecessors[0]==b.Predecessors[0])return;
            const double step=.5;
            double a0=double.PositiveInfinity,a1=-1,b0=double.PositiveInfinity,b1=-1;
            for(double s=0;s<=a.Length+step*.5;s+=step)
            {
                TrafficVector p=a.PointAt(Math.Min(s,a.Length));
                for(double t=0;t<=b.Length+step*.5;t+=step)
                    if((b.PointAt(Math.Min(t,b.Length))-p).SquareLength<wide*wide)
                    {a0=Math.Min(a0,s);a1=Math.Max(a1,s);b0=Math.Min(b0,t);b1=Math.Max(b1,t);}
            }
            if(a1<0)return;
            a.Conflicts.Add(new LaneConflict(b.Id,a0,a1,b0,b1));
            b.Conflicts.Add(new LaneConflict(a.Id,b0,b1,a0,a1));
        }

        private void Validate()
        {
            foreach(var lane in Lanes)
            {
                if(lane.Successors.Count==0)throw new InvalidOperationException($"Lane {lane.Id} is a dead end at {lane.PointAt(lane.Length).X:F0} {lane.PointAt(lane.Length).Z:F0}, from {lane.PointAt(0).X:F0} {lane.PointAt(0).Z:F0}.");
                if(!(lane.SpeedLimit>0)||!(lane.Length>1))throw new InvalidOperationException($"Lane {lane.Id} has no length or speed limit.");
                foreach(int next in lane.Successors)
                {
                    if((Lanes[next].Start-lane.End).Length>.3||TrafficVector.Dot(Lanes[next].StartDirection,lane.EndDirection)<.9)
                        throw new InvalidOperationException($"Lane {lane.Id} does not join lane {next}.");
                    if(!lane.IsConnector&&Lanes[next].IsConnector&&Lanes[next].Predecessors.Count!=1)
                        throw new InvalidOperationException($"Connector {next} needs exactly one entry lane.");
                }
                if(lane.IsConnector&&lane.Successors.Count!=1)throw new InvalidOperationException($"Connector {lane.Id} needs exactly one exit lane.");
                if(lane.Left>=0&&Lanes[lane.Left].Right!=lane.Id||lane.Right>=0&&Lanes[lane.Right].Left!=lane.Id)
                    throw new InvalidOperationException($"Neighbours of lane {lane.Id} do not agree.");
            }
        }
    }
}
