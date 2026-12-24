using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // Makes lanes and connectors from junction points and two-way roads, straight or bent.
    // Traffic keeps to the right.
    public sealed class RoadNetworkBuilder
    {
        private const double LaneWidth=3.5,CornerSpace=6;
        private sealed class Road{public int A,B,LanesEachWay,Priority;public double Limit,Side,Width;public TrafficVector[] Middle;public RoadLane[] FromA,FromB;}
        private readonly List<TrafficVector> nodes=new List<TrafficVector>();
        private readonly List<IntersectionControl> controls=new List<IntersectionControl>();
        private readonly List<double> offsets=new List<double>();
        private readonly List<Road> roads=new List<Road>();

        public int Node(double x,double z,IntersectionControl control=IntersectionControl.None,double signalOffset=0)
        {nodes.Add(new TrafficVector(x,z));controls.Add(control);offsets.Add(signalOffset);return nodes.Count-1;}
        // The middle holds the points of a bent road between both ends. The road has to be
        // straight up to the first and after the last of them.
        public void Connect(int a,int b,double speedLimit,int lanesEachWay=1,int priority=0,double side=0,double width=LaneWidth,TrafficVector[] middle=null)
            =>roads.Add(new Road{A=a,B=b,Limit=speedLimit,LanesEachWay=lanesEachWay,Priority=priority,Side=side,Width=width,Middle=middle});

        public RoadNetwork Build()
        {
            var network=new RoadNetwork();var radius=new double[nodes.Count];
            var wide=new double[nodes.Count];foreach(var r in roads){wide[r.A]=Math.Max(wide[r.A],r.Side);wide[r.B]=Math.Max(wide[r.B],r.Side);}
            foreach(var r in roads)
            {
                double half=r.LanesEachWay*r.Width+CornerSpace;
                radius[r.A]=Math.Max(radius[r.A],half);radius[r.B]=Math.Max(radius[r.B],half);
            }
            // Room beside the lanes, for parked cars, moves the stop lines back as well.
            for(int n=0;n<nodes.Count;n++)radius[n]+=wide[n];
            foreach(var r in roads)
            {
                r.FromA=MakeLanes(network,r,r.A,r.B,radius);r.FromB=MakeLanes(network,r,r.B,r.A,radius);
            }
            for(int n=0;n<nodes.Count;n++)
            {
                var x=network.AddIntersection(nodes[n],radius[n],controls[n]);x.SignalOffset=offsets[n];
                foreach(var entry in roads)
                {
                    if(entry.A!=n&&entry.B!=n)continue;
                    RoadLane[] incoming=entry.B==n?entry.FromA:entry.FromB;
                    int exits=0;foreach(var r in roads)if(r!=entry&&(r.A==n||r.B==n))exits++;
                    if(exits==0){TurnAround(network,x,incoming,entry.B==n?entry.FromB:entry.FromA,entry.Priority);continue;}
                    foreach(var exit in roads)
                    {
                        if(exit.A!=n&&exit.B!=n||exit==entry)continue;
                        RoadLane[] outgoing=exit.A==n?exit.FromA:exit.FromB;
                        TrafficVector din=incoming[0].EndDirection,dout=outgoing[0].StartDirection;
                        double angle=Math.Atan2(TrafficVector.Cross(din,dout),TrafficVector.Dot(din,dout));
                        TurnKind turn=angle>.6?TurnKind.Left:angle<-.6?TurnKind.Right:TurnKind.Straight;
                        // A bend without a junction keeps every lane.
                        bool all=turn==TurnKind.Straight||exits==1;
                        int count=all?Math.Max(incoming.Length,1):1;
                        for(int i=0;i<count;i++)
                        {
                            int from=all?i:turn==TurnKind.Left?0:incoming.Length-1;
                            int to=all?Math.Min(i,outgoing.Length-1):turn==TurnKind.Left?0:outgoing.Length-1;
                            Join(network,x,incoming[from],outgoing[to],turn,entry.Priority);
                        }
                    }
                }
                if(controls[n]==IntersectionControl.Signal)AddPhases(network,x);
            }
            network.Complete();return network;
        }

        private RoadLane[] MakeLanes(RoadNetwork network,Road r,int from,int to,double[] radius)
        {
            var middle=new List<TrafficVector>{nodes[from]};
            if(r.Middle!=null){middle.AddRange(r.Middle);if(from!=r.A)middle.Reverse(1,r.Middle.Length);}
            middle.Add(nodes[to]);int last=middle.Count-1;
            TrafficVector first=(middle[1]-middle[0]).Normalized,end=(middle[last]-middle[last-1]).Normalized;
            if(last>1&&((middle[1]-middle[0]).Length<radius[from]+5||(middle[last]-middle[last-1]).Length<radius[to]+5))throw new InvalidOperationException("A bend too close to a junction.");
            middle[0]+=first*radius[from];middle[last]-=end*radius[to];
            var lanes=new RoadLane[r.LanesEachWay];
            for(int i=0;i<lanes.Length;i++)
            {
                var points=new TrafficVector[last+1];
                for(int k=0;k<=last;k++)
                {
                    TrafficVector before=k==0?first:(middle[k]-middle[k-1]).Normalized,after=k==last?end:(middle[k+1]-middle[k]).Normalized,way=(before+after).Normalized;
                    points[k]=middle[k]+way.Left*(-r.Width*(i+.5)/TrafficVector.Dot(way,after));
                }
                lanes[i]=network.AddLane(r.Limit,points);
                lanes[i].RoadPriority=r.Priority;lanes[i].Width=r.Width;
                if(i>0){lanes[i].Left=lanes[i-1].Id;lanes[i-1].Right=lanes[i].Id;}
            }
            return lanes;
        }

        private static void Join(RoadNetwork network,RoadIntersection x,RoadLane from,RoadLane to,TurnKind turn,int priority)
        {
            TrafficVector a=from.End,b=to.Start,da=from.EndDirection,db=to.StartDirection;
            TrafficVector[] points;
            if(turn==TurnKind.Straight&&Math.Abs(TrafficVector.Cross(da,(b-a).Normalized))<1e-6)points=new[]{a,b};
            else
            {
                // Handle lengths that make a cubic curve follow a circle on a square corner.
                // To the right it swings out a little, or the rear wheels would climb the kerb.
                TrafficVector gap=b-a;double handle=turn==TurnKind.Right?.74:.5523;
                double la=Math.Max(3,Math.Abs(TrafficVector.Dot(gap,da)))*handle,lb=Math.Max(3,Math.Abs(TrafficVector.Dot(gap,db)))*handle;
                points=Curve(a,a+da*la,b-db*lb,b,16);
            }
            AddConnector(network,x,from,to,points,turn,priority);
        }

        private static TrafficVector[] Curve(TrafficVector a,TrafficVector p1,TrafficVector p2,TrafficVector b,int steps)
        {
            var points=new TrafficVector[steps+1];
            for(int i=0;i<=steps;i++)
            {
                double t=i/(double)steps,u=1-t;
                points[i]=a*(u*u*u)+p1*(3*u*u*t)+p2*(3*u*t*t)+b*(t*t*t);
            }
            return points;
        }

        // The end of a road: swing out to the right, then turn left around a circle.
        private static void TurnAround(RoadNetwork network,RoadIntersection x,RoadLane[] incoming,RoadLane[] outgoing,int priority)
        {
            const double swing=16,inner=7;
            TrafficVector d=incoming[0].EndDirection,right=d.Left*-1;
            for(int i=0;i<incoming.Length;i++)
            {
                TrafficVector a=incoming[i].End,b=outgoing[i].Start;double r=inner+LaneWidth*i;
                TrafficVector c=(a+b)*.5+d*swing,near=c+right*r,far=c-right*r;
                var points=new List<TrafficVector>(Curve(a,a+d*(swing*.5),near-d*(swing*.5),near,12));
                for(int k=1;k<16;k++){double t=Math.PI*k/16;points.Add(c+right*(r*Math.Cos(t))+d*(r*Math.Sin(t)));}
                points.AddRange(Curve(far,far-d*(swing*.5),b+d*(swing*.5),b,12));
                AddConnector(network,x,incoming[i],outgoing[i],points.ToArray(),TurnKind.Left,priority);
            }
        }

        private static void AddConnector(RoadNetwork network,RoadIntersection x,RoadLane from,RoadLane to,TrafficVector[] points,TurnKind turn,int priority)
        {
            var lane=network.AddLane(Math.Min(from.SpeedLimit,to.SpeedLimit),points);
            lane.Intersection=x.Id;lane.Turn=turn;lane.RoadPriority=priority;
            x.Connectors.Add(lane.Id);network.Link(from,lane);network.Link(lane,to);
        }

        // One phase per axis. Left turns share the green and must find a gap.
        private static void AddPhases(RoadNetwork network,RoadIntersection x)
        {
            TrafficVector axis=network.Lanes[x.Connectors[0]].StartDirection;
            var along=new SignalPhase();var across=new SignalPhase();
            // Fast roads need a longer yellow.
            double fast=0;foreach(int id in x.Connectors)fast=Math.Max(fast,network.Lanes[network.Lanes[id].Predecessors[0]].SpeedLimit);if(fast>17)along.Yellow=across.Yellow=4;
            foreach(int c in x.Connectors)
                (Math.Abs(TrafficVector.Dot(axis,network.Lanes[c].StartDirection))>.7?along:across).Connectors.Add(c);
            x.Phases.Add(along);if(across.Connectors.Count>0)x.Phases.Add(across);
        }
    }

    public static class TrafficTestNetworks
    {
        public const double Street=11.1,Avenue=16.7;

        // Six blocks. The middle street is an avenue with two lanes each way,
        // crossed once with signals and once without. The rim has T junctions.
        public static RoadNetwork Blocks()
        {
            var b=new RoadNetworkBuilder();double[] xs={0,180,390,570},zs={0,120,240};
            var n=new int[4,3];
            for(int i=0;i<4;i++)for(int j=0;j<3;j++)
            {
                bool corner=(i==0||i==3)&&j!=1;
                var control=corner?IntersectionControl.None:i==1&&j==1?IntersectionControl.Signal:IntersectionControl.Priority;
                n[i,j]=b.Node(xs[i],zs[j],control);
            }
            for(int j=0;j<3;j++)for(int i=0;i<3;i++)
                b.Connect(n[i,j],n[i+1,j],j==1?Avenue:Street,j==1?2:1,j==1?2:1);
            for(int i=0;i<4;i++)for(int j=0;j<2;j++)
                b.Connect(n[i,j],n[i,j+1],Street,1,i==0||i==3?3:0);
            return b.Build();
        }

        // A four-way crossing where everyone yields to the right, so four cars can block each other.
        public static RoadNetwork EqualCrossing()
        {
            var b=new RoadNetworkBuilder();int c=b.Node(0,0,IntersectionControl.Equal);
            foreach(var end in new[]{b.Node(120,0),b.Node(0,120),b.Node(-120,0),b.Node(0,-120)})b.Connect(c,end,Street);
            return b.Build();
        }

        // A long avenue with a turning place at each end.
        public static RoadNetwork Highway(double length)
        {
            var b=new RoadNetworkBuilder();b.Connect(b.Node(0,0),b.Node(length,0),Avenue,2);return b.Build();
        }
    }
}
