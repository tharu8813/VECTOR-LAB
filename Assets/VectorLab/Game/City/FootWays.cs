using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The way through the city for somebody without a car: along the pavements and over the crosswalks, and if they like with
    // the buses and the underground, whichever way is there first, the waiting counted.
    public sealed class FootWays
    {
        public enum Kind { Walk, Bus, Metro }
        public sealed class Leg
        {
            public Kind Kind;
            // Points of the line, metres along it, and seconds: all of it, and the ride without the wait.
            public int First,Last;public double From,To,Seconds,Ride;
            // The bus line, or -1; the first and the last stop in the numbers of the line or of the underground.
            public int Line=-1,Board=-1,Off=-1;
            public int Stops;
        }
        // Seconds between the street and the platform, and what a change is worth to somebody, which is not counted as time.
        private const double Down=38,Bother=45;
        private readonly CityLife life;
        // The clock of the underground.
        public Func<double> MetroTime;
        private readonly List<SpatialCityEntrances.Entrance> exits=new List<SpatialCityEntrances.Entrance>();
        private readonly List<int> exitStop=new List<int>();
        private MetroTrack metro;private BusStops.Stop[] stops;private CityLife.Field[] fields;private TrafficVector[] places;
        public FootWays(CityLife life){this.life=life;}

        private void Ready()
        {
            if(stops==BusStops.All&&metro==MetroTrack.Current&&fields!=null)return;stops=BusStops.All;metro=MetroTrack.Current;exits.Clear();exitStop.Clear();
            if(metro!=null)foreach(var way in SpatialCityEntrances.Ways){int stop=metro.Stop(way.Station);if(stop<0)continue;foreach(var e in way.Exits){exits.Add(e);exitStop.Add(stop);}}
            places=new TrafficVector[stops.Length+exits.Count];fields=new CityLife.Field[places.Length];for(int i=0;i<stops.Length;i++)places[i]=stops[i].At(-.2,1.6);
            for(int i=0;i<exits.Count;i++){var p=exits[i].At(0,-.9f);places[stops.Length+i]=new TrafficVector(p.x,p.z);}
        }
        private CityLife.Field To(int i)=>fields[i]??=life.WalkTo(places[i],Far);
        // Farther than that nobody walks to a stop.
        private const double Far=1200,All=9000;
        // The line from here to there and its parts. False when there is no way on foot.
        public bool Find(TrafficVector from,TrafficVector goal,bool transit,List<TrafficVector> line,List<Leg> legs)
        {
            line.Clear();legs.Clear();var home=life.WalkTo(goal,All);if(home==null)return false;double pace=FootPlayer.Walk;double direct=life.WalkFar(from,home)/pace;
            if(transit){Ready();if(places.Length>0&&Ride(from,goal,home,direct,line,legs))return true;}
            line.Clear();legs.Clear();if(double.IsInfinity(direct))return false;return Walk(from,goal,home,line,legs);
        }
        private bool Walk(TrafficVector from,TrafficVector to,CityLife.Field field,List<TrafficVector> line,List<Leg> legs)
        {
            int first=Math.Max(0,line.Count-1);if(!life.WalkLine(from,to,field,line)||line.Count<2)return false;double far=0;for(int i=first+1;i<line.Count;i++)far+=(line[i]-line[i-1]).Length;
            legs.Add(new Leg{Kind=Kind.Walk,First=first,Last=line.Count-1,Seconds=far/FootPlayer.Walk,Ride=far/FootPlayer.Walk});return true;
        }
        private bool Ride(TrafficVector from,TrafficVector goal,CityLife.Field home,double direct,List<TrafficVector> line,List<Leg> legs)
        {
            int n=places.Length,b=stops.Length;double pace=FootPlayer.Walk;
            // Seconds until one is there, and what it feels like. Reached on foot or off a vehicle; from a vehicle one does not walk to where one could have ridden.
            var time=new double[n];var worth=new double[n];var before=new int[n];var how=new Leg[n];var done=new bool[n];
            for(int i=0;i<n;i++){before[i]=-1;time[i]=life.WalkFar(from,To(i))/pace;worth[i]=time[i];}
            double best=direct,bestWorth=direct;int last=-1;double now=MetroTime?.Invoke()??0;
            void Try(int at,int to,double when,double what,Leg leg){if(what>=worth[to]-1e-6||done[to])return;worth[to]=what;time[to]=when;before[to]=at;how[to]=leg;}
            for(;;)
            {
                int at=-1;double least=bestWorth;for(int i=0;i<n;i++)if(!done[i]&&worth[i]<least){least=worth[i];at=i;}if(at<0)break;done[at]=true;double t=time[at];
                double end=life.WalkFar(places[at],home)/pace;if(how[at]!=null&&worth[at]+end<bestWorth){bestWorth=worth[at]+end;best=t+end;last=at;}
                if(at<b)
                {
                    var stop=stops[at];foreach(int k in stop.Lines)
                    {
                        var l=BusStops.Lines[k];int from_=l.Index(stop),count=l.Stops.Count;double every=l.Length/CityLife.BusPace/2,wait=life.Due(l,from_,out _);if(double.IsInfinity(wait)||wait>1e8)wait=every;wait=Math.Max(0,wait);while(wait<t)wait+=every;wait-=t;
                        for(int j=1;j<count;j++){int to=(from_+j)%count;double ride=l.Between(from_,to)/CityLife.BusPace;Try(at,l.Stops[to].Id,t+wait+ride,worth[at]+wait+ride+Bother,new Leg{Kind=Kind.Bus,Line=k,Board=from_,Off=to,Stops=j,Seconds=wait+ride,Ride=ride});}
                    }
                }
                else
                {
                    int stop=exitStop[at-b],count=metro.Stops.Length;double since=metro.Since(stop,now+t+Down),wait=Down+(since<MetroLine.Shuts-3?0:metro.Round-since),ride=0;
                    for(int j=1;j<count;j++)
                    {
                        int one=(stop+j-1)%count,to=(stop+j)%count;ride+=metro.Run[one]+MetroLine.Stands;for(int e=0;e<exits.Count;e++)if(exitStop[e]==to)Try(at,b+e,t+wait+ride+Down,worth[at]+wait+ride+Down+Bother,new Leg{Kind=Kind.Metro,Board=stop,Off=to,Stops=j,Seconds=wait+ride+Down,Ride=ride+Down});
                    }
                }
                if(how[at]!=null)for(int i=0;i<n;i++){if(done[i]||i==at)continue;double w=life.WalkFar(places[at],To(i))/pace;if(w<400)Try(at,i,t+w,worth[at]+w,null);}
            }
            if(last<0)return false;var chain=new List<int>();for(int i=last;i>=0;i=before[i])chain.Insert(0,i);var here=from;
            for(int c=0;c<chain.Count;c++)
            {
                int i=chain[c];if(how[i]==null){if(!Walk(here,places[i],To(i),line,legs))return false;}else
                {
                    var leg=how[i];leg.First=line.Count-1;if(leg.Kind==Kind.Bus)Follow(BusStops.Lines[leg.Line],leg,line);else for(double s=0,l=Between(leg.Board,leg.Off);s<l;s+=10){var p=metro.At(metro.Mark[leg.Board]+s);line.Add(new TrafficVector(p.x,p.z));}
                    line.Add(places[i]);leg.Last=line.Count-1;legs.Add(leg);
                }
                here=places[i];
            }
            return Walk(here,goal,home,line,legs);
        }
        private double Between(int from,int to){double d=metro.Mark[to]-metro.Mark[from];return d<=0?d+metro.Length:d;}
        private static void Follow(BusStops.Line l,Leg leg,List<TrafficVector> line)
        {
            double at=l.At[leg.Board],end=at+l.Between(leg.Board,leg.Off);int n=l.Path.Count;
            for(int round=0;round<2;round++)for(int i=0;i<n;i++){double s=l.Along[i]+round*l.Length;if(s>at+.5&&s<end-.5)line.Add(l.Path[i]);}
        }
    }
    public sealed partial class CityLife
    {
        // The blocks one can walk to over the crossings: some lie between wide roads that nobody crosses.
        internal static bool[] Reached()
        {
            int n=SpatialCity.Blocks.Length;var next=new List<int>[n];for(int i=0;i<n;i++)next[i]=new List<int>();
            foreach(var b in SpatialCity.Blocks)for(int corner=0;corner<4;corner++)
            {
                var c=CrossingAt(b,corner);if(c==null)continue;foreach(bool x in new[]{false,true}){if(!c.Crossable(ArmOf(corner,x)))continue;Kerbs(c,corner,x,c.CrosswalkMiddle,out _,out var to);var o=SpatialCity.BlockAt(to.X,to.Z);if(o!=null&&o!=b){next[b.Id].Add(o.Id);next[o.Id].Add(b.Id);}}
            }
            bool[] best=new bool[n];int most=0;var seen=new bool[n];for(int i=0;i<n;i++)
            {
                if(seen[i])continue;var here=new List<int>{i};seen[i]=true;for(int k=0;k<here.Count;k++)foreach(int o in next[here[k]])if(!seen[o]){seen[o]=true;here.Add(o);}
                if(here.Count<=most)continue;most=here.Count;best=new bool[n];foreach(int k in here)best[k]=true;
            }
            return best;
        }
        // Ways to a place from every corner of the city; null when it lies beside no pavement.
        internal Field WalkTo(TrafficVector goal,double most)
        {
            var on=Pavement(goal);var b=SpatialCity.BlockAt(on.X,on.Z);return (on-goal).Length<70&&b!=null&&SideOf(b.Id,on,1e3,out int side)?Lay(on,b.Id,side,most):null;
        }
        private static bool Stood(TrafficVector p,out TrafficVector on,out int block,out int side)
        {on=Pavement(p);side=block=-1;var b=SpatialCity.BlockAt(on.X,on.Z);if(b==null||(on-p).Length>120||!SideOf(b.Id,on,1e3,out side))return false;block=b.Id;return true;}
        internal double WalkFar(TrafficVector from,Field f)
        {
            if(f==null||!Stood(from,out var on,out int block,out int side))return double.PositiveInfinity;double more=(on-from).Length;
            if(block==f.Block&&side==f.Side)return more+(Line(block,side,on,.5)-Line(block,side,f.At,.5)).Length;
            return more+Math.Min((CornerPoint(block,side,.5)-on).Length+f.Far[block*4+side],(CornerPoint(block,(side+1)%4,.5)-on).Length+f.Far[block*4+(side+1)%4]);
        }
        internal bool WalkLine(TrafficVector from,TrafficVector to,Field f,List<TrafficVector> line)
        {
            void Add(TrafficVector p){if(line.Count==0||(line[line.Count-1]-p).Length>.3)line.Add(p);}
            if(f==null||!Stood(from,out var on,out int block,out int side))return false;Add(from);Add(Line(block,side,on,.5));
            if(block!=f.Block||side!=f.Side)
            {
                int a=block*4+side,c=block*4+(side+1)%4;double da=(CornerPoint(block,side,.5)-on).Length+f.Far[a],dc=(CornerPoint(block,(side+1)%4,.5)-on).Length+f.Far[c];int k=da<=dc?a:c;if(double.IsInfinity(f.Far[k]))return false;Add(CornerPoint(k/4,k%4,.5));
                for(int guard=0;f.Next[k]>=0&&guard<400;guard++)
                {
                    int next=f.Next[k];if(next/4!=k/4)foreach(var (o,_,x) in over[k]){if(o!=next)continue;var cross=CrossingAt(SpatialCity.Blocks[k/4],k%4);Kerbs(cross,k%4,x,cross.CrosswalkMiddle,out var p,out var q);Add(p);Add(q);break;}
                    k=next;Add(CornerPoint(k/4,k%4,.5));
                }
            }
            Add(Line(f.Block,f.Side,f.At,.5));if((to-line[line.Count-1]).Length>.3)line.Add(to);return line.Count>1;
        }
    }
}
