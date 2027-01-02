using System;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Where people of the town and the player have something to do: doors of shops, benches,
    // vending machines and the workshops beside the petrol stations.
    public static class SpatialCityPlaces
    {
        public enum Kind { Shop, Bench, Vending, Workshop }
        public sealed class Place
        {
            public int Id;
            public Kind Kind;
            // Where somebody stands to use it, and the way they look then. For a bench: before it, looking away from it.
            public Vector3 At,Way;
            // On the seat of a bench or a step inside the door.
            public Vector3 In;
            // What a shop sells, in the numbers of SpatialCityScenery.Interior, and its sign.
            public int Goods,Sign;
            // The door of a shop: the middle of it, where it hangs, how wide, and whether it hangs on the right seen from outside.
            public Vector3 Door,Hinge;
            public float Wide;
            public bool Mirrored;
            // Colour of its frame, a place in Storefront.png.
            public int Frame;
            public int Block;
            // The room behind the door and the house it is in.
            public SpatialCityScenery.ShopSpace Room;
            public SpatialCityScenery.Building House;
        }
        private static List<Place> all;
        public static IReadOnlyList<Place> All=>Volatile.Read(ref all)??TownLock.Once(ref all,SpatialCityScenery.CreatePlaces);
        private static Dictionary<int,List<Place>> cells;
        private const float Cell=24;
        internal static void Forget(){all=null;cells=null;}
        private static Dictionary<int,List<Place>> Sorted()
        {
            var sorted=new Dictionary<int,List<Place>>();foreach(var p in All){int k=Key(p.At.x,p.At.z);if(!sorted.TryGetValue(k,out var list))sorted.Add(k,list=new List<Place>());list.Add(p);}return sorted;
        }
        private static int Key(double x,double z)=>(int)Math.Floor(x/Cell)+10000*(int)Math.Floor(z/Cell);
        // The nearest one within reach of somebody; workshops are asked for by cars.
        public static Place Near(double x,double z,double reach,Predicate<Place> which=null)
        {
            var sorted=Volatile.Read(ref cells)??TownLock.Once(ref cells,Sorted);
            Place found=null;double best=reach*reach;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(sorted.TryGetValue(Key(x+i*Cell,z+j*Cell),out var list))foreach(var p in list)
            {double dx=p.At.x-x,dz=p.At.z-z,d=dx*dx+dz*dz;if(d<best&&(which==null||which(p))){best=d;found=p;}}
            return found;
        }
    }

    public static partial class SpatialCityScenery
    {
        private static List<(float X,float Z,float S,bool AlongZ)> seats;
        private static List<(Vector3 At,int Side,int Look)> machines;
        public const float MachineHalf=.5f,MachineDeep=.62f,MachineTall=1.83f;
        // Half of the door that opens; beside it the glass stands still.
        private static float LeafHalf(float third)=>Math.Min(.5f,third*.5f-.06f);
        // Narrow shops stand in one house and wide ones in the next.
        private static float ShopWide(Building h,int side){int k=(h.Seed/7+side*3)%6;return k==0?4.3f:k==1?4.9f:k==2?5.6f:k==3?6.4f:k==4?7.4f:8.8f;}
        private static (int Count,float Plane,float From,float Wide) Front(Building h,int side)
        {
            float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1;int count=Math.Max(1,(int)Math.Round((a1-a0)/ShopWide(h,side)));
            return (count,plane,a0,(a1-a0)/count);
        }
        // How much of a stretch of a front has another house right before it.
        private static float Hidden(Building h,int side,float from,float to,Dictionary<(int,int),List<Building>> grid=null)
        {
            const float gap=1.7f;float x0=side==0?h.X0-gap:side==1?h.X1:from,x1=side==0?h.X0:side==1?h.X1+gap:to,z0=side==2?h.Z0-gap:side==3?h.Z1:from,z1=side==2?h.Z0:side==3?h.Z1+gap:to,most=0;
            if(grid!=null)
            {
                const float cell=64;int cx0=(int)Math.Floor(x0/cell),cx1=(int)Math.Floor(x1/cell),cz0=(int)Math.Floor(z0/cell),cz1=(int)Math.Floor(z1/cell);
                for(int cx=cx0;cx<=cx1;cx++)for(int cz=cz0;cz<=cz1;cz++)if(grid.TryGetValue((cx,cz),out var list))foreach(var o in list)
                    if(o!=h&&o.Solid&&o.From==0&&o.X1>x0+.02f&&o.X0<x1-.02f&&o.Z1>z0+.02f&&o.Z0<z1-.02f)most=Math.Max(most,side<2?Math.Min(o.Z1,to)-Math.Max(o.Z0,from):Math.Min(o.X1,to)-Math.Max(o.X0,from));
                return most;
            }
            foreach(var o in houses)if(o!=h&&o.Solid&&o.From==0&&o.X1>x0+.02f&&o.X0<x1-.02f&&o.Z1>z0+.02f&&o.Z0<z1-.02f)most=Math.Max(most,side<2?Math.Min(o.Z1,to)-Math.Max(o.Z0,from):Math.Min(o.X1,to)-Math.Max(o.X0,from));return most;
        }
        // No shops towards a wall: such a front stays plain.
        private static void CloseFronts()
        {
            // The wall round a school is one too, and the one round a place to drive through.
            var grounds=new List<(float X0,float X1,float Z0,float Z1)>();foreach(var c in SpatialCitySchools.Lay())grounds.Add((c.X0,c.X1,c.Z0,c.Z1));foreach(var h in houses)if(h.Venue!=null&&h.Venue.Sort==SpatialCityVenues.Sort.Burger)grounds.Add((h.Venue.GX0,h.Venue.GX1,h.Venue.GZ0,h.Venue.GZ1));float Walled(Building h,int side,float a,float b)
            {
                const float gap=1.7f;float at=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,most=0;foreach(var c in grounds)
                {float near=side==0?at-c.X1:side==1?c.X0-at:side==2?at-c.Z1:c.Z0-at;if(near>-.1f&&near<gap)most=Math.Max(most,Math.Min(b,side<2?c.Z1:c.X1)-Math.Max(a,side<2?c.Z0:c.X0));}return most;
            }
            const float cell=64;var grid=new Dictionary<(int,int),List<Building>>();
            foreach(var o in houses)if(o.Solid&&o.From==0)
            {
                int cx0=(int)Math.Floor(o.X0/cell),cx1=(int)Math.Floor(o.X1/cell),cz0=(int)Math.Floor(o.Z0/cell),cz1=(int)Math.Floor(o.Z1/cell);
                for(int cx=cx0;cx<=cx1;cx++)for(int cz=cz0;cz<=cz1;cz++){if(!grid.TryGetValue((cx,cz),out var list))grid.Add((cx,cz),list=new List<Building>());list.Add(o);}
            }
            foreach(var h in houses)for(int side=0;side<4;side++){if((h.Shops>>side&1)==0)continue;float a=side<2?h.Z0:h.X0,b=side<2?h.Z1:h.X1;if(Math.Max(Hidden(h,side,a,b,grid),Walled(h,side,a,b))>(b-a)*.5f)h.Shops&=~(1<<side);}
        }
        private static Vector3 On(int side,float plane,float along,float out_,float y){float p=plane+(side%2==0?-out_:out_);return side<2?new Vector3(p,y,along):new Vector3(along,y,p);}
        // Drinks for a coin, against the pier between two shops whose doors are elsewhere. After everything else, so that numbers of solids stay.
        private static void Machines()
        {
            machines=new List<(Vector3,int,int)>();
            foreach(var h in houses)for(int side=0;side<4;side++)
            {
                if(!h.Solid||(h.Shops>>side&1)==0)continue;var (count,plane,from,wide)=Front(h,side);
                for(int s=1;s<count;s++)
                {
                    // Not beside a door, and only at every fifth place or so.
                    if(!DoorLeft(h,side,s-1)||DoorLeft(h,side,s)||new Dice(h.Seed*19+side*7+s).Next()>.42f)continue;
                    var at=On(side,plane,from+s*wide,.06f+MachineDeep*.5f,Base);var ahead=On(side,plane,from+s*wide,1.6f,Base);
                    if(SpatialCityStation.Of(at.x,at.z,2)>=0||SpatialCity.Curb(ahead.x,ahead.z,out _,out _)>-.6)continue;
                    machines.Add((at,side,machines.Count));float hx=side<2?MachineDeep*.5f:MachineHalf,hz=side<2?MachineHalf:MachineDeep*.5f;
                    poles.Add(new StaticBoxContact(new Vector3(at.x-hx,-.5f,at.z-hz),new Vector3(at.x+hx,Base+MachineTall,at.z+hz)));break;
                }
            }
        }
        private static void DrawMachines(Func<Part,float,float,MapBuilder> on)
        {
            foreach(var (at,side,look) in machines)
            {
                float plane=side<2?at.x:at.z,along=side<2?at.z:at.x;
                void Block(Part part,float d0,float d1,float a0,float a1,float y0,float y1)
                {var p=On(side,plane,along+a0,d0,Base+y0);var q=On(side,plane,along+a1,d1,Base+y1);on(part,at.x,at.z).Box(Math.Min(p.x,q.x),Math.Max(p.x,q.x),p.y,q.y,Math.Min(p.z,q.z),Math.Max(p.z,q.z),true);}
                const float f=MachineDeep*.5f,w=MachineHalf;var paint=look%3==0?Part.Red:look%3==1?Part.Panel:Part.Trim;
                Block(paint,-f,f,-w,w,-.02f,MachineTall);Block(Part.Dark,f,f+.003f,-w,w,-.02f,.07f);
                // The window with three rows of tins before a lit back, the slot for money and the flap below.
                Block(Part.Dark,f,f+.004f,-w+.06f,w-.06f,.78f,1.72f);
                for(int r=0;r<3;r++)
                {
                    float y=.86f+r*.29f;Block(Part.Lamp,f+.004f,f+.010f,-w+.09f,w-.09f,y+.205f,y+.225f);Block(Part.Metal,f+.004f,f+.05f,-w+.08f,w-.08f,y-.02f,y);
                    for(int k=0;k<8;k++){float a=-w+.145f+k*.102f;var tin=((k*5+r*3+look)%6) switch{0=>Part.Red,1=>Part.Panel,2=>Part.Metal,3=>Part.Wood,4=>Part.Trim,_=>Part.Panel};float tall=k%3==0?.17f:.122f;var foot=On(side,plane,along+a,f+.030f,Base+y);on(tin,at.x,at.z).Rod(foot,foot+Vector3.up*tall,.031f,.031f,8);on(Part.Metal,at.x,at.z).Rod(foot+Vector3.up*tall,foot+Vector3.up*(tall+.008f),.031f,.026f,8);
                        // Its button under the shelf.
                        Block(k%4==2?Part.Red:Part.Metal,f+.05f,f+.054f,a-.016f,a+.016f,y-.016f,y-.004f);}
                }
                Block(Part.Metal,f,f+.012f,w-.20f,w-.08f,.52f,.70f);Block(Part.Lamp,f+.012f,f+.014f,w-.18f,w-.10f,.64f,.67f);Block(Part.Dark,f,f+.012f,-w+.12f,w-.28f,.20f,.40f);
            }
        }
        internal static List<SpatialCityPlaces.Place> CreatePlaces()
        {
            Lay();var list=new List<SpatialCityPlaces.Place>();
            void Add(SpatialCityPlaces.Kind kind,Vector3 at,Vector3 way,Vector3 inside,int sign=0)
            {
                var block=SpatialCity.BlockAt(at.x,at.z);
                list.Add(new SpatialCityPlaces.Place{Id=list.Count,Kind=kind,At=at,Way=way,In=inside,Sign=sign,Goods=kind==SpatialCityPlaces.Kind.Shop?interior[sign]:0,Block=block?.Id??-1});
            }
            foreach(var h in houses)for(int side=0;side<4;side++)
            {
                if(!h.Solid||(h.Shops>>side&1)==0||(h.Blind>>side&1)!=0)continue;var (count,plane,from,wide)=Front(h,side);var into=MapBuilder.Normal(side)*-1;
                for(int s=0;s<count;s++)
                {
                    float l=from+s*wide+.24f,r=from+(s+1)*wide-.24f,third=(r-l)/3;bool left=DoorLeft(h,side,s);float door=left?l+third*.5f:r-third*.5f;var at=On(side,plane,door,.75f,Base);
                    if(SpatialCityStation.Of(at.x,at.z,1)>=0||Hidden(h,side,door-.55f,door+.55f)>0)continue;Add(SpatialCityPlaces.Kind.Shop,at,into,On(side,plane,door,-1.25f,Base),SignOf(h,side,s));
                    // It hangs on the side away from the window. LookRotation of the way out has its right along this.
                    var p=list[list.Count-1];float half=LeafHalf(third);var right=Vector3.Cross(Vector3.up,into*-1);bool rises=(side<2?right.z:right.x)>0;p.Wide=half*2;p.Door=On(side,plane,door,-.3f,Base+.02f);
                    p.Hinge=On(side,plane,door+(left?-half:half),-.3f,Base+.02f);p.Mirrored=left!=rises;p.Room=RoomOf(h,side,s);p.House=h;p.Frame=FrameOf(p.Sign);
                }
            }
            foreach(var (x,z,s,alongZ) in seats)
            {
                if(SpatialCityStation.Of(x,z,1)>=0)continue;var way=alongZ?new Vector3(-s,0,0):new Vector3(0,0,-s);var seat=new Vector3(x,Base,z);Add(SpatialCityPlaces.Kind.Bench,seat+way*.62f,way,seat+way*.04f);
            }
            foreach(var (at,side,_) in machines){var out_=MapBuilder.Normal(side);Add(SpatialCityPlaces.Kind.Vending,at+out_*(MachineDeep*.5f+.55f),out_*-1,at);}
            for(int k=0;k<SpatialCityStation.Sites.Length;k++){var at=SpatialCityStation.Workshop(k);Add(SpatialCityPlaces.Kind.Workshop,at,Vector3.left,at);}
            return list;
        }
    }
}
