using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The small things of a street: shops one can look into, covers and drains in
    // the road, bins, hydrants, switch boxes, benches and bicycles on the pavement.
    public static partial class SpatialCityScenery
    {
        public const float ShopDepth=2.4f;
        // Push that a litter bin and a hydrant stand, Ns.
        public const float BinLimit=350,HydrantLimit=2600;

        // Somebody in a shop, who sells or looks at the shelves. Known once the town is drawn.
        public readonly struct Guest
        {public readonly Vector3 Position;public readonly double Heading;public readonly int Look;public readonly TownPeople.Kind Kind;public Guest(Vector3 position,double heading,int look,TownPeople.Kind kind){Position=position;Heading=heading;Look=look;Kind=kind;}}
        // What they do in a shop, by their number.
        private static readonly TownPeople.Kind[] idles={TownPeople.Kind.Idle,TownPeople.Kind.Waiting,TownPeople.Kind.Look,TownPeople.Kind.Waiting,TownPeople.Kind.Text,TownPeople.Kind.Look,TownPeople.Kind.Phone};
        private static readonly List<Guest> guests=new List<Guest>();
        public static IReadOnlyList<Guest> Guests=>guests;

        // A room behind the window between l and r. "from" and "to" tell where the next side of the house has rooms too.
        private static void ShopRoom(int side,float inner,float l,float r,int kind,bool from,bool to,Dice dice,MapBuilder shop,MapBuilder dark,MapBuilder metal,MapBuilder wood,MapBuilder glass,MapBuilder poster)
        {
            float s=side%2==0?1:-1;const float low=Base+.02f,high=Base+3.03f;float al=l+(from?ShopDepth:0),ar=r-(to?ShopDepth:0);
            if(ar-al<.4f){float m=(al+ar)*.5f;al=m-.2f;ar=m+.2f;}
            Vector3 V(float deep,float along,float y)=>side<2?new Vector3(inner+s*deep,y,along):new Vector3(along,y,inner+s*deep);
            Vector3 right=side<2?Vector3.forward:Vector3.right,front=MapBuilder.Normal(side);
            float u0=kind%4/4f,v0=kind/4*.5f;bool turned=side==0||side==3;
            // A place in the picture of this room, 0 to 1 both ways.
            Vector3 T(float u,float v)=>new Vector3(u0+.002f+.246f*u,v0+.002f+.496f*v,0);
            float U(float t)=>turned?1-t:t;
            shop.Quad(V(ShopDepth,al,low),V(ShopDepth,al,high),V(ShopDepth,ar,high),V(ShopDepth,ar,low),front,T(U(0),.04f),T(U(0),.86f),T(U(1),.86f),T(U(1),.04f));
            shop.Quad(V(0,l,low),V(ShopDepth,al,low),V(ShopDepth,ar,low),V(0,r,low),Vector3.up,T(U(0),.008f),T(U(0),.038f),T(U(1),.038f),T(U(1),.008f));
            shop.Quad(V(0,l,high),V(ShopDepth,al,high),V(ShopDepth,ar,high),V(0,r,high),Vector3.down,T(U(0),.985f),T(U(0),.875f),T(U(1),.875f),T(U(1),.985f));
            // The walls at both ends show the ends of the same picture, turned round the corner.
            float share=.45f;
            shop.Quad(V(0,l,low),V(0,l,high),V(ShopDepth,al,high),V(ShopDepth,al,low),right,T(U(share),.04f),T(U(share),.86f),T(U(0),.86f),T(U(0),.04f));
            shop.Quad(V(0,r,low),V(0,r,high),V(ShopDepth,ar,high),V(ShopDepth,ar,low),right*-1,T(U(1-share),.04f),T(U(1-share),.86f),T(U(1),.86f),T(U(1),.04f));
            void Block(MapBuilder on,float d0,float d1,float a0,float a1,float y0,float y1)
            {
                var p=V(d0,a0,y0);var q=V(d1,a1,y1);on.Box(Math.Min(p.x,q.x),Math.Max(p.x,q.x),y0,y1,Math.Min(p.z,q.z),Math.Max(p.z,q.z),y0>low+.05f);
            }
            // A stand with goods on all sides, painted with a piece of the picture.
            void Goods(float d0,float d1,float a0,float a1,float top,float p0,float p1,float q0,float q1)
            {
                shop.Quad(V(d0,a0,low),V(d0,a0,top),V(d0,a1,top),V(d0,a1,low),front,T(p0,q0),T(p0,q1),T(p1,q1),T(p1,q0));
                float end=p0+(p1-p0)*Math.Min(1,(d1-d0)/(a1-a0));
                shop.Quad(V(d0,a0,low),V(d0,a0,top),V(d1,a0,top),V(d1,a0,low),right*-1,T(p0,q0),T(p0,q1),T(end,q1),T(end,q0));
                shop.Quad(V(d0,a1,low),V(d0,a1,top),V(d1,a1,top),V(d1,a1,low),right,T(p0,q0),T(p0,q1),T(end,q1),T(end,q0));
                shop.Quad(V(d0,a0,top),V(d1,a0,top),V(d1,a1,top),V(d0,a1,top),Vector3.up,T(p0,.2f),T(p0,.21f),T(p1,.21f),T(p1,.2f));
            }
            float wide=r-l;bool doorLeft=dice.Next()<.5f;float third=wide/3,d0a=doorLeft?l+.02f:r-third,d1a=doorLeft?l+third:r-.02f,g0=doorLeft?l+third+.15f:l+.25f,g1=doorLeft?r-.25f:r-third-.15f,gm=(g0+g1)*.5f;
            switch(kind)
            {
                case 0:Goods(.75f,1.2f,g0+.1f,g1-.2f,Base+1.3f,.04f,.46f,.06f,.40f);break;
                case 2:Goods(.7f,1.15f,g0+.1f,g1-.1f,Base+1.15f,.60f,.98f,.10f,.46f);break;
                case 5:Goods(.7f,1.0f,g0+.2f,g1-.4f,Base+1.45f,.06f,.61f,.23f,.47f);break;
                case 6:Goods(.25f,.55f,g0,g1,Base+.55f,.04f,.96f,.08f,.27f);Goods(.55f,.9f,g0,g1,Base+.95f,.04f,.96f,.26f,.62f);break;
                case 7:Goods(.8f,1.2f,g0+.2f,g1-.2f,Base+1.2f,.03f,.5f,.44f,.84f);break;
                case 4:Block(wood,.8f,1.4f,g0+.2f,g1-.3f,Base+.70f,Base+.75f);Block(dark,.85f,.88f,g0+.22f,g1-.32f,Base+.05f,Base+.70f);Block(dark,.95f,.98f,gm-.25f,gm+.25f,Base+.84f,Base+1.16f);Block(dark,.93f,1.02f,gm-.06f,gm+.06f,Base+.75f,Base+.85f);break;
                default:
                    foreach(float d in new[]{.55f,1.55f})for(int k=0;k<2;k++)
                    {
                        float a=g0+(g1-g0)*(k==0?.24f:.78f);Block(wood,d-.3f,d+.3f,a-.38f,a+.38f,Base+.70f,Base+.74f);Block(dark,d-.03f,d+.03f,a-.03f,a+.03f,low,Base+.70f);Block(dark,d-.2f,d+.2f,a-.2f,a+.2f,low,Base+.04f);
                        foreach(int e in new[]{-1,1}){float c=a+e*.55f;Block(wood,d-.19f,d+.19f,c-.18f,c+.18f,Base+.46f,Base+.50f);Block(wood,d-.19f,d+.19f,c+e*.16f-.02f,c+e*.16f+.02f,Base+.50f,Base+.92f);foreach(int f in new[]{-1,1})Block(dark,d+f*.16f-.015f,d+f*.16f+.015f,c-.015f,c+.015f,low,Base+.46f);}
                        // Two who eat here and talk to each other.
                        var middle=V(d,a,low);int lot=Math.Abs((int)(middle.x*131)*7919^(int)(middle.z*173)*104729)%1000;
                        if(lot<430&&a-.55f>l+.3f&&a+.55f<r-.3f&&!guests.Exists(g=>(g.Position-middle).sqrMagnitude<1.6f))foreach(int e in new[]{-1,1})
                        {var way=right*-e;guests.Add(new Guest(V(d,a+e*.55f,low),Math.Atan2(way.z,way.x),lot*7+(e>0?3:0),lot%3==0?TownPeople.Kind.Sit:(lot%2==0)==(e>0)?TownPeople.Kind.Talk:TownPeople.Kind.Listen));}
                    }
                    break;
            }
            // Frame, door and the pane itself.
            for(int k=1;k<3;k++)Block(dark,-.03f,.04f,l+k*third-.028f,l+k*third+.028f,low,high);
            Block(dark,-.03f,.04f,l,r,Base+2.40f,Base+2.46f);
            // The door itself is hung by CityView; here is what stands still beside and above it.
            float bottom=.10f,sill=.18f,mid=doorLeft?l+third*.5f:r-third*.5f,half=LeafHalf(third),e0=mid-half,e1=mid+half;
            Block(dark,-.03f,.04f,d0a,e0-.02f,low,Base+bottom);Block(dark,-.03f,.04f,e1+.02f,d1a,low,Base+bottom);foreach(float e in new[]{e0-.032f,e1+.002f})Block(dark,-.03f,.04f,e,e+.03f,low,Base+2.40f);Block(dark,-.06f,.04f,doorLeft?d1a:l,doorLeft?r:d0a,low,Base+sill);
            void Pane(float a,float b,float y0,float y1)=>glass.Quad(V(-.005f,a,y0),V(-.005f,a,y1),V(-.005f,b,y1),V(-.005f,b,y0),front);
            Pane(l,e0,low,high);Pane(e1,r,low,high);Pane(e0,e1,Base+2.43f,high);
            {
                // Behind the tables or in the aisle between stand and shelves.
                bool tables=kind==1||kind==3;float deep=tables?2.06f:1.78f,low0=al+.45f,high0=ar-.45f;double street=Math.Atan2(front.z,front.x);
                if(high0-low0>1.2f)
                {
                    // Not on the toes of somebody at a table.
                    void Stands(Vector3 place,double way){int look=dice.Index(997);foreach(var g in guests)if((g.Position-place).sqrMagnitude<.8f)return;guests.Add(new Guest(place,way,look,idles[look%idles.Length]));}
                    float first=dice.Range(low0,high0);if(dice.Next()<.6f)Stands(V(deep,first,low),street+dice.Range(-.35f,.35f));
                    float second=first+(first<(low0+high0)*.5f?1:-1)*dice.Range(.75f,1.3f);
                    if(!tables&&dice.Next()<.45f)Stands(V(deep-.05f,Math.Max(low0,Math.Min(high0,second)),low),street+Math.PI+dice.Range(-.5f,.5f));
                }
            }
            if(dice.Next()<.55f)
            {
                // Only what the shop has to do with; nothing in the window of the others.
                int pick=dice.Index(BannerKinds);pick=kind switch{1=>8,2=>15,3=>7,4=>pick%3==0?2:pick%3==1?6:14,7=>3,_=>-1};if(pick<0)return;
                float bu=pick%8/8f,bv=pick/8*.5f,a=dice.Range(g0+.3f,Math.Max(g0+.31f,g1-.3f)),y=Base+dice.Range(1.0f,1.3f);
                float w=.17f,h=.68f;Vector3 P(bool more,bool top)=>new Vector3(bu+.004f+(more!=turned?.117f:0),bv+(top?.49f:.01f),0);
                poster.Quad(V(-.012f,a-w,y),V(-.012f,a-w,y+h),V(-.012f,a+w,y+h),V(-.012f,a+w,y),front,P(false,false),P(false,true),P(true,true),P(true,false));
            }
        }
        // Covers and drains in the road, and what stands along the kerb between trees and lamps.
        private static void FurnishKerb(SpatialCity.Link l)
        {
            Vector3 At(double across,double along,float y)=>l.AlongZ?new Vector3((float)(l.At+across),y,(float)along):new Vector3((float)along,y,(float)(l.At+across));
            void Piece(double across,double along,float y0,float y1,float wide,float length,Part part)
            {var c=At(across,along,(y0+y1)*.5f);bits.Add((c,l.AlongZ?new Vector3(wide,y1-y0,length):new Vector3(length,y1-y0,wide),part));}
            void Solid(double across,double along,float wide,float length,float high)
            {var c=At(across,along,0);float x=(l.AlongZ?wide:length)*.5f,z=(l.AlongZ?length:wide)*.5f;poles.Add(new StaticBoxContact(new Vector3(c.x-x,-.5f,c.z-z),new Vector3(c.x+x,Base+high,c.z+z)));}
            double from=l.Begin,to=l.End,half=SpatialCity.Half(l.Kind),bay=SpatialCity.Bay(l.Kind);var dice=new Dice((int)(l.At*31+from*17)+(l.AlongZ?5:0));
            if(to-from<20)return;
            for(double a=from+dice.Range(6,16);a<to-6;a+=dice.Range(26,44))
            {
                // Iron cover in the wheel track or the middle of a lane.
                int side=dice.Next()<.5f?-1:1;double across=side*Math.Min(half-1.2,dice.Range(1.0f,2.4f));
                things.Add(("Cover",At(across,a,0),dice.Next()<.5f?Vector3.forward:Vector3.right));
            }
            if(l.Kind==SpatialCity.Road.Lane)return;
            foreach(int side in new[]{-1,1})for(double a=from+dice.Range(4,14);a<to-4;a+=dice.Range(19,27))
            {
                double across=side*(half-.23);Piece(across,a,-.05f,.005f,.34f,.52f,Part.Metal);Piece(across,a,-.05f,.006f,.28f,.46f,Part.Dark);
                for(int k=-3;k<=3;k++)Piece(across,a+k*.065,-.04f,.0085f,.28f,.018f,Part.Metal);
            }
            // Between the poles, which stand every nine metres.
            int spaces=Math.Max(1,(int)Math.Round((to-from-6)/9.0));double step=(to-from-6)/spaces;
            foreach(int side in new[]{-1,1})
            {
                var there=At(side*(half+1),(from+to)*.5,0);var block=SpatialCity.BlockAt(there.x,there.z);if(block==null||block.Walk<3)continue;
                for(int n=0;n<spaces;n++)
                {
                    double a=from+3+(n+.5)*step;float pick=dice.Next();var foot=At(side*(half+.72),a,Base);if(SpatialCityStation.Clear(foot.x,foot.z))continue;
                    Vector3 road=l.AlongZ?Vector3.right*-side:Vector3.forward*-side,along_=l.AlongZ?Vector3.forward:Vector3.right;
                    if(pick<.16f)
                    {
                        var bin=Pole(foot,.21f,BinLimit);bin.Rods.Add((foot,foot+Vector3.up*.78f,.19f,.21f));bin.Rods.Add((foot+Vector3.up*.78f,foot+Vector3.up*.91f,.225f,.225f));bin.Thing="Bin";bin.Way=along_;
                    }
                    else if(pick<.24f)
                    {
                        var h=Pole(foot,.13f,HydrantLimit);h.Rods.Add((foot,foot+Vector3.up*.60f,.10f,.085f));h.Rods.Add((foot+Vector3.up*.60f,foot+Vector3.up*.74f,.10f,.03f));h.Rods.Add((foot,foot+Vector3.up*.05f,.15f,.15f));
                        var across=l.AlongZ?Vector3.forward:Vector3.right;h.Rods.Add((foot+Vector3.up*.45f-across*.16f,foot+Vector3.up*.45f+across*.16f,.05f,.05f));h.Thing="Hydrant";h.Way=road;
                    }
                    else if(pick<.32f)
                    {
                        Piece(side*(half+.72),a,Base,Base+.1f,.5f,1.12f,Part.Curb);foreach(int e in new[]{-1,1})things.Add(("Cabinet",At(side*(half+.72),a+e*.265,Base+.1f),road*-1));
                        Solid(side*(half+.72),a,.48f,1.08f,1.22f);
                    }
                    else if(pick>.92f)
                    {
                        foreach(int e in new[]{-1,1}){things.Add(("Planter",At(side*(half+.72),a+e*.47,Base),road*-1));foreach(int f in new[]{-1,0,1})bushes.Add((At(side*(half+.72),a+e*.47+f*.26,Base+.52f),.21f));}
                        Solid(side*(half+.72),a,.44f,1.88f,.7f);
                    }
                    else if(pick<.46f)Bench(foot.x,foot.z,-side,l.AlongZ);
                    else if(pick<.58f)
                    {
                        int count=2+dice.Index(3);for(int k=0;k<count;k++)Bicycle(At(side*(half+.72),a+(k-(count-1)*.5)*.62,Base),l.AlongZ?Vector3.right*side:Vector3.forward*side,dice);
                        Solid(side*(half+.72),a,.9f,count*.62f,.95f);
                    }
                }
            }
        }
        private static void Bicycle(Vector3 at,Vector3 way,Dice dice)
        {
            var part=dice.Index(4) switch{0=>Part.Red,1=>Part.Panel,2=>Part.Metal,_=>Part.Dark};var side=Vector3.Cross(Vector3.up,way);var lean=side*.09f;
            // Seen from its side: forward, up; leaning on its stand.
            Vector3 P(float f,float u,float s=0)=>at+way*f+Vector3.up*u+lean*u+side*s;
            void Bar(Vector3 a,Vector3 b,float r,Part p,int sides=5)=>bars.Add((a,b,r,r,p,sides));
            foreach(float w in new[]{-.33f,.33f})
            {
                const int n=12;for(int k=0;k<n;k++){double a=2*Math.PI*k/n,b=2*Math.PI*(k+1)/n;Bar(P(w+.29f*(float)Math.Cos(a),.31f+.29f*(float)Math.Sin(a)),P(w+.29f*(float)Math.Cos(b),.31f+.29f*(float)Math.Sin(b)),.016f,Part.Dark,4);}
                for(int k=0;k<4;k++){double a=Math.PI*k/4;float c=.28f*(float)Math.Cos(a),d=.28f*(float)Math.Sin(a);Bar(P(w-c,.31f-d),P(w+c,.31f+d),.0025f,Part.Metal,3);}
            }
            Vector3 seat=P(-.14f,.78f),crank=P(-.03f,.30f),head=P(.24f,.74f);
            Bar(seat,crank,.014f,part);Bar(seat,head,.014f,part);Bar(crank,head,.016f,part);Bar(P(-.33f,.31f),crank,.010f,part);Bar(P(-.33f,.31f),seat,.009f,part);Bar(head,P(.33f,.31f),.012f,part);
            Bar(seat,P(-.15f,.86f),.012f,Part.Metal);Bar(P(-.27f,.88f),P(-.04f,.875f),.04f,Part.Dark);Bar(head,P(.22f,.92f),.012f,Part.Metal);Bar(P(.20f,.92f,-.26f),P(.20f,.92f,.26f),.012f,Part.Dark);Bar(P(-.03f,.30f,-.09f),P(-.03f,.30f,.09f),.012f,Part.Metal);
        }
    }
}
