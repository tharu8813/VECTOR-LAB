using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Streets made over with models and photographed walls, after pictures of Seoul: the first is the shopping
    // street of the old town at z = -60. The layout, the shops and all that people do there stay as they were.
    public static partial class SpatialCityScenery
    {
        // A model of Models.bytes at its place; it faces "Way".
        public readonly struct Model
        {
            public readonly string Name;public readonly Vector3 At,Way;public readonly float Scale;
            public Model(string name,Vector3 at,Vector3 way,float scale=1){Name=name;At=at;Way=way;Scale=scale;}
        }
        private static List<Model> models;
        public static IReadOnlyList<Model> Models{get{Lay();return models;}}
        // For comparing pictures: the street as it was before. -vector-old-street, or set before the town is laid out.
        public static bool OldStreets=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-old-street")>=0;
        private const float StreetWest=899,StreetEast=967.5f,StreetSouth=-92.6f,StreetNorth=-25.2f,StreetMiddle=-60;
        public static bool Rebuilt(float x,float z)=>!OldStreets&&SpatialCity.Seoul&&x>StreetWest&&x<StreetEast&&z>StreetSouth&&z<StreetNorth;
        private static bool Rebuilt(Building h)=>h.Solid&&h.Venue==null&&Rebuilt((h.X0+h.X1)*.5f,(h.Z0+h.Z1)*.5f);
        // Neighbours never wear the same wall.
        private static Part WallOf(Building h)
        {
            int along=(h.X0+h.X1)*.5f<916.5f?0:(h.X0+h.X1)*.5f<931.6f?1:(h.X0+h.X1)*.5f<949.8f?2:3;
            return (h.Z0+h.Z1)*.5f<StreetMiddle?new[]{Part.WallRedBrick,Part.WallSquareTile,Part.WallLongTile,Part.WallGranite}[along]:new[]{Part.WallLongTile,Part.WallRedBrick,Part.WallPlaster,Part.WallStucco}[along];
        }
        // After everything else, so that numbers of solids stay.
        private static void Rebuild()
        {
            models=new List<Model>();if(OldStreets||!SpatialCity.Seoul)return;
            foreach(var h in houses)if(Rebuilt(h))for(int side=0;side<4;side++)if((h.Shops>>side&1)!=0&&(h.Blind>>side&1)==0)DressWall(h,side);
            var posts=new List<Vector3>();var d=new Dice(77);float walk=(float)SpatialCity.Half(SpatialCity.Road.Bays)+.72f;
            foreach(int side in new[]{-1,1})
            {
                float z=StreetMiddle+side*walk;var road=Vector3.forward*-side;
                foreach(float want in new[]{918f,946.5f})if(Place(want,z,.45f,6,out float x)){var foot=new Vector3(x,Base,z);posts.Add(foot);Post(foot,road,side<0);}
                foreach(float want in new[]{927f,937f,955.5f})if(Place(want,z,.9f,4,out float x))Tub(new Vector3(x,Base,z),road);
                if(Place(908f,z,.8f,5,out float c)){var foot=new Vector3(c,Base,z);models.Add(new Model("Cabinet",foot,road*-1));Stop(foot,.24f,.5f,1.12f,Vector3.right);}
                foreach(float want in new[]{911f,935f,949f})if(Place(want,z,.6f,5,out float r))Refuse(new Vector3(r,Base,z),d);
            }
            // Wires from post to post, over the street and down to the houses.
            for(int i=0;i+1<posts.Count;i+=2)
            {
                var a=posts[i];var b=posts[i+1];
                foreach(float across in new[]{-.62f,0,.62f}){Hang(a+new Vector3(0,9.62f,across),b+new Vector3(0,9.62f,across),.55f,.012f);Hang(a+new Vector3(0,8.52f,across),b+new Vector3(0,8.52f,across),.6f,.011f);}
                foreach(var line in new[]{(6.3f,.75f,.022f),(6.15f,.95f,.03f),(5.95f,.70f,.016f)})Hang(a+Vector3.up*line.Item1,b+Vector3.up*line.Item1,line.Item2,line.Item3);
            }
            if(posts.Count==4){Hang(posts[0]+Vector3.up*8.4f,posts[2]+Vector3.up*8.3f,.35f,.014f);Hang(posts[1]+Vector3.up*6.4f,posts[3]+Vector3.up*6.2f,.4f,.02f);Hang(posts[1]+Vector3.up*8.4f,posts[2]+Vector3.up*8.3f,.7f,.012f);}
            foreach(var p in posts)foreach(var h in houses)
            {
                if(!Rebuilt(h)||(h.Z0<StreetMiddle)!=(p.z<StreetMiddle)||h.X1<p.x-16||h.X0>p.x+16)continue;
                float x=Math.Max(h.X0+.4f,Math.Min(h.X1-.4f,p.x+(h.X0+h.X1-2*p.x)*.3f)),wall=p.z<StreetMiddle?h.Z1+.06f:h.Z0-.06f;
                Hang(p+Vector3.up*7.4f,new Vector3(x,Math.Min(h.Top-.5f,Base+7.2f),wall),.35f,.012f);Hang(p+Vector3.up*6.2f,new Vector3(x+.5f,Math.Min(h.Top-.8f,Base+6.6f),wall),.5f,.017f);
            }
        }
        // The nearest place at the kerb with nothing else about it.
        private static bool Place(float want,float z,float room,float most,out float x)
        {
            for(float away=0;away<=most;away+=.25f)foreach(int s in new[]{1,-1})
            {
                x=want+s*away;bool free=x>StreetWest+3&&x<StreetEast-6;
                foreach(var p in poles)if(free&&p.Max.x>x-room&&p.Min.x<x+room&&p.Max.z>z-.5f&&p.Min.z<z+.5f)free=false;
                foreach(var t in things)if(free&&t.Name!="Cover"&&Math.Abs(t.At.x-x)<room+.4f&&Math.Abs(t.At.z-z)<1)free=false;
                foreach(var m in models)if(free&&m.At.y<Base+.5f&&Math.Abs(m.At.x-x)<room+.5f&&Math.Abs(m.At.z-z)<1)free=false;
                foreach(var b in bits)if(free&&b.Center.y<1.2f&&b.Center.y>Base+.01f&&Math.Abs(b.Center.x-x)<room+b.Size.x*.5f&&Math.Abs(b.Center.z-z)<.6f+b.Size.z*.5f)free=false;
                if(free)return true;
            }
            x=0;return false;
        }
        private static void Hang(Vector3 a,Vector3 b,float sag,float thick)
        {
            const int n=9;var last=a;for(int k=1;k<=n;k++){float t=k/(float)n;var p=a+(b-a)*t-Vector3.up*(sag*4*t*(1-t));bars.Add((last,p,thick,thick,Part.Cable,4));last=p;}
        }
        // A post of concrete, as everywhere in Seoul, with what the power company hangs on it.
        private static void Post(Vector3 foot,Vector3 road,bool transformers)
        {
            const float high=10.4f;var top=foot+Vector3.up*high;bars.Add((foot-Vector3.up*.3f,top,.165f,.105f,Part.Trim,14));poles.Add(new StaticBoxContact(new Vector3(foot.x-.16f,-.5f,foot.z-.16f),new Vector3(foot.x+.16f,Base+high,foot.z+.16f)));
            // Yellow and black against cars, and steps for those who climb.
            for(int k=0;k<6;k++)bars.Add((foot+Vector3.up*(.35f+k*.2f),foot+Vector3.up*(.55f+k*.2f),.170f-k*.0012f,.169f-k*.0012f,k%2==0?Part.LineYellow:Part.Dark,14));
            for(int k=0;k<11;k++){float y=2.6f+k*.45f;var way=Vector3.right*(k%2==0?1:-1);bars.Add((foot+Vector3.up*y+way*.12f,foot+Vector3.up*y+way*.30f,.009f,.009f,Part.Metal,5));}
            foreach(float y in new[]{8.65f,7.55f})models.Add(new Model("Insulators",foot+Vector3.up*y+Vector3.right*.12f,Vector3.right,1.45f));
            if(transformers)foreach(int s in new[]{-1,1})models.Add(new Model("Transformer",foot+Vector3.up*6.55f+Vector3.right*(s*.42f)+road*.1f,road,1.35f));
            models.Add(new Model("PowerBox",foot+Vector3.up*1.75f-road*.20f,road*-1,1.1f));models.Add(new Model("CableBox",foot+Vector3.up*6.0f+road*.14f,road,1.8f));
            bars.Add((foot+Vector3.up*2.3f-road*.17f,foot+Vector3.up*5.9f-road*.15f,.022f,.022f,Part.Metal,6));
        }
        // A tub with green in it between the parked cars and the people.
        private static void Tub(Vector3 foot,Vector3 road)
        {
            models.Add(new Model("Planter",foot,road*-1));for(int k=-1;k<=1;k++)bushes.Add((foot+new Vector3(k*.36f,.56f,0),.24f));
            poles.Add(new StaticBoxContact(new Vector3(foot.x-.63f,-.5f,foot.z-.24f),new Vector3(foot.x+.63f,Base+.6f,foot.z+.24f)));
        }
        // Bags and boxes put out for the night.
        private static void Refuse(Vector3 foot,Dice d)
        {
            Vector3 Way(){double t=d.Next()*2*Math.PI;return new Vector3((float)Math.Sin(t),0,(float)Math.Cos(t));}
            int bags=2+d.Index(3);for(int k=0;k<bags;k++)models.Add(new Model("Bag",foot+new Vector3((k-(bags-1)*.5f)*.42f,0,d.Range(-.12f,.12f)),Way(),d.Range(.8f,1.1f)));
            if(d.Next()<.7f)models.Add(new Model("Box",foot+new Vector3(bags*.21f+.28f,0,.05f),Way(),1));
        }
        // What hangs on a front above the shops, and what stands before them.
        private static void DressWall(Building h,int side)
        {
            float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1,upper=Base+ShopHeight;var way=MapBuilder.Normal(side);
            int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));float bay=(a1-a0)/bays;var d=new Dice(h.Seed*17+side);
            Vector3 P(float a,float before,float y)=>On(side,plane,a,before,y);
            for(int f=0;f<Math.Min(h.Floors,8);f++)for(int k=0;k<bays;k++)
            {
                if(d.Next()>.34f)continue;float a=a0+(k+.5f)*bay+d.Range(-.45f,.45f),y=upper+f*FloorHeight-.12f;
                models.Add(new Model(d.Next()<.3f?"AirconOld":"Aircon",P(a,.27f,y),way,.92f));
                // Its pipe goes up to the window.
                bars.Add((P(a+.42f,.10f,y+.5f),P(a+.46f,.04f,y+1.25f),.022f,.022f,Part.Trim,6));
            }
            if(h.Floors<=5)foreach(float a in new[]{a0+.16f,a1-.16f})
            {
                models.Add(new Model("GutterFoot",P(a,.14f,upper-.05f),way,.8f));for(float y=upper+.27f;y+.8f<h.Top;y+=.8f)models.Add(new Model("Gutter",P(a,.09f,y),way,.8f));
            }
            // Telephone and television run along the wall from box to box.
            float line=upper+FloorHeight-.28f;if(h.Floors<2)line=upper+.2f;var last=P(a0+.5f,.03f,line);
            for(int k=1;k<bays;k++)
            {
                var next=P(a0+k*bay+d.Range(-.3f,.3f),.03f,line+d.Range(-.05f,.05f));bars.Add((last,next,.011f,.011f,Part.Cable,4));if(d.Next()<.5f){models.Add(new Model("CableBox",next-Vector3.up*.14f,way,1.35f));bars.Add((next-Vector3.up*.75f,next+Vector3.up*.35f,.009f,.009f,Part.Cable,4));}last=next;
            }
            var (count,_,_,_)=Front(h,side);
            for(int s=0;s<count;s++)
            {
                var m=RoomOf(h,side,s);if(m.Fit==ShopRooms.Fit.Lobby||m.Fit==ShopRooms.Fit.Vacant)continue;
                float third=(m.R-m.L)/3,g0=m.DoorLeft?m.L+third+.4f:m.L+.3f,g1=m.DoorLeft?m.R-.3f:m.R-third-.4f;bool taken=false;foreach(var o in outside)taken|=o.Side==side&&Math.Abs(o.Plane-plane)<1&&o.A1>g0-.1f&&o.A0<g1+.1f;
                if(taken||g1-g0<1)continue;var along=side<2?Vector3.forward:Vector3.right;float mid=(g0+g1)*.5f;
                switch(m.Fit)
                {
                    case ShopRooms.Fit.Food:case ShopRooms.Fit.Pub:case ShopRooms.Fit.Cafe:case ShopRooms.Fit.Snacks:case ShopRooms.Fit.Sushi:case ShopRooms.Fit.Bakery:
                        if(g1-g0<1.9f)goto default;
                        models.Add(new Model("Chair",P(mid-.66f,.42f,Base),along,.92f));models.Add(new Model("Chair",P(mid+.66f,.42f,Base),along*-1,.92f));
                        bars.Add((P(mid,.42f,Base),P(mid,.42f,Base+.7f),.025f,.025f,Part.Metal,8));bars.Add((P(mid,.42f,Base+.70f),P(mid,.42f,Base+.725f),.31f,.31f,Part.Trim,20));break;
                    case ShopRooms.Fit.Mart:case ShopRooms.Fit.Hardware:case ShopRooms.Fit.Electronics:case ShopRooms.Fit.Books:
                        for(int k=0;k<2;k++)models.Add(new Model("Crate",P(g0+.3f,.30f,Base+k*.24f),way));models.Add(new Model("Box",P(g0+.85f,.32f,Base),along,.95f));if(d.Next()<.6f)models.Add(new Model("Box",P(g0+.84f,.33f,Base+.32f),way,.85f));break;
                    default:
                        models.Add(new Model("Pot",P(m.DoorLeft?g0:g1,.26f,Base),way,2.4f));models.Add(new Model("Pot",P(m.DoorLeft?g0+.5f:g1-.5f,.24f,Base),along,1.8f));break;
                }
            }
        }
    }
}
