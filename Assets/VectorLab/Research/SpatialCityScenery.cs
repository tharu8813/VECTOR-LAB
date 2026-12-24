using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Everything standing in the town: houses with shops below, pavements, signals,
    // street lamps and trees. One fixed layout feeds the solid boxes and the drawing.
    public static class SpatialCityScenery
    {
        // Office to Apartment are the fronts above the shops, in the order of Style.
        public enum Part { Road, Pavement, Curb, Yard, Grass, Tactile, Office, Brick, Tile, Glass, Apartment, Wall, Trim, Dark, Shop, Sign, Banner, Metal, Lamp, Bark, Leaves, Awning, SignalBox,
            // The same fronts in other colours.
            OfficeTwo, BrickTwo, TileTwo, GlassTwo, ApartmentTwo }
        public enum Style { Office, Brick, Tile, Glass, Apartment }
        // One picture of a front shows four windows on four floors.
        public const float BayWidth=3.2f,FloorHeight=3.3f,ShopHeight=4.2f,Base=(float)SpatialCity.CurbHeight;
        public sealed class Building
        {
            public float X0,X1,Z0,Z1;
            public int Floors,Seed;
            public Style Style;
            // Sides on a street with shops at the bottom, and sides against a neighbour.
            public int Shops,Blind;
            public float Top=>Base+(Shops!=0?ShopHeight:0)+Floors*FloorHeight;
            public bool Solid=true;
        }
        public readonly struct Lantern
        {
            public readonly Vector3 Foot,Way;
            public Lantern(Vector3 foot,Vector3 way){Foot=foot;Way=way;}
            public Vector3 Head=>Foot+Vector3.up*7.4f+Way*1.7f;
        }
        // Lamps of a signal. Along tells the street whose traffic it controls: true for the ones in z.
        public readonly struct Head
        {
            public readonly int I,J;
            public readonly bool Along,Walkers;
            public readonly Vector3 Center,Way;
            public Head(int i,int j,bool along,bool walkers,Vector3 center,Vector3 way){I=i;J=j;Along=along;Walkers=walkers;Center=center;Way=way;}
        }
        // A pole that can break off: its solid, what it carries, and the push it stands.
        public sealed class Stand
        {
            public Vector3 Foot;
            public int Solid,Lantern=-1;
            // Ns within a few hundredths of a second.
            public float Limit;
            public readonly List<(Vector3 A,Vector3 B,float Ra,float Rb)> Rods=new List<(Vector3,Vector3,float,float)>();
            public readonly List<Head> Heads=new List<Head>();
        }
        // Corners of a mesh that belong to one of them.
        public readonly struct Share{public readonly int Stand,First,Count;public Share(int stand,int first,int count){Stand=stand;First=first;Count=count;}}
        // A place to park: its middle and the way the cars face.
        public readonly struct ParkingBay{public readonly Vector3 Center,Way;public ParkingBay(Vector3 center,Vector3 way){Center=center;Way=way;}}
        public const float BayLength=6.2f;
        public readonly struct Tree
        {
            public readonly Vector3 Foot;public readonly float Height,Half;
            public Tree(Vector3 foot,float height){Foot=foot;Height=height;Half=.11f+.008f*height;}
        }
        public const int ShopKinds=32,Interiors=8,BannerKinds=16;
        // What stands behind the window of each sign: 0 shelves, 1 cafe, 2 books, 3 food, 4 office, 5 clothes, 6 flowers and fruit, 7 medicine.
        private static readonly int[] interior={7,1,0,2,3,7,3,1,6,4,3,2,5,3,4,0,5,6,4,3,7,2,5,5,3,3,0,4,7,1,2,1};
        public static int Interior(int sign)=>interior[sign];

        private static List<Building> buildings;
        private static List<Lantern> lanterns;
        private static List<Head> heads;
        private static List<Tree> trees;
        private static List<StaticBoxContact> poles;
        private static List<Stand> stands;
        private static Dictionary<int,int> standOf;
        private static List<(Vector3 Center,Vector3 Size,Part Part)> bits;
        public static IReadOnlyList<Building> Buildings{get{Lay();return buildings;}}
        public static IReadOnlyList<Lantern> Lanterns{get{Lay();return lanterns;}}
        public static IReadOnlyList<Head> Heads{get{Lay();return heads;}}
        public static IReadOnlyList<Stand> Stands{get{Lay();return stands;}}
        public static int StandOf(int solid)=>standOf.TryGetValue(solid,out int k)?k:-1;
        public static IReadOnlyList<Tree> Trees{get{Lay();return trees;}}
        public static bool IsPark(int i,int j)=>i==1&&j==2;
        public static bool IsEstate(int i,int j)=>i==3&&j==3||i==0&&j==0;

        private sealed class Dice
        {
            private uint state;public Dice(int seed){state=unchecked((uint)seed*2654435761u+977);for(int i=0;i<4;i++)Next();}
            public float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            public float Range(float a,float b)=>a+(b-a)*Next();
            public int Index(int n)=>Math.Min(n-1,(int)(Next()*n));
        }
        private static void Lay()
        {
            if(buildings!=null)return;
            var houses=new List<Building>();lanterns=new List<Lantern>();heads=new List<Head>();trees=new List<Tree>();poles=new List<StaticBoxContact>();
            stands=new List<Stand>();standOf=new Dictionary<int,int>();bits=new List<(Vector3,Vector3,Part)>();
            var dice=new Dice(20261224);
            void House(float x0,float x1,float z0,float z1,int floors,Style style,int shops,int blind)=>
                houses.Add(new Building{X0=x0,X1=x1,Z0=z0,Z1=z1,Floors=floors,Style=style,Shops=shops,Blind=blind,Seed=dice.Index(1000000)});
            Style Any(bool avenue){float t=dice.Next();return avenue?t<.34f?Style.Glass:t<.7f?Style.Office:Style.Tile:t<.42f?Style.Brick:t<.8f?Style.Tile:Style.Office;}
            // A row of houses along a street, wall to wall apart from a few narrow gaps.
            void Row(bool alongZ,float from,float to,float near,float far,int front,bool avenue,int first,int last)
            {
                float at=from;bool start=true;
                while(at<to-1)
                {
                    float width=dice.Range(13,avenue?26:21);if(to-at-width<11)width=to-at;
                    bool end=at+width>=to-.01f;int floors=avenue?5+dice.Index(8):2+dice.Index(4);
                    int shops=1<<front;if(start&&first>=0)shops|=1<<first;if(end&&last>=0)shops|=1<<last;
                    int low=alongZ?2:0,high=low+1,blind=(1<<low|1<<high)&~shops;
                    float a=at+(start?0:.25f),b=at+width-(end?0:.25f),n0=Math.Min(near,far),n1=Math.Max(near,far);
                    if(alongZ)House(n0,n1,a,b,floors,Any(avenue),shops,blind);else House(a,b,n0,n1,floors,Any(avenue),shops,blind);
                    at+=width;start=false;
                }
            }
            const float depth=17;float walk=(float)SpatialCity.PavementWidth;
            for(int j=0;j<SpatialCity.Blocks;j++)for(int i=0;i<SpatialCity.Blocks;i++)
            {
                SpatialCity.Block(i,j,out double bx0,out double bx1,out double bz0,out double bz1);
                float x0=(float)bx0+walk,x1=(float)bx1-walk,z0=(float)bz0+walk,z1=(float)bz1-walk;
                if(IsPark(i,j))
                {
                    for(int k=0;k<46;k++)
                    {
                        float x=dice.Range(x0+1,x1-1),z=dice.Range(z0+1,z1-1),mx=(x0+x1)*.5f,mz=(z0+z1)*.5f;
                        if(Math.Abs(x-mx)<3||Math.Abs(z-mz)<3||(x-mx)*(x-mx)+(z-mz)*(z-mz)<130)continue;
                        bool close=false;foreach(var t in trees)close|=(t.Foot-new Vector3(x,Base,z)).sqrMagnitude<16;
                        if(!close)Plant(x,z,dice.Range(6,10));
                    }
                    for(int k=0;k<4;k++)foreach(float s in new[]{-1f,1f})Bench((x0+x1)*.5f+s*3.4f,z0+9+k*(z1-z0-18)/3,s);
                    continue;
                }
                if(IsEstate(i,j))
                {
                    // Slab blocks of flats among trees.
                    for(int k=0;k<4;k++)
                    {
                        float z=z0+7+k*(z1-z0-14-13)/3f;int floors=14+dice.Index(5);
                        House(x0+8+(k%2)*6,x1-14+(k%2)*6,z,z+13,floors,Style.Apartment,0,3);
                        for(int t=0;t<5;t++)if(k<3)Plant(x0+6+t*(x1-x0-12)/4+dice.Range(-1,1),z+13+(z1-z0-79)/6f+dice.Range(-1,1),dice.Range(5,8));
                    }
                    continue;
                }
                Row(true,z0,z1,x0,x0+depth,0,i==SpatialCity.Avenue,2,3);Row(true,z0,z1,x1,x1-depth,1,i+1==SpatialCity.Avenue,2,3);
                Row(false,x0+depth+.5f,x1-depth-.5f,z0,z0+depth,2,j==SpatialCity.Avenue,-1,-1);
                Row(false,x0+depth+.5f,x1-depth-.5f,z1,z1-depth,3,j+1==SpatialCity.Avenue,-1,-1);
            }
            // The town goes on beyond the last streets.
            float ox0=(float)SpatialCity.MinX-walk,ox1=(float)SpatialCity.MaxX+walk,oz0=(float)SpatialCity.MinZ-walk,oz1=(float)SpatialCity.MaxZ+walk;
            Row(true,oz0-depth,oz1+depth,ox0,ox0-depth,1,false,-1,-1);Row(true,oz0-depth,oz1+depth,ox1,ox1+depth,0,false,-1,-1);
            Row(false,ox0+.5f,ox1-.5f,oz0,oz0-depth,3,false,-1,-1);Row(false,ox0+.5f,ox1-.5f,oz1,oz1+depth,2,false,-1,-1);
            for(int k=0;k<150;k++)
            {
                float angle=dice.Range(0,6.2832f),far=dice.Range(28,330),c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
                float reach=Math.Min((ox1-ox0)*.5f/Math.Max(.01f,Math.Abs(c)),(oz1-oz0)*.5f/Math.Max(.01f,Math.Abs(s)))+depth+far*1.25f;
                float x=(ox0+ox1)*.5f+c*reach,z=(oz0+oz1)*.5f+s*reach,w=dice.Range(12,20),d=dice.Range(11,17);
                float room=26;bool close=x+w>ox0-depth-5&&x-w<ox1+depth+5&&z+d>oz0-depth-5&&z-d<oz1+depth+5;
                foreach(var h in houses)if(!h.Solid&&Math.Abs((h.X0+h.X1)*.5f-x)<room&&Math.Abs((h.Z0+h.Z1)*.5f-z)<room)close=true;
                if(close)continue;
                bool flats=dice.Next()<.6f;House(x-w*.5f,x+w*.5f,z-d*.5f,z+d*.5f,flats?12+dice.Index(12):6+dice.Index(12),flats?Style.Apartment:Any(true),0,0);
                houses[houses.Count-1].Solid=false;
            }
            for(int road=0;road<SpatialCity.Roads;road++)
            {
                for(int k=0;k<SpatialCity.Blocks;k++){Furnish(true,road,k);Furnish(false,road,k);}
            }
            for(int j=1;j<SpatialCity.Roads-1;j++)for(int i=1;i<SpatialCity.Roads-1;i++)Signals(i,j);
            foreach(var h in houses)if(h.Solid)poles.Add(new StaticBoxContact(new Vector3(h.X0,-1,h.Z0),new Vector3(h.X1,h.Top,h.Z1)));
            buildings=houses;

            void Plant(float x,float z,float height)
            {
                var t=new Tree(new Vector3(x,Base,z),height);trees.Add(t);
                poles.Add(new StaticBoxContact(new Vector3(x-t.Half,-.5f,z-t.Half),new Vector3(x+t.Half,3,z+t.Half)));
            }
            void Bench(float x,float z,float s)
            {
                bits.Add((new Vector3(x,Base+.44f,z),new Vector3(.45f,.06f,1.7f),Part.Bark));bits.Add((new Vector3(x+s*.24f,Base+.72f,z),new Vector3(.05f,.36f,1.7f),Part.Bark));
                foreach(float e in new[]{-.7f,.7f})bits.Add((new Vector3(x,Base+.2f,z+e),new Vector3(.4f,.42f,.07f),Part.Metal));
                poles.Add(new StaticBoxContact(new Vector3(x-.27f,-.5f,z-.85f),new Vector3(x+.27f,Base+.9f,z+.85f)));
            }
            // Street lamps with trees between them on both pavements.
            void Furnish(bool alongZ,int road,int k)
            {
                double from=alongZ?SpatialCity.RoadZ[k]:SpatialCity.RoadX[k],to=alongZ?SpatialCity.RoadZ[k+1]:SpatialCity.RoadX[k+1];
                double middle=alongZ?SpatialCity.RoadX[road]:SpatialCity.RoadZ[road],half=SpatialCity.Half(road);
                from+=alongZ?SpatialCity.StopRadius(road,k):SpatialCity.StopRadius(k,road);to-=alongZ?SpatialCity.StopRadius(road,k+1):SpatialCity.StopRadius(k+1,road);
                int spaces=Math.Max(1,(int)Math.Round((to-from-6)/9.0));double step=(to-from-6)/spaces;
                foreach(int side in new[]{-1,1})for(int n=0;n<=spaces;n++)
                {
                    float along=(float)(from+3+n*step),across=(float)(middle+side*(half+.75));
                    var foot=alongZ?new Vector3(across,Base,along):new Vector3(along,Base,across);
                    if((n+(side>0?1:0))%3==0)
                    {
                        lanterns.Add(new Lantern(foot,alongZ?new Vector3(-side,0,0):new Vector3(0,0,-side)));var lamp=Pole(foot,.09f,LampLimit);lamp.Lantern=lanterns.Count-1;
                        lamp.Rods.Add((foot,foot+Vector3.up*7.2f,.095f,.06f));var arm=lanterns[lanterns.Count-1];
                        lamp.Rods.Add((foot+Vector3.up*7.1f,arm.Head+Vector3.up*.06f,.05f,.04f));
                    }
                    else Plant(foot.x,foot.z,dice.Range(5.2f,7.2f));
                }
            }
            Stand Pole(Vector3 foot,float r,float limit)
            {
                var stand=new Stand{Foot=foot,Solid=poles.Count,Limit=limit};standOf.Add(poles.Count,stands.Count);stands.Add(stand);
                // A speed too small to matter: it makes the solver keep account of the push.
                poles.Add(new StaticBoxContact(new Vector3(foot.x-r,-.5f,foot.z-r),new Vector3(foot.x+r,3,foot.z+r)).Moving(new Vector3(0,0,1e-4f)));return stand;
            }
            void Signals(int i,int j)
            {
                float cx=(float)SpatialCity.RoadX[i],cz=(float)SpatialCity.RoadZ[j],hx=(float)SpatialCity.Half(i),hz=(float)SpatialCity.Half(j),stop=(float)SpatialCity.StopRadius(i,j);
                foreach(bool along in new[]{true,false})foreach(int way in new[]{-1,1})
                {
                    // Drivers going "way" look at the far side of the crossing, on their right.
                    float side=along?way:-way,half=along?hx:hz;int lanes=SpatialCity.LanesEachWay(along?i:j);
                    Vector3 P(float across,float forward,float y)=>along?new Vector3(cx+across,y,cz+forward):new Vector3(cx+forward,y,cz+across);
                    float mast=side*(half+.7f),beyond=way*(stop+.6f);var foot=P(mast,beyond,Base);var pole=Pole(foot,.13f,SignalLimit);
                    pole.Rods.Add((foot,foot+Vector3.up*6.2f,.13f,.09f));
                    float reach=side*(half-lanes*(float)SpatialCity.LaneWidth-(float)SpatialCity.Gutter+1.0f);
                    pole.Rods.Add((P(mast,beyond,5.95f),P(reach,beyond,6.1f),.07f,.05f));
                    var back=along?new Vector3(0,0,-way):new Vector3(-way,0,0);
                    for(int l=0;l<lanes;l++)
                    {
                        float at=side*(float)SpatialCity.LaneWidth*(l+.5f);
                        heads.Add(new Head(i,j,along,false,P(at,beyond-way*.2f,5.75f),back));pole.Heads.Add(heads[heads.Count-1]);
                    }
                    // People cross the other street on both sides of this one, looking along it.
                    float middle=(float)SpatialCity.CrosswalkMiddle(i,j);
                    foreach(int s in new[]{-1,1})
                    {
                        float other=along?hz:hx;var post=P(s*(middle+2.5f),way*(other+.6f),Base);var thin=Pole(post,.06f,WalkerLimit);
                        thin.Rods.Add((post,post+Vector3.up*3.1f,.06f,.05f));
                        heads.Add(new Head(i,j,along,true,post+Vector3.up*2.75f+back*.16f,back));thin.Heads.Add(heads[heads.Count-1]);
                    }
                }
            }
        }
        public const float WalkerLimit=1500,LampLimit=4200,SignalLimit=6000;
        // How far a look from one point to another gets before a house, 0 to 1.
        public static float Sight(Vector3 from,Vector3 to,float room=.35f)
        {
            Lay();float best=1;var d=to-from;
            foreach(var h in buildings)
            {
                if(!h.Solid)continue;float a=0,b=best;
                bool Cut(float p,float v,float lo,float hi)
                {
                    if(Math.Abs(v)<1e-6f)return p>lo&&p<hi;
                    float t0=(lo-p)/v,t1=(hi-p)/v;if(t0>t1)(t0,t1)=(t1,t0);a=Math.Max(a,t0);b=Math.Min(b,t1);return a<b;
                }
                if(Cut(from.x,d.x,h.X0-room,h.X1+room)&&Cut(from.z,d.z,h.Z0-room,h.Z1+room)&&Cut(from.y,d.y,-1,h.Top+room)&&a>0)best=a;
            }
            return best;
        }
        public static SpatialObstacleField CreateField(){Lay();return new SpatialObstacleField(poles.ToArray());}

        public sealed class Piece
        {
            public Part Part;public SpatialDrivingRoadPreset.SurfaceMesh Mesh;public bool Far;public List<Share> Shares;
        }
        // One mesh per material and block, so that the camera skips what it cannot see.
        public static List<Piece> CreateMeshes()
        {
            Lay();var made=new Dictionary<int,MapBuilder>();var owned=new Dictionary<MapBuilder,List<Share>>();
            MapBuilder On(Part part,float x,float z)
            {
                int i=0,j=0;while(i<SpatialCity.Roads&&x>=SpatialCity.RoadX[i])i++;while(j<SpatialCity.Roads&&z>=SpatialCity.RoadZ[j])j++;
                bool far=x<SpatialCity.MinX-25||x>SpatialCity.MaxX+25||z<SpatialCity.MinZ-25||z>SpatialCity.MaxZ+25;
                int key=(int)part+100*(far?200+(x>0?1:0)+(z>55?2:0):i+6*j);if(!made.TryGetValue(key,out var b))made.Add(key,b=new MapBuilder());return b;
            }
            Ground(On);
            foreach(var h in buildings)Draw(h,On);
            for(int k=0;k<stands.Count;k++)foreach(var part in StandParts)
            {
                var s=stands[k];var b=On(part,s.Foot.x,s.Foot.z);int first=b.Corners;DrawStand(s,part,b,Vector3.zero);if(b.Corners==first)continue;
                if(!owned.TryGetValue(b,out var shares))owned.Add(b,shares=new List<Share>());shares.Add(new Share(k,first,b.Corners-first));
            }
            foreach(var b in bits)On(b.Part,b.Center.x,b.Center.z).Box(b.Center.x-b.Size.x*.5f,b.Center.x+b.Size.x*.5f,b.Center.y-b.Size.y*.5f,b.Center.y+b.Size.y*.5f,b.Center.z-b.Size.z*.5f,b.Center.z+b.Size.z*.5f,true);
            foreach(var t in trees)
            {
                var dice=new Dice((int)(t.Foot.x*100)*7919^(int)(t.Foot.z*100));float h=t.Height;
                On(Part.Bark,t.Foot.x,t.Foot.z).Rod(t.Foot-Vector3.up*.3f,t.Foot+Vector3.up*(h*.62f),t.Half*1.15f,t.Half*.5f,7,false);
                var leaves=On(Part.Leaves,t.Foot.x,t.Foot.z);leaves.Crown(t.Foot+Vector3.up*(h*.68f),h*.27f,h*.3f,30,h*.29f,dice.Next);
                if(!Raised(t.Foot))continue;
                // Iron grate around the foot of a street tree.
                On(Part.Dark,t.Foot.x,t.Foot.z).Box(t.Foot.x-.55f,t.Foot.x+.55f,Base,Base+.012f,t.Foot.z-.55f,t.Foot.z+.55f);
            }
            var list=new List<Piece>();foreach(var pair in made)list.Add(new Piece{Part=(Part)(pair.Key%100),Mesh=pair.Value.ToMesh(),Far=pair.Key/100>=200,Shares=owned.TryGetValue(pair.Value,out var mine)?mine:null});
            return list;
        }
        public static readonly Part[] StandParts={Part.Metal,Part.Lamp,Part.SignalBox};
        // What a pole has of one material, moved by "shift".
        private static void DrawStand(Stand s,Part part,MapBuilder b,Vector3 shift)
        {
            if(part==Part.Metal)foreach(var r in s.Rods)b.Rod(r.A+shift,r.B+shift,r.Ra,r.Rb);
            if(part!=Part.SignalBox&&s.Lantern>=0)
            {
                var l=lanterns[s.Lantern];var h=l.Head+shift;float x=Math.Abs(l.Way.x)>.5f?.38f:.13f,z=Math.Abs(l.Way.x)>.5f?.13f:.38f;
                if(part==Part.Metal)b.Box(h.x-x,h.x+x,h.y,h.y+.09f,h.z-z,h.z+z,true);else b.Box(h.x-x+.03f,h.x+x-.03f,h.y-.02f,h.y,h.z-z+.03f,h.z+z-.03f,true);
            }
            if(part==Part.SignalBox)foreach(var h in s.Heads)
            {
                var across=Vector3.Cross(Vector3.up,h.Way);
                float wide=h.Walkers?.19f:.62f,high=h.Walkers?.36f:.2f;Vector3 c=h.Center-h.Way*.12f+shift;
                float ex=Math.Abs(across.x)*wide+Math.Abs(h.Way.x)*.1f,ez=Math.Abs(across.z)*wide+Math.Abs(h.Way.z)*.1f;
                b.Box(c.x-ex,c.x+ex,c.y-high,c.y+high,c.z-ez,c.z+ez,true);
            }
        }
        // One pole alone with its foot at zero; null when it has nothing of that material.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateStand(int k,Part part)
        {Lay();var b=new MapBuilder();DrawStand(stands[k],part,b,-stands[k].Foot);return b.Corners>0?b.ToMesh():null;}
        // The stub that stays in the ground.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateStub(int k)
        {Lay();var r=stands[k].Rods[0];var b=new MapBuilder();b.Rod(Vector3.zero,Vector3.up*.06f,r.Ra*1.05f,r.Ra*.95f);b.Box(-r.Ra*1.7f,r.Ra*1.7f,-.02f,.02f,-r.Ra*1.7f,r.Ra*1.7f);return b.ToMesh();}
        private static bool Raised(Vector3 p)=>SpatialCity.Curb(p.x,p.z,out _,out _)>-1.2;
        // Lamps of one colour of one signal: 0 red, 1 yellow, 2 green for cars, 0 and 2 for people.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateLamps(int i,int j,bool along,bool walkers,int color,List<Share> shares=null)
        {
            Lay();var b=new MapBuilder();
            for(int k=0;k<stands.Count;k++)foreach(var h in stands[k].Heads)
            {
                if(h.I!=i||h.J!=j||h.Along!=along||h.Walkers!=walkers)continue;
                int first=b.Corners;
                // Red is on the left for the one who looks at it, and on top for people.
                var right=-Vector3.Cross(Vector3.up,h.Way);
                if(walkers)
                {
                    var c=h.Center+Vector3.up*(color==0?.17f:-.17f);Person(b,c,h.Way,right,color==2);
                }
                else b.Disc(h.Center+right*((color-1)*.4f),h.Way,.155f);
                shares?.Add(new Share(k,first,b.Corners-first));
            }
            return b.ToMesh();
        }
        // A little standing or walking figure out of lit bars.
        private static void Person(MapBuilder b,Vector3 c,Vector3 way,Vector3 right,bool walking)
        {
            void Bar(float x0,float y0,float x1,float y1,float w)
            {
                var a=c+right*x0+Vector3.up*y0;var d=c+right*x1+Vector3.up*y1;var n=Vector3.Cross(way,d-a).normalized*w;
                b.Quad(a-n,a+n,d+n,d-n,way);
            }
            b.Disc(c+Vector3.up*.105f,way,.027f,8);Bar(0,.07f,0,-.02f,.026f);
            if(walking){Bar(0,-.02f,-.05f,-.13f,.013f);Bar(0,-.02f,.055f,-.12f,.013f);Bar(0,.06f,-.06f,.0f,.011f);Bar(0,.06f,.06f,.01f,.011f);}
            else{Bar(-.014f,-.02f,-.014f,-.13f,.012f);Bar(.014f,-.02f,.014f,-.13f,.012f);Bar(-.036f,.065f,-.036f,-.03f,.009f);Bar(.036f,.065f,.036f,-.03f,.009f);}
        }

        private static void Ground(Func<Part,float,float,MapBuilder> on)
        {
            // Roads: one sheet per block of streets.
            float edge=30;var xs=new List<float>{(float)SpatialCity.MinX-edge};var zs=new List<float>{(float)SpatialCity.MinZ-edge};
            foreach(double x in SpatialCity.RoadX)xs.Add((float)x);foreach(double z in SpatialCity.RoadZ)zs.Add((float)z);
            xs.Add((float)SpatialCity.MaxX+edge);zs.Add((float)SpatialCity.MaxZ+edge);
            for(int j=0;j+1<zs.Count;j++)for(int i=0;i+1<xs.Count;i++)
                on(Part.Road,(xs[i]+xs[i+1])*.5f,(zs[j]+zs[j+1])*.5f).Quad(new Vector3(xs[i],0,zs[j]),new Vector3(xs[i],0,zs[j+1]),new Vector3(xs[i+1],0,zs[j+1]),new Vector3(xs[i+1],0,zs[j]),Vector3.up);
            const float stone=.16f;float walk=(float)SpatialCity.PavementWidth;
            for(int j=0;j<SpatialCity.Blocks;j++)for(int i=0;i<SpatialCity.Blocks;i++)
            {
                SpatialCity.Block(i,j,out double x0,out double x1,out double z0,out double z1);
                Rim((float)x0,(float)x1,(float)z0,(float)z1,(float)SpatialCity.Corner,1);
                float a=(float)x0+walk,b=(float)x1-walk,c=(float)z0+walk,d=(float)z1-walk;
                on(IsPark(i,j)?Part.Grass:Part.Yard,(a+b)*.5f,(c+d)*.5f).Quad(new Vector3(a,Base,c),new Vector3(a,Base,d),new Vector3(b,Base,d),new Vector3(b,Base,c),Vector3.up);
                if(!IsPark(i,j))continue;
                float mx=(a+b)*.5f,mz=(c+d)*.5f,y=Base+.01f;var path=on(Part.Pavement,mx,mz);
                path.Quad(new Vector3(mx-2.4f,y,c),new Vector3(mx-2.4f,y,d),new Vector3(mx+2.4f,y,d),new Vector3(mx+2.4f,y,c),Vector3.up);
                path.Quad(new Vector3(a,y,mz-2.2f),new Vector3(a,y,mz+2.2f),new Vector3(b,y,mz+2.2f),new Vector3(b,y,mz-2.2f),Vector3.up);
                // Fountain in the middle.
                on(Part.Curb,mx,mz).Rod(new Vector3(mx,Base,mz),new Vector3(mx,Base+.5f,mz),4.2f,4.1f,28);on(Part.Glass,mx,mz).Rod(new Vector3(mx,Base+.5f,mz),new Vector3(mx,Base+.51f,mz),3.7f,3.7f,28);
                on(Part.Curb,mx,mz).Rod(new Vector3(mx,Base+.3f,mz),new Vector3(mx,Base+1.9f,mz),.5f,.28f,14);
            }
            Rim((float)SpatialCity.MinX,(float)SpatialCity.MaxX,(float)SpatialCity.MinZ,(float)SpatialCity.MaxZ,(float)SpatialCity.OuterCorner,-1);
            // Kerb stone and paving around a rounded rectangle, inwards for a block and outwards around the town.
            void Rim(float x0,float x1,float z0,float z1,float r,int inwards)
            {
                var around=new List<(float X,float Z,float Nx,float Nz)>();const int arc=8;
                for(int q=0;q<4;q++)
                {
                    float cx=q==0||q==3?x1-r:x0+r,cz=q<2?z1-r:z0+r;
                    for(int k=0;k<=arc;k++){double t=Math.PI*.5*(q+k/(double)arc);around.Add((cx,cz,(float)Math.Cos(t),(float)Math.Sin(t)));}
                }
                // Long sides are cut so that every stretch belongs to its own tile.
                Vector3 At((float X,float Z,float Nx,float Nz) p,float inset,float y)
                {
                    float left=r-inset*inwards;
                    if(left>=0)return new Vector3(p.X+p.Nx*left,y,p.Z+p.Nz*left);
                    return new Vector3(p.X+Math.Sign(p.X-(x0+x1)*.5f)*left,y,p.Z+Math.Sign(p.Z-(z0+z1)*.5f)*left);
                }
                for(int k=0;k<around.Count;k++)
                {
                    var p=around[k];var q=around[(k+1)%around.Count];
                    float length=(At(p,0,0)-At(q,0,0)).magnitude;int cuts=length>40?Math.Max(1,(int)(length/40)):1;
                    for(int c=0;c<cuts;c++)
                    {
                        void Band(Part part,float a,float b,float y)
                        {
                            Vector3 L(float inset,float t){var u=At(p,inset,y);var v=At(q,inset,y);return u+(v-u)*t;}
                            float t0=c/(float)cuts,t1=(c+1)/(float)cuts;var m=L(a,(t0+t1)*.5f);
                            on(part,m.x,m.z).Quad(L(a,t0),L(b,t0),L(b,t1),L(a,t1),Vector3.up);
                        }
                        Band(Part.Curb,0,stone,Base+.004f);Band(Part.Pavement,stone,walk,Base);Band(Part.Tactile,2.05f,2.35f,Base+.006f);
                        var e0=At(p,0,0)+(At(q,0,0)-At(p,0,0))*(c/(float)cuts);var e1=At(p,0,0)+(At(q,0,0)-At(p,0,0))*((c+1)/(float)cuts);
                        var up=Vector3.up*(Base+.004f);var n=new Vector3(p.Nx+q.Nx,0,p.Nz+q.Nz)*inwards;
                        on(Part.Curb,(e0.x+e1.x)*.5f,(e0.z+e1.z)*.5f).Quad(e0,e0+up,e1+up,e1,n);
                    }
                }
            }
        }

        private static void Draw(Building h,Func<Part,float,float,MapBuilder> on)
        {
            float cx=(h.X0+h.X1)*.5f,cz=(h.Z0+h.Z1)*.5f;MapBuilder B(Part p)=>on(p,cx,cz);
            var dice=new Dice(h.Seed);bool two=h.Seed%5<2;var front=(two?Part.OfficeTwo:Part.Office)+(int)h.Style;float upper=Base+(h.Shops!=0?ShopHeight:0),top=h.Top;
            int slip=dice.Index(4),lift=dice.Index(4);
            for(int side=0;side<4;side++)
            {
                float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1;
                bool shops=(h.Shops>>side&1)!=0,blind=(h.Blind>>side&1)!=0;
                if(blind){B(Part.Wall).Wall(side,plane,a0,a1,h.Solid?0:-20,top,a0,a1,0,top);continue;}
                // Whole windows only: the picture is stretched a little to fit.
                int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));float u0=(slip+side)/4f;
                B(front).Wall(side,plane,a0,a1,upper,top,u0,u0+bays/4f,lift/4f,(lift+h.Floors)/4f);
                if(!h.Solid)B(Part.Wall).Wall(side,plane,a0,a1,-20,upper,a0,a1,0,upper+20);
                else if(h.Style!=Style.Glass)for(int f=h.Style==Style.Brick?h.Floors:1;f<=h.Floors;f++)
                    if(h.Style!=Style.Brick)B(Part.Trim).Ledge(side,plane,a0,a1,upper+f*FloorHeight-.16f,upper+f*FloorHeight+.05f,0,h.Style==Style.Apartment?.5f:.12f);
                if(h.Solid&&h.Style==Style.Apartment)for(int b=0;b<=bays;b+=4)
                {float at=a0+(a1-a0)*Math.Min(1,b/(float)bays);B(Part.Trim).Ledge(side,plane,Math.Max(a0,at-.12f),Math.Min(a1,at+.12f),upper,top,0,.5f);}
                if(!h.Solid)continue;
                if(!shops)
                {
                    if(upper>Base)B(Part.Wall).Wall(side,plane,a0,a1,0,upper,a0,a1,0,upper);
                    continue;
                }
                int count=Math.Max(1,(int)Math.Round((a1-a0)/5.6f));float w=(a1-a0)/count,inner=plane+(side%2==0?.3f:-.3f);
                // Dark lintel over the row of shops, and piers between them.
                B(Part.Dark).Wall(side,plane,a0,a1,Base+3.05f,upper,a0,a1,0,1);B(Part.Trim).Ledge(side,plane,a0,a1,upper-.14f,upper+.1f,0,.22f);
                B(Part.Dark).Ledge(side,inner,a0,a1,Base+3.02f,Base+3.08f,0,.3f);
                for(int s=0;s<=count;s++){float at=a0+s*w;B(h.Style==Style.Brick?front:Part.Trim).Ledge(side,inner,Math.Max(a0,at-.24f),Math.Min(a1,at+.24f),0,Base+3.05f,0,.34f,false);}
                for(int s=0;s<count;s++)
                {
                    int sign=dice.Index(ShopKinds),inside=interior[sign];float l=a0+s*w+.24f,r=a0+(s+1)*w-.24f;
                    float iu=(inside%4)/4f,iv=inside/4*.5f;const float pad=.002f;
                    B(Part.Shop).Picture(side,inner,l,r,Base+.02f,Base+3.03f,iu+pad,iu+.25f-pad,iv+pad,iv+.5f-pad);
                    // Low sill, frame and door posts stand in front of the glass.
                    B(Part.Dark).Ledge(side,inner,l,r,0,Base+.16f,0,.07f,false);
                    float wide=Math.Min(r-l-.1f,6),high=wide/8,mid=(l+r)*.5f,sy=Base+3.55f;
                    B(Part.Dark).Ledge(side,plane,mid-wide*.5f-.05f,mid+wide*.5f+.05f,sy-high*.5f-.05f,sy+high*.5f+.05f,0,.2f);
                    float su=sign%2*.5f,sv=sign/2/16f;float face=plane+(side%2==0?-.205f:.205f);
                    B(Part.Sign).Picture(side,face,mid-wide*.5f,mid+wide*.5f,sy-high*.5f,sy+high*.5f,su,su+.5f,sv,sv+1/16f);
                    if(dice.Next()<.35f)
                    {
                        // Cloth roof, sloping down over the pavement.
                        float s0=side%2==0?-1:1,y1=Base+3.05f,y0=Base+2.55f,p1=plane+s0*.02f,p0=plane+s0*1.15f;var n=MapBuilder.Normal(side);
                        Vector3 V(float p,float a,float y)=>side<2?new Vector3(p,y,a):new Vector3(a,y,p);
                        Vector3 T(int end,float down)=>new Vector3(end*(float)Math.Round((r-l)/.7f),((sign&3)+.1f+.8f*down)/4,0);
                        for(int k=0;k<2;k++)B(Part.Awning).Quad(V(p1,l,y1-.02f*k),V(p0,l,y0-.02f*k),V(p0,r,y0-.02f*k),V(p1,r,y1-.02f*k),k==0?n+Vector3.up:-n-Vector3.up,
                            T(0,1),T(0,0),T(1,0),T(1,1));
                        B(Part.Awning).Quad(V(p0,l,y0),V(p0,l,y0-.2f),V(p0,r,y0-.2f),V(p0,r,y0),n,T(0,1),T(0,.6f),T(1,.6f),T(1,1));
                    }
                    // Upright signs over the pavement, one above another like in any shopping street.
                    if(dice.Next()<.75f)
                    {
                        int stack=1+dice.Index(Math.Min(2,h.Floors));for(int k=0;k<stack;k++)
                        {
                            int kind=dice.Index(BannerKinds);float at=a0+s*w+(s==0?.5f:.0f),y=upper+.55f+k*2.9f,bu=kind%8/8f,bv=kind/8*.5f;const float bw=.66f,bh=2.6f,thick=.11f;
                            float near=plane+(side%2==0?-.18f:.18f),out_=plane+(side%2==0?-.18f-bw:.18f+bw),q0=Math.Min(near,out_),q1=Math.Max(near,out_);
                            if(side<2)B(Part.Dark).Box(q0-.03f,q1+.03f,y-.03f,y+bh+.03f,at-thick+.004f,at+thick-.004f,true);else B(Part.Dark).Box(at-thick+.004f,at+thick-.004f,y-.03f,y+bh+.03f,q0-.03f,q1+.03f,true);
                            foreach(int f in new[]{0,1})B(Part.Banner).Picture(side<2?2+f:f,at+(f==0?-thick:thick),q0,q1,y,y+bh,bu,bu+.125f,bv,bv+.5f);
                            B(Part.Metal).Ledge(side,plane,at-.03f,at+.03f,y+.3f,y+.36f,0,.2f);B(Part.Metal).Ledge(side,plane,at-.03f,at+.03f,y+bh-.36f,y+bh-.3f,0,.2f);
                        }
                    }
                }
            }
            // Flat roof behind a low wall, with a stair house, water tank and air conditioners.
            B(Part.Yard).Quad(new Vector3(h.X0,top,h.Z0),new Vector3(h.X0,top,h.Z1),new Vector3(h.X1,top,h.Z1),new Vector3(h.X1,top,h.Z0),Vector3.up);
            const float wall=.22f,rise=.95f;var rim=B(h.Style==Style.Brick?Part.Trim:Part.Wall);
            rim.Box(h.X0-.06f,h.X1+.06f,top-.1f,top+rise,h.Z0-.06f,h.Z0+wall);rim.Box(h.X0-.06f,h.X1+.06f,top-.1f,top+rise,h.Z1-wall,h.Z1+.06f);
            rim.Box(h.X0-.06f,h.X0+wall,top-.1f,top+rise,h.Z0+wall,h.Z1-wall);rim.Box(h.X1-wall,h.X1+.06f,top-.1f,top+rise,h.Z0+wall,h.Z1-wall);
            float rx=dice.Range(h.X0+4,h.X1-4),rz=dice.Range(h.Z0+4,h.Z1-4);
            B(Part.Wall).Box(rx-2.3f,rx+2.3f,top,top+2.7f,rz-2.1f,rz+2.1f);
            if(!h.Solid)return;
            B(Part.Metal).Rod(new Vector3(rx,top+2.7f,rz),new Vector3(rx,top+4.4f,rz),.95f,.95f,14);
            for(int k=0;k<3+dice.Index(4);k++){float x=dice.Range(h.X0+1.2f,h.X1-1.2f),z=dice.Range(h.Z0+1.2f,h.Z1-1.2f);B(Part.Metal).Box(x-.45f,x+.45f,top,top+1.1f,z-.2f,z+.2f);}
        }

        public static List<ParkingBay> CreateBays()
        {
            var list=new List<ParkingBay>();
            for(int road=0;road<SpatialCity.Roads;road++)foreach(bool alongZ in new[]{true,false})for(int k=0;k<SpatialCity.Blocks;k++)
            {
                if(SpatialCity.Bay(road)<=0)continue;BaySpan(alongZ,road,k,out double from,out int count);
                double middle=alongZ?SpatialCity.RoadX[road]:SpatialCity.RoadZ[road];
                foreach(int side in new[]{-1,1})for(int n=0;n<count;n++)
                {
                    float along=(float)(from+(n+.5)*BayLength),across=(float)(middle+side*(SpatialCity.Half(road)-SpatialCity.Bay(road)*.5));
                    // Everybody keeps right: towards +z on the +x side, towards +x on the -z side.
                    list.Add(alongZ?new ParkingBay(new Vector3(across,0,along),new Vector3(0,0,side)):new ParkingBay(new Vector3(along,0,across),new Vector3(-side,0,0)));
                }
            }
            return list;
        }
        private static void BaySpan(bool alongZ,int road,int k,out double from,out int count)
        {
            from=alongZ?SpatialCity.RoadZ[k]:SpatialCity.RoadX[k];double to=alongZ?SpatialCity.RoadZ[k+1]:SpatialCity.RoadX[k+1];
            from+=(alongZ?SpatialCity.StopRadius(road,k):SpatialCity.StopRadius(k,road))+4;to-=(alongZ?SpatialCity.StopRadius(road,k+1):SpatialCity.StopRadius(k+1,road))+4;
            count=(int)((to-from)/BayLength);from+=(to-from-count*BayLength)*.5;
        }
        // Painted lines of all streets.
        public static List<RefinedDrivingTrack.Mark> CreateMarks()
        {
            var list=new List<RefinedDrivingTrack.Mark>();const RefinedDrivingTrack.MarkKind white=RefinedDrivingTrack.MarkKind.White,yellow=RefinedDrivingTrack.MarkKind.Yellow;
            for(int road=0;road<SpatialCity.Roads;road++)foreach(bool alongZ in new[]{true,false})for(int k=0;k<SpatialCity.Blocks;k++)
            {
                double from=alongZ?SpatialCity.RoadZ[k]:SpatialCity.RoadX[k],to=alongZ?SpatialCity.RoadZ[k+1]:SpatialCity.RoadX[k+1],middle=alongZ?SpatialCity.RoadX[road]:SpatialCity.RoadZ[road];
                bool lightA=alongZ?SpatialCity.Signalled(road,k):SpatialCity.Signalled(k,road),lightB=alongZ?SpatialCity.Signalled(road,k+1):SpatialCity.Signalled(k+1,road);
                from+=alongZ?SpatialCity.StopRadius(road,k):SpatialCity.StopRadius(k,road);to-=alongZ?SpatialCity.StopRadius(road,k+1):SpatialCity.StopRadius(k+1,road);
                void Line(double across,double a,double b,double width,RefinedDrivingTrack.MarkKind kind)=>
                    list.Add(alongZ?new RefinedDrivingTrack.Mark((float)(middle+across),(float)((a+b)*.5),(float)width,(float)(b-a),kind):
                        new RefinedDrivingTrack.Mark((float)((a+b)*.5),(float)(middle+across),(float)(b-a),(float)width,kind));
                int lanes=SpatialCity.LanesEachWay(road);double half=SpatialCity.Half(road);
                if(lanes>1){Line(-.12,from,to,.12,yellow);Line(.12,from,to,.12,yellow);}else Line(0,from,to,.13,yellow);
                foreach(int s in new[]{-1,1})
                {
                    if(lanes>1)for(double a=from+2;a+3<to;a+=8)Line(s*SpatialCity.LaneWidth,a,a+3,.12,white);
                    double edge=half-SpatialCity.Bay(road);
                    Line(s*(edge-.32),from,to,.1,white);if(SpatialCity.Bay(road)<=0)continue;
                    BaySpan(alongZ,road,k,out double bay,out int bays);for(int b=0;b<=bays;b++)Line(s*(edge+half-.25)*.5,bay+b*BayLength-.05,bay+b*BayLength+.05,half-edge+.2,white);
                }
                // Cars keep right: towards +z on the +x side, towards +x on the -z side.
                double lane=lanes*SpatialCity.LaneWidth;int right=alongZ?1:-1;
                void Stop(double at,int side){double a=side*.15,b=side*(lane-.1);Line((a+b)*.5,at-.2,at+.2,Math.Abs(b-a),white);}
                Stop(to-.1,right);Stop(from+.1,-right);
                foreach(bool end in new[]{false,true})
                {
                    if(!(end?lightB:lightA))continue;
                    // Zebra crossing between the stop line and the corner.
                    double z0=end?to+SpatialCity.CrosswalkFar:from-SpatialCity.CrosswalkNear,z1=end?to+SpatialCity.CrosswalkNear:from-SpatialCity.CrosswalkFar;
                    int bars=(int)((2*half-.4)/.9);for(int b=0;b<bars;b++)Line((b-(bars-1)*.5)*.9,z0,z1,.45,white);
                }
            }
            return list;
        }
    }
}
