using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // A* over lanes. A step is either "drive on to a successor" or "change to a neighbour".
    // The cost of reaching a lane is the time until its end.
    public sealed class LaneRouter
    {
        private const double LaneChangeCost=4,LeftTurnCost=4,ShortestChangeLane=8,PreferredChangeLane=16;
        internal const double RightTurnCost=2,UTurnCost=8;
        private readonly RoadNetwork network;
        private readonly double[] cost;
        private readonly int[] previous;
        private readonly int[] stamp;
        private readonly bool[] closed,first;
        private readonly List<(double Priority,int Lane)> heap=new List<(double,int)>();
        private int run;
        // Lanes that somebody has found shut lately, and what it costs to go there all the same.
        public List<int> Shut;private const double ShutCost=240;
        // For somebody who has to be somewhere: metres left on the first lane. Then every change of lane needs its piece of street, and a way
        // that asks for three of them before the next crossing is passed over for one that can be driven. Negative: not asked.
        public double Ahead=-1;private readonly int[] over;private const double ChangeRoom=36,ChangeRest=22,TooManyCost=24;
        public LaneRouter(RoadNetwork network)
        {
            this.network=network;int n=network.Lanes.Count;
            cost=new double[n];previous=new int[n];stamp=new int[n];closed=new bool[n];over=new int[n];first=new bool[n];
        }
        public int Expanded{get;private set;}

        // Fills route with lanes from start to goal and returns its cost, or infinity.
        // mayChangeFirst is false when the car is too close to the end of its lane.
        // rights is what a right turn costs: for somebody long, who sweeps over the lane beside the exit, a good deal.
        // useHeuristic false gives plain Dijkstra, which the checks compare against.
        public double Find(int start,int goal,List<int> route,bool mayChangeFirst=true,bool useHeuristic=true,double rights=RightTurnCost,double uturns=UTurnCost)
        {
            run++;Expanded=0;heap.Clear();route.Clear();
            Visit(start,-1,0,goal,useHeuristic,0,true);
            while(heap.Count>0)
            {
                int lane=Pop();if(closed[lane])continue;
                closed[lane]=true;Expanded++;
                if(lane==goal)
                {
                    for(int i=goal;i>=0;i=previous[i])route.Add(i);
                    route.Reverse();return cost[goal];
                }
                RoadLane a=network.Lanes[lane];
                foreach(int next in a.Successors)
                {
                    RoadLane b=network.Lanes[next];
                    double turn=!b.IsConnector?0:b.Turn==TurnKind.UTurn?uturns:b.Turn==TurnKind.Left?LeftTurnCost:b.Turn==TurnKind.Right?rights:0;
                    Visit(next,lane,cost[lane]+b.Length/b.SpeedLimit+turn,goal,useHeuristic);
                }
                if(a.Length<ShortestChangeLane||lane==start&&!mayChangeFirst)continue;
                double change=LaneChangeCost+(a.Length<PreferredChangeLane?6:0);int overs=over[lane]+1;if(Ahead>=0&&overs>((first[lane]?Ahead:a.Length)-ChangeRest)/ChangeRoom)change+=TooManyCost;
                if(a.Left>=0)Visit(a.Left,lane,cost[lane]+change,goal,useHeuristic,overs,first[lane]);
                if(a.Right>=0)Visit(a.Right,lane,cost[lane]+change,goal,useHeuristic,overs,first[lane]);
            }
            return double.PositiveInfinity;
        }

        private void Visit(int lane,int from,double g,int goal,bool useHeuristic,int overs=0,bool begins=false)
        {
            if(stamp[lane]!=run){stamp[lane]=run;closed[lane]=false;cost[lane]=double.PositiveInfinity;}
            if(Shut!=null&&from>=0&&Shut.Contains(lane))g+=ShutCost;if(closed[lane]||g>=cost[lane])return;
            cost[lane]=g;previous[lane]=from;over[lane]=overs;first[lane]=begins;
            double h=useHeuristic?(network.Lanes[goal].End-network.Lanes[lane].End).Length/network.TopSpeedLimit:0;
            Push(g+h,lane);
        }
        private static bool Before((double Priority,int Lane) a,(double Priority,int Lane) b)
            =>a.Priority<b.Priority||a.Priority==b.Priority&&a.Lane<b.Lane;
        private void Push(double priority,int lane)
        {
            heap.Add((priority,lane));int i=heap.Count-1;
            while(i>0){int p=(i-1)/2;if(!Before(heap[i],heap[p]))break;var t=heap[i];heap[i]=heap[p];heap[p]=t;i=p;}
        }
        private int Pop()
        {
            int lane=heap[0].Lane,last=heap.Count-1;heap[0]=heap[last];heap.RemoveAt(last);
            for(int i=0;;)
            {
                int c=2*i+1;if(c>=heap.Count)break;
                if(c+1<heap.Count&&Before(heap[c+1],heap[c]))c++;
                if(!Before(heap[c],heap[i]))break;
                var t=heap[i];heap[i]=heap[c];heap[c]=t;i=c;
            }
            return lane;
        }
    }
}
