using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The shopping streets: rooms behind the windows, shop fronts, signs, what stands before the shops and
    // what hangs on the floors above. Pictures come from tools/SurfaceMaps/shops.cjs.
    public static partial class SpatialCityScenery
    {
        // Space behind one front. A shop at a corner is less deep, and round the corner is the entrance of the house.
        public sealed class ShopSpace
        {
            public int Side,Sign,Seed;
            // The window, and the room behind it, along the wall.
            public float L,R,Lo,Hi,Inner,Depth;
            public bool DoorLeft;
            // A hall of one of the larger places.
            public SpatialCityVenues.Hall Hall;
            public ShopRooms.Fit Fit=>Hall!=null?Hall.Fit:(ShopRooms.Fit)fits[Sign];
            public float Y=>Hall!=null?Hall.Y:0;
            public float Tall=>Hall!=null?Hall.Tall:ShopRooms.High;
            private bool Turned=>Side==0||Side==3;
            public Vector3 Into=>MapBuilder.Normal(Side)*-1;
            private Vector3 Right=>Side<2?new Vector3(0,0,Turned?-1:1):new Vector3(Turned?-1:1,0,0);
            // Left corner of the floor for somebody who looks in.
            public Vector3 Corner{get{float a=Turned?Hi:Lo;return Side<2?new Vector3(Inner,Base+.02f+Y,a):new Vector3(a,Base+.02f+Y,Inner);}}
            public Vector3 Middle{get{float a=(L+R)*.5f;return Side<2?new Vector3(Inner,Base+1.4f+Y,a):new Vector3(a,Base+1.4f+Y,Inner);}}
            public Vector3 At(float x,float z)=>Corner+Right*x+Into*z;
            public Vector3 Turn(Vector3 way)=>Right*way.x+Into*way.z;
            public ShopRooms Fill(bool plan=false)=>Hall!=null?Hall.Fill(plan):new ShopRooms(Fit,Hi-Lo,Depth,DoorLeft!=Turned,Seed,Sign,plan);
        }
        private static readonly List<ShopSpace> rooms=new List<ShopSpace>();
        public static IReadOnlyList<ShopSpace> Rooms=>rooms;
        private const float RoomDeep=4.6f,CornerDeep=2.7f;

        private static bool Corner(Building h,int side,bool low)=>(h.Shops>>(low?side<2?2:0:side<2?3:1)&1)!=0;
        // Round the corner from a shop: along x the fronts at both ends give way to the ones along z.
        private static bool Yields(Building h,int side,int s,int count)=>side>=2&&(s==0&&Corner(h,side,true)||s==count-1&&Corner(h,side,false));
        private static int CountOf(Building h,int side)=>Front(h,side).Count;
        // The sign over a shop, known without drawing it.
        private static int SignOf(Building h,int side,int s)
        {
            int count=CountOf(h,side);var d=new Dice(h.Seed*53+side*17+s+11);
            bool entrance=Yields(h,side,s,count)||count>=3&&h.Floors>=3&&s==1+h.Seed%(count-2)&&side<2&&!Corner(h,side,true)&&!Corner(h,side,false);
            return entrance?ShopKinds-Lobbies+h.Seed%Lobbies:d.Index(ShopKinds-Lobbies);
        }
        private static bool DoorLeft(Building h,int side,int s)
        {int count=CountOf(h,side);if(count==1&&side>1&&Corner(h,side,true)!=Corner(h,side,false))return Corner(h,side,false);if(Yields(h,side,s,count))return s!=0;return new Dice(h.Seed*37+side*101+s).Next()<.5f;}
        private static float SafeCornerDeep(Building h,int orthoSide)
        {
            var (_,_,_,orthoWide)=Front(h,orthoSide);
            return Math.Max(2.25f,Math.Min(CornerDeep,orthoWide-1.95f));
        }
        private static ShopSpace RoomOf(Building h,int side,int s)
        {
            var (count,plane,from,wide)=Front(h,side);float l=from+s*wide+.24f,r=from+(s+1)*wide-.24f;
            float span=side<2?h.X1-h.X0:h.Z1-h.Z0,half=span*.5f-.55f;
            bool low=s==0&&Corner(h,side,true),high=s==count-1&&Corner(h,side,false);
            bool opp=(h.Shops>>(side^1)&1)!=0&&(h.Blind>>(side^1)&1)==0;
            bool orthoLow=Corner(h,side,true),orthoHigh=Corner(h,side,false);
            // Vary shop depth front-to-back according to building size without overlapping opposite or orthogonal shops.
            float maxDeep=opp?half:Math.Min(span-1.35f,9.4f);
            if(side>=2)
            {
                // Keep side>=2 shops strictly shallower than the side<2 corner shop's width so they never clip into s=1 or s=count-2 on side<2.
                if(orthoLow){var (_,_,_,w0)=Front(h,0);maxDeep=Math.Min(maxDeep,w0-.50f);}
                if(orthoHigh){var (_,_,_,w1)=Front(h,1);maxDeep=Math.Min(maxDeep,w1-.50f);}
            }
            else if(orthoLow||orthoHigh)
            {
                maxDeep=Math.Min(maxDeep,half);
            }
            var dDice=new Dice(h.Seed*41+side*19+s*7+3);
            float wanted=3.4f+dDice.Next()*Math.Min(5.4f,Math.Max(1.6f,maxDeep-3.2f));
            float depth=Math.Max(2.7f,Math.Min(wanted,maxDeep));
            var room=new ShopSpace{Side=side,Sign=SignOf(h,side,s),Seed=h.Seed*37+side*101+s,L=l,R=r,Lo=l,Hi=r,Inner=plane+(side%2==0?.3f:-.3f),Depth=depth,DoorLeft=DoorLeft(h,side,s)};
            if(side<2)
            {
                if(low||high)
                {
                    float cd=CornerDeep;
                    if(low)cd=Math.Min(cd,SafeCornerDeep(h,2));
                    if(high)cd=Math.Min(cd,SafeCornerDeep(h,3));
                    room.Depth=cd;
                }
            }
            else
            {
                // Always stay strictly behind the side<2 corner shop's back wall (Inner + SafeCornerDeep).
                float cut=SafeCornerDeep(h,side)+.42f-.24f;
                if(low)room.Lo=l+cut;
                if(high)room.Hi=r-cut;
            }
            return room;
        }
        // The colour of the door and window frames, as a place in Storefront.png.
        private static int FrameOf(int sign)
        {
            int Pick(params int[] c)=>c[sign/2%c.Length];
            switch((ShopRooms.Fit)fits[sign])
            {
                case ShopRooms.Fit.Convenience:return Pick(1,2);case ShopRooms.Fit.Cafe:return Pick(0,6,4,3);case ShopRooms.Fit.Books:return Pick(4,7,6);case ShopRooms.Fit.Food:return Pick(3,4,0,5);
                case ShopRooms.Fit.Clothes:return Pick(0,2,54);case ShopRooms.Fit.Flowers:return Pick(6,2);case ShopRooms.Fit.Pharmacy:return Pick(2,1);case ShopRooms.Fit.Bakery:return Pick(5,7,4);
                case ShopRooms.Fit.Hair:return Pick(0,2);case ShopRooms.Fit.Pub:return Pick(4,0,8);case ShopRooms.Fit.Optician:return Pick(2,0);case ShopRooms.Fit.Snacks:return Pick(1,3);case ShopRooms.Fit.Lobby:return Pick(0,1);
                case ShopRooms.Fit.Vacant:return Pick(1,0);case ShopRooms.Fit.Stationery:return Pick(1,2);case ShopRooms.Fit.Pet:return Pick(5,2);case ShopRooms.Fit.Electronics:return Pick(0,1);case ShopRooms.Fit.Gym:return Pick(0,2,54);
                case ShopRooms.Fit.Photo:return Pick(2,0);case ShopRooms.Fit.Music:return Pick(4,0,3);case ShopRooms.Fit.Sushi:return Pick(4,5,0);case ShopRooms.Fit.Hardware:return Pick(1,7);default:return 1;
            }
        }
        // The wall below the window and how high it is.
        private static (int Cell,float High) SillOf(int sign)
        {
            int Pick(params int[] c)=>c[sign/3%c.Length];
            switch((ShopRooms.Fit)fits[sign])
            {
                case ShopRooms.Fit.Cafe:return (Pick(54,9,10),.42f);case ShopRooms.Fit.Books:return (Pick(12,4),.45f);case ShopRooms.Fit.Food:return (Pick(12,9,11,53),.72f);case ShopRooms.Fit.Bakery:return (Pick(9,54,12),.5f);
                case ShopRooms.Fit.Pub:return (Pick(12,13,54),.8f);case ShopRooms.Fit.Snacks:return (Pick(9,10),.5f);case ShopRooms.Fit.Mart:case ShopRooms.Fit.Laundry:case ShopRooms.Fit.Flowers:case ShopRooms.Fit.Hardware:return (9,.28f);
                case ShopRooms.Fit.Sushi:return (Pick(53,54,12),.68f);case ShopRooms.Fit.Music:return (Pick(12,4),.45f);case ShopRooms.Fit.Pet:case ShopRooms.Fit.Photo:return (Pick(9,10),.34f);default:return (14,.17f);
            }
        }
        // The board that goes with a shop, on its window and on the pavement; -1 for none.
        private static int BoardOf(int sign)
        {
            if(sign==9)return 36;if(sign==27)return 34;
            switch((ShopRooms.Fit)fits[sign])
            {
                case ShopRooms.Fit.Cafe:return 28;case ShopRooms.Fit.Pub:return 29;case ShopRooms.Fit.Food:return 30;case ShopRooms.Fit.Pharmacy:return 31;case ShopRooms.Fit.Snacks:return 33;case ShopRooms.Fit.Clothes:return 35;
                case ShopRooms.Fit.Mart:return 37;case ShopRooms.Fit.Hair:return 38;case ShopRooms.Fit.Bakery:return 39;case ShopRooms.Fit.Lobby:return 32;case ShopRooms.Fit.Sushi:return 30;case ShopRooms.Fit.Vacant:return 44;default:return -1;
            }
        }

        // ---- Boxes on a wall with pieces of Storefront.png ----

        private static Vector3 CellAt(int cell,float u,float v)=>new Vector3((cell%8+.012f+.976f*u)/8,1-(cell/8+.988f-.976f*v)/8,0);
        // Between two places along a wall, two heights and two distances before it. "size" is how many metres one picture covers, 0 for all of it.
        private static void Clad(MapBuilder b,int side,float plane,float a0,float a1,float y0,float y1,float d0,float d1,int cell,float size=0,bool under=true,int other=-1)
        {
            if(a1-a0<.002f||y1-y0<.002f)return;var n=MapBuilder.Normal(side);var right=side<2?Vector3.forward:Vector3.right;bool turned=side==0||side==3;if(other<0)other=cell;
            Vector3 P(float a,float y,float d)=>On(side,plane,a,d,y);
            void Face(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Vector3 way,int c,float u,float v)=>b.Quad(p,q,r,s,way,CellAt(c,0,0),CellAt(c,0,v),CellAt(c,u,v),CellAt(c,u,0));
            float Part(float metres)=>size<=0?1:Math.Min(1,metres/size);
            for(float a=a0;a<a1-.001f;)
            {
                float e=size<=0?a1:Math.Min(a1,a+size);for(float y=y0;y<y1-.001f;)
                {
                    float f=size<=0?y1:Math.Min(y1,y+size),u=Part(e-a),v=Part(f-y);
                    b.Quad(P(a,y,d1),P(a,f,d1),P(e,f,d1),P(e,y,d1),n,CellAt(cell,turned?u:0,0),CellAt(cell,turned?u:0,v),CellAt(cell,turned?0:u,v),CellAt(cell,turned?0:u,0));
                    // Whoever is in the room sees it from behind; without a back there they looked through the wall.
                    Face(P(a,y,d0),P(a,f,d0),P(e,f,d0),P(e,y,d0),n*-1,other,u,v);y=f;
                }
                a=e;
            }
            Face(P(a0,y0,d0),P(a0,y1,d0),P(a0,y1,d1),P(a0,y0,d1),right*-1,other,Part(d1-d0),Part(y1-y0));Face(P(a1,y0,d0),P(a1,y1,d0),P(a1,y1,d1),P(a1,y0,d1),right,other,Part(d1-d0),Part(y1-y0));
            Face(P(a0,y1,d0),P(a0,y1,d1),P(a1,y1,d1),P(a1,y1,d0),Vector3.up,other,Part(a1-a0),Part(d1-d0));if(under)Face(P(a0,y0,d0),P(a0,y0,d1),P(a1,y0,d1),P(a1,y0,d0),Vector3.down,other,Part(a1-a0),Part(d1-d0));
        }
        // Flat pictures with clear parts, crossed: plants and flowers. "k" of n by n in the cell.
        private static void Sprig(MapBuilder b,Vector3 foot,float wide,float high,int cell,int k,int n,float turn)
        {
            float u0=(k%n+.03f)/n,u1=(k%n+.97f)/n,v0=1-(k/n+.985f)/n,v1=1-(k/n+.03f)/n;
            for(int i=0;i<2;i++){double t=turn+i*Math.PI/2;var d=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t))*(wide*.5f);var n0=Vector3.Cross(Vector3.up,d);
                foreach(var way in new[]{n0,n0*-1})b.Quad(foot-d,foot-d+Vector3.up*high,foot+d+Vector3.up*high,foot+d,way,CellAt(cell,u0,v0),CellAt(cell,u0,v1),CellAt(cell,u1,v1),CellAt(cell,u1,v0));}
        }

        // What one sees of a shop from far away: the picture of such a room on the walls behind the window. Near the eye
        // CityView puts the room itself into this box, which is a little larger on all sides.
        private static void FarRoom(ShopSpace m,MapBuilder shop)
        {
            const float g=.03f;bool turned=m.Side==0||m.Side==3,mirror=m.DoorLeft==turned;int fit=(int)m.Fit;float y0=Base+.02f-g*.6f,y1=Base+.02f+ShopRooms.High+g*.6f,deep=m.Depth+g,a0=m.Lo-g,a1=m.Hi+g;
            const int grid=5;const float cell=1f/grid;float cu=fit%grid*cell,cv=1-(fit/grid+1)*cell;var front=MapBuilder.Normal(m.Side);var right=m.Side<2?Vector3.forward:Vector3.right;
            Vector3 V(float d,float a,float y)=>On(m.Side,m.Inner,a,-d,y);
            // The middle of the picture shrinks with the distance; see tools/ShopRooms.
            Vector3 T(bool far,bool end,bool top){float k=far?9f/(9f+4.6f*.55f):1,u=(turned!=mirror)?end?-.5f:.5f:end?.5f:-.5f;return new Vector3(cu+(.5f+u*k*.996f)*cell,cv+(.04f+.82f*(.5f+(top?.5f:-.5f)*k*.996f))*cell,0);}
            void Face(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Vector3 way,Vector3 tp,Vector3 tq,Vector3 tr,Vector3 ts)=>shop.Quad(p,q,r,s,way,tp,tq,tr,ts);
            Face(V(deep,a0,y0),V(deep,a0,y1),V(deep,a1,y1),V(deep,a1,y0),front,T(true,false,false),T(true,false,true),T(true,true,true),T(true,true,false));
            Face(V(0,a0,y0),V(deep,a0,y0),V(deep,a1,y0),V(0,a1,y0),Vector3.up,T(false,false,false),T(true,false,false),T(true,true,false),T(false,true,false));
            Face(V(0,a0,y1),V(deep,a0,y1),V(deep,a1,y1),V(0,a1,y1),Vector3.down,T(false,false,true),T(true,false,true),T(true,true,true),T(false,true,true));
            Face(V(0,a0,y0),V(0,a0,y1),V(deep,a0,y1),V(deep,a0,y0),right,T(false,false,false),T(false,false,true),T(true,false,true),T(true,false,false));
            Face(V(0,a1,y0),V(0,a1,y1),V(deep,a1,y1),V(deep,a1,y0),right*-1,T(false,true,false),T(false,true,true),T(true,true,true),T(true,true,false));
        }
        private static void ShopFront(ShopSpace m,Func<Part,MapBuilder> B)
        {
            lock(rooms)rooms.Add(m);FarRoom(m,B(Part.Shop));int side=m.Side;float inner=m.Inner,l=m.L,r=m.R;var b=B(Part.Storefront);var dice=new Dice(m.Seed*3+1);int frame=FrameOf(m.Sign);var (wall,high)=SillOf(m.Sign);
            var spots=m.Fill(true).Spots;
            lock(guests)foreach(var p in spots)
            {
                var at=m.At(p.X,p.Z);bool free=true;foreach(var g in guests)if((g.Position-at).sqrMagnitude<.42f)free=false;if(!free)continue;
                var way=m.Turn(p.Way);double turn=p.Kind==TownPeople.Kind.Sit?0:dice.Range(-.3f,.3f);int look=(int)(dice.Next()*997);if(p.Staff)guests.Add(new Guest(at,Math.Atan2(way.z,way.x)+turn,look,p.Kind,true));
            }
            const float low=Base+.02f,top=Base+3.03f,over=Base+2.40f;
            void Bar(float a0,float a1,float y0,float y1,float d0=-.045f,float d1=.045f)=>Clad(b,side,inner,a0,a1,y0,y1,d0,d1,frame);
            float third=(r-l)/3,mid=m.DoorLeft?l+third*.5f:r-third*.5f,half=LeafHalf(third),e0=mid-half,e1=mid+half,g0=m.DoorLeft?l+third:l,g1=m.DoorLeft?r:r-third;
            // Where the room does not reach there is a wall behind the glass, covered with a picture.
            float c0=m.Lo>l+.1f?l:m.Hi,c1=m.Lo>l+.1f?m.Lo:r;bool covered=c1-c0>.1f;
            if(covered)
            {
                int paint=m.Sign%2==0?48:3;Clad(b,side,inner,c0,c1,low,top,-.12f,-.03f,paint,0,false);float w=Math.Min(1.7f,c1-c0-.3f),c=(c0+c1)*.5f;Clad(b,side,inner,c-w*.5f,c+w*.5f,Base+.75f,Base+.75f+w,-.03f,-.02f,45,0,true,1);
            }
            // The frame: around it, over the doors and between the panes.
            Bar(l,l+.05f,low,top);Bar(r-.05f,r,low,top);Bar(l,r,top-.06f,top+.02f);Bar(l,r,over,over+.06f);
            Bar(m.DoorLeft?g0-.03f:g1-.03f,m.DoorLeft?g0+.03f:g1+.03f,low,top);int panes=high>.4f&&m.Sign%3!=0?4:2;for(int k=1;k<panes;k++){float a=g0+(g1-g0)*k/panes;Bar(a-.022f,a+.022f,low+high,panes==4&&m.Sign%2==0?top:k==2||panes==2?top:over,-.035f,.035f);}
            foreach(float e in new[]{e0-.034f,e1+.002f})Bar(e,e+.032f,low,over);if(m.DoorLeft)Bar(e1+.03f,g0,low,Base+.10f);else Bar(g1,e0-.03f,low,Base+.10f);
            Clad(b,side,inner,g0,g1,low-.02f,low+high,-.06f,.10f,wall,1.2f,false);Bar(g0,g1,low+high,low+high+.045f,-.09f,.14f);
            // Keep the door swing clear. Recess the glass behind paired jambs and a
            // projecting head with a folded drip edge, all in the shop's own atlas.
            float left=e0-.092f,right=e1+.092f;
            int lining=frame==0?4:0;
            Clad(b,side,inner,left,e0-.012f,low,over,.044f,.165f,lining);
            Clad(b,side,inner,e1+.012f,right,low,over,.044f,.165f,lining);
            Bar(left-.035f,right+.035f,over+.005f,over+.112f,.046f,.35f);
            Clad(b,side,inner,left-.045f,right+.045f,over+.067f,over+.135f,.347f,.395f,lining);
            // A shadow gap under the display sill and a durable plinth below.
            if(high>.16f)
            {
                Clad(b,side,inner,g0+.02f,g1-.02f,low,low+.114f,.098f,.158f,14);
                Clad(b,side,inner,g0+.015f,g1-.015f,low+high-.042f,low+high-.012f,.099f,.135f,lining);
            }
            // A step of stone in the doorway and a mat before it.
            Clad(b,side,inner,m.DoorLeft?l:g1,m.DoorLeft?g0:r,Base-.02f,Base+.021f,-.05f,.30f,14,0,false);if(m.Fit!=ShopRooms.Fit.Vacant&&dice.Next()<.7f)Clad(b,side,inner,mid-half+.05f,mid+half-.05f,Base-.01f,Base+.012f,.38f,.96f,42,0,false,0);
            void Pane(float p0,float p1,float y0,float y1)=>B(Part.ShopGlass).Quad(On(side,inner,p0,.005f,y0),On(side,inner,p0,.005f,y1),On(side,inner,p1,.005f,y1),On(side,inner,p1,.005f,y0),MapBuilder.Normal(side));
            Pane(l,e0,low,top);Pane(e1,r,low,top);Pane(e0,e1,Base+2.43f,top);
            void Sheet(float a,float y,float size,int cell)=>Clad(b,side,inner,a-size*.5f,a+size*.5f,y,y+size,.006f,.010f,cell,0,false,2);
            if(m.Fit==ShopRooms.Fit.Vacant)
            {
                // Big "For Lease" poster in the middle of the window and yellow "임대 문의" banner across the glass.
                if(!covered){float w=Math.Min(2.8f,g1-g0-.2f),c=(g0+g1)*.5f;Sheet(c,low+Math.Max(high+.22f,.82f),Math.Min(1.08f,g1-g0-.35f),44);Lettering(B(Part.WindowText),side,inner,c,over-.32f,w,15,.014f);}
            }
            else
            {
                // Opening hours beside the door and a picture on the window.
                float beside=m.DoorLeft?g0+.24f:g1-.24f;if(dice.Next()<.8f)Sheet(beside,Base+1.25f,.27f,40);int board=BoardOf(m.Sign);
                if(board>=0&&!covered&&dice.Next()<.6f)Sheet(m.DoorLeft?g1-.42f:g0+.42f,low+Math.Max(high+.12f,.75f),.55f,board);
                // Lettering on the glass over the door or low on the window.
                if(m.Fit!=ShopRooms.Fit.Lobby&&dice.Next()<.5f&&!covered)
                {float w=Math.Min(3.1f,g1-g0-.3f),c=(g0+g1)*.5f,y=over+.10f;Lettering(B(Part.WindowText),side,inner,c,y,w,m.Fit switch{ShopRooms.Fit.Cafe=>28,ShopRooms.Fit.Bakery=>29,ShopRooms.Fit.Food=>31,ShopRooms.Fit.Snacks=>31,ShopRooms.Fit.Pub=>31,ShopRooms.Fit.Sushi=>31,ShopRooms.Fit.Photo=>25,ShopRooms.Fit.Gym=>13,_=>30},.012f);}
            }
        }
        private static void Lettering(MapBuilder b,int side,float plane,float middle,float y,float wide,int text,float before)
        {
            float u=text%2*.5f,v=1-(text/2+1)/16f,p=plane+(side%2==0?-before:before);b.Picture(side,p,middle-wide*.5f,middle+wide*.5f,y,y+wide/8,u+.004f,u+.496f,v+.002f,v+.0605f);
        }

        // The sign over the shop: a box with light in it, or letters standing on a panel.
        private static void ShopSign(Building h,ShopSpace m,float plane,Func<Part,MapBuilder> B)
        {
            int sign=m.Sign,side=m.Side;char type=signTypes[sign];const float ratio=1024*SignRows/4096f;float wide=Math.Min(m.R-m.L+.2f,5.2f),high=wide/ratio,mid=(m.L+m.R)*.5f,sy=Base+3.57f,y0=sy-high*.5f,y1=sy+high*.5f;
            float thick=type=='P'||type=='V'?.24f:.09f,face=plane+(side%2==0?-thick-.004f:thick+.004f);int edge=type=='P'||type=='V'?1:type=='W'?4:type=='M'?1:0;
            Clad(B(Part.Storefront),side,plane,mid-wide*.5f-.03f,mid+wide*.5f+.03f,y0-.03f,y1+.03f,-.02f,thick,edge);
            int half=SignRows*2;float du=1f/SignCols,u=SignCols==4?(sign%2+(sign<half?0:2))*du:sign%2*du,v=1-(sign%half/2+1)/(float)SignRows,dv=1f/SignRows;
            void Lay(Part part,float p,float cut)=>B(part).Picture(side,p,mid-wide*(.5f-cut),mid+wide*(.5f-cut),y0+high*cut,y1-high*cut,u+du*cut,u+du*(1-cut),v+dv*cut,v+dv*(1-cut));
            Lay(Part.Sign,face,.001f);
            if(type=='P'||type=='V')return;for(int k=0;k<4;k++)Lay(Part.Letters,face+(side%2==0?-1:1)*(.022f+k*.014f),.006f);
            if(type!='W'&&!(type=='S'&&sign%2==0))return;
            // Lamps on arms that shine down on it.
            for(int k=0;k<3;k++)
            {
                float a=mid+(k-1)*wide*.34f;Vector3 P(float d,float y)=>On(side,plane,a,d,y);var metal=B(Part.Metal);metal.Rod(P(0,y1+.10f),P(.30f,y1+.20f),.010f,.010f,5,false);metal.Rod(P(.30f,y1+.20f),P(.40f,y1+.12f),.010f,.010f,5,false);
                metal.Rod(P(.42f,y1+.13f),P(.36f,y1+.02f),.025f,.075f,8);B(Part.Lamp).Disc(P(.357f,y1+.014f),(P(.36f,y1+.02f)-P(.42f,y1+.13f)).normalized,.06f,8);
            }
        }
        // Upright signs over the pavement, one above another like in any shopping street.
        private static void Uprights(Building h,int side,float plane,float at,float upper,Dice dice,Func<Part,MapBuilder> B)
        {
            int stack=1+dice.Index(Math.Min(4,h.Floors));float y=upper+.5f;bool one=dice.Next()<.4f;float size=dice.Range(.62f,.86f);
            for(int k=0;k<stack;k++)
            {
                int kind=dice.Index(BannerKinds);float bw=one?size:dice.Range(.58f,.88f),bh=bw*2,thick=.10f,bu=kind%8/8f,bv=1-(kind/8+1)/4f;if(y+bh>h.Top)break;
                Clad(B(Part.Storefront),side,plane,at-thick+.004f,at+thick-.004f,y-.03f,y+bh+.03f,.17f,.23f+bw,kind%3==0?0:1);
                float near=plane+(side%2==0?-.20f:.20f),out_=plane+(side%2==0?-.20f-bw:.20f+bw),q0=Math.Min(near,out_),q1=Math.Max(near,out_);
                foreach(int f in new[]{0,1})B(Part.Banner).Picture(side<2?2+f:f,at+(f==0?-thick:thick),q0,q1,y,y+bh,bu+.0015f,bu+.1235f,bv+.002f,bv+.248f);
                foreach(float e in new[]{y+.2f,y+bh-.26f})B(Part.Metal).Ledge(side,plane,at-.025f,at+.025f,e,e+.05f,0,.19f);y+=bh+(one?.06f:dice.Range(.08f,.6f));
            }
        }
        // Lettering in the windows, air conditioners with their pipes, and what runs down the wall.
        private static void UpperFront(Building h,int side,float plane,float a0,float a1,int bays,float upper,Func<Part,MapBuilder> B)
        {
            var dice=new Dice(h.Seed*11+side*7+3);float bay=(a1-a0)/bays;var b=B(Part.Storefront);bool flats=h.Style==Style.Apartment;
            if(!flats)for(int f=0;f<Math.Min(h.Floors,7);f++)
            {
                if(dice.Next()>(f<3?.62f:.3f))continue;int text=dice.Index(28),from=dice.Index(bays),count=1+dice.Index(Math.Min(3,bays));float wide=h.Style switch{Style.Office=>2.6f,Style.Glass=>2.6f,Style.Tile=>1.95f,_=>1.5f},y=upper+f*FloorHeight+(dice.Next()<.6f?1.06f:2.3f);
                for(int k=0;k<count&&from+k<bays;k++)Lettering(B(Part.WindowText),side,plane,a0+(from+k+.5f)*bay,y,wide,text,.02f-(f<DeepFloors?OpeningOf(h.Style).Deep:0));
            }
            if(h.Style==Style.Glass||h.Floors>9)return;
            bool photo=Rebuilt(h);
            // Streets made over have models for these, see DressWall.
            if(!flats&&!photo)for(int f=0;f<h.Floors;f++)for(int k=0;k<bays;k++)
            {
                if(dice.Next()>.2f)continue;float a=a0+(k+.5f)*bay+dice.Range(-.5f,.5f),y=upper+f*FloorHeight+.24f;
                Clad(b,side,plane,a-.40f,a+.40f,y,y+.56f,.06f,.36f,16,0,true,2);foreach(float e in new[]{-.3f,.27f})B(Part.Metal).Ledge(side,plane,a+e,a+e+.03f,y-.04f,y,0,.38f);
                Clad(b,side,plane,a+.42f,a+.46f,y+.2f,Math.Min(h.Top,y+1.0f),0,.045f,2);
            }
            // Rain pipes at the ends and a yellow gas pipe with its meters.
            if(!photo)foreach(float a in new[]{a0+.12f,a1-.12f}){B(Part.Metal).Rod(On(side,plane,a,.075f,upper),On(side,plane,a,.075f,h.Top),.045f,.045f,7,false);for(float y=upper+.6f;y<h.Top;y+=2.4f)B(Part.Metal).Ledge(side,plane,a-.07f,a+.07f,y,y+.04f,0,.13f);}
            if(h.Seed%3!=0)
            {
                float a=a0+Math.Max(1,h.Seed%bays)*bay;B(Part.LineYellow).Rod(On(side,plane,a,.05f,upper+.1f),On(side,plane,a,.05f,h.Top-1.2f),.018f,.018f,6);
                for(int f=0;f<h.Floors;f++)Clad(b,side,plane,a+.03f,a+.29f,upper+f*FloorHeight+.35f,upper+f*FloorHeight+.62f,.02f,.17f,18,0,true,2);
            }
        }

        // ---- Before the shops ----

        private enum Goods{Board,Bistro,Crates,Buckets,Boxes,Bottles,Plants,Rail}
        private static List<(Goods What,int Side,float Plane,float A0,float A1,int Sign,int Seed)> outside;
        // After everything else, so that numbers of solids stay.
        private static void PutOutside()
        {
            outside=new List<(Goods,int,float,float,float,int,int)>();
            foreach(var h in houses)for(int side=0;side<4;side++)
            {
                if(!h.Solid||(h.Shops>>side&1)==0||(h.Blind>>side&1)!=0)continue;var (count,plane,_,_)=Front(h,side);
                for(int s=0;s<count;s++)
                {
                    var m=RoomOf(h,side,s);var d=new Dice(m.Seed*5+2);float third=(m.R-m.L)/3,g0=m.DoorLeft?m.L+third+.35f:m.L+.35f,g1=m.DoorLeft?m.R-.35f:m.R-third-.35f;var kind=Goods.Plants;float wide=1.1f,chance=.45f,deep=.62f;
                    switch(m.Fit)
                    {
                        case ShopRooms.Fit.Cafe:kind=d.Next()<.6f?Goods.Bistro:Goods.Board;chance=.8f;break;case ShopRooms.Fit.Bakery:case ShopRooms.Fit.Books:kind=Goods.Board;chance=.6f;break;
                        case ShopRooms.Fit.Mart:kind=Goods.Crates;chance=1;break;case ShopRooms.Fit.Flowers:kind=Goods.Buckets;chance=1;break;case ShopRooms.Fit.Convenience:kind=Goods.Boxes;chance=.4f;break;
                        case ShopRooms.Fit.Clothes:kind=d.Next()<.4f?Goods.Rail:Goods.Board;chance=.55f;break;case ShopRooms.Fit.Food:kind=d.Next()<.6f?Goods.Board:Goods.Plants;chance=.6f;break;case ShopRooms.Fit.Pub:kind=d.Next()<.5f?Goods.Bottles:Goods.Board;chance=.75f;break;
                        case ShopRooms.Fit.Snacks:case ShopRooms.Fit.Sushi:kind=Goods.Board;chance=.6f;break;case ShopRooms.Fit.Hardware:case ShopRooms.Fit.Stationery:kind=Goods.Boxes;chance=.45f;break;
                        case ShopRooms.Fit.Pet:case ShopRooms.Fit.Music:case ShopRooms.Fit.Photo:kind=Goods.Plants;chance=.5f;break;case ShopRooms.Fit.Lobby:case ShopRooms.Fit.Vacant:chance=0;break;
                    }
                    if(kind==Goods.Board&&BoardOf(m.Sign)<0)kind=Goods.Plants;
                    if(d.Next()>chance)continue;wide=kind switch{Goods.Board=>.66f,Goods.Bistro=>1.7f,Goods.Crates=>g1-g0,Goods.Buckets=>g1-g0,Goods.Boxes=>.9f,Goods.Bottles=>1.0f,Goods.Rail=>1.4f,_=>.5f};if(wide>g1-g0)continue;
                    float a=m.DoorLeft?g1-wide:g0;if(kind==Goods.Board)a=m.DoorLeft?g0:g1-wide;var c=On(side,plane,a+wide*.5f,.35f,Base);var ahead=On(side,plane,a+wide*.5f,1.7f,Base);
                    if(SpatialCityStation.Of(c.x,c.z,2)>=0||SpatialCity.Curb(ahead.x,ahead.z,out _,out _)>-.6||SpatialCity.BlockAt(c.x,c.z)?.Walk<3)continue;
                    outside.Add((kind,side,plane,a,a+wide,m.Sign,m.Seed));var p=On(side,plane,a,.04f,0);var q=On(side,plane,a+wide,.04f+deep,0);
                    float tall=kind switch{Goods.Board=>1.0f,Goods.Bistro=>.8f,Goods.Crates=>.7f,Goods.Rail=>1.3f,Goods.Bottles=>.95f,_=>.75f};
                    poles.Add(new StaticBoxContact(new Vector3(Math.Min(p.x,q.x),-.5f,Math.Min(p.z,q.z)),new Vector3(Math.Max(p.x,q.x),Base+tall,Math.Max(p.z,q.z))));
                }
            }
        }
        private static void DrawOutside(Func<Part,float,float,MapBuilder> on)
        {
            foreach(var (what,side,plane,a0,a1,sign,seed) in outside)
            {
                float am=(a0+a1)*.5f;var c=On(side,plane,am,.35f,Base);MapBuilder B(Part p)=>on(p,c.x,c.z);var b=B(Part.Storefront);var dice=new Dice(seed*7+4);const float y=Base;
                Vector3 P(float a,float d,float up)=>On(side,plane,a,d,Base+up);
                void Box(float p0,float p1,float h0,float h1,float d0,float d1,int cell,int other=-1)=>Clad(b,side,plane,p0,p1,y+h0,y+h1,d0,d1,cell,0,true,other);
                void Pot(float a,float d,float r,float high,Part part)=>B(part).Rod(P(a,d,0),P(a,d,high),r*.8f,r,10);
                switch(what)
                {
                    case Goods.Board:
                    {
                        // Two leaning boards on a hinge.
                        int cell=BoardOf(sign);bool turned=side==0||side==3;
                        foreach(int e in new[]{0,1})
                        {
                            float foot=e==0?.62f:.10f,head=.36f+(e==0?.02f:-.02f);var n=(MapBuilder.Normal(side)*(e==0?1:-1)+Vector3.up*.27f).normalized;Vector3 L0=P(a0,foot,0),L1=P(a0,head,.98f),R1=P(a1,head,.98f),R0=P(a1,foot,0);
                            void Leaf(float cut,float up0,float up1,float out_,int k,bool text)
                            {
                                Vector3 Q(bool end,bool top){float t=top?up1:up0,s=end?1-cut:cut;var p=(L0*(1-t)+L1*t)*(1-s)+(R0*(1-t)+R1*t)*s;return p+n*out_;}bool flip=text&&turned!=(e==1);
                                b.Quad(Q(false,false),Q(false,true),Q(true,true),Q(true,false),n,CellAt(k,flip?1:0,0),CellAt(k,flip?1:0,1),CellAt(k,flip?0:1,1),CellAt(k,flip?0:1,0));if(!text)b.Quad(Q(false,false),Q(false,true),Q(true,true),Q(true,false),n*-1,CellAt(k,0,0),CellAt(k,0,1),CellAt(k,1,1),CellAt(k,1,0));
                            }
                            Leaf(0,0,1,0,sign%2==0?4:0,false);Leaf(.06f,.30f,.95f,.006f,cell,true);
                        }
                        break;
                    }
                    case Goods.Bistro:
                    {
                        var metal=B(Part.Metal);metal.Rod(P(am,.34f,.02f),P(am,.34f,.70f),.02f,.02f,6,false);metal.Rod(P(am,.34f,0),P(am,.34f,.02f),.2f,.19f,12);B(Part.Dark).Rod(P(am,.34f,.70f),P(am,.34f,.725f),.29f,.29f,18);
                        foreach(int e in new[]{-1,1})
                        {
                            float k=am+e*.58f;Box(k-.19f,k+.19f,.43f,.46f,.15f,.53f,55);float back=k+e*.18f;Box(back-.012f,back+.012f,.60f,.84f,.15f,.53f,55);
                            foreach(float d in new[]{.17f,.50f}){metal.Rod(P(back,d,0),P(back,d,.84f),.011f,.011f,5,false);metal.Rod(P(k-e*.17f,d,0),P(k-e*.17f,d,.43f),.011f,.011f,5,false);}
                        }
                        Pot(am,.34f,.0f,0,Part.Dark);Sprig(b,P(am,.34f,.78f),.14f,.2f,26,dice.Index(16),4,.4f);B(Part.Trim).Rod(P(am,.34f,.725f),P(am,.34f,.80f),.028f,.032f,8);break;
                    }
                    case Goods.Crates:
                        for(int row=0;row<2;row++)
                        {
                            float d0=row==0?.08f:.36f,d1=d0+.27f,high=row==0?.50f:.26f;Box(a0,a1,0,high,d0,d1,5);
                            for(float a=a0+.01f;a+.3f<a1;a+=.44f)
                            {
                                float e=Math.Min(a1-.01f,a+.42f);int pick=dice.Index(4);Box(a,e,high,high+.12f,d0+.01f,d1-.01f,pick%2==0?20:21);int fruit=22+dice.Index(3);
                                Vector3 p=P(a+.02f,d0+.02f,high+.13f),q=P(a+.02f,d1-.02f,high+.11f),r=P(e-.02f,d1-.02f,high+.11f),s=P(e-.02f,d0+.02f,high+.13f),m=P((a+e)*.5f,(d0+d1)*.5f,high+.20f);
                                void Slope(Vector3 f,Vector3 g,float u0,float v0,float u1,float v1)=>b.Quad(f,m,(m+g)*.5f,g,Vector3.up,CellAt(fruit,u0,v0),CellAt(fruit,.35f,.25f),CellAt(fruit,(.35f+u1)*.5f,(.25f+v1)*.5f),CellAt(fruit,u1,v1));
                                Slope(p,q,0,.5f,0,0);Slope(q,r,0,0,.7f,0);Slope(r,s,.7f,0,.7f,.5f);Slope(s,p,.7f,.5f,0,.5f);Box((a+e)*.5f-.07f,(a+e)*.5f+.07f,high+.17f,high+.27f,d1-.02f,d1-.012f,2);
                            }
                        }
                        break;
                    case Goods.Buckets:
                        for(int row=0;row<2;row++)
                        {
                            float d=row==0?.20f:.48f,lift=row==0?.28f:0;if(row==0)Box(a0,a1,0,lift,.06f,.34f,5);
                            for(float a=a0+.13f;a+.1f<a1;a+=.27f){float r=.095f;B(dice.Next()<.5f?Part.Dark:Part.Trim).Rod(P(a,d,lift),P(a,d,lift+.22f),r*.8f,r,9);if(dice.Next()<.75f)Sprig(b,P(a,d,lift+.15f),.36f,dice.Range(.32f,.42f),26,dice.Index(16),4,dice.Range(0,1.5f));else Sprig(b,P(a,d,lift+.18f),.42f,dice.Range(.4f,.6f),25,dice.Index(4),2,dice.Range(0,1.5f));}
                        }
                        break;
                    case Goods.Boxes:
                    {float a=a0;for(int k=0;k<2;k++){int n=1+dice.Index(2);for(int i=0;i<n;i++)Box(a+i*.02f,a+.42f-i*.02f,i*.3f,i*.3f+.3f,.10f,.44f,21);a+=.46f;}break;}
                    case Goods.Bottles:
                        for(int k=0;k<2;k++){int n=2+dice.Index(2);for(int i=0;i<n;i++)Box(a0+k*.5f,a0+k*.5f+.46f,i*.29f,i*.29f+.28f,.08f,.42f,20,dice.Next()<.5f?20:22-2);}break;
                    case Goods.Rail:
                    {
                        var metal=B(Part.Metal);foreach(float a in new[]{a0+.04f,a1-.04f}){metal.Rod(P(a,.35f,0),P(a,.35f,1.35f),.014f,.014f,6,false);metal.Rod(P(a,.12f,.02f),P(a,.58f,.02f),.014f,.014f,6);}metal.Rod(P(a0+.04f,.35f,1.35f),P(a1-.04f,.35f,1.35f),.014f,.014f,6);
                        for(float a=a0+.12f;a<a1-.1f;a+=.055f){int cloth=56+dice.Index(8);float w=dice.Range(.17f,.21f),len=dice.Range(.62f,.82f);Box(a,a+.032f,1.31f-len,1.31f,.35f-w,.35f+w,cloth);}break;
                    }
                    default:
                        Pot(am,.30f,.19f,.42f,sign%2==0?Part.Dark:Part.Trim);Sprig(b,P(am,.30f,.36f),.85f,dice.Range(.8f,1.1f),25,dice.Index(4),2,dice.Range(0,1.5f));break;
                }
            }
        }
    }
}
