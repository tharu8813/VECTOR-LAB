using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The way to a place in the town along its lanes: a line to draw, the next turn and how far it is.
    public sealed class TownGuide
    {
        public enum Turn { None, Straight, Left, Right, Around, Arrive, Bus, Metro, Alight }
        public const double OffRoute=24,ArriveFoot=6;
        // From the outer lanes of a boulevard to a door behind its open places.
        public static double ArriveCar=>SpatialCity.Seoul?26:16;
        private readonly RoadNetwork network;
        private readonly LaneRouter router;
        private readonly List<int> lanes=new List<int>(),trial=new List<int>();
        private readonly List<(double At,Turn Turn)> turns=new List<(double,Turn)>();
        private readonly List<double> along=new List<double>();
        private double passed,away,wait;
        // From where the player was when it was worked out to the place itself.
        public readonly List<TrafficVector> Line=new List<TrafficVector>();
        public bool Active{get;private set;}
        public TrafficVector Goal{get;private set;}
        // Metres still to go along the way, and seconds at the speeds allowed there.
        public double Left{get;private set;}
        public double Seconds{get;private set;}
        public Turn Next{get;private set;}
        public double NextIn{get;private set;}
        // Changes when there is another way.
        public int Number{get;private set;}
        // Where on the line the player is.
        public int Segment{get;private set;}
        public TrafficVector Here{get;private set;}
        public bool Arrived{get;private set;}
        public int Reckonings{get;private set;}
        // On foot: over the pavements, and with the bus and the underground when these are wanted.
        public FootWays Ways;
        public bool Transit;
        // How the player is carried just now; then they do not lose their way.
        public FootWays.Kind Carried;
        public readonly List<FootWays.Leg> Legs=new List<FootWays.Leg>();
        // The part of the way the player is on, or null for a way along the lanes.
        public FootWays.Leg Leg{get{foreach(var l in Legs)if(passed<l.To-.5)return l;return Legs.Count>0?Legs[Legs.Count-1]:null;}}
        private bool walks;
        public FootWays.Kind KindAt(int point){foreach(var l in Legs)if(point>=l.First&&point<l.Last)return l.Kind;return FootWays.Kind.Walk;}
        private bool ReckonFoot(TrafficVector from)
        {
            Legs.Clear();if(Ways==null||!Ways.Find(from,Goal,Transit,Line,Legs))return false;
            along.Clear();turns.Clear();double s=0;for(int i=0;i<Line.Count;i++){if(i>0)s+=(Line[i]-Line[i-1]).Length;along.Add(s);}
            foreach(var l in Legs)
            {
                l.From=along[l.First];l.To=along[l.Last];if(l.Kind!=FootWays.Kind.Walk){turns.Add((l.From,l.Kind==FootWays.Kind.Bus?Turn.Bus:Turn.Metro));turns.Add((l.To,Turn.Alight));continue;}
                // A corner is where the way some steps on leads elsewhere than the way some steps back.
                double last=-99;for(int i=l.First+1;i<l.Last;i++)
                {
                    int a=i,b=i;while(a>l.First&&along[i]-along[a]<14)a--;while(b<l.Last&&along[b]-along[i]<14)b++;var u=(Line[i]-Line[a]).Normalized;var v=(Line[b]-Line[i]).Normalized;double bend=Math.Atan2(TrafficVector.Cross(u,v),TrafficVector.Dot(u,v));
                    if(Math.Abs(bend)<.85||along[i]-last<16)continue;last=along[i];turns.Add((last,bend>0?Turn.Left:Turn.Right));
                }
            }
            Left=s;passed=0;away=0;Segment=0;Here=Line[0];Number++;Time();Look();return true;
        }
        private void Time(){Seconds=0;foreach(var l in Legs){double full=l.To-l.From;Seconds+=passed>=l.To?0:passed<=l.From||full<1e-6?l.Seconds:l.Ride*(l.To-passed)/full;}}
        public TownGuide(RoadNetwork network){this.network=network;router=new LaneRouter(network);}
        public void Stop(){Active=Arrived=false;Line.Clear();turns.Clear();Legs.Clear();Next=Turn.None;Number++;}
        public bool Start(TrafficVector goal,TrafficVector from,double heading,bool onFoot){Goal=goal;Active=true;Arrived=false;if(Reckon(from,heading,onFoot))return true;Stop();return false;}

        private static bool Beside(RoadLane l,TrafficVector p,out double s,out double off){s=TrafficMath.Clamp(l.Project(p,out _),0,l.Length);off=(l.PointAt(s)-p).Length;return true;}
        // Lanes near a place, the nearest of each direction.
        private List<(int Lane,double S,double Off)> Near(TrafficVector p,double heading,bool any)
        {
            var found=new List<(int,double,double)>();
            // Out on the circuit, the proving ground and the runways the next road is far away.
            double most=OuterLand.Beyond(p.X,p.Z)?1700:400;for(double reach=14;reach<most&&found.Count==0;reach*=1.8)foreach(var l in network.Lanes)
            {
                if(l.IsConnector||!l.Near(p,reach))continue;Beside(l,p,out double s,out double off);if(off>reach)continue;
                double turned=Math.Cos(l.DirectionAt(s).Angle-heading);if(!any)off+=turned>.35?0:turned>-.35?8:22;
                found.Add((l.Id,s,off));
            }
            found.Sort((a,b)=>a.Item3.CompareTo(b.Item3));return found;
        }
        private bool Reckon(TrafficVector from,double heading,bool onFoot)
        {
            Reckonings++;walks=onFoot;Legs.Clear();if(onFoot&&ReckonFoot(from))return true;Legs.Clear();var starts=Near(from,heading,onFoot);var ends=Near(Goal,0,true);if(starts.Count==0||ends.Count==0)return false;
            double best=double.PositiveInfinity,startAt=0,endAt=0;lanes.Clear();
            int most=6;
            for(int i=0;i<starts.Count&&i<most;i++)
            {
                if(!onFoot&&i>0&&starts[i].Off>starts[0].Off+14)continue;
                for(int k=0;k<ends.Count&&k<4;k++)
                {
                    var a=starts[i];var b=ends[k];if(b.Off>ends[0].Off+16||ends[0].Off<58&&b.Off>=58)continue;double cost;
                    if(a.Lane==b.Lane&&b.S>=a.S-2){trial.Clear();trial.Add(a.Lane);cost=(b.S-a.S)/network.Lanes[a.Lane].SpeedLimit;}
                    else if(a.Lane==b.Lane)
                    {
                        // Past it already: once round and back.
                        cost=double.PositiveInfinity;List<int> loop=null;foreach(int next in network.Lanes[a.Lane].Successors){double c=router.Find(next,b.Lane,trial);if(c<cost){cost=c;loop=new List<int>(trial);}}
                        if(loop==null)continue;trial.Clear();trial.Add(a.Lane);trial.AddRange(loop);cost+=(network.Lanes[a.Lane].Length-a.S-network.Lanes[b.Lane].Length+b.S)/network.Lanes[b.Lane].SpeedLimit;
                    }
                    else{cost=router.Find(a.Lane,b.Lane,trial);if(double.IsInfinity(cost))continue;cost-=a.S/network.Lanes[a.Lane].SpeedLimit+(network.Lanes[b.Lane].Length-b.S)/network.Lanes[b.Lane].SpeedLimit;}
                    // Prefers the side of the street where the place is, and avoids absurd detours when an adjacent start lane is reachable.
                    cost+=b.Off*.35+a.Off*(onFoot?.6:.8);if(cost>=best)continue;best=cost;startAt=a.S;endAt=b.S;lanes.Clear();lanes.AddRange(trial);
                }
            }
            if(lanes.Count==0)return false;
            BuildLine(startAt,endAt);return true;
        }
        // Locks the displayed navigation route and turn-by-turn cues to Autopilot's exact planned lane list.
        public bool FollowLanes(IReadOnlyList<int> planned,int fromIndex,double startAt,double endAt,int expectedGoalLane=-1)
        {
            if(!Active||walks||planned==null||fromIndex<0||fromIndex>=planned.Count)return false;
            int lastLane=planned[planned.Count-1];
            if(expectedGoalLane>=0&&lastLane!=expectedGoalLane)return false;
            if((network.Lanes[lastLane].PointAt(TrafficMath.Clamp(endAt,0,network.Lanes[lastLane].Length))-Goal).Length>420)return false;
            int count=planned.Count-fromIndex;
            if(lanes.Count==count)
            {
                bool same=true;
                for(int i=0;i<count;i++)if(lanes[i]!=planned[fromIndex+i]){same=false;break;}
                if(same)return false;
            }
            lanes.Clear();
            for(int i=fromIndex;i<planned.Count;i++)lanes.Add(planned[i]);
            BuildLine(startAt,endAt);return true;
        }
        private void BuildLine(double startAt,double endAt)
        {
            Line.Clear();along.Clear();turns.Clear();double s0=0,time=0;TrafficVector last=default;
            void Add(TrafficVector p){if(Line.Count>0){double d=(p-last).Length;if(d<.05)return;s0+=d;}Line.Add(p);along.Add(s0);last=p;}
            void Lead(RoadLane l,double a,double b){Add(l.PointAt(a));Add(l.PointAt(b));time+=Math.Max(0,b-a)/(l.SpeedLimit*.8);}
            double enter=TrafficMath.Clamp(startAt,0,network.Lanes[lanes[0]].Length);
            for(int i=0;i<lanes.Count;i++)
            {
                var l=network.Lanes[lanes[i]];bool end=i==lanes.Count-1;double to=end?TrafficMath.Clamp(endAt,0,l.Length):l.Length;
                bool change=!end&&(l.Left==lanes[i+1]||l.Right==lanes[i+1]);
                // The next lane beside this one is reached some way on.
                if(change)
                {
                    to=Math.Min(l.Length,enter+Math.Min(30,(l.Length-enter)*.4));
                    // Before the place itself, when it lies on this road: not past it over many lanes.
                    int more=0;for(int k=i;k+1<lanes.Count&&more>=0;k++){var one=network.Lanes[lanes[k]];more=one.Left==lanes[k+1]||one.Right==lanes[k+1]?more+1:-1;}
                    if(more>1)to=Math.Min(to,enter+Math.Max(0,endAt-enter)/(more+1));if(more>1){Lead(l,enter,to);enter=to;continue;}
                }
                if(l.IsConnector){var way=l.Turn==TurnKind.UTurn?Turn.Around:l.Turn==TurnKind.Left?Turn.Left:l.Turn==TurnKind.Right?Turn.Right:Turn.Straight;if(Math.Cos(l.EndDirection.Angle-l.StartDirection.Angle)<-.7)way=Turn.Around;if(way!=Turn.Straight)turns.Add((s0,way));}
                Add(l.PointAt(enter));for(int k=0;k<l.Points.Length;k++)if(l.Distances[k]>enter+.1&&l.Distances[k]<to-.1)Add(l.Points[k]);Add(l.PointAt(Math.Max(enter,to)));
                time+=Math.Max(0,to-enter)/(l.SpeedLimit*.8);enter=change?Math.Min(l.Length,to+Math.Min(14,(l.Length-to)*.6)):0;
            }
            if((Goal-last).Length<60)Add(Goal);
            Seconds=time;Left=s0;passed=0;away=0;Segment=0;Here=Line[0];Number++;Look();
        }
        private void Look()
        {
            Next=Turn.Arrive;NextIn=Left;foreach(var t in turns)if(t.At>passed-1){Next=t.Turn;NextIn=Math.Max(0,t.At-passed);return;}
        }
        // Once a frame or less often.
        public void Step(TrafficVector at,double heading,double speed,bool onFoot,double dt)
        {
            if(!Active)return;bool carried=Carried!=FootWays.Kind.Walk;if(walks!=onFoot&&!carried&&Ways!=null&&(wait-=dt)<=0){wait=1;if(!Reckon(at,heading,onFoot))Stop();return;}double reach=(Goal-at).Length;if(!carried&&reach<(onFoot?ArriveFoot:ArriveCar)){Arrived=true;Active=false;Line.Clear();turns.Clear();Number++;Next=Turn.None;return;}
            double best=double.PositiveInfinity,where=passed;int seg=Segment;var here=Here;
            for(int i=Math.Max(0,Segment-2);i+1<Line.Count&&along[i]<passed+90;i++)
            {
                var d=Line[i+1]-Line[i];double l=d.SquareLength;if(l<1e-9)continue;double t=TrafficMath.Clamp(TrafficVector.Dot(at-Line[i],d)/l,0,1);var p=Line[i]+d*t;double off=(p-at).Length;
                if(off<best-.01){best=off;where=along[i]+Math.Sqrt(l)*t;seg=i;here=p;}
            }
            double total=along.Count>0?along[along.Count-1]:0;
            bool wrong=best>OffRoute||!onFoot&&speed>3&&best<9&&seg+1<Line.Count&&TrafficVector.Dot((Line[seg+1]-Line[seg]).Normalized,TrafficVector.FromAngle(heading))<-.6;
            if(carried){away=0;if(best<(Carried==FootWays.Kind.Metro?120:OffRoute*2)&&where>=passed){passed=where;Segment=seg;Here=here;Left=Math.Max(0,total-passed);Time();}Look();return;}
            if(wrong)away+=dt;else{away=0;if(best<=OffRoute){double was=Left;passed=where;Segment=seg;Here=here;Left=Math.Max(0,total-passed);if(Legs.Count>0)Time();else if(was>1)Seconds*=Left/was;}}
            wait-=dt;if(away>1.2&&wait<=0){wait=2.5;Reckon(at,heading,onFoot);return;}Look();
        }
    }
    // The town from above as a picture, north up, for the small map and the large one.
    public static class TownPicture
    {
        public const double Metre=1.25;
        public static double X0=>SpatialCity.EdgeMinX-60;
        public static double Z0=>SpatialCity.EdgeMinZ-60;
        public static int Width=>(int)((SpatialCity.EdgeMaxX+60-X0)*Metre);
        public static int Height=>(int)(((SpatialCityHill.Here?SpatialCityHill.North+40:SpatialCity.EdgeMaxZ+60)-Z0)*Metre);
        // Red, green, blue for every point, from the lower left; opaque. Takes a moment, so not on the thread that draws.
        public static byte[] Paint()=>Paint(default,out _,out _);
        public static byte[] Paint(System.Threading.CancellationToken token,out int width,out int height)
        {
            int w=width=Width,h=height=Height;var p=new byte[w*h*4];
            void Dot(int x,int y,int r,int g,int b){int k=(y*w+x)*4;p[k]=(byte)r;p[k+1]=(byte)g;p[k+2]=(byte)b;p[k+3]=255;}
            var opts=new System.Threading.Tasks.ParallelOptions{CancellationToken=token};
            System.Threading.Tasks.Parallel.For(0,h,opts,y=>
            {
                token.ThrowIfCancellationRequested();
                double z=Z0+(y+.5)/Metre;for(int x=0;x<w;x++)
                {
                    double at=X0+(x+.5)/Metre,edge=SpatialCity.Curb(at,z,out _,out _);var block=SpatialCity.BlockAt(at,z);bool inside=block!=null&&at>block.X0-6&&at<block.X1+6&&z>block.Z0-6&&z<block.Z1+6;
                    if(edge>0){int s=edge<.7?-14:0;Dot(x,y,104+s,113+s,126+s);continue;}
                    if(inside&&edge>-block.Walk){Dot(x,y,60,66,75);continue;}
                    if(!inside){Dot(x,y,34,46,42);continue;}
                    switch(block.Use){case SpatialCity.District.Park:case SpatialCity.District.Garden:Dot(x,y,42,72,52);break;case SpatialCity.District.School:Dot(x,y,58,58,50);break;default:Dot(x,y,44,49,57);break;}
                }
            });
            foreach(var b in SpatialCityScenery.Buildings)
            {
                token.ThrowIfCancellationRequested();
                int x0=(int)((b.X0-X0)*Metre),x1=(int)((b.X1-X0)*Metre),y0=(int)((b.Z0-Z0)*Metre),y1=(int)((b.Z1-Z0)*Metre);int up=Math.Min(26,b.Floors*2);
                for(int y=Math.Max(0,y0);y<Math.Min(h,y1);y++)for(int x=Math.Max(0,x0);x<Math.Min(w,x1);x++){bool rim=x==x0||y==y0||x==x1-1||y==y1-1;Dot(x,y,rim?52:70+up,rim?57:75+up,rim?66:85+up);}
            }
            return p;
        }
    }
}
