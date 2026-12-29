using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // A house one can walk through: its walls with the doors in them, what stands in its rooms, its floors and its stairs.
    // It takes the place of the solid box that keeps cars out.
    public sealed class Indoor
    {
        public sealed class Room
        {
            public ShopRooms Plan;public ShopRooms.Fit Fit;public Vector3 Corner,Right,Into;public float W,D,Tall;public bool Up,Down;public int Level;
            public Vector3 At(float x,float z,float y=0)=>Corner+Right*x+Into*z+Vector3.up*y;
            public Vector3 Turn(Vector3 way)=>Right*way.x+Vector3.up*way.y+Into*way.z;
            public void Local(double x,double z,out float a,out float b){float dx=(float)x-Corner.x,dz=(float)z-Corner.z;a=dx*Right.x+dz*Right.z;b=dx*Into.x+dz*Into.z;}
            public bool Holds(double x,double z,float room=0){Local(x,z,out float a,out float b);return a>-room&&a<W+room&&b>-room&&b<D+room;}
            public static bool OnStairs(float a,float b)=>a<ShopRooms.StairWide&&b>ShopRooms.StairFrom&&b<ShopRooms.StairFrom+ShopRooms.StairLong;
            // The ramp under the steps.
            public float Rise(float b)=>Math.Max(0,Math.Min(1,(b-ShopRooms.StairFrom)/ShopRooms.StairLong))*(Tall+ShopRooms.Slab);
            public readonly List<StaticBoxContact> Things=new List<StaticBoxContact>();
        }
        // Something to use, where it lies on the map.
        public sealed class Thing{public ShopRooms.Use What;public Vector3 At,Way;public int Arg,Room;public bool Taken;}
        public readonly List<Room> Rooms=new List<Room>();
        public readonly List<Thing> Things=new List<Thing>();
        public readonly SpatialCityVenues.Site Site;public readonly SpatialCityPlaces.Place Shop;
        public readonly float X0,X1,Z0,Z1,Top;
        private readonly List<StaticBoxContact> walls=new List<StaticBoxContact>(),lids=new List<StaticBoxContact>();
        // The glass before the tracks: nobody's view goes round behind it, where the trains run.
        private readonly List<StaticBoxContact> brinks=new List<StaticBoxContact>();
        // The gaps of the doors as they lie on the map: the middle, along the wall, and half the width.
        public readonly List<(Vector3 At,Vector3 Along,float Half,float High,bool Glass)> Doors=new List<(Vector3,Vector3,float,float,bool)>();

        public Indoor(SpatialCityVenues.Site site)
        {
            Site=site;X0=site.X0;X1=site.X1;Z0=site.Z0;Z1=site.Z1;var gaps=site.Design.Doors;
            foreach(var h in site.Halls)Rooms.Add(new Room{Plan=h.Fill(true),Fit=h.Fit,Corner=site.At(0,0,h.Y),Right=site.Right,Into=site.Into,W=site.WideAt(h.Level),D=site.HallDeep,Tall=h.Tall,Up=h.Up,Down=h.Down,Level=h.Level});
            Top=SpatialCityScenery.Base+site.Public+site.Design.Floors*SpatialCityScenery.FloorHeight;if(site.Sunk){Dig();Furnish(false);EdgeDoors();}else Build(gaps,site.Design.Roof==SpatialCityVenues.Roof.Deck);
            foreach(var p in site.Outside)Things.Add(new Thing{What=p.What,At=p.What==ShopRooms.Use.Table?p.At:new Vector3(p.At.x,SpatialCityScenery.Base,p.At.z),Way=p.Way,Arg=p.Arg,Room=-1});
        }
        public Indoor(SpatialCityPlaces.Place shop)
        {
            Shop=shop;var s=shop.Room;var h=shop.House;X0=h.X0;X1=h.X1;Z0=h.Z0;Z1=h.Z1;Top=h.Top;var right=s.Turn(Vector3.right);
            var room=new Room{Plan=s.Fill(true),Fit=s.Fit,Corner=s.Corner,Right=right,Into=s.Into,W=s.Hi-s.Lo,D=s.Depth,Tall=s.Tall};Rooms.Add(room);room.Local(shop.Door.x,shop.Door.z,out float a,out _);
            Build(new[]{new SpatialCityVenues.Gap(a,shop.Wide*.5f,2.35f)},false);
        }
        // A car of the underground, as it stands at a stop. Whoever rides in it stays in these numbers; the car carries them along.
        public readonly bool Carried;
        private readonly float rim=.1f,ends;
        private readonly List<StaticBoxContact> leaves=new List<StaticBoxContact>();
        public Indoor(MetroCall call,int car)
        {
            Carried=true;rim=.9f;ends=1.1f;var site=call.Site;Site=site;const float h=MetroLine.Half,l=MetroLine.Car;var low=call.At(0,0);X0=site.X0;X1=site.X1;Z0=site.Z0;Z1=site.Z1;Top=low.y+3;
            var r=new Room{Fit=ShopRooms.Fit.Carriage,Corner=call.At(call.W*.5f+(car-MetroLine.Cars*.5f)*l,call.D-MetroLine.Edge*.5f-h),Right=call.Right,Into=call.Into,W=l,D=h*2,Tall=MetroLine.High};Rooms.Add(r);float y=r.Corner.y;
            void Add(List<StaticBoxContact> to,float a0,float a1,float b0,float b1,float y0,float y1)=>to.Add(Box(r,a0+l*.5f,a1+l*.5f,b0+h,b1+h,y+y0,y+y1));
            const float lining=.10f,past=1.1f,end=MetroLine.Gap+.10f;Add(walls,-l*.5f,l*.5f,h-lining,h+.5f,-1,3);float from=-l*.5f;
            // The ends: shut where the driver sits, else a way between two walls that reaches into the next car.
            foreach(int e in new[]{-1,1}){float a0=e<0?-l*.5f-past:l*.5f-end,a1=e<0?-l*.5f+end:l*.5f+past;if(e<0?car==0:car==MetroLine.Cars-1)Add(walls,a0,a1,-h-1,h,-1,3);else{Add(walls,a0,a1,-h-1,-MetroLine.Gang,-1,3);Add(walls,a0,a1,MetroLine.Gang,h+.5f,-1,3);Add(walls,a0,a1,-MetroLine.Gang,MetroLine.Gang,2.04f,3);}}
            for(int k=0;k<=MetroLine.CarDoors;k++){bool last=k==MetroLine.CarDoors;float d=last?0:MetroLine.DoorAt(k),to=last?l*.5f:d-MetroLine.DoorHalf;Add(walls,from,to,-h-.9f,-h+lining,-1,3);if(!last){Add(walls,to,d+MetroLine.DoorHalf,-h-.2f,-h+lining,2.04f,3);Add(MetroLine.AtPlatform(car,k)?leaves:walls,to,d+MetroLine.DoorHalf,-h-.045f,-h+lining,0,2.04f);from=d+MetroLine.DoorHalf;}
                MetroLine.Bench(k,out float a,out float b);foreach(int side in new[]{-1,1}){if(MetroLine.Benched(k,side))Add(r.Things,a,b,side<0?-h:h-MetroLine.SeatDeep,side<0?-h+MetroLine.SeatDeep:h,0,.86f);}}
            lids.Add(Box(r,-past,l+past,-.9f,h*2,y+MetroLine.High,y+2.9f));
            for(int i=0;i<MetroLine.Seats.Length;i++){var s=MetroLine.Seats[i];Things.Add(new Thing{What=ShopRooms.Use.Seat,At=r.At(s.X+l*.5f,s.Z+h),Way=r.Into*(s.Z<0?1:-1),Arg=0,Room=0});}
            ShutDoors(true);
        }
        // The doors of a car.
        public void ShutDoors(bool shut)=>Shuts(leaves,shut);
        private void Shuts(List<StaticBoxContact> doors,bool shut){foreach(var b in doors){bool there=Shut.Contains(b);if(shut&&!there)Shut.Add(b);else if(!shut&&there)Shut.Remove(b);}}
        // The doors along the edges of the platforms, each edge for itself.
        private readonly Dictionary<(int,bool),List<StaticBoxContact>> edges=new Dictionary<(int,bool),List<StaticBoxContact>>();
        public void ShutDoors(int level,bool back,bool shut){if(edges.TryGetValue((level,back),out var doors))Shuts(doors,shut);}
        public void ShutEdges(bool shut){foreach(var doors in edges.Values)Shuts(doors,shut);}
        private void EdgeDoors()
        {
            for(int i=1;i<Rooms.Count;i++)foreach(bool back in new[]{false,true})
            {
                if(!MetroLine.Tracked(Site.Number,i,back))continue;var r=Rooms[i];float b=back?0:r.D-MetroLine.Edge;var doors=new List<StaticBoxContact>();edges.Add((i,back),doors);brinks.Add(Box(r,-1,r.W+1,b-.06f,b+.06f,r.Corner.y-.2f,r.Corner.y+r.Tall+.2f));
                for(int k=0;k<MetroLine.Doors;k++){float c=r.W*.5f+MetroLine.Door(k);doors.Add(Box(r,c-MetroLine.DoorHalf,c+MetroLine.DoorHalf,b-.06f,b+.06f,r.Corner.y,r.Corner.y+2.3f));}
            }
            ShutEdges(true);
        }
        private static StaticBoxContact Box(Room r,float a0,float a1,float b0,float b1,float y0,float y1)
        {var p=r.At(a0,b0);var q=r.At(a1,b1);return new StaticBoxContact(new Vector3(Math.Min(p.x,q.x),y0,Math.Min(p.z,q.z)),new Vector3(Math.Max(p.x,q.x),y1,Math.Max(p.z,q.z)));}
        private void Build(SpatialCityVenues.Gap[] gaps,bool open)
        {
            var r=Rooms[0];r.Local(X0,Z0,out float a0,out float b0);r.Local(X1,Z1,out float a1,out float b1);if(a0>a1)(a0,a1)=(a1,a0);if(b0>b1)(b0,b1)=(b1,b0);float low=r.Corner.y;const float foot=-1;
            // Walls stop below a deck under the sky, which has a rail of its own.
            float top=open?Rooms[Rooms.Count-1].Corner.y-.02f:Top;
            walls.Add(Box(r,a0,0,b0,b1,foot,top));walls.Add(Box(r,r.W,a1,b0,b1,foot,top));walls.Add(Box(r,0,r.W,r.D,b1,foot,top));float at=0;
            foreach(var g in gaps){if(g.X-g.Half>at)walls.Add(Box(r,at,g.X-g.Half,-.09f,.07f,-1,top));walls.Add(Box(r,g.X-g.Half,g.X+g.Half,-.09f,.07f,low+g.High,top));at=g.X+g.Half;Doors.Add((r.At(g.X,0),r.Right,g.Half,g.High,g.Glass));}
            if(at<r.W)walls.Add(Box(r,at,r.W,-.09f,.07f,-1,top));Furnish(open);
        }
        // The rooms of a station lie in the earth, the hall open to the passage in front of it.
        private void Dig()
        {
            const float thick=.4f;foreach(var r in Rooms)
            {
                // On a platform the walls lie behind the tracks, or at the end of the floor where there is none.
                bool front=r.Level>0&&MetroLine.Tracked(Site.Number,r.Level,false),back=r.Level>0&&MetroLine.Tracked(Site.Number,r.Level,true);float n0=back?-MetroLine.Edge:-.1f,n1=r.Level>0&&!front?r.D-MetroLine.Edge:r.D;
                float y0=r.Corner.y-.2f,y1=r.Corner.y+r.Tall+.2f;walls.Add(Box(r,-thick,0,n0,n1+thick,y0,y1));walls.Add(Box(r,r.W,r.W+thick,n0,n1+thick,y0,y1));walls.Add(Box(r,-thick,r.W+thick,n1-(front||r.Level==0?0:.02f),n1+thick,y0,y1));
                if(r.Level>0){walls.Add(Box(r,-thick,r.W+thick,back?n0-thick:-thick,back?n0:.02f,y0,y1));continue;}
                walls.Add(Box(r,-thick,SpatialCityEntrances.OpenFrom,-.05f,.02f,y0,y1));walls.Add(Box(r,SpatialCityEntrances.OpenTo,r.W+thick,-thick,.02f,y0,y1));walls.Add(Box(r,SpatialCityEntrances.OpenFrom,SpatialCityEntrances.OpenTo,-.05f,.02f,r.Corner.y+SpatialCityEntrances.High,y1));
            }
        }
        private void Furnish(bool open)
        {
            for(int i=0;i<Rooms.Count;i++)
            {
                var m=Rooms[i];float y=m.Corner.y;const float cut=.05f;
                foreach(var b in m.Plan.Blocks){m.Things.Add(Box(m,b.X0+Math.Min(cut,(b.X1-b.X0)*.3f),b.X1-Math.Min(cut,(b.X1-b.X0)*.3f),b.Z0+Math.Min(cut,(b.Z1-b.Z0)*.3f),b.Z1-Math.Min(cut,(b.Z1-b.Z0)*.3f),y+b.Y0,y+b.Y1));if(b.Y1>=m.Tall-.05f)lids.Add(Box(m,b.X0,b.X1,b.Z0,b.Z1,y+b.Y0,y+b.Y1));}
                if(!(open&&i==Rooms.Count-1))
                {
                    float c0=y+m.Tall,c1=c0+ShopRooms.Slab;if(!m.Up)lids.Add(Box(m,0,m.W,0,m.D,c0,c1));
                    else{lids.Add(Box(m,ShopRooms.StairWide,m.W,0,m.D,c0,c1));lids.Add(Box(m,0,ShopRooms.StairWide,0,ShopRooms.StairFrom,c0,c1));lids.Add(Box(m,0,ShopRooms.StairWide,ShopRooms.StairFrom+ShopRooms.StairLong,m.D,c0,c1));}
                }
                foreach(var p in m.Plan.Points)
                {
                    var t=new Thing{What=p.What,At=m.At(p.At.x,p.At.z,p.At.y),Way=m.Turn(p.Way),Arg=p.Arg,Room=i};
                    if(p.What==ShopRooms.Use.Seat)foreach(var s in m.Plan.Spots)if(s.Staff&&s.Kind==TownPeople.Kind.Sit&&Math.Abs(s.X-p.At.x)<.3f&&Math.Abs(s.Z-p.At.z)<.3f)t.Taken=true;
                    Things.Add(t);
                }
            }
        }
        // Gates that are shut at the moment.
        public readonly List<StaticBoxContact> Shut=new List<StaticBoxContact>();
        // Is that solid the house itself, or a tower that rises out of it?
        public bool Is(StaticBoxContact b)=>Carried||Site!=null&&Site.Sunk||b.Min.x>X0-.01f&&b.Max.x<X1+.01f&&b.Min.z>Z0-.01f&&b.Max.z<Z1+.01f&&b.Max.y>SpatialCityScenery.Base+2;
        public int RoomAt(double x,double y,double z){int best=-1;float high=float.MinValue;for(int i=0;i<Rooms.Count;i++){var r=Rooms[i];if(r.Corner.y<=y+.7&&r.Corner.y>high&&Within(r,x,z)&&!Over(r,x,y,z)){high=r.Corner.y;best=i;}}return best;}
        // Where trains stop on both sides of a platform, the doorsill of the near side lies before the room begins.
        private bool Within(Room r,double x,double z){if(r.Holds(x,z))return true;if(Carried||Site==null||!Site.Sunk||r.Level<1||!MetroLine.Tracked(Site.Number,r.Level,true))return false;r.Local(x,z,out float a,out float b);return a>0&&a<r.W&&b>-.5f&&b<=0;}
        // A platform is longer than the hall over it: passages lead over its ceiling, and whoever is in one is not in the room.
        private bool Over(Room r,double x,double y,double z){if(Carried||Site==null||!Site.Sunk||r.Level<1||y<r.Corner.y+r.Tall)return false;r.Local(x,z,out float a,out float b);return !Room.OnStairs(a,b);}
        // The floor under somebody at a height, NaN outside.
        public double Floor(double x,double y,double z)
        {
            double best=double.NaN,low=double.NaN;void Try(double f){if(double.IsNaN(low)||f<low)low=f;if(f<=y+.62&&(double.IsNaN(best)||f>best))best=f;}
            foreach(var r in Rooms)
            {
                r.Local(x,z,out float a,out float b);if(a<-ends||a>r.W+ends||b<(r.Fit==ShopRooms.Fit.Platform?-.5f:-rim)||b>r.D||Over(r,x,y,z))continue;bool stairs=Room.OnStairs(a,b);
                if(!(r.Down&&stairs))Try(r.Corner.y);if(r.Up&&stairs)Try(r.Corner.y+r.Rise(b));
            }
            return double.IsNaN(best)?low:best;
        }
        public void Solids(double x,double z,float reach,double y,List<StaticBoxContact> into)
        {
            void All(List<StaticBoxContact> from){foreach(var b in from)if(b.Max.y>y+FootPlayer.Climb&&b.Min.y<y+FootPlayer.Tall&&x>b.Min.x-reach&&x<b.Max.x+reach&&z>b.Min.z-reach&&z<b.Max.z+reach)into.Add(b);}
            All(walls);All(Shut);foreach(var r in Rooms)if(r.Corner.y<y+2.6&&r.Corner.y>y-5.5)All(r.Things);
        }
        // How far a look gets before a wall or a ceiling, 0 to 1.
        public float Sight(Vector3 from,Vector3 to,float room)
        {
            float best=1;var d=to-from;void Look(StaticBoxContact b)
            {
                float a=0,e=best;bool Cut(float p,float v,float lo,float hi){lo-=room;hi+=room;if(Math.Abs(v)<1e-6f)return p>lo&&p<hi;float t0=(lo-p)/v,t1=(hi-p)/v;if(t0>t1)(t0,t1)=(t1,t0);a=Math.Max(a,t0);e=Math.Min(e,t1);return a<e;}
                if(Cut(from.x,d.x,b.Min.x,b.Max.x)&&Cut(from.y,d.y,b.Min.y,b.Max.y)&&Cut(from.z,d.z,b.Min.z,b.Max.z)&&a>0)best=a;
            }
            foreach(var b in walls)Look(b);foreach(var b in lids)Look(b);foreach(var b in brinks)Look(b);return best;
        }
        // One for each thread: ways through a house are looked for beside the town, while others walk about in the same house.
        [ThreadStatic]private static List<StaticBoxContact> nearby;
        public bool Free(double x,double z,double y,double radius)
        {var found=nearby??=new List<StaticBoxContact>();found.Clear();Solids(x,z,(float)radius,y,found);foreach(var b in found)if(FootWorld.Touch(b,new Game.Traffic.TrafficVector(x,z),radius,out _,out _))return false;return true;}
        // The way for somebody through one room, null when there is none. Both ends may stand a little inside of furniture.
        public List<Vector3> Route(int room,Vector3 from,Vector3 to,double radius=.2)
        {
            const float g=.2f;var r=Rooms[room];int nx=(int)(r.W/g)+1,nz=(int)(r.D/g)+1;double y=r.Corner.y;r.Local(from.x,from.z,out float fa,out float fb);r.Local(to.x,to.z,out float ta,out float tb);
            var known=new sbyte[nx*nz];bool Open(int i,int k){int c=i+k*nx;if(known[c]==0){var p=r.At(i*g,k*g);bool edge=i*g<.25f||i*g>r.W-.25f||k*g<.25f||k*g>r.D-.25f;known[c]=(sbyte)(!edge&&!(r.Up||r.Down)|!Room.OnStairs(i*g,k*g)&&!edge&&Free(p.x,p.z,y,radius)?1:-1);}return known[c]>0;}
            int Near(float a,float b){int best=-1;double most=1.1;for(int i=Math.Max(0,(int)(a/g)-5);i<=Math.Min(nx-1,(int)(a/g)+6);i++)for(int k=Math.Max(0,(int)(b/g)-5);k<=Math.Min(nz-1,(int)(b/g)+6);k++){double d=Math.Sqrt((i*g-a)*(i*g-a)+(k*g-b)*(k*g-b));if(d<most&&Open(i,k)){most=d;best=i+k*nx;}}return best;}
            int start=Near(fa,fb),goal=Near(ta,tb);if(start<0||goal<0)return null;var cost=new float[nx*nz];var back=new int[nx*nz];for(int i=0;i<cost.Length;i++){cost[i]=float.MaxValue;back[i]=-1;}
            var queue=new SortedSet<(float F,int C)>();cost[start]=0;queue.Add((0,start));while(queue.Count>0)
            {
                var here=queue.Min;queue.Remove(here);int c=here.C;if(c==goal)break;int x=c%nx,z=c/nx;
                for(int i=-1;i<=1;i++)for(int k=-1;k<=1;k++){int q=x+i,w=z+k;if(i==0&&k==0||q<0||w<0||q>=nx||w>=nz||!Open(q,w)||i!=0&&k!=0&&(!Open(q,z)||!Open(x,w)))continue;int n=q+w*nx;float next=cost[c]+(i!=0&&k!=0?1.414f:1);if(next>=cost[n]-1e-4f)continue;float Guess(){float dx=Math.Abs(q-goal%nx),dz=Math.Abs(w-goal/nx);return Math.Max(dx,dz)+.414f*Math.Min(dx,dz);}cost[n]=next;back[n]=c;queue.Add((next+Guess(),n));}
            }
            if(back[goal]<0&&goal!=start)return null;var cells=new List<int>();for(int c=goal;c>=0;c=back[c])cells.Add(c);cells.Reverse();var way=new List<Vector3>();
            // Only where it bends.
            for(int i=0;i<cells.Count;i++)if(i==0||i==cells.Count-1||cells[i+1]-cells[i]!=cells[i]-cells[i-1])way.Add(r.At(cells[i]%nx*g,cells[i]/nx*g));return way;
        }
    }
}
