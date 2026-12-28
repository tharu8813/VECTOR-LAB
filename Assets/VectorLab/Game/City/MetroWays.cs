using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // One storey of a station as its passengers know it: where there is room to walk, the way from one place to another, and the
    // places where one does something. All of it comes from the room itself, in its own metres.
    public sealed class MetroWays
    {
        public sealed class Place
        {
            public ShopRooms.Use What;public int Arg,Point=-1;
            // The shop it belongs to, -1 for none. Where one stands, the way one looks there, and the seat itself.
            public int Stall=-1;public double X,Z,Face,SeatX,SeatZ;public bool Sits;public object By;
        }
        public const double Room=.26;
        private const double G=.2,Low=-3.2;
        public readonly List<Place> Places=new List<Place>();
        public readonly float Wide,Deep;
        private readonly int nx,nz;private readonly double z0;private readonly bool[] open;private readonly float[] price;
        public MetroWays(SpatialCityVenues.Site site,int level)
        {
            var hall=site.Halls[level];var plan=hall.Fill(true);Wide=site.WideAt(level);Deep=site.HallDeep;z0=level==0?Low:0;double end=level==0?Deep:Deep-MetroLine.Edge;nx=(int)(Wide/G)+1;nz=(int)((end-z0)/G)+1;open=new bool[nx*nz];price=new float[nx*nz];
            for(int k=0;k<nz;k++)for(int i=0;i<nx;i++)
            {
                double x=i*G,z=z0+k*G;bool ok=x>.3&&x<Wide-.3&&z<end-(level==0||!MetroLine.Tracked(site.Number,level,false)?.3:.55);
                // The passage and the wide way out of it; the well of the stairs; the line of the gates, which one only passes in a lane.
                if(level==0){if(z<.32)ok&=z>-2.95&&(z<-.32?x>3&&x<SpatialCityEntrances.OpenTo-.4:x>SpatialCityEntrances.OpenFrom+.32&&x<SpatialCityEntrances.OpenTo-.32);if(z>0&&Math.Abs(x-ShopRooms.GateX)<ShopRooms.GateLong+Room)ok=false;}else ok&=z>(MetroLine.Tracked(site.Number,level,true)?.55:.3);
                if(x<ShopRooms.StairWide+.06+Room&&z>ShopRooms.StairFrom-.06-Room&&z<ShopRooms.StairFrom+ShopRooms.StairLong+.06+Room)ok=false;open[i+k*nx]=ok;
            }
            foreach(var b in plan.Blocks)
            {
                if(b.Y0>1.75f||b.Y1<.15f)continue;for(int k=Math.Max(0,(int)((b.Z0-Room-z0)/G));k<=Math.Min(nz-1,(int)((b.Z1+Room-z0)/G)+1);k++)for(int i=Math.Max(0,(int)((b.X0-Room)/G));i<=Math.Min(nx-1,(int)((b.X1+Room)/G)+1);i++)
                {double x=i*G,z=z0+k*G,dx=x-Math.Max(b.X0,Math.Min(b.X1,x)),dz=z-Math.Max(b.Z0,Math.Min(b.Z1,z));if(dx*dx+dz*dz<Room*Room)open[i+k*nx]=false;}
            }
            // Nobody likes to brush along a wall.
            for(int k=0;k<nz;k++)for(int i=0;i<nx;i++){float near=0;for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++){int x=i+a,z=k+b;if(x<0||z<0||x>=nx||z>=nz||!open[x+z*nx])near=Math.Max(near,Math.Max(Math.Abs(a),Math.Abs(b))<=1?.9f:.35f);}price[i+k*nx]=near;}
            float half=(SpatialCityEntrances.OpenTo+Wide)*.5f;int n=0;foreach(var p in plan.Points)
            {
                var place=new Place{What=p.What,Arg=p.Arg,Point=n++,X=p.At.x,Z=p.At.z,Face=Math.Atan2(p.Way.z,p.Way.x)};if(level==0){if(p.At.x>ShopRooms.StallsFrom&&p.At.z>8.7f)place.Stall=ShopRooms.StallAt(p.At.x,Math.Max(p.At.z,ShopRooms.StallFront));if(p.What==ShopRooms.Use.Toilet||p.What==ShopRooms.Use.Sink)place.Arg=p.At.x<half?0:1;}
                switch(p.What)
                {
                    case ShopRooms.Use.Seat:if(!Stand(place,p))continue;break;
                    case ShopRooms.Use.Table:case ShopRooms.Use.Staff:case ShopRooms.Use.GateIn:case ShopRooms.Use.GateOut:case ShopRooms.Use.Train:continue;
                    // Close enough to touch it.
                    case ShopRooms.Use.TicketMachine:case ShopRooms.Use.TopUp:place.X+=p.Way.x*.16;place.Z+=p.Way.z*.16;break;
                }
                Places.Add(place);
            }
            if(level>0)return;const double into=Math.PI/2;
            // Before the clerks of the shops, and before the maps on the wall.
            void Add(ShopRooms.Use what,double x,double z,double face,int stall,int arg=0)=>Places.Add(new Place{What=what,X=x,Z=z,Face=face,Stall=stall,Arg=arg});
            Add(ShopRooms.Use.Checkout,32.7,12.05,into,1);Add(ShopRooms.Use.Checkout,34.86,12.4,into,2);Add(ShopRooms.Use.Checkout,39.04,12.4,into,3);foreach(double x in new[]{16.4,17.0,17.6})Add(ShopRooms.Use.Board,x,Deep-1.15,into,-1);
        }
        // Before a bench one turns round and sits down; to a chair at a table one comes from the side.
        private bool Stand(Place place,in ShopRooms.Point p)
        {
            place.Sits=true;place.SeatX=p.At.x;place.SeatZ=p.At.z;foreach(var (a,b) in new[]{(.55,0.0),(0.0,.55),(0.0,-.55),(-.6,0.0),(.4,.5),(.4,-.5)}){double x=p.At.x+p.Way.x*a-p.Way.z*b,z=p.At.z+p.Way.z*a+p.Way.x*b;if(!Free(x,z))continue;place.X=x;place.Z=z;return true;}
            return false;
        }
        private int Cell(double x,double z){int i=(int)Math.Round(x/G),k=(int)Math.Round((z-z0)/G);return i<0||k<0||i>=nx||k>=nz?-1:i+k*nx;}
        public bool Free(double x,double z){int c=Cell(x,z);return c>=0&&open[c];}
        // Straight from one place to the other without touching anything?
        public bool Clear(double x0,double z0_,double x1,double z1){double dx=x1-x0,dz=z1-z0_,l=Math.Sqrt(dx*dx+dz*dz);int n=(int)(l/.1)+1;for(int i=0;i<=n;i++)if(!Free(x0+dx*i/n,z0_+dz*i/n))return false;return true;}
        private int Near(double x,double z)
        {
            int at=Cell(x,z);if(at>=0&&open[at])return at;int best=-1,i0=(int)Math.Round(x/G),k0=(int)Math.Round((z-z0)/G);double most=1.3;
            for(int k=Math.Max(0,k0-6);k<=Math.Min(nz-1,k0+6);k++)for(int i=Math.Max(0,i0-6);i<=Math.Min(nx-1,i0+6);i++){if(!open[i+k*nx])continue;double dx=i*G-x,dz=z0+k*G-z,d=Math.Sqrt(dx*dx+dz*dz);if(d<most){most=d;best=i+k*nx;}}return best;
        }
        // ---- The shortest way ----

        private float[] cost;private int[] back,mark;private int turn;
        private readonly List<(float F,int C)> heap=new List<(float,int)>();private readonly List<int> cells=new List<int>();
        private void Push(float f,int c){heap.Add((f,c));int i=heap.Count-1;while(i>0){int up=(i-1)/2;if(heap[up].F<=heap[i].F)break;(heap[up],heap[i])=(heap[i],heap[up]);i=up;}}
        private int Pop(){int top=heap[0].C;int last=heap.Count-1;heap[0]=heap[last];heap.RemoveAt(last);int i=0;while(true){int l=i*2+1,s=i;if(l<last&&heap[l].F<heap[s].F)s=l;if(l+1<last&&heap[l+1].F<heap[s].F)s=l+1;if(s==i)return top;(heap[s],heap[i])=(heap[i],heap[s]);i=s;}}
        // Only the bends of it, without the place where one is; false when there is none. Everybody cuts the corners a little differently.
        public bool Route(double x0,double z0_,double x1,double z1,double lean,List<(double X,double Z)> into)
        {
            into.Clear();int from=Near(x0,z0_),goal=Near(x1,z1);if(from<0||goal<0)return false;if(cost==null){cost=new float[nx*nz];back=new int[nx*nz];mark=new int[nx*nz];}
            if(Free(x0,z0_)&&Free(x1,z1)&&Clear(x0,z0_,x1,z1)){into.Add((x1,z1));return true;}
            turn++;heap.Clear();mark[from]=turn;cost[from]=0;back[from]=-1;Push(0,from);int gx=goal%nx,gz=goal/nx;bool found=from==goal;while(heap.Count>0&&!found)
            {
                int c=Pop();if(c==goal){found=true;break;}int x=c%nx,z=c/nx;float so=cost[c];
                for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++)
                {
                    int q=x+a,w=z+b;if(a==0&&b==0||q<0||w<0||q>=nx||w>=nz)continue;int n=q+w*nx;if(!open[n]||a!=0&&b!=0&&(!open[q+z*nx]||!open[x+w*nx]))continue;
                    float next=so+(a!=0&&b!=0?1.414f:1)*(1+price[n]);if(mark[n]==turn&&next>=cost[n]-1e-4f)continue;mark[n]=turn;cost[n]=next;back[n]=c;float dx=Math.Abs(q-gx),dz=Math.Abs(w-gz);Push(next+Math.Max(dx,dz)+.414f*Math.Min(dx,dz),n);
                }
            }
            if(!found)return false;cells.Clear();for(int c=goal;c>=0;c=back[c])cells.Add(c);cells.Reverse();
            // As far ahead as one can see.
            double px=x0,pz=z0_;int at=0;if(!Free(x0,z0_)){px=from%nx*G;pz=z0+from/nx*G;into.Add((px,pz));}
            while(at<cells.Count-1)
            {
                int far=at+1;for(int k=cells.Count-1;k>at+1;k=at+(k-at)*3/4)if(Clear(px,pz,cells[k]%nx*G,z0+cells[k]/nx*G)){far=k;break;}
                double x=cells[far]%nx*G,z=z0+cells[far]/nx*G,dx=x-px,dz=z-pz,l=Math.Sqrt(dx*dx+dz*dz);if(far<cells.Count-1&&l>.5&&lean!=0){double sx=x-dz/l*lean,sz=z+dx/l*lean;int beyond=Math.Min(cells.Count-1,far+1);if(Free(sx,sz)&&Clear(px,pz,sx,sz)&&Clear(sx,sz,cells[beyond]%nx*G,z0+cells[beyond]/nx*G)){x=sx;z=sz;}}
                into.Add((x,z));px=x;pz=z;at=far;
            }
            if(into.Count==0||Math.Abs(px-x1)>.02||Math.Abs(pz-z1)>.02)into.Add((x1,z1));return true;
        }
    }
}
