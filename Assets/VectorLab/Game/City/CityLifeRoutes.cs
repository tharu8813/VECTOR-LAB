using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The way on foot from any corner of the town to a door, over the crossings; and the paths through the parks.
    public sealed partial class CityLife
    {
        // How far every corner of every block is from one place, and which corner comes next on the way there.
        internal sealed class Field{public int Block,Side;public TrafficVector At;public double[] Far;public int[] Next;}
        private List<(int To,double Cost,bool OverX,bool Back)>[] over;
        // The same crossings from where they arrive. Where a street ends at a longer block the crossing lies before the middle of its side:
        // whoever comes over it goes on to a corner of that block, and from there goes "Back" over the crossing of the other side.
        private List<(int From,double Cost)>[] into;
        private static int SignX(int corner)=>corner==1||corner==2?-1:1;
        private static int SignZ(int corner)=>corner>=2?-1:1;
        private static SpatialCity.Crossing CrossingAt(SpatialCity.Block b,int corner)=>SpatialCity.CrossingAt(SignX(corner)<0?b.I1:b.I0,SignZ(corner)<0?b.J1:b.J0);
        private static int ArmOf(int corner,bool overX)=>overX?SignZ(corner)>0?1:3:SignX(corner)>0?0:2;
        // From kerb to kerb; around the rounded corner it lies further back.
        private static void Kerbs(SpatialCity.Crossing c,int corner,bool overX,double middle,out TrafficVector from,out TrafficVector to)
        {
            int sx=SignX(corner),sz=SignZ(corner);double hx=c.HalfX+.55,hz=c.HalfZ+.55;from=overX?new TrafficVector(c.X+sx*hx,c.Z+sz*middle):new TrafficVector(c.X+sx*middle,c.Z+sz*hz);to=overX?new TrafficVector(c.X-sx*hx,from.Z):new TrafficVector(from.X,c.Z-sz*hz);
            if(SpatialCity.BlockAt(to.X,to.Z)==null)return;var back=overX?new TrafficVector(sx*.1,0):new TrafficVector(0,sz*.1);
            while(SpatialCity.Curb(from.X,from.Z,out _,out _)>-.45)from+=back;while(SpatialCity.Curb(to.X,to.Z,out _,out _)>-.45)to-=back;
        }
        // The two goals that take somebody over the street.
        private static void Cross(List<Goal> path,SpatialCity.Crossing c,Crosswalk at,bool overX,TrafficVector from,TrafficVector to)
        {path.Add(new Goal{P=from,Gate=true,At=c,Along=!overX,Over=at,Bay=SpatialCity.Bay(overX?c.AlongZ:c.AlongX)});path.Add(new Goal{P=to,OnRoad=true});}
        private void LayRoutes()
        {
            over=new List<(int,double,bool,bool)>[SpatialCity.Blocks.Length*4];into=new List<(int,double)>[over.Length];for(int i=0;i<into.Length;i++)into[i]=new List<(int,double)>(2);
            foreach(var b in SpatialCity.Blocks)for(int corner=0;corner<4;corner++)
            {
                var list=over[b.Id*4+corner]=new List<(int,double,bool,bool)>(2);var c=CrossingAt(b,corner);if(c==null)continue;
                foreach(bool x in new[]{false,true})
                {
                    if(CrosswalkAt(c,ArmOf(corner,x))==null)continue;Kerbs(c,corner,x,c.CrosswalkMiddle,out var from,out var to);var other=SpatialCity.BlockAt(to.X,to.Z);if(other==null||other==b)continue;
                    // The corner of the other side that lies next to this crossing.
                    int next=x?corner==0?1:corner==1?0:corner==2?3:2:corner==0?3:corner==1?2:corner==2?1:0;
                    list.Add((other.Id*4+next,(to-from).Length+(CornerPoint(b.Id,corner,.5)-from).Length+(CornerPoint(other.Id,next,.5)-to).Length+(c.Signalled?16:8),x,false));into[other.Id*4+next].Add((b.Id*4+corner,list[list.Count-1].Item2));
                }
            }
            for(int k=0;k<over.Length;k++)foreach(var (to,cost,x,back) in over[k].ToArray()){if(back||over[to].Exists(o=>o.To==k))continue;over[to].Add((k,cost,x,true));into[k].Add((to,cost));}
        }
        // The crossing that leads from one corner to another, from kerb to kerb.
        private void Over_(int k,(int To,double Cost,bool OverX,bool Back) way,double shift,out SpatialCity.Crossing c,out Crosswalk at,out TrafficVector from,out TrafficVector to)
        {
            int own=way.Back?way.To:k;c=CrossingAt(SpatialCity.Blocks[own/4],own%4);at=CrosswalkAt(c,ArmOf(own%4,way.OverX));Kerbs(c,own%4,way.OverX,c.CrosswalkMiddle+shift,out from,out to);if(way.Back)(from,to)=(to,from);
        }
        // Which side of the block a place belongs to: side 0 runs from corner 0 to corner 1.
        private static bool SideOf(int block,TrafficVector at,double most,out int side)
        {
            side=-1;double best=most;for(int c=0;c<4;c++)
            {
                var a=CornerPoint(block,c,.5);var to=CornerPoint(block,(c+1)%4,.5)-a;double l=to.Length;if(l<4)continue;var w=to*(1/l);double s=TrafficVector.Dot(at-a,w),off=Math.Abs(TrafficVector.Cross(w,at-a));
                if(s<-.5||s>l+.5||off>=best)continue;best=off;side=c;
            }
            return side>=0;
        }
        // The place on the line somebody walks along that side which lies before a door.
        private static TrafficVector Line(int block,int side,TrafficVector at,double wide)
        {
            var a=CornerPoint(block,side,wide);var to=CornerPoint(block,(side+1)%4,wide)-a;double l=to.Length;var w=to*(1/l);return a+w*TrafficMath.Clamp(TrafficVector.Dot(at-a,w),0,l);
        }
        internal Field Lay(TrafficVector at,int block,int side,double most=900)
        {
            int n=over.Length;var f=new Field{Block=block,Side=side,At=at,Far=new double[n],Next=new int[n]};for(int i=0;i<n;i++){f.Far[i]=double.PositiveInfinity;f.Next[i]=-1;}
            var queue=new Queue<int>();foreach(int c in new[]{side,(side+1)%4}){f.Far[block*4+c]=(CornerPoint(block,c,.5)-Line(block,side,at,.5)).Length;queue.Enqueue(block*4+c);}
            while(queue.Count>0)
            {
                int k=queue.Dequeue(),b=k/4,c=k%4;double d=f.Far[k];
                void Try(int from,double cost){if(d+cost>=f.Far[from]-1e-6||d+cost>most)return;f.Far[from]=d+cost;f.Next[from]=k;queue.Enqueue(from);}
                foreach(int way in new[]{1,3}){int q=(c+way)%4;Try(b*4+q,(CornerPoint(b,q,.5)-CornerPoint(b,c,.5)).Length);}
                foreach(var (from,cost) in into[k])Try(from,cost);
            }
            return f;
        }
        // Goals from one corner to the pavement before the place.
        private void Toward(Person p,List<Goal> path,int block,int corner,Field f)
        {
            int k=block*4+corner;for(int guard=0;f.Next[k]>=0&&guard<80;guard++)
            {
                int to=f.Next[k];
                // Through the park or between the houses rather than round them.
                if(to/4==k/4&&(p.Bike==null||!p.Bike.On)&&GreenOf(k/4) is Green g)
                {
                    int end=to;while(f.Next[end]>=0&&f.Next[end]/4==end/4)end=f.Next[end];bool last=f.Next[end]<0;
                    if((end!=to||last)&&Across(p,g,CornerPoint(k/4,k%4,p.Side),last?Line(f.Block,f.Side,f.At,p.Side):CornerPoint(end/4,end%4,p.Side),path)){if(last)return;k=end;continue;}
                }
                if(to/4!=k/4)foreach(var way in over[k])
                {
                    if(way.To!=to)continue;Over_(k,way,days.Range(-1.3,1.3),out var c,out var walk,out var from,out var at);Cross(path,c,walk,way.OverX,from,at);break;
                }
                path.Add(new Goal{P=CornerPoint(to/4,to%4,p.Side)});k=to;
            }
            path.Add(new Goal{P=Line(f.Block,f.Side,f.At,p.Side)});
        }
        // The same from anywhere along one side of a block. False when there is no way.
        private bool Toward(Person p,List<Goal> path,int block,int side,TrafficVector from,Field f)
        {
            if(block==f.Block&&side==f.Side){path.Add(new Goal{P=Line(block,side,f.At,p.Side)});return true;}
            int best=-1;double least=double.PositiveInfinity;foreach(int c in new[]{side,(side+1)%4}){double d=(CornerPoint(block,c,.5)-from).Length+f.Far[block*4+c];if(d<least){least=d;best=c;}}
            if(best<0)return false;path.Add(new Goal{P=CornerPoint(block,best,p.Side)});Toward(p,path,block,best,f);return true;
        }
        // Back to walking about, from wherever they are.
        private void Settle(Person p)
        {
            p.Path.Clear();p.On=null;var on=Pavement(p.Position);var b=SpatialCity.BlockAt(on.X,on.Z);if(b==null||!SideOf(b.Id,on,1e3,out int side)){if((p.Position-You).Length>Seen)Set(p);else p.Path.Add(new Goal{P=on,OnRoad=true});return;}
            p.From=-1;p.Block=b.Id;bool up=days.Next()<.5;p.Corner=up?(side+1)%4:side;p.Way=up?1:3;if((on-p.Position).Length>.5)p.Path.Add(new Goal{P=on,OnRoad=true});p.Path.Add(new Goal{P=Line(b.Id,side,on,p.Side)});p.Path.Add(new Goal{P=CornerPoint(b.Id,p.Corner,p.Side)});
        }

        // ---- Parks ----

        private sealed class Green{public SpatialCity.Block Block;public volatile Walkable Land;public readonly Field[] Mids=new Field[4];public readonly List<SpatialCityPlaces.Place> Benches=new List<SpatialCityPlaces.Place>();public bool Whole=>Block.Use==SpatialCity.District.Park;}
        private readonly List<Green> greens=new List<Green>();
        private static TrafficVector Middle(SpatialCity.Block b)=>new TrafficVector((b.X0+b.X1)*.5,(b.Z0+b.Z1)*.5);
        private void LayGreens()
        {
            foreach(var b in SpatialCity.Blocks)
            {
                if(b.Use!=SpatialCity.District.Park&&b.Use!=SpatialCity.District.Garden&&b.Use!=SpatialCity.District.Estate)continue;var g=new Green{Block=b};greens.Add(g);var m=Middle(b);
                foreach(var q in SpatialCityPlaces.All)
                {
                    if(q.Block!=b.Id||q.Kind!=SpatialCityPlaces.Kind.Bench)continue;double dx=Math.Abs(q.At.x-m.X),dz=Math.Abs(q.At.z-m.Z);if(q.At.x<b.X0+b.Walk||q.At.x>b.X1-b.Walk||q.At.z<b.Z0+b.Walk||q.At.z>b.Z1-b.Walk)continue;
                    if(dx>8||dz>8)g.Benches.Add(q);
                }
            }
        }
        private Field Mid(Green g,int side)
        {
            if(g.Mids[side]==null){var a=CornerPoint(g.Block.Id,side,.5);var b=CornerPoint(g.Block.Id,(side+1)%4,.5);var m=Middle(g.Block);var w=(b-a).Normalized;g.Mids[side]=Lay(a+w*TrafficVector.Dot(m-a,w),g.Block.Id,side);}
            return g.Mids[side];
        }
        private Green GreenOf(int block){foreach(var g in greens)if(g.Block.Id==block)return g;return null;}
    }
}
