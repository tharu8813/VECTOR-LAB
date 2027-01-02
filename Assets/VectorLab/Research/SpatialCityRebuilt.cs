using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The old town made over with models and photographed walls, after pictures of Seoul. The layout, the shops
    // and all that people do there stay as they were.
    public static partial class SpatialCityScenery
    {
        // A model of Models.bytes at its place; it faces "Way". Of rain pipes so many pieces stand on each other.
        public readonly struct Model
        {
            public readonly string Name;public readonly Vector3 At,Way;public readonly float Scale;public readonly int Pieces;
            public Model(string name,Vector3 at,Vector3 way,float scale=1,int pieces=1){Name=name;At=at;Way=way;Scale=scale;Pieces=pieces;}
        }
        private static List<Model> models;
        public static IReadOnlyList<Model> Models{get{Lay();return models;}}
        // For comparing pictures: the town as it was before. -vector-old-street, or set before the town is laid out.
        public static bool OldStreets=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-old-street")>=0;
        public static bool Rebuilt(float x,float z)=>!OldStreets&&SpatialCity.Seoul&&SpatialCity.OldTown(x,z)&&SpatialCity.BlockAt(x,z)!=null;
        private static Dictionary<Building,Part> walls;
        // Posts of the lanes, with the way to the lane.
        private static readonly List<(Vector3 Foot,Vector3 Road,bool Transformer)> lanePosts=new List<(Vector3,Vector3,bool)>();
        private static bool Rebuilt(Building h)=>walls!=null&&walls.ContainsKey(h);

        // After everything else, so that numbers of solids stay.
        private static void Rebuild()
        {
            models=new List<Model>();walls=new Dictionary<Building,Part>();if(OldStreets){lanePosts.Clear();return;}
            ChooseWalls();
            foreach(var h in houses)
            {
                if(!h.Solid||h.Venue!=null||h.Style==Style.Apartment||h.Shape==Shape.Tower)continue;
                for(int side=0;side<4;side++)if((h.Blind>>side&1)==0)
                {
                    bool shops=(h.Shops>>side&1)!=0;if(walls.ContainsKey(h)&&(shops||h.Shape==Shape.Villa||h.Shape==Shape.Cottage))DressWall(h,side,shops);if(shops)DressDoors(h,side);
                }
            }
            foreach(var l in SpatialCity.Links)
                if((l.Kind==SpatialCity.Road.Bays||l.Kind==SpatialCity.Road.Street)&&l.End-l.Begin>24&&SpatialCity.OldTown(l.A.X,l.A.Z)&&SpatialCity.OldTown(l.B.X,l.B.Z))DressStreet(l);
            foreach(var p in lanePosts)Hardware(p.Foot,p.Road,7.66f,.75f,p.Transformer);lanePosts.Clear();
        }
        // By what the house was built of, and never the same wall as a neighbour.
        private static void ChooseWalls()
        {
            var brick=new[]{Part.WallRedBrick,Part.WallDarkBrick,Part.WallPlaster,Part.WallRedBrick,Part.WallStucco,Part.WallDarkBrick};
            var tile=new[]{Part.WallSquareTile,Part.WallLongTile,Part.WallBrownTile,Part.WallRedBrick,Part.WallWhiteTile,Part.WallLongTile};
            var office=new[]{Part.WallGranite,Part.WallLongTile,Part.WallStucco,Part.WallWhiteTile,Part.WallPlaster,Part.WallBrownTile};
            // Nobody builds forty floors of brick.
            var tower=new[]{Part.WallGranite,Part.WallWhiteTile,Part.WallLongTile,Part.WallGranite,Part.WallStucco};
            const float cell=64;var grid=new Dictionary<(int,int),List<(Building H,Part P)>>();
            foreach(var h in houses)
            {
                if(!h.Solid||h.Venue!=null||h.Style==Style.Glass||h.Style==Style.Apartment)continue;
                var list=h.Shape==Shape.Tower||h.Floors>14?tower:h.Style==Style.Brick?brick:h.Style==Style.Tile?tile:office;int first=h.Seed/7%list.Length;var part=list[first];
                int cx0=(int)Math.Floor((h.X0-3)/cell),cx1=(int)Math.Floor((h.X1+3)/cell),cz0=(int)Math.Floor((h.Z0-3)/cell),cz1=(int)Math.Floor((h.Z1+3)/cell);
                for(int k=0;k<list.Length;k++)
                {
                    part=list[(first+k)%list.Length];bool taken=false;
                    for(int cx=cx0;cx<=cx1&&!taken;cx++)for(int cz=cz0;cz<=cz1&&!taken;cz++)if(grid.TryGetValue((cx,cz),out var near))
                        foreach(var other in near)if(other.P==part&&other.H.X1>h.X0-3&&other.H.X0<h.X1+3&&other.H.Z1>h.Z0-3&&other.H.Z0<h.Z1+3){taken=true;break;}
                    if(!taken)break;
                }
                walls.Add(h,part);
                int hx0=(int)Math.Floor(h.X0/cell),hx1=(int)Math.Floor(h.X1/cell),hz0=(int)Math.Floor(h.Z0/cell),hz1=(int)Math.Floor(h.Z1/cell);
                for(int cx=hx0;cx<=hx1;cx++)for(int cz=hz0;cz<=hz1;cz++){if(!grid.TryGetValue((cx,cz),out var bucket))grid.Add((cx,cz),bucket=new List<(Building,Part)>());bucket.Add((h,part));}
            }
        }

        // ---- At the kerb ----

        private static void DressStreet(SpatialCity.Link l)
        {
            double half=SpatialCity.Half(l.Kind);var along=l.AlongZ?Vector3.forward:Vector3.right;var across=l.AlongZ?Vector3.right:Vector3.forward;
            Vector3 At(double c,double a)=>across*(float)(l.At+c)+along*(float)a+Vector3.up*Base;
            // What stands about the street already, as rectangles.
            var full=new List<(float X0,float X1,float Z0,float Z1)>();var low=At(-half-5,l.Begin-4);var high=At(half+5,l.End+4);
            void Take(float x0,float x1,float z0,float z1){if(x1>low.x&&x0<high.x&&z1>low.z&&z0<high.z)full.Add((x0,x1,z0,z1));}
            foreach(var p in poles)if(p.Max.y>Base&&p.Min.y<2)Take(p.Min.x,p.Max.x,p.Min.z,p.Max.z);
            foreach(var t in things)if(t.Name!="Cover")Take(t.At.x-.4f,t.At.x+.4f,t.At.z-.4f,t.At.z+.4f);
            foreach(var s in seats)Take(s.Item1-.8f,s.Item1+.8f,s.Item2-.8f,s.Item2+.8f);
            foreach(var b in bits)if(b.Center.y<1.2f&&b.Center.y>Base+.01f)Take(b.Center.x-b.Size.x*.5f,b.Center.x+b.Size.x*.5f,b.Center.z-b.Size.z*.5f,b.Center.z+b.Size.z*.5f);
            // The nearest place at the kerb with nothing else about it.
            bool Place(double c,double want,float room,float most,out Vector3 foot)
            {
                for(float away=0;away<=most;away+=.25f)foreach(int s in new[]{1,-1})
                {
                    double a=want+s*away;foot=At(c,a);if(a<l.Begin+4||a>l.End-6||SpatialCityStation.Clear(foot.x,foot.z)||SpatialCityStation.Beside(foot.x,foot.z,1)||SpatialCityEntrances.Before(foot.x,foot.z))continue;
                    float x=l.AlongZ?.42f:room,z=l.AlongZ?room:.42f;bool free=true;foreach(var f in full)if(f.X1>foot.x-x&&f.X0<foot.x+x&&f.Z1>foot.z-z&&f.Z0<foot.z+z){free=false;break;}
                    if(!free)continue;full.Add((foot.x-x*.7f,foot.x+x*.7f,foot.z-z*.7f,foot.z+z*.7f));return true;
                }
                foot=default;return false;
            }
            var d=new Dice((int)(l.At*41+l.Begin*13)+(l.AlongZ?7:0));int spans=Math.Max(2,(int)Math.Round((l.End-l.Begin)/29));double step=(l.End-l.Begin)/spans;var rows=new[]{new List<Vector3>(),new List<Vector3>()};
            // The posts stand on one side only, and their wires stay on that side.
            int posts=(l.A.Id+l.B.Id)%2==0?1:-1;
            foreach(int side in new[]{-1,1})
            {
                var there=At(side*(half+1),(l.Begin+l.End)*.5);var block=SpatialCity.BlockAt(there.x,there.z);if(block==null)continue;bool wide=block.Walk>=3;var road=across*-side;double c=side*(half+(wide?.72:.45));
                if(side==posts)for(int n=0;n<spans;n++)if(Place(c,l.Begin+(n+.5)*step+(side>0?1.5:-1.5),.45f,8,out var foot)){rows[side<0?0:1].Add(foot);Post(foot,road,n%2==0);}
                // Narrow pavements keep what room they have for people.
                if(!wide)continue;
                for(double a=l.Begin+14;a<l.End-6;a+=27)if(Place(c,a,.9f,4,out var foot))Tub(foot,road,along);
                if(Place(c,l.Begin+(l.End-l.Begin)*d.Range(.15f,.85f),.8f,5,out var box)){models.Add(new Model("Cabinet",box,road*-1));Stop(box,.24f,.5f,1.12f,along);}
            }
            // Wires from post to post and down to the houses; none over the street.
            foreach(var row in rows)
            {
                for(int i=0;i+1<row.Count;i++)
                {
                    var a=row[i];var b=row[i+1];
                    foreach(float s in new[]{-.62f,0,.62f})Hang(a+across*s+Vector3.up*9.32f,b+across*s+Vector3.up*9.32f,.55f,.012f);
                    Hang(a+Vector3.up*6.3f,b+Vector3.up*6.3f,.75f,.022f);
                }
                int side=row==rows[0]?-1:1;foreach(var p in row)foreach(var h in houses)
                {
                    if(!walls.ContainsKey(h))continue;float at=l.AlongZ?p.z:p.x,h0=l.AlongZ?h.Z0:h.X0,h1=l.AlongZ?h.Z1:h.X1,front=l.AlongZ?side<0?h.X1:h.X0:side<0?h.Z1:h.Z0,gap=(front-(l.AlongZ?p.x:p.z))*side;
                    if(gap<0||gap>7||h1<at-14||h0>at+14)continue;
                    float a=Math.Max(h0+.4f,Math.Min(h1-.4f,at+(h0+h1-2*at)*.3f));Vector3 On(float a_,float y)=>across*(front-side*.06f)+along*a_+Vector3.up*y;
                    Hang(p+Vector3.up*7.4f,On(a,Math.Min(h.Top-.5f,Base+7.2f)),.35f,.012f);Hang(p+Vector3.up*6.2f,On(Math.Min(h1-.1f,a+.5f),Math.Min(h.Top-.8f,Base+6.6f)),.5f,.017f);
                }
            }
        }
        private static void Hang(Vector3 a,Vector3 b,float sag,float thick)
        {
            const int n=7;var last=a;for(int k=1;k<=n;k++){float t=k/(float)n;var p=a+(b-a)*t-Vector3.up*(sag*4*t*(1-t));bars.Add((last,p,thick,thick,Part.Cable,4));last=p;}
        }
        // A post of concrete, as everywhere in Seoul.
        private static void Post(Vector3 foot,Vector3 road,bool transformers)
        {
            const float high=10.4f;bars.Add((foot-Vector3.up*.3f,foot+Vector3.up*high,.165f,.105f,Part.Trim,14));poles.Add(new StaticBoxContact(new Vector3(foot.x-.16f,-.5f,foot.z-.16f),new Vector3(foot.x+.16f,Base+high,foot.z+.16f)));
            Hardware(foot,road,8.65f,1.1f,transformers);
        }
        // What the power company hangs on a post, the upper arm at this height.
        private static void Hardware(Vector3 foot,Vector3 road,float arms,float apart,bool transformers)
        {
            // Yellow and black against cars, and steps for those who climb.
            var along=Vector3.Cross(Vector3.up,road);
            for(int k=0;k<6;k++)bars.Add((foot+Vector3.up*(.35f+k*.2f),foot+Vector3.up*(.55f+k*.2f),.172f-k*.0012f,.171f-k*.0012f,k%2==0?Part.LineYellow:Part.Dark,12));
            for(int k=0;2.6f+k*.45f<arms-1.4f;k++){float y=2.6f+k*.45f;var way=along*(k%2==0?1:-1);bars.Add((foot+Vector3.up*y+way*.12f,foot+Vector3.up*y+way*.30f,.009f,.009f,Part.Metal,5));}
            foreach(float y in new[]{arms,arms-apart})models.Add(new Model("Insulators",foot+Vector3.up*y+along*.12f,along,1.45f));
            if(transformers)foreach(int s in new[]{-1,1})models.Add(new Model("Transformer",foot+Vector3.up*(arms-apart-1)+along*(s*.42f)+road*.1f,road,1.35f));
            models.Add(new Model("PowerBox",foot+Vector3.up*1.75f-road*.20f,road*-1,1.1f));models.Add(new Model("CableBox",foot+Vector3.up*(arms-apart-1.55f)+road*.14f,road,1.8f));
            bars.Add((foot+Vector3.up*2.3f-road*.17f,foot+Vector3.up*(arms-2.75f)-road*.15f,.022f,.022f,Part.Metal,6));
        }
        // A tub with green in it between the parked cars and the people.
        private static void Tub(Vector3 foot,Vector3 road,Vector3 along)
        {
            models.Add(new Model("Planter",foot,road*-1));for(int k=-1;k<=1;k++)bushes.Add((foot+along*(k*.36f)+Vector3.up*.56f,.24f));Stop(foot,.24f,.63f,.6f,along);
        }

        // ---- At the houses ----

        // Whether another house stands there: rows meet at corners.
        private static bool Within(Building own,Vector3 p,float room)
        {foreach(var o in houses)if(o!=own&&o.Solid&&p.x>o.X0-room&&p.x<o.X1+room&&p.z>o.Z0-room&&p.z<o.Z1+room&&p.y<o.Top+.1f&&p.y>o.Foot)return true;return false;}
        // What hangs on a front above the shops, or on the walls of a home.
        private static void DressWall(Building h,int side,bool shops)
        {
            float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1,upper=Base+(h.Shops!=0?ShopHeight:0);var way=MapBuilder.Normal(side);
            int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));float bay=(a1-a0)/bays;var d=new Dice(h.Seed*17+side);
            Vector3 P(float a,float before,float y)=>On(side,plane,a,before,y);
            for(int f=shops?0:1;f<Math.Min(h.Floors,10);f++)for(int k=0;k<bays;k++)
            {
                if(d.Next()>(shops?.32f:.2f))continue;float a=a0+(k+.5f)*bay+d.Range(-.45f,.45f),y=upper+f*FloorHeight-.12f;if(a<a0+.6f||a>a1-.6f||Within(h,P(a,.27f,y+.3f),.5f))continue;
                models.Add(new Model(d.Next()<.3f?"AirconOld":"Aircon",P(a,.27f,y),way,.92f));
                // Its pipe goes up to the window. From far away only this plain box inside it is drawn.
                bars.Add((P(a+.42f,.10f,y+.5f),P(a+.46f,.04f,y+1.25f),.022f,.022f,Part.Trim,6));bits.Add((P(a,.16f,y+.65f),side<2?new Vector3(.2f,.38f,.66f):new Vector3(.66f,.38f,.2f),Part.Trim));
            }
            if(h.Floors<=6&&h.Top-upper>2.5f)foreach(float a in new[]{a0+.16f,a1-.16f})
            {
                if(!shops&&a>a0+1)break;if(Within(h,P(a,.14f,upper+1),.1f))continue;float foot=shops?upper-.05f:Base+.05f;int pieces=(int)((h.Top-foot-.35f)/.8f);
                models.Add(new Model("GutterFoot",P(a,.14f,foot),way,.8f));models.Add(new Model("Gutter",P(a,.09f,foot+.32f),way,.8f,pieces));bars.Add((P(a,.09f,foot+.3f),P(a,.09f,foot+.32f+pieces*.8f),.036f,.036f,Part.Trim,5));
            }
            if(!shops)return;
            // Telephone and television run along the wall from box to box.
            float line=h.Floors<2?upper+.2f:upper+FloorHeight-.28f;var last=P(a0+.5f,.03f,line);
            for(int k=1;k<bays;k++)
            {
                var next=P(a0+k*bay+d.Range(-.3f,.3f),.03f,line+d.Range(-.05f,.05f));bars.Add((last,next,.011f,.011f,Part.Cable,4));if(d.Next()<.5f){models.Add(new Model("CableBox",next-Vector3.up*.14f,way,1.35f));bars.Add((next-Vector3.up*.75f,next+Vector3.up*.35f,.009f,.009f,Part.Cable,4));}last=next;
            }
        }
        // What the shops put before their windows, where the pavement is wide.
        private static void DressDoors(Building h,int side)
        {
            float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1;var way=MapBuilder.Normal(side);var d=new Dice(h.Seed*19+side);Vector3 P(float a,float before,float y)=>On(side,plane,a,before,y);
            var middle=P(side<2?(h.Z0+h.Z1)*.5f:(h.X0+h.X1)*.5f,.5f,0);var block=SpatialCity.BlockAt(middle.x,middle.z);if(block==null||block.Walk<3)return;
            var (count,_,_,_)=Front(h,side);
            for(int s=0;s<count;s++)
            {
                var m=RoomOf(h,side,s);if(m.Fit==ShopRooms.Fit.Lobby||m.Fit==ShopRooms.Fit.Vacant||d.Next()<.25f)continue;
                float third=(m.R-m.L)/3,g0=m.DoorLeft?m.L+third+.4f:m.L+.3f,g1=m.DoorLeft?m.R-.3f:m.R-third-.4f;bool taken=false;foreach(var o in outside)taken|=o.Side==side&&Math.Abs(o.Plane-plane)<1&&o.A1>g0-.1f&&o.A0<g1+.1f;
                var spot=P((g0+g1)*.5f,.4f,0);// Not where another house was put right before the window.
                foreach(var o in houses)taken|=o!=h&&o.Solid&&spot.x>o.X0&&spot.x<o.X1&&spot.z>o.Z0&&spot.z<o.Z1;if(taken||g1-g0<1||SpatialCityStation.Clear(spot.x,spot.z))continue;var along=side<2?Vector3.forward:Vector3.right;float mid=(g0+g1)*.5f;
                switch(m.Fit)
                {
                    case ShopRooms.Fit.Food:case ShopRooms.Fit.Pub:case ShopRooms.Fit.Cafe:case ShopRooms.Fit.Snacks:case ShopRooms.Fit.Sushi:case ShopRooms.Fit.Bakery:
                        if(g1-g0<1.9f)goto default;
                        models.Add(new Model("Chair",P(mid-.66f,.42f,Base),along,.92f));models.Add(new Model("Chair",P(mid+.66f,.42f,Base),along*-1,.92f));
                        bars.Add((P(mid,.42f,Base),P(mid,.42f,Base+.7f),.025f,.025f,Part.Metal,8));bars.Add((P(mid,.42f,Base+.70f),P(mid,.42f,Base+.725f),.31f,.31f,Part.Trim,20));break;
                    case ShopRooms.Fit.Mart:case ShopRooms.Fit.Hardware:case ShopRooms.Fit.Electronics:case ShopRooms.Fit.Books:
                        for(int k=0;k<2;k++)models.Add(new Model("Crate",P(g0+.3f,.30f,Base+k*.24f),way));models.Add(new Model("Box",P(g0+.85f,.32f,Base),along,.95f));if(d.Next()<.6f)models.Add(new Model("Box",P(g0+.84f,.33f,Base+.32f),way,.85f));break;
                    default:
                        models.Add(new Model("Pot",P(m.DoorLeft?g0:g1,.26f,Base),way,2.4f));if(d.Next()<.6f)models.Add(new Model("Pot",P(m.DoorLeft?g0+.5f:g1-.5f,.24f,Base),along,1.8f));break;
                }
            }
        }
    }
}
