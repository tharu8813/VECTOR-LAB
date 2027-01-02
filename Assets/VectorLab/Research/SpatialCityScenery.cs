using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Everything standing in the town: houses with shops below, pavements, signals,
    // street lamps and trees. One fixed layout feeds the solid boxes and the drawing.
    public static partial class SpatialCityScenery
    {
        // Office to Apartment are the fronts above the shops, in the order of Style.
        public enum Part { Road, Pavement, Curb, Yard, Grass, Tactile, Office, Brick, Tile, Glass, Apartment, Wall, Trim, Dark, Shop, Sign, Banner, Metal, Lamp, Bark, Leaves, Awning, SignalBox,
            // The same fronts in other colours.
            OfficeTwo, BrickTwo, TileTwo, GlassTwo, ApartmentTwo,
            // Homes, parks and the ring road.
            RoofGreen, RoofTile, RoofRed, Sand, Water, Cable, RoadSign, Panel, LineWhite, LineYellow, Forest, TreeLine,
            ShopGlass, Red, Wood, Gutter,
            // Things with pictures of their own: hydrants, bins, switch boxes, planters and covers.
            Street,
            // Fronts of shops and what stands before them, letters on signs and on windows.
            Storefront, Letters, WindowText,
            // Tyre tracks, oil and mended places on the roads.
            Wear,
            // Old stones on the paths of the parks.
            Cobbles,
            // Green boards over wide roads.
            GuideSign,
            // Names of the larger places.
            VenueSign, TowerGlazing,
            // Photographed walls of the streets made over, see SpatialCityRebuilt.
            WallLongTile, WallSquareTile, WallRedBrick, WallStucco, WallPlaster, WallGranite, WallDarkBrick, WallBrownTile, WallWhiteTile,
            // Earth round the trees.
            Soil,
            // Red paint on the wood of the palace, and boards with the names of the great places.
            Lacquer, CitySign,
            // The great places: dressed stone, roof tiles, slabs of the squares and of the court, painted wood, boards that shine, statues.
            Ashlar, Giwa, Plaza, Court, Dancheong, Boards, Bronze, Gold, Spray, Statue, Rooms,
            // The land outside: young and ripe rice, the sea, white and orange paint, sheets of steel, blue, bunches of leaves.
            Crop, Ripe, Sea, White, Orange, Cladding, Blue, Clump,
            // Glass of the airport and of the circuit, with light behind it at night.
            LitGlass }
        public enum Style { Office, Brick, Tile, Glass, Apartment }
        // One picture of a front shows four windows on four floors.
        // What tells houses apart beside their fronts: their roofs, doors and balconies.
        public enum Shape { Town, Villa, Cottage, Tower }
        public const float BayWidth=3.2f,FloorHeight=3.3f,ShopHeight=4.2f,Base=(float)SpatialCity.CurbHeight;
        public sealed class Building
        {
            public float X0,X1,Z0,Z1;
            public int Floors,Seed;
            public Style Style;
            public Shape Shape;
            // The side of the door, where it has one of its own.
            public int Door;
            // Sides on a street with shops at the bottom, and sides against a neighbour.
            public int Shops,Blind;
            // One of the larger places; its halls take the lowest storeys.
            public SpatialCityVenues.Site Venue;
            public float Top=>Base+(Venue!=null?Venue.Public:Shops!=0?ShopHeight:0)+Floors*FloorHeight;
            public bool Solid=true;
            // Storeys that stand inside a wider house below, as on a tower that gets narrower: they are not there at all.
            public int From;
            public float Foot=>From>0?Base+From*FloorHeight:-1;
        }
        public readonly struct Lantern
        {
            public readonly Vector3 Foot,Way;public readonly float Tall,Reach;
            public Lantern(Vector3 foot,Vector3 way,float tall,float reach){Foot=foot;Way=way;Tall=tall;Reach=reach;}
            public Vector3 Head=>Foot+Vector3.up*Tall+Way*Reach;
        }
        // Lamps of a signal. Along tells the street whose traffic it controls: true for the ones in z.
        public readonly struct Head
        {
            public readonly int At;
            // Arrow: a fourth lamp for the left turns, between the yellow and the green one.
            public readonly bool Along,Walkers,Arrow;
            public readonly Vector3 Center,Way;
            public Head(int at,bool along,bool walkers,Vector3 center,Vector3 way,bool arrow=false){At=at;Along=along;Walkers=walkers;Center=center;Way=way;Arrow=arrow;}
            // How far a lamp lies to the right of the middle, as they see it who look at it.
            public float Lamp(int color)=>Arrow?((color==3?2:color==2?3:color)-1.5f)*.4f:(color-1)*.4f;
        }
        // A pole that can break off: its solid, what it carries, and the push it stands.
        public sealed class Stand
        {
            public Vector3 Foot;
            public int Solid,Lantern=-1;
            // What is drawn in place of the rods, and the way it faces.
            public string Thing;
            public Vector3 Way;
            // Ns within a few hundredths of a second.
            public float Limit;
            public readonly List<(Vector3 A,Vector3 B,float Ra,float Rb)> Rods=new List<(Vector3,Vector3,float,float)>();
            public readonly List<Head> Heads=new List<Head>();
            public readonly List<Board> Boards=new List<Board>();
            public readonly List<(Vector3 Center,Vector3 Way)> UTurns=new List<(Vector3,Vector3)>();
        }
        // A road sign: small ones are round, square or triangular, wide ones show the way.
        public enum Plate { Round, Square, Warning, Yield, Guide, Overhead }
        public readonly struct Board
        {
            public readonly Vector3 Center,Way;public readonly Plate Plate;public readonly int Picture;public readonly float Size;
            public Board(Vector3 center,Vector3 way,Plate plate,int picture,float size){Center=center;Way=way;Plate=plate;Picture=picture;Size=size;}
        }
        // Corners of a mesh that belong to one of them.
        public readonly struct Share{public readonly int Stand,First,Count;public Share(int stand,int first,int count){Stand=stand;First=first;Count=count;}}
        // A place to park: its middle and the way the cars face.
        public readonly struct ParkingBay{public readonly Vector3 Center,Way;public ParkingBay(Vector3 center,Vector3 way){Center=center;Way=way;}}
        public const float BayLength=6.2f;
        public readonly struct Tree
        {
            public readonly Vector3 Foot;public readonly float Height,Half;public readonly TreeShape.Kind Kind;
            public Tree(Vector3 foot,float height){Foot=foot;Height=height;Half=.11f+.008f*height;Kind=streetKind??Wild(foot);}
        }
        public const int Interiors=8,BannerKinds=32;
        // What stands behind the window of each sign: 0 shelves, 1 cafe, 2 books, 3 food, 4 office, 5 clothes, 6 flowers and fruit, 7 medicine.
        public static int Interior(int sign)=>interior[sign];

        // Every street has trees of one kind, chosen by the street; elsewhere they are mixed.
        [ThreadStatic]private static TreeShape.Kind? streetKind;
        private static TreeShape.Kind Wild(Vector3 foot){int k=Math.Abs((int)(foot.x*3.1f)*73+(int)(foot.z*2.7f)*151)%10;return k<4?TreeShape.Kind.Zelkova:k<7?TreeShape.Kind.Cherry:k<9?TreeShape.Kind.Plane:TreeShape.Kind.Ginkgo;}
        private static TreeShape.Kind Along(SpatialCity.Link l)
        {
            int k=Math.Abs((int)Math.Round(l.At)*31+(l.AlongZ?17:0))%6;return Wide(l.Kind)?k<3?TreeShape.Kind.Plane:k<5?TreeShape.Kind.Ginkgo:TreeShape.Kind.Zelkova:k<2?TreeShape.Kind.Ginkgo:k<4?TreeShape.Kind.Zelkova:TreeShape.Kind.Cherry;
        }
        // A tree where it stands, as it is drawn. Trees of a cell are drawn one by one near by and as one mesh far away.
        public readonly struct Planted{public readonly Vector3 Foot;public readonly float Turn,Wide,High;public readonly TreeShape.Kind Kind;public readonly int Shape;public Planted(Vector3 foot,float turn,float wide,float high,TreeShape.Kind kind,int shape){Foot=foot;Turn=turn;Wide=wide;High=high;Kind=kind;Shape=shape;}}
        public sealed class Grove{public Vector3 Center;public readonly List<Planted> Trees=new List<Planted>();public SpatialDrivingRoadPreset.SurfaceMesh Far;}
        private const float GroveSize=24,TreeGrowth=1.36f,TallestTree=9.6f;
        private static List<Grove> groves;private static object grovesOf;
        public static List<Grove> Groves()
        {
            Lay();lock(TownLock.Key())
            {
                if(groves!=null&&ReferenceEquals(grovesOf,trees))return groves;
                var cells=new Dictionary<(int,int),Grove>();
                foreach(var t in trees)
                {
                    var key=((int)Math.Floor(t.Foot.x/GroveSize),(int)Math.Floor(t.Foot.z/GroveSize));if(!cells.TryGetValue(key,out var grove))cells.Add(key,grove=new Grove());
                    var d=new Dice((int)(t.Foot.x*100)*7919^(int)(t.Foot.z*100));float high=Math.Min(TallestTree*(.9f+.1f*d.Next()),t.Height*TreeGrowth*(.94f+.12f*d.Next()));
                    grove.Trees.Add(new Planted(t.Foot,d.Next()*6.2832f,high*d.Range(.86f,1.10f),high,t.Kind,d.Index(TreeShape.Shapes)));
                }
                var list=new List<Grove>(cells.Values);
                foreach(var grove in list)
                {
                    var b=new MapBuilder();var sum=Vector3.zero;foreach(var p in grove.Trees){sum+=p.Foot;b.Append(TreeShape.Of(p.Kind,p.Shape,2).Leaves,p.Foot,p.Turn,p.Wide,p.High);}
                    grove.Center=sum*(1f/grove.Trees.Count);grove.Far=b.ToPlainMesh();
                }
                groves=list;grovesOf=trees;return list;
            }
        }
        private static List<Building> buildings,houses;
        private static List<Lantern> lanterns;
        private static List<Head> heads;
        private static List<Tree> trees;
        private static List<StaticBoxContact> poles;
        private static List<Stand> stands;
        private static Dictionary<int,int> standOf;
        private static List<(Vector3 Center,Vector3 Size,Part Part)> bits;
        // Round bars, tapered, of any material: poles that do not break, cables, posts.
        private static List<(Vector3 A,Vector3 B,float Ra,float Rb,Part Part,int Sides)> bars;
        // Sloped roofs over a rectangle.
        private static List<(float X0,float X1,float Z0,float Z1,float Y,float Rise,Part Part)> hips;
        // Flat patches just above the ground.
        private static List<(float X0,float X1,float Z0,float Z1,float Y,Part Part)> sheets;
        private static List<(float X,float Z,float R)> pools;
        private static List<(Vector3 Center,float R)> bushes;
        private static List<(string Name,Vector3 At,Vector3 Way)> things;
        private static Dice dice;
        public static IReadOnlyList<Building> Buildings{get{Lay();return buildings;}}
        public static IReadOnlyList<Lantern> Lanterns{get{Lay();return lanterns;}}
        public static IReadOnlyList<Head> Heads{get{Lay();return heads;}}
        public static IReadOnlyList<Stand> Stands{get{Lay();return stands;}}
        public static int StandOf(int solid)=>standOf.TryGetValue(solid,out int k)?k:-1;
        public static IReadOnlyList<Tree> Trees{get{Lay();return trees;}}

        private sealed class Dice
        {
            private uint state;public uint State{get=>state;set=>state=value;}public Dice(int seed){state=unchecked((uint)seed*2654435761u+977);for(int i=0;i<4;i++)Next();}
            public float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            public float Range(float a,float b)=>a+(b-a)*Next();
            public int Index(int n)=>Math.Min(n-1,(int)(Next()*n));
        }
        internal static void EnsureLaid()=>Lay();
        private static void Lay()
        {
            if(Volatile.Read(ref buildings)!=null)return;
            lock(TownLock.Key())if(buildings==null)LayAll();
        }
        private static void LayAll()
        {
            var sw=System.Diagnostics.Stopwatch.StartNew();double M(){double ms=sw.Elapsed.TotalMilliseconds;sw.Restart();return ms;}
            houses=new List<Building>();lanterns=new List<Lantern>();heads=new List<Head>();trees=new List<Tree>();poles=new List<StaticBoxContact>();
            stands=new List<Stand>();standOf=new Dictionary<int,int>();bits=new List<(Vector3,Vector3,Part)>();bars=new List<(Vector3,Vector3,float,float,Part,int)>();
            hips=new List<(float,float,float,float,float,float,Part)>();sheets=new List<(float,float,float,float,float,Part)>();pools=new List<(float,float,float)>();
            seats=new List<(float,float,float,bool)>();bushes=new List<(Vector3,float)>();things=new List<(string,Vector3,Vector3)>();slopes.Clear();plates.Clear();works.Clear();raises.Clear();glows.Clear();dice=new Dice(20261224);
            foreach(var b in SpatialCity.Blocks)Fill(b);double fillMs=M();
            Surroundings();
            OverpassThings();
            foreach(var l in SpatialCity.Links)Furnish(l);
            foreach(var l in SpatialCity.Links)FurnishKerb(l);
            FurnishRing();
            foreach(var c in SpatialCity.Crossings)if(c.Signalled)Signals(c);double furnishMs=M();
            Nest();CloseFronts();
            foreach(var h in houses)if(h.Solid)poles.Add(new StaticBoxContact(new Vector3(h.X0,h.Foot,h.Z0),new Vector3(h.X1,h.Top,h.Z1)));double nestMs=M();
            Machines();PutOutside();Clutter();double clutterMs=M();
            Rebuild();double rebuildMs=M();
            Enrich();double enrichMs=M();
            CityTunnelThings();BridgeSolids();OuterThings();double outerMs=M();
            Volatile.Write(ref buildings,houses);
#if UNITY_5_3_OR_NEWER
            if(SpatialCity.Seoul)Debug.Log(FormattableString.Invariant($"VECTOR LAB LAY PROFILE | total={fillMs+furnishMs+nestMs+clutterMs+rebuildMs+enrichMs+outerMs:F0}ms fill={fillMs:F0} furnish={furnishMs:F0} nest={nestMs:F0} clutter={clutterMs:F0} rebuild={rebuildMs:F0} enrich={enrichMs:F0} outer={outerMs:F0}"));
#endif
        }
        // What stands on something wider begins a storey below its roof; inside the lower house are the rooms of the shops.
        private static void Nest()
        {
            const float cell=64;
            var grid=new Dictionary<(int,int),List<Building>>();
            foreach(var h in houses)
            {
                int x0=(int)Math.Floor(h.X0/cell),x1=(int)Math.Floor(h.X1/cell),z0=(int)Math.Floor(h.Z0/cell),z1=(int)Math.Floor(h.Z1/cell);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){if(!grid.TryGetValue((x,z),out var l))grid.Add((x,z),l=new List<Building>());l.Add(h);}
            }
            foreach(var h in houses)
            {
                if(h.Shops!=0)continue;
                int x0=(int)Math.Floor((h.X0-.01f)/cell),x1=(int)Math.Floor((h.X1+.01f)/cell),z0=(int)Math.Floor((h.Z0-.01f)/cell),z1=(int)Math.Floor((h.Z1+.01f)/cell);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)if(grid.TryGetValue((x,z),out var l))foreach(var low in l)
                {
                    if(low==h||low.Solid!=h.Solid||low.Top>=h.Top||h.X0<low.X0-.01f||h.X1>low.X1+.01f||h.Z0<low.Z0-.01f||h.Z1>low.Z1+.01f)continue;
                    h.From=Math.Max(h.From,Math.Min(h.Floors-1,Math.Max(1,(int)((low.Top-Base)/FloorHeight)-1)));
                }
            }
        }
        private static Building House(float x0,float x1,float z0,float z1,int floors,Style style,int shops,int blind)
        {
            var h=new Building{X0=x0,X1=x1,Z0=z0,Z1=z1,Floors=floors,Style=style,Shops=shops,Blind=blind,Seed=dice.Index(1000000)};houses.Add(h);return h;
        }
        private static Style Any(bool avenue){float t=dice.Next();return avenue?t<.34f?Style.Glass:t<.7f?Style.Office:Style.Tile:t<.42f?Style.Brick:t<.8f?Style.Tile:Style.Office;}
        // A row of houses along a street, wall to wall apart from a few narrow gaps. First and last are
        // the sides at both ends: a street with shops there, -1 for a neighbour, -2 for an open side.
        private static void Row(bool alongZ,float from,float to,float near,float far,int front,int low,int more,float widest,int first,int last)
        {
            float at=from;bool start=true;
            while(at<to-1)
            {
                float width=dice.Range(13,widest);if(to-at-width<11)width=to-at;if(width>widest+8)width*=.5f;
                bool end=at+width>=to-.01f;int floors=low+dice.Index(more);
                int shops=1<<front;if(start&&first>=0)shops|=1<<first;if(end&&last>=0)shops|=1<<last;
                int a0=alongZ?2:0,a1=a0+1,blind=((start&&first==-2?0:1<<a0)|(end&&last==-2?0:1<<a1))&~shops;
                float a=at+(start?0:.25f),b=at+width-(end?0:.25f),n0=Math.Min(near,far),n1=Math.Max(near,far);var style=Any(low>4);
                if(alongZ)House(n0,n1,a,b,floors,style,shops,blind);else House(a,b,n0,n1,floors,style,shops,blind);
                at+=width;start=false;
            }
        }
        private static void Plant(float x,float z,float height,bool solid=true)
        {
            if(SpatialCityStation.Clear(x,z)||SpatialCityEntrances.Before(x,z))return;
            var t=new Tree(new Vector3(x,Base,z),height);trees.Add(t);
            if(solid)poles.Add(new StaticBoxContact(new Vector3(x-t.Half,-.5f,z-t.Half),new Vector3(x+t.Half,3,z+t.Half)));
        }
        private static void PlantAt(Vector3 foot,float height)
        {var t=new Tree(foot,height);trees.Add(t);poles.Add(new StaticBoxContact(foot-new Vector3(t.Half,.6f,t.Half),foot+new Vector3(t.Half,3,t.Half)));}
        // A box of some material, solid if a car should notice it.
        private static void Slab(float x0,float x1,float y0,float y1,float z0,float z1,Part part,bool solid)
        {
            if(x0>x1)(x0,x1)=(x1,x0);if(z0>z1)(z0,z1)=(z1,z0);
            bits.Add((new Vector3((x0+x1)*.5f,Base+(y0+y1)*.5f,(z0+z1)*.5f),new Vector3(x1-x0,y1-y0,z1-z0),part));
            if(solid)poles.Add(new StaticBoxContact(new Vector3(x0,-.5f,z0),new Vector3(x1,Base+y1,z1)));
        }
        private static void Bench(float x,float z,float s,bool alongZ=true)
        {
            seats.Add((x,z,s,alongZ));
            void Piece(float across,float along,float y,Vector3 size,Part part)=>bits.Add((alongZ?new Vector3(x+across,Base+y,z+along):new Vector3(x+along,Base+y,z+across),alongZ?size:new Vector3(size.z,size.y,size.x),part));
            Piece(0,0,.44f,new Vector3(.45f,.06f,1.7f),Part.Wood);Piece(s*.24f,0,.72f,new Vector3(.05f,.36f,1.7f),Part.Wood);
            foreach(float e in new[]{-.7f,.7f})Piece(0,e,.2f,new Vector3(.4f,.42f,.07f),Part.Metal);
            float hx=alongZ?.27f:.85f,hz=alongZ?.85f:.27f;poles.Add(new StaticBoxContact(new Vector3(x-hx,-.5f,z-hz),new Vector3(x+hx,Base+.9f,z+hz)));
        }
        private static Stand Pole(Vector3 foot,float r,float limit)
        {
            var stand=new Stand{Foot=foot,Solid=poles.Count,Limit=limit};standOf.Add(poles.Count,stands.Count);stands.Add(stand);
            // A speed too small to matter: it makes the solver keep account of the push.
            poles.Add(new StaticBoxContact(new Vector3(foot.x-r,-.5f,foot.z-r),new Vector3(foot.x+r,3,foot.z+r)).Moving(new Vector3(0,0,1e-4f)));return stand;
        }
        private static void Lamp(Vector3 foot,Vector3 way,float tall,float reach)
        {
            if(SpatialCityStation.Clear(foot.x,foot.z)||SpatialCityStation.Of(foot.x,foot.z,.41)>=0)return;
            var l=new Lantern(foot,way,tall,reach);var lamp=Pole(foot,.09f,LampLimit);lamp.Lantern=lanterns.Count;lanterns.Add(l);
            lamp.Rods.Add((foot,foot+Vector3.up*(tall-.2f),.095f,.06f));lamp.Rods.Add((foot+Vector3.up*(tall-.3f),l.Head+Vector3.up*.06f,.05f,.04f));
        }
        // Street lamps with trees between them on both pavements; poles with cables along the lanes.
        private static void Furnish(SpatialCity.Link l){streetKind=Along(l);try{FurnishStreet(l);}finally{streetKind=null;}}
        private static void FurnishStreet(SpatialCity.Link l)
        {
            Vector3 At(double across,double along)=>l.AlongZ?new Vector3((float)(l.At+across),Base,(float)along):new Vector3((float)along,Base,(float)(l.At+across));
            double from=l.Begin,to=l.End,half=SpatialCity.Half(l.Kind);
            if(l.Kind==SpatialCity.Road.Lane){Cables(l);}
            else
            {
                int spaces=Math.Max(1,(int)Math.Round((to-from-6)/9.0));double step=(to-from-6)/spaces;
                foreach(int side in new[]{-1,1})
                {
                    // Narrow pavements leave room for lamps only, with a tree here and there.
                    var there=At(side*(half+1),(from+to)*.5);var block=SpatialCity.BlockAt(there.x,there.z);bool narrow=block!=null&&block.Walk<3;double off=narrow?.45:.75;
                    for(int n=0;n<=spaces;n++)
                    {
                        var foot=At(side*(half+off),from+3+n*step);
                        bool reserved=BridgeApproach(foot);
                        if((n+(side>0?1:0))%3==0){if(!reserved)Lamp(foot,l.AlongZ?new Vector3(-side,0,0):new Vector3(0,0,-side),Wide(l.Kind)?10.5f:7.4f,Wide(l.Kind)?3.2f:1.7f);}
                        else if(!narrow||n%3==1)
                        {
                            float height=narrow?dice.Range(4,5.2f):dice.Range(5.2f,7.2f);
                            if(!reserved)Plant(foot.x,foot.z,height);
                        }
                    }
                }
            }
            RoadSigns(l);
        }
        private static void Signals(SpatialCity.Crossing c)
        {
            float cx=(float)c.X,cz=(float)c.Z,hx=(float)c.HalfX,hz=(float)c.HalfZ,stop=(float)c.Stop;
            foreach(bool along in new[]{true,false})foreach(int way in new[]{-1,1})
            {
                int ahead=(along?1:0)+(way>0?0:2);var road=along?c.AlongZ:c.AlongX;
                Vector3 P(float across,float forward,float y)=>along?new Vector3(cx+across,y,cz+forward):new Vector3(cx+forward,y,cz+across);
                var back=along?new Vector3(0,0,-way):new Vector3(-way,0,0);
                // Drivers going "way" look at the far side of the crossing, on their right.
                if(c.Arm[(ahead+2)%4])
                {
                    float side=along?way:-way,half=along?hx:hz;int lanes=SpatialCity.Lanes(road);
                    float mast=side*(half+.7f),beyond=way*(c.Arm[ahead]?stop+.6f:(along?hz:hx)+(c.OnRing?.7f:.8f));var foot=P(mast,beyond,Base);var pole=Pole(foot,.13f,SignalLimit);
                    pole.Rods.Add((foot,foot+Vector3.up*6.2f,.13f,.09f));
                    bool uturn=c.Arrows&&lanes>=3;
                    float reach=uturn?side*.12f:side*(half-lanes*(float)SpatialCity.Width(road)-(float)SpatialCity.Gutter+1.0f);
                    pole.Rods.Add((P(mast,beyond,5.95f),P(reach,beyond,6.1f),.07f,.05f));
                    // Over a wide road one for the inner lanes and one for the outer ones are enough.
                    for(int l=0;l<lanes;l+=lanes>2?lanes-lanes/2:1)
                    {
                        float at=side*(float)SpatialCity.Width(road)*(l+.5f);
                        heads.Add(new Head(c.Id,along,false,P(at,beyond-way*.2f,5.75f),back,c.Arrows));pole.Heads.Add(heads[heads.Count-1]);
                    }
                    // Mount a Korean blue/white U-turn sign right beside the inner-lane signal head.
                    if(uturn)pole.UTurns.Add((P(side*.35f,beyond-way*.18f,5.68f),back));
                }
                if(!c.Walkers)continue;
                // People cross the other street on both sides of this one, looking along it.
                float middle=(float)c.CrosswalkMiddle;
                foreach(int s in new[]{-1,1})
                {
                    if(!c.Arm[along?s>0?0:2:s>0?1:3])continue;
                    float other=along?hz:hx;var post=P(s*(middle+2.5f),way*(other+.6f),Base);var thin=Pole(post,.06f,WalkerLimit);
                    thin.Rods.Add((post,post+Vector3.up*3.1f,.06f,.05f));
                    heads.Add(new Head(c.Id,along,true,post+Vector3.up*2.75f+back*.16f,back));thin.Heads.Add(heads[heads.Count-1]);
                }
            }
        }
        public const float WalkerLimit=3000,LampLimit=4200,SignalLimit=6000;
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
                if(Cut(from.x,d.x,h.X0-room,h.X1+room)&&Cut(from.z,d.z,h.Z0-room,h.Z1+room)&&Cut(from.y,d.y,h.Foot,h.Top+room)&&a>0)best=a;
            }
            return best;
        }
        public static SpatialObstacleField CreateField(){Lay();var stops=BusStops.Solids;var taxis=TaxiStands.Solids;if(stops.Length+taxis.Length==0)return CreateBare();var all=new List<StaticBoxContact>(poles);all.AddRange(stops);all.AddRange(taxis);return new SpatialObstacleField(all.ToArray());}
        // Without the bus stops, which look for their places in it.
        internal static SpatialObstacleField CreateBare(){Lay();return new SpatialObstacleField(poles.ToArray());}

        public sealed class Piece
        {
            public Part Part;public SpatialDrivingRoadPreset.SurfaceMesh Mesh;public bool Far;public List<Share> Shares;
#if UNITY_5_3_OR_NEWER
            public MapMesh.Packed Packed;
#endif
            // Small things are not worth drawing from further away than this from the middle of their tile.
            public float Reach;public Vector3 Center;
            // Belongs to the land outside.
            public bool Outer;
            // Metres to which its shadow is drawn: far away only the bodies of the houses throw one.
            // Small work of the great places: its shadow tells only from close by.
            public bool Fine;
            public float Cast=>Fine?180:Part==Part.Leaves||Part==Part.Bark?480:Part==Part.Shop||Part==Part.Panel?380:float.IsPositiveInfinity(Reach)?Reach:320;
            public bool House=>Part>=Part.Office&&Part<=Part.Wall||Part>=Part.OfficeTwo&&Part<=Part.ApartmentTwo||Part>=Part.WallLongTile&&Part<=Part.WallWhiteTile||Part==Part.Ashlar;
            public bool Flat=>Far&&!House||Part==Part.Crop||Part==Part.Ripe||Part==Part.Sea||Part<=Part.Tactile||Part==Part.Lamp||Part==Part.Cable||Part>=Part.LineWhite&&Part<Part.WallLongTile||Part==Part.Sand||Part==Part.Water||Part==Part.Soil||Part==Part.Plaza||Part==Part.Court;
        }
        private const float Tile=120,NearTile=60,NearReach=520;
        // A tile full of leaves or shop fronts is cut in four, and again in four, so that the camera and each shadow
        // draw little that they do not see. Light ones stay whole: more pieces cost time as well.
        private const int Cuts=4,MostTriangles=5000;
        // How many faces were set apart from another in the same plane; off only for a check that counts them.
        public static int Apart{get;private set;}
        internal static bool Layered=true;
        // Seen through: what lies over what depends on the order in one mesh.
        private static bool Whole(Part part)=>part==Part.Wear||part==Part.ShopGlass;
        private static float ReachOf(Part part)
        {
            switch(part)
            {
                case Part.Tactile:case Part.Soil:return 420;case Part.Cable:return 520;case Part.Awning:case Part.RoadSign:return 750;case Part.LineWhite:case Part.LineYellow:case Part.Curb:return 900;case Part.Red:case Part.Wood:case Part.Street:return 550;case Part.Gutter:return 620;case Part.ShopGlass:case Part.WindowText:return 480;case Part.Storefront:return 680;case Part.Letters:return 600;
                case Part.Banner:case Part.Metal:case Part.SignalBox:case Part.Trim:case Part.Lamp:return 1000;case Part.Bark:case Part.Dark:case Part.Sign:case Part.VenueSign:case Part.CitySign:return 1600;case Part.Spray:return 550;case Part.Statue:case Part.Rooms:case Part.Boards:case Part.Gold:case Part.Bronze:return 1400;
            }
            return float.PositiveInfinity;
        }
        // One mesh per material and tile, so that the camera skips what it cannot see.
        public static List<Piece> CreateMeshes()
        {
            StreetThings.Preload();
            var sw=System.Diagnostics.Stopwatch.StartNew();
            double Mark(){double ms=sw.Elapsed.TotalMilliseconds;sw.Restart();return ms;}
            Lay();double layMs=Mark();
            var outerTask=Task.Run(()=>CreateOuter());
            var visitorsTask=Task.Run(()=>{var _=Visitors;});
            var grovesTask=Task.Run(()=>Groves());
            var wellList=new List<(float,float,float,float)>(SpatialCityVenues.Wells());AddUnderpassWells(wellList);wells=wellList.ToArray();guests.Clear();rooms.Clear();Mechanics();var made=new Dictionary<int,MapBuilder[]>();var owned=new Dictionary<MapBuilder,List<Share>>();
            static MapBuilder NearGrid(Dictionary<int,MapBuilder[]> grid,Part part,float x,float z)
            {
                int i=(int)Math.Floor((x-SpatialCity.EdgeMinX+20)/NearTile),j=(int)Math.Floor((z-SpatialCity.EdgeMinZ+20)/NearTile),key=(int)part+100*(10000+i+100*j);if(!grid.TryGetValue(key,out var cells))grid.Add(key,cells=new MapBuilder[Cuts*Cuts]);return cells[0]??=new MapBuilder();
            }
            static MapBuilder OnGrid(Dictionary<int,MapBuilder[]> grid,Part part,float x,float z)
            {
                bool far=x<SpatialCity.EdgeMinX-20||x>SpatialCity.EdgeMaxX+20||z<SpatialCity.EdgeMinZ-20||z>SpatialCity.EdgeMaxZ+20;
                int i=(int)Math.Floor((x-SpatialCity.EdgeMinX+20)/Tile),j=(int)Math.Floor((z-SpatialCity.EdgeMinZ+20)/Tile);
                int key=(int)part+100*(far?2000+(int)Math.Floor(x/420+18)+40*(int)Math.Floor(z/420+8):i+30*j),cut=0;
                if(!far&&!Whole(part))
                {
                    int u=(int)((x-SpatialCity.EdgeMinX+20-i*Tile)*Cuts/Tile),v=(int)((z-SpatialCity.EdgeMinZ+20-j*Tile)*Cuts/Tile);
                    cut=Math.Max(0,Math.Min(Cuts-1,u))+Cuts*Math.Max(0,Math.Min(Cuts-1,v));
                }
                if(!grid.TryGetValue(key,out var cells))grid.Add(key,cells=new MapBuilder[Cuts*Cuts]);return cells[cut]??=new MapBuilder();
            }
            void MergeGrid(Dictionary<int,MapBuilder[]> src,Dictionary<MapBuilder,List<Share>> srcOwned=null)
            {
                foreach(var pair in src)
                {
                    if(!made.TryGetValue(pair.Key,out var dstCells)){made.Add(pair.Key,pair.Value);if(srcOwned!=null)foreach(var cell in pair.Value)if(cell!=null&&srcOwned.TryGetValue(cell,out var sh))owned[cell]=sh;continue;}
                    var srcCells=pair.Value;
                    for(int c=0;c<srcCells.Length;c++)
                    {
                        var sc=srcCells[c];if(sc==null||sc.Corners==0)continue;
                        List<Share> sh=null;srcOwned?.TryGetValue(sc,out sh);
                        if(dstCells[c]==null){dstCells[c]=sc;if(sh!=null)owned[sc]=sh;}
                        else
                        {
                            int baseCorner=dstCells[c].Corners;dstCells[c].Append(sc);
                            if(sh!=null)
                            {
                                if(!owned.TryGetValue(dstCells[c],out var listSh))owned.Add(dstCells[c],listSh=new List<Share>());
                                foreach(var s in sh)listSh.Add(new Share(s.Stand,s.First+baseCorner,s.Count));
                            }
                        }
                    }
                }
            }
            MapBuilder On(Part part,float x,float z)=>OnGrid(made,part,x,z);

            // Run ground, buildings, extras, stands, and tree pits with bounded P-core concurrency (6 workers) to avoid GC/E-core thrashing.
            int workers=Math.Max(2,Math.Min(Environment.ProcessorCount/3,6));
            var popts=new ParallelOptions{MaxDegreeOfParallelism=workers};
            int bChunks=Math.Min(workers,Math.Max(1,buildings.Count));
            int wChunks=Math.Min(4,Math.Max(1,works.Count));
            int tChunks=Math.Min(workers,Math.Max(1,trees.Count));
            int sChunks=Math.Min(4,Math.Max(1,stands.Count));
            var bGrids=new Dictionary<int,MapBuilder[]>[bChunks];
            var groundTask=Task.Run(()=>{var g=new Dictionary<int,MapBuilder[]>();Ground((p,x,z)=>OnGrid(g,p,x,z));return g;});
            Parallel.For(0,bChunks,popts,chunk=>
            {
                var g=bGrids[chunk]=new Dictionary<int,MapBuilder[]>();
                int from=chunk*buildings.Count/bChunks,to=(chunk+1)*buildings.Count/bChunks;
                MapBuilder L(Part p,float x,float z)=>OnGrid(g,p,x,z);
                for(int i=from;i<to;i++)Draw(buildings[i],L);
            });
            MergeGrid(groundTask.GetAwaiter().GetResult());
            for(int c=0;c<bChunks;c++)MergeGrid(bGrids[c]);
            foreach(var s in SpatialCityVenues.All)if(s.Loose||s.Far)Underground(s);
            double buildAllMs=Mark();

            var extraJobs=new List<Func<(Dictionary<int,MapBuilder[]> Grid,Dictionary<MapBuilder,List<Share>> Owned)>>();
            extraJobs.Add(()=>{var g=new Dictionary<int,MapBuilder[]>();MapBuilder L(Part p,float x,float z)=>OnGrid(g,p,x,z);Worn(L);DrawBeyond(L);DrawMachines(L);StationNames(L);DrawPlates(L);DrawCityTunnels(L);DrawOverpasses(L);return (g,null);});
            extraJobs.Add(()=>{var g=new Dictionary<int,MapBuilder[]>();DrawExtras((p,x,z)=>OnGrid(g,p,x,z));return (g,null);});
            extraJobs.Add(()=>{var g=new Dictionary<int,MapBuilder[]>();DrawOutside((p,x,z)=>OnGrid(g,p,x,z));return (g,null);});
            for(int chunk=0;chunk<wChunks;chunk++)
            {
                int from=chunk*works.Count/wChunks,to=(chunk+1)*works.Count/wChunks;
                extraJobs.Add(()=>{var g=new Dictionary<int,MapBuilder[]>();for(int i=from;i<to;i++){var w=works[i];w.Draw(p=>w.Fine?NearGrid(g,p,w.X,w.Z):OnGrid(g,p,w.X,w.Z));}return (g,null);});
            }
            for(int chunk=0;chunk<bChunks;chunk++)
            {
                int from=chunk*buildings.Count/bChunks,to=(chunk+1)*buildings.Count/bChunks;
                extraJobs.Add(()=>{var g=new Dictionary<int,MapBuilder[]>();DrawClutterRoofs(from,to,(p,x,z)=>OnGrid(g,p,x,z));return (g,null);});
            }
            PrepareClutterShopGrid();
            for(int chunk=0;chunk<tChunks;chunk++)
            {
                int from=chunk*trees.Count/tChunks,to=(chunk+1)*trees.Count/tChunks;
                extraJobs.Add(()=>{var g=new Dictionary<int,MapBuilder[]>();DrawClutterTrees(from,to,(p,x,z)=>OnGrid(g,p,x,z));return (g,null);});
            }
            for(int chunk=0;chunk<sChunks;chunk++)
            {
                int from=chunk*stands.Count/sChunks,to=(chunk+1)*stands.Count/sChunks;
                extraJobs.Add(()=>
                {
                    var g=new Dictionary<int,MapBuilder[]>();var o=new Dictionary<MapBuilder,List<Share>>();
                    for(int k=from;k<to;k++)foreach(var part in StandParts)
                    {
                        var s=stands[k];var b=OnGrid(g,part,s.Foot.x,s.Foot.z);int first=b.Corners;DrawStand(s,part,b,Vector3.zero);if(b.Corners==first)continue;
                        if(!o.TryGetValue(b,out var shares))o.Add(b,shares=new List<Share>());shares.Add(new Share(k,first,b.Corners-first));
                    }
                    return (g,o);
                });
            }
            for(int chunk=0;chunk<tChunks;chunk++)
            {
                int from=chunk*trees.Count/tChunks,to=(chunk+1)*trees.Count/tChunks;
                extraJobs.Add(()=>
                {
                    var g=new Dictionary<int,MapBuilder[]>();
                    for(int i=from;i<to;i++)
                    {
                        var t=trees[i];float h=t.Height;
                        if(!Raised(t.Foot)||SpatialCity.RingAt(t.Foot.x,t.Foot.z,out _,out _,out _)>-14)continue;
                        float pit=h<5.2f?.40f:.60f,x=t.Foot.x,z=t.Foot.z;const float stone=.09f;var rim=OnGrid(g,Part.Curb,x,z);OnGrid(g,Part.Soil,x,z).Quad(new Vector3(x-pit,Base+.010f,z-pit),new Vector3(x-pit,Base+.010f,z+pit),new Vector3(x+pit,Base+.010f,z+pit),new Vector3(x+pit,Base+.010f,z-pit),Vector3.up);
                        rim.Box(x-pit-stone,x+pit+stone,Base,Base+.028f,z-pit-stone,z-pit);rim.Box(x-pit-stone,x+pit+stone,Base,Base+.028f,z+pit,z+pit+stone);rim.Box(x-pit-stone,x-pit,Base,Base+.028f,z-pit,z+pit);rim.Box(x+pit,x+pit+stone,Base,Base+.028f,z-pit,z+pit);
                    }
                    return (g,null);
                });
            }
            var jobResults=new (Dictionary<int,MapBuilder[]> Grid,Dictionary<MapBuilder,List<Share>> Owned)[extraJobs.Count];
            Parallel.For(0,extraJobs.Count,popts,idx=>{jobResults[idx]=extraJobs[idx]();});
            ClearClutterShopGrid();
            for(int idx=0;idx<jobResults.Length;idx++)MergeGrid(jobResults[idx].Grid,jobResults[idx].Owned);
            TowerPeople();
            foreach(var q in slopes)On(q.Part,q.A.x,q.A.z).Quad(q.A,q.B,q.C,q.D,q.Way);
            foreach(var b in bits)On(b.Part,b.Center.x,b.Center.z).Box(b.Center.x-b.Size.x*.5f,b.Center.x+b.Size.x*.5f,b.Center.y-b.Size.y*.5f,b.Center.y+b.Size.y*.5f,b.Center.z-b.Size.z*.5f,b.Center.z+b.Size.z*.5f,true);
            foreach(var t in things)StreetThings.Draw(On(Part.Street,t.At.x,t.At.z),t.Name,t.At,t.Way);
            double mergeMs=Mark();

            // Faces of all materials that lie in one plane, over the borders of the tiles as well.
            var every=new List<MapBuilder>();foreach(var pair in made)foreach(var cell in pair.Value)if(cell!=null&&cell.Corners>0)every.Add(cell);
            Apart=Layered?MapBuilder.Settle(every):0;double settleMs=Mark();

            // Parallelize mesh gathering + vertex packing together across all tiles.
            var entries=new KeyValuePair<int,MapBuilder[]>[made.Count];int ei=0;foreach(var pair in made)entries[ei++]=pair;
            var perEntry=new List<Piece>[entries.Length];
            Parallel.For(0,entries.Length,popts,idx=>
            {
                var pair=entries[idx];
                var part=(Part)(pair.Key%100);bool near=pair.Key/100>=10000,far=!near&&pair.Key/100>=2000;
                var local=new List<Piece>();
                GatherInto(pair.Value,0,0,Cuts,local);
                // All cuts of a tile come and go together, by the middle of the whole tile.
                var lo=new Vector3(float.MaxValue,0,float.MaxValue);var hi=new Vector3(float.MinValue,0,float.MinValue);
                for(int k=0;k<local.Count;k++)foreach(var v in local[k].Mesh.Vertices){lo=new Vector3(Math.Min(lo.x,v.x),0,Math.Min(lo.z,v.z));hi=new Vector3(Math.Max(hi.x,v.x),0,Math.Max(hi.z,v.z));}
                float reach=far?float.PositiveInfinity:near?Math.Min(NearReach,ReachOf(part)):ReachOf(part);
                var center=(lo+hi)*.5f;
                for(int k=0;k<local.Count;k++)
                {
                    var p=local[k];p.Part=part;p.Far=far;p.Fine=near;p.Center=center;p.Reach=reach;
#if UNITY_5_3_OR_NEWER
                    if(p.Mesh.Vertices.Length>0)p.Packed=MapMesh.Pack(p.Mesh);
#endif
                }
                perEntry[idx]=local;
            });
            var list=new List<Piece>();for(int idx=0;idx<perEntry.Length;idx++)list.AddRange(perEntry[idx]);
            double gatherPackMs=Mark();
            var outerPieces=outerTask.GetAwaiter().GetResult();
#if UNITY_5_3_OR_NEWER
            Parallel.For(0,outerPieces.Count,popts,i=>{var p=outerPieces[i];if(p.Mesh.Vertices.Length>0)p.Packed=MapMesh.Pack(p.Mesh);});
#endif
            list.AddRange(outerPieces);
            grovesTask.GetAwaiter().GetResult();
            visitorsTask.GetAwaiter().GetResult();
            double outerMs=Mark();
#if UNITY_5_3_OR_NEWER
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SCENERY PROFILE | total={layMs+buildAllMs+mergeMs+settleMs+gatherPackMs+outerMs:F0}ms lay={layMs:F0} buildAll={buildAllMs:F0} merge={mergeMs:F0} settle={settleMs:F0} gatherPack={gatherPackMs:F0} outer={outerMs:F0} pieces={list.Count}"));
#endif
            return list;
            void GatherInto(MapBuilder[] cells,int u,int v,int wide,List<Piece> target)
            {
                int triangles=0;for(int j=v;j<v+wide;j++)for(int i=u;i<u+wide;i++)triangles+=cells[i+Cuts*j]?.Triangles??0;
                if(triangles>MostTriangles&&wide>1){int half=wide/2;for(int q=0;q<4;q++)GatherInto(cells,u+q%2*half,v+q/2*half,half,target);return;}
                MapBuilder all=null;List<Share> mine=null;bool own=false;
                for(int j=v;j<v+wide;j++)for(int i=u;i<u+wide;i++)
                {
                    var cell=cells[i+Cuts*j];if(cell==null||cell.Corners==0)continue;
                    owned.TryGetValue(cell,out var shares);
                    if(all==null){all=cell;mine=shares;continue;}
                    if(!own){own=true;var first=all;all=new MapBuilder();all.Append(first);}
                    if(shares!=null){mine??=new List<Share>();foreach(var s in shares)mine.Add(new Share(s.Stand,s.First+all.Corners,s.Count));}
                    all.Append(cell);
                }
                if(all!=null){if(!Layered||own)all.Settled();}if(all!=null)target.Add(new Piece{Mesh=all.ToMesh(),Shares=mine});
            }
        }
        public static readonly Part[] StandParts={Part.Metal,Part.Lamp,Part.SignalBox,Part.RoadSign,Part.Street,Part.GuideSign,Part.Blue,Part.LineWhite,Part.Dark};
        // What a pole has of one material, moved by "shift".
        private static void DrawStand(Stand s,Part part,MapBuilder b,Vector3 shift)
        {
            if(s.Thing!=null){if(part==Part.Street)StreetThings.Draw(b,s.Thing,s.Foot+shift,s.Way);return;}
            if(part==Part.Metal)foreach(var r in s.Rods)b.Rod(r.A+shift,r.B+shift,r.Ra,r.Rb);
            if(part==Part.RoadSign||part==Part.GuideSign||part==Part.Metal)foreach(var sign in s.Boards)if(part==Part.Metal||part==Part.GuideSign==(sign.Plate==Plate.Overhead))DrawBoard(b,sign,shift,part==Part.Metal);
            if((part==Part.Metal||part==Part.Blue||part==Part.LineWhite||part==Part.Dark)&&s.UTurns.Count>0)foreach(var u in s.UTurns)DrawUTurnSign(b,part,u.Center+shift,u.Way);
            if((part==Part.Metal||part==Part.Lamp)&&s.Lantern>=0)
            {
                var l=lanterns[s.Lantern];var h=l.Head+shift;float x=Math.Abs(l.Way.x)>.5f?.38f:.13f,z=Math.Abs(l.Way.x)>.5f?.13f:.38f;
                if(part==Part.Metal)b.Box(h.x-x,h.x+x,h.y,h.y+.09f,h.z-z,h.z+z,true);else b.Box(h.x-x+.03f,h.x+x-.03f,h.y-.02f,h.y,h.z-z+.03f,h.z+z-.03f,true);
            }
            if(part==Part.SignalBox)foreach(var h in s.Heads)
            {
                var across=Vector3.Cross(Vector3.up,h.Way);
                float wide=h.Walkers?.19f:h.Arrow?.82f:.62f,high=h.Walkers?.36f:.2f;Vector3 c=h.Center-h.Way*.12f+shift;
                float ex=Math.Abs(across.x)*wide+Math.Abs(h.Way.x)*.1f,ez=Math.Abs(across.z)*wide+Math.Abs(h.Way.z)*.1f;
                b.Box(c.x-ex,c.x+ex,c.y-high,c.y+high,c.z-ez,c.z+ez,true);
            }
        }
        // Korean regulatory U-turn sign (blue square + white 180-degree arrow + white auxiliary sub-plate) mounted on the signal gantry.
        private static void DrawUTurnSign(MapBuilder b,Part part,Vector3 c,Vector3 way)
        {
            var right=-Vector3.Cross(Vector3.up,way).normalized;
            Vector3 P(float x,float y,float z)=>c+right*x+Vector3.up*y+way*z;
            void Rect(float x0,float x1,float y0,float y1,float z,bool back=false)
            {
                if(back)b.Quad(P(x0,y0,z),P(x1,y0,z),P(x1,y1,z),P(x0,y1,z),-way);
                else b.Quad(P(x0,y0,z),P(x0,y1,z),P(x1,y1,z),P(x1,y0,z),way);
            }
            if(part==Part.Metal)
            {
                Rect(-.38f,.38f,-.38f,.38f,-.025f,true);
                Rect(-.38f,.38f,-.68f,-.42f,-.025f,true);
                b.Rod(P(0,.34f,-.02f),P(0,.42f,-.02f),.025f,.025f,5,false);
                return;
            }
            if(part==Part.Blue){Rect(-.38f,.38f,-.38f,.38f,.005f);return;}
            if(part==Part.Dark)
            {
                // Sub-plate signal-condition text bars ("좌회전시").
                Rect(-.27f,.27f,-.52f,-.475f,.015f);
                Rect(-.20f,.20f,-.62f,-.575f,.015f);
                return;
            }
            // White inner border, 180-degree U-turn arrow, and white auxiliary plate underneath.
            const float z=.014f;
            Rect(-.34f,.34f,.31f,.34f,z);Rect(-.34f,.34f,-.34f,-.31f,z);Rect(-.34f,-.31f,-.31f,.31f,z);Rect(.31f,.34f,-.31f,.31f,z);
            // Right rising stem, top arch, left descending stem, and downward arrowhead.
            Rect(.10f,.18f,-.22f,.10f,z);
            Rect(-.14f,.18f,.10f,.18f,z);
            Rect(-.18f,-.10f,-.10f,.14f,z);
            b.Quad(P(-.14f,-.24f,z),P(-.26f,-.06f,z),P(-.02f,-.06f,z),P(-.14f,-.24f,z),way);
            Rect(-.38f,.38f,-.68f,-.42f,.006f);
        }
        // One pole alone with its foot at zero; null when it has nothing of that material.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateStand(int k,Part part)
        {Lay();var b=new MapBuilder();DrawStand(stands[k],part,b,-stands[k].Foot);return b.Corners>0?b.ToMesh():null;}
        // The stub that stays in the ground.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateStub(int k)
        {Lay();var r=stands[k].Rods[0];var b=new MapBuilder();b.Rod(Vector3.zero,Vector3.up*.06f,r.Ra*1.05f,r.Ra*.95f);b.Box(-r.Ra*1.7f,r.Ra*1.7f,-.02f,.02f,-r.Ra*1.7f,r.Ra*1.7f);return b.ToMesh();}
        private static bool Raised(Vector3 p)=>SpatialCity.Curb(p.x,p.z,out _,out _)>-1.2;
        // Lamps of one colour of one signal: 0 red, 1 yellow, 2 green, 3 the green arrow for cars, 0 and 2 for people.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateLamps(int at,bool along,bool walkers,int color,List<Share> shares=null)
        {
            Lay();var b=new MapBuilder();
            for(int k=0;k<stands.Count;k++)foreach(var h in stands[k].Heads)
            {
                if(h.At!=at||h.Along!=along||h.Walkers!=walkers||color==3&&!h.Arrow)continue;
                int first=b.Corners;
                // Red is on the left for the one who looks at it, and on top for people.
                var right=-Vector3.Cross(Vector3.up,h.Way);
                if(walkers)
                {
                    var c=h.Center+Vector3.up*(color==0?.17f:-.17f);Person(b,c,h.Way,right,color==2);
                }
                else if(color==3)Arrow(b,h.Center+right*h.Lamp(3),h.Way,right);
                else b.Disc(h.Center+right*h.Lamp(color),h.Way,.155f);
                shares?.Add(new Share(k,first,b.Corners-first));
            }
            return b.ToMesh();
        }
        // Points to the left for those who look at it.
        private static void Arrow(MapBuilder b,Vector3 c,Vector3 way,Vector3 right)
        {
            void Bar(float x0,float y0,float x1,float y1)
            {
                var a=c+right*x0+Vector3.up*y0;var d=c+right*x1+Vector3.up*y1;var n=Vector3.Cross(way,d-a).normalized*.022f;b.Quad(a-n,a+n,d+n,d-n,way);
            }
            Bar(.13f,0,-.12f,0);Bar(-.13f,0,-.02f,.1f);Bar(-.13f,0,-.02f,-.1f);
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

        private static void Draw(Building h,Func<Part,float,float,MapBuilder> on)
        {
            if(h.Venue!=null){DrawVenue(h,on);return;}
            float cx=(h.X0+h.X1)*.5f,cz=(h.Z0+h.Z1)*.5f;MapBuilder B(Part p)=>on(p,cx,cz);
            var dice=new Dice(h.Seed);bool two=h.Seed%5<2,photo=Rebuilt(h);var body=photo?walls[h]:Part.Wall;var front=(two?Part.OfficeTwo:Part.Office)+(int)h.Style;float upper=Base+(h.Shops!=0?ShopHeight:0)+h.From*FloorHeight,top=h.Top;int floors=h.Floors-h.From;
            int slip=dice.Index(4),lift=dice.Index(4);
            for(int side=0;side<4;side++)
            {
                float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1;
                bool shops=(h.Shops>>side&1)!=0,blind=(h.Blind>>side&1)!=0;
                bool plinth=h.Solid&&h.From==0&&h.Shape!=Shape.Villa&&h.Shape!=Shape.Cottage;
                if(blind)
                {
                    B(body).Wall(side,plane,a0,a1,h.Solid?0:-20,top,a0,a1,0,top);
                    if(plinth){B(Part.Curb).Ledge(side,plane,a0,a1,Base-.04f,Base+.42f,0,.06f);B(Part.Trim).Ledge(side,plane,a0,a1,Base+.42f,Base+.46f,0,.075f);}
                    continue;
                }
                // Whole windows only: the picture is stretched a little to fit.
                int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));float u0=(slip+side)/4f;
                if(h.Solid)Front(B(front),B(Part.Trim),h.Style,side,plane,a0,a1,upper,floors,bays,u0,(lift+h.From)/4f,photo?B(body):null);else B(front).Wall(side,plane,a0,a1,upper,top,u0,u0+bays/4f,(lift+h.From)/4f,(lift+h.Floors)/4f);
                if(!h.Solid){if(shops)FarShops(h,side,plane,a0,a1,upper,B);else if(h.From==0)B(Part.Wall).Wall(side,plane,a0,a1,-20,upper,a0,a1,0,upper+20);}
                else if(h.Style!=Style.Glass)for(int f=h.Style==Style.Brick?floors:1;f<=floors;f++)
                    if(h.Style!=Style.Brick)B(Part.Trim).Ledge(side,plane,a0,a1,upper+f*FloorHeight-.16f,upper+f*FloorHeight+.05f,0,h.Style==Style.Apartment?.5f:.12f);
                if(h.Solid&&h.Style==Style.Apartment)for(int b=0;b<=bays;b+=4)
                {float at=a0+(a1-a0)*Math.Min(1,b/(float)bays);B(Part.Trim).Ledge(side,plane,Math.Max(a0,at-.12f),Math.Min(a1,at+.12f),upper,top,0,.5f);}
                if(!h.Solid)continue;
                Relief(h,side,plane,a0,a1,bays,upper,photo?body:Part.Trim,B);
                if(!shops)
                {
                    if(upper>Base&&h.From==0)B(body).Wall(side,plane,a0,a1,0,upper,a0,a1,0,upper);
                    if(plinth){B(Part.Curb).Ledge(side,plane,a0,a1,Base-.04f,Base+.42f,0,.06f);B(Part.Trim).Ledge(side,plane,a0,a1,Base+.42f,Base+.46f,0,.075f);}
                    continue;
                }
                int count=Math.Max(1,(int)Math.Round((a1-a0)/ShopWide(h,side)));float w=(a1-a0)/count,inner=plane+(side%2==0?.3f:-.3f);
                // Dark lintel over the row of shops, and piers between them.
                B(Part.Dark).Wall(side,plane,a0,a1,Base+3.05f,upper,a0,a1,0,1);B(Part.Dark).Wall(side^1,plane+(side%2==0?.02f:-.02f),a0,a1,Base+3.05f,upper,a0,a1,0,1);B(Part.Trim).Ledge(side,plane,a0,a1,upper-.14f,upper+.1f,0,.22f);
                B(Part.Dark).Ledge(side,inner,a0,a1,Base+3.05f,Base+3.10f,0,.3f);
                int clad=new[]{11,13,14,9,12}[h.Style==Style.Brick?4:h.Seed%4];
                // The outer piers stand a hair beyond the wall beside them: in one plane with it the two flicker.
                for(int s=0;s<=count;s++){float at=a0+s*w,p0=s==0?a0-.005f:at-.24f,p1=s==count?a1+.005f:at+.24f;Clad(B(Part.Storefront),side,inner,p0,p1,Base+.26f,Base+3.05f,0,.34f,clad,1.2f,false);Clad(B(Part.Storefront),side,inner,p0-(s>0?.01f:.003f),p1+(s<count?.01f:.003f),Base-.05f,Base+.26f,0,.36f,14,1.2f,false);}
                UpperFront(h,side,plane,a0,a1,bays,upper,B);
                for(int s=0;s<count;s++)
                {
                    dice.Next();var room=RoomOf(h,side,s);float l=room.L,r=room.R;ShopFront(room,B);ShopSign(h,room,plane,B);
                    if(dice.Next()<.35f&&room.Fit!=ShopRooms.Fit.Lobby&&room.Fit!=ShopRooms.Fit.Vacant)
                    {
                        // Cloth roof, sloping down over the pavement.
                        float s0=side%2==0?-1:1,y1=Base+3.05f,y0=Base+2.55f,p1=plane+s0*.02f,p0=plane+s0*1.15f;var n=MapBuilder.Normal(side);
                        Vector3 V(float p,float a,float y)=>side<2?new Vector3(p,y,a):new Vector3(a,y,p);
                        Vector3 T(int end,float down)=>new Vector3(end*(float)Math.Round((r-l)/.7f),((room.Sign&3)+.1f+.8f*down)/4,0);
                        for(int k=0;k<2;k++)B(Part.Awning).Quad(V(p1,l,y1-.02f*k),V(p0,l,y0-.02f*k),V(p0,r,y0-.02f*k),V(p1,r,y1-.02f*k),k==0?n+Vector3.up:-n-Vector3.up,
                            T(0,1),T(0,0),T(1,0),T(1,1));
                        B(Part.Awning).Quad(V(p0,l,y0),V(p0,l,y0-.2f),V(p0,r,y0-.2f),V(p0,r,y0),n,T(0,1),T(0,.6f),T(1,.6f),T(1,1));
                        foreach(float a in new[]{l+.03f,r-.03f})B(Part.Metal).Rod(V(plane,a,Base+2.35f),V(p0,a,y0-.03f),.014f,.014f,5,false);
                    }
                    if(dice.Next()<.9f)Uprights(h,side,plane,a0+s*w+(s==0?.5f:.0f),upper,dice,B);
                }
            }
            if(h.Solid&&(h.Shape==Shape.Villa||h.Shape==Shape.Cottage))DrawDoor(h,on);
            if(h.Shape==Shape.Cottage)
            {
                float over=.5f;Hip(B(two?Part.RoofRed:Part.RoofTile),h.X0-over,h.X1+over,h.Z0-over,h.Z1+over,top+.02f,Math.Min(h.X1-h.X0,h.Z1-h.Z0)*.27f);
                B(Part.Trim).Box(h.X0-over,h.X1+over,top-.14f,top+.02f,h.Z0-over,h.Z1+over,true);return;
            }
            // Flat roof behind a low wall, with a stair house, water tank and air conditioners.
            B(h.Shape==Shape.Villa&&h.Seed%7<5?Part.RoofGreen:Part.Yard).Quad(new Vector3(h.X0,top,h.Z0),new Vector3(h.X0,top,h.Z1),new Vector3(h.X1,top,h.Z1),new Vector3(h.X1,top,h.Z0),Vector3.up);
            if(h.Solid)RoofScape(h,body,front,photo,B);else
            {
                const float wall=.22f,rise=.95f;var rim=B(photo?body:h.Style==Style.Brick?Part.Trim:Part.Wall);
                rim.Box(h.X0-.06f,h.X1+.06f,top-.1f,top+rise,h.Z0-.06f,h.Z0+wall);rim.Box(h.X0-.06f,h.X1+.06f,top-.1f,top+rise,h.Z1-wall,h.Z1+.06f);
                rim.Box(h.X0-.06f,h.X0+wall,top-.1f,top+rise,h.Z0+wall,h.Z1-wall);rim.Box(h.X1-wall,h.X1+.06f,top-.1f,top+rise,h.Z0+wall,h.Z1-wall);
                float rx=dice.Range(h.X0+4,h.X1-4),rz=dice.Range(h.Z0+4,h.Z1-4);B(Part.Wall).Box(rx-2.3f,rx+2.3f,top,top+2.7f,rz-2.1f,rz+2.1f);
            }
        }
        public static List<ParkingBay> CreateBays()
        {
            var list=new List<ParkingBay>();
            foreach(var l in SpatialCity.Links)
            {
                double bay=SpatialCity.Bay(l.Kind);if(bay<=0)continue;BaySpan(l,out double from,out int count);
                foreach(int side in new[]{-1,1})for(int n=0;n<count;n++)
                {
                    float along=(float)(from+(n+.5)*BayLength),across=(float)(l.At+side*(SpatialCity.Half(l.Kind)-bay*.5));
                    // Everybody keeps right: towards +z on the +x side, towards +x on the -z side.
                    list.Add(l.AlongZ?new ParkingBay(new Vector3(across,0,along),new Vector3(0,0,side)):new ParkingBay(new Vector3(along,0,across),new Vector3(-side,0,0)));
                }
            }
            return list;
        }
        private static void BaySpan(SpatialCity.Link l,out double from,out int count)
        {
            from=l.Begin+4;double to=l.End-4;count=Math.Max(0,(int)((to-from)/BayLength));from+=(to-from-count*BayLength)*.5;
        }
        // Painted lines of all straight streets; those of the ring are part of the scenery.
        public static List<RefinedDrivingTrack.Mark> CreateMarks()
        {
            var list=new List<RefinedDrivingTrack.Mark>();const RefinedDrivingTrack.MarkKind white=RefinedDrivingTrack.MarkKind.White,yellow=RefinedDrivingTrack.MarkKind.Yellow;
            void Paint(bool alongZ,double middle,double across,double a,double b,double width,RefinedDrivingTrack.MarkKind kind)
            {
                if(a>b)(a,b)=(b,a);
                if(b-a<.05)return;
                if(UnderpassSpan(alongZ,middle,across,out double r0,out double r1)&&b>r0&&a<r1)
                {
                    if(a<r0-.05)Paint(alongZ,middle,across,a,r0,width,kind);
                    if(b>r1+.05)Paint(alongZ,middle,across,r1,b,width,kind);
                    return;
                }
                double mx=alongZ?middle+across:(a+b)*.5,mz=alongZ?(a+b)*.5:middle+across;
                if(InUnderpass(mx,mz))return;
                list.Add(alongZ?new RefinedDrivingTrack.Mark((float)mx,(float)mz,(float)width,(float)(b-a),kind):
                    new RefinedDrivingTrack.Mark((float)mx,(float)mz,(float)(b-a),(float)width,kind));
            }
            // Cars keep right: towards +z on the +x side, towards +x on the -z side.
            void Stop(bool alongZ,double middle,double at,int side,double lane)
            {double a=side*.15,b=side*(lane-.1);Paint(alongZ,middle,(a+b)*.5,at-.2,at+.2,Math.Abs(b-a),white);}
            foreach(var l in SpatialCity.Links)
            {
                double from=l.Begin,to=l.End,half=SpatialCity.Half(l.Kind),wide=SpatialCity.Width(l.Kind),bay=SpatialCity.Bay(l.Kind),edge=half-bay;int lanes=SpatialCity.Lanes(l.Kind);
                void Line(double across,double a,double b,double width,RefinedDrivingTrack.MarkKind kind)=>Paint(l.AlongZ,l.At,across,a,b,width,kind);
                if(lanes>1){Line(-.12,from,to,.12,yellow);Line(.12,from,to,.12,yellow);}
                else if(l.Kind==SpatialCity.Road.Lane)for(double a=from+1;a+2<to;a+=5)Line(0,a,a+2,.12,yellow);
                else Line(0,from,to,.13,yellow);
                foreach(int s in new[]{-1,1})
                {
                    if(lanes>2)WideLines(l,s,Line,list);
                    else
                    {
                        if(lanes>1)for(double a=from+2;a+3<to;a+=8)Line(s*wide,a,a+3,.12,white);
                        ApproachArrows(l,s,list);
                    }
                    Line(s*(edge-.32),from,to,.1,white);if(bay<=0)continue;
                    BaySpan(l,out double first,out int bays);for(int b=0;b<=bays;b++)Line(s*(edge+half-.25)*.5,first+b*BayLength-.05,first+b*BayLength+.05,half-edge+.2,white);
                }
                double lane=lanes*wide;int right=l.AlongZ?1:-1;
                bool MajorOverMinor(SpatialCity.Crossing c,int onwards)
                {
                    if(c.Signalled||!c.Arm[onwards])return false;
                    var cross=l.AlongZ?c.AlongX:c.AlongZ;
                    return lanes>SpatialCity.Lanes(cross)||l.Kind!=SpatialCity.Road.Lane&&cross==SpatialCity.Road.Lane;
                }
                // Continue centerlines, lane dividers, and non-alley edge lines across unsignalized side-street / alley junctions.
                int onwardB=l.AlongZ?1:0;
                double spanEnd=to+2*l.B.Stop;
                if(lanes>2&&l.B.Divided)foreach(double a in new[]{-.12,.12})Line(a,to,spanEnd,.12,yellow);
                if(MajorOverMinor(l.B,onwardB))
                {
                    // Centerline across the alley mouth: solid double yellow when divided, dashed yellow when left turns into the alley are allowed.
                    if(!(lanes>2&&l.B.Divided))
                    {
                        for(double a=to+1.5;a+2.5<spanEnd;a+=5.5)
                        {
                            if(lanes>1){Line(-.12,a,a+2.5,.12,yellow);Line(.12,a,a+2.5,.12,yellow);}
                            else Line(0,a,a+2.5,.13,yellow);
                        }
                    }
                    // Continue white dashed lane-divider lines cleanly through the unsignalized alley junction.
                    foreach(int s in new[]{-1,1})
                    {
                        for(int n=1;n<lanes;n++)
                            for(double a=to+1.5;a+3<spanEnd;a+=8)Line(s*wide*n,a,a+3,.12,white);
                        // On a T-junction side with no entering alley, keep the road edge line unbroken.
                        int sideArm=l.AlongZ?(s>0?0:2):(s>0?1:3);
                        if(!l.B.Arm[sideArm])Line(s*(edge-.32),to,spanEnd,.1,white);
                    }
                }
                // Nobody stops where the street just bends, runs past one that ends there, or is a major road passing an unsignalized side street / alley.
                bool Halts(SpatialCity.Crossing c,int onwards)
                {
                    if(c.Signalled)return true;
                    if(MajorOverMinor(c,onwards))return false;
                    return c.Zebra((onwards+2)%4)||c.Arms==4||c.Arms==3&&!c.Arm[onwards];
                }
                if(Halts(l.B,l.AlongZ?1:0))Stop(l.AlongZ,l.At,to-.1,right,lane);if(Halts(l.A,l.AlongZ?3:2))Stop(l.AlongZ,l.At,from+.1,-right,lane);
                foreach(bool end in new[]{false,true})
                {
                    var c=end?l.B:l.A;if(!c.Walkers&&!c.Zebra((l.AlongZ?1:0)+(end?2:0)))continue;
                    // Zebra crossing between the stop line and the corner.
                    double z0=end?to+SpatialCity.CrosswalkFar:from-SpatialCity.CrosswalkNear,z1=end?to+SpatialCity.CrosswalkNear:from-SpatialCity.CrosswalkFar;
                    int bars=(int)((2*half-.4)/.9);for(int b=0;b<bars;b++)Line((b-(bars-1)*.5)*.9,z0,z1,.45,white);
                }
            }
            // On the ring only those who come up to a signal stop.
            foreach(var c in SpatialCity.Crossings)
            {
                if(!c.OnRing)continue;bool alongZ=c.AlongZ==SpatialCity.Road.Ring;double middle=alongZ?c.X:c.Z,at=alongZ?c.Z:c.X;int right=alongZ?1:-1;
                double all=SpatialCity.Lanes(SpatialCity.Road.Ring)*SpatialCity.LaneWidth;Stop(alongZ,middle,at-c.Stop-.1,right,all);Stop(alongZ,middle,at+c.Stop+.1,-right,all);
            }
            // Curved white dashed left-turn guide lines inside signalized multi-lane intersections.
            LeftTurnGuides(list);
            // Yellow round the places where taxis wait.
            foreach(var s in TaxiStands.All)
            {
                bool alongZ=Math.Abs(s.Way.Z)>.5;var a=s.At(-BayLength*(TaxiStands.Places-.5),-1.05);var b=s.At(BayLength*.5,-1.05);const double wide=2.1;var from=s.At(0,-wide);var to=s.At(0,-.12);
                double line=alongZ?from.X:from.Z,z0=alongZ?Math.Min(a.Z,b.Z):Math.Min(a.X,b.X),z1=alongZ?Math.Max(a.Z,b.Z):Math.Max(a.X,b.X),near=alongZ?to.X:to.Z;Paint(alongZ,line,0,z0,z1,.14,yellow);foreach(double z in new[]{z0,z1})Paint(!alongZ,z,0,Math.Min(line,near),Math.Max(line,near),.14,yellow);
            }
            return list;
        }
    }
}
