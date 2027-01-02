using System;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The places of a town that are more than a shop: where each stands, how it is built and which halls it has.
    // They take the ground of what a block would have there. One can walk through all of their halls.
    public static class SpatialCityVenues
    {
        public enum Sort { Hyper, Hospital, School, Middle, High, University, Fire, Officetel, Burger, Police, Church, Flats, Metro, Market, Garage, Bank, Terrace, Korean, Cafe, Books, Fashion, Rooftop }
        public enum Roof { Flat, Gable, Hip, Deck }
        // A way in: its middle from the left end of the hall, how wide and high, and whether glass slides open there.
        public readonly struct Gap{public readonly float X,Half,High;public readonly bool Glass;public Gap(float x,float half,float high,bool glass=true){X=x;Half=half;High=high;Glass=glass;}}
        public sealed class Design
        {
            public Sort Sort;public float Wide,Deep,Setback,Tall;public ShopRooms.Fit[] Halls;public int Floors,Count,Sign;public SpatialCityScenery.Style Style;public Roof Roof;
            // Pictures of Storefront.png for the walls and the frames, and the material of the band with the name.
            public int Wall,Frame;public SpatialCityScenery.Part Band;public bool Walled;
            public Gap[] Doors;
            public bool Food=>Sort==Sort.Burger||Sort==Sort.Terrace||Sort==Sort.Korean||Sort==Sort.Cafe||Sort==Sort.Rooftop||Sort==Sort.Books;
        }
        private static Design D(Sort sort,int count,float wide,float deep,float setback,float tall,int floors,int sign,SpatialCityScenery.Style style,Roof roof,int wall,int frame,SpatialCityScenery.Part band,bool walled,Gap[] doors,params ShopRooms.Fit[] halls)=>
            new Design{Sort=sort,Count=count,Wide=wide,Deep=deep,Setback=setback,Tall=tall,Floors=floors,Sign=sign,Style=style,Roof=roof,Wall=wall,Frame=frame,Band=band,Walled=walled,Halls=halls,Doors=doors??new[]{new Gap((wide-Sides*2)*.5f,1.1f,2.35f)}};
        // The walls are so thick at the sides and at the back, and the glass lies so far behind the front.
        public const float Sides=.25f,Front=.3f,Behind=.25f;
        public static readonly Design[] Designs=
        {
            D(Sort.Hyper,1,40,26,1.5f,4.6f,0,2,SpatialCityScenery.Style.Glass,Roof.Flat,50,1,SpatialCityScenery.Part.LineYellow,false,new[]{new Gap(13,1.6f,2.5f),new Gap(20.5f,1.6f,2.5f)},ShopRooms.Fit.Hyper),
            D(Sort.Hospital,1,26,17,1.5f,3.4f,7,4,SpatialCityScenery.Style.Office,Roof.Flat,2,2,SpatialCityScenery.Part.Trim,false,null,ShopRooms.Fit.Clinic),
            D(Sort.School,1,30,14,5,3.2f,2,11,SpatialCityScenery.Style.Tile,Roof.Flat,12,2,SpatialCityScenery.Part.Trim,true,null,ShopRooms.Fit.School,ShopRooms.Fit.ClassRoom),
            D(Sort.Middle,1,30,14,5,3.2f,3,12,SpatialCityScenery.Style.Brick,Roof.Flat,11,2,SpatialCityScenery.Part.Trim,true,null,ShopRooms.Fit.School,ShopRooms.Fit.ClassRoom),
            D(Sort.High,1,30,14,5,3.2f,4,13,SpatialCityScenery.Style.Office,Roof.Flat,9,7,SpatialCityScenery.Part.Trim,true,null,ShopRooms.Fit.School,ShopRooms.Fit.ClassRoom),
            D(Sort.University,1,30,17,4,3.6f,5,14,SpatialCityScenery.Style.Glass,Roof.Flat,11,3,SpatialCityScenery.Part.Dark,false,null,ShopRooms.Fit.Campus,ShopRooms.Fit.Lecture),
            D(Sort.Fire,1,22,16,3.5f,5,2,5,SpatialCityScenery.Style.Tile,Roof.Flat,8,8,SpatialCityScenery.Part.Red,true,new[]{new Gap(4.6f,2,3.9f,false),new Gap(10.8f,2,3.9f,false),new Gap(16,.8f,2.35f)},ShopRooms.Fit.FireHall),
            D(Sort.Officetel,1,24,17,1,3.8f,20,8,SpatialCityScenery.Style.Glass,Roof.Flat,14,0,SpatialCityScenery.Part.Dark,false,null,ShopRooms.Fit.Officetel,ShopRooms.Fit.FoodCourt),
            D(Sort.Burger,2,15,14,5,3.4f,0,15,SpatialCityScenery.Style.Glass,Roof.Flat,55,0,SpatialCityScenery.Part.Red,false,null,ShopRooms.Fit.Burger,ShopRooms.Fit.BurgerUp),
            D(Sort.Police,1,18,14,4,3.4f,2,3,SpatialCityScenery.Style.Tile,Roof.Flat,9,7,SpatialCityScenery.Part.Panel,true,null,ShopRooms.Fit.Police),
            D(Sort.Church,1,14,22,3,7,0,10,SpatialCityScenery.Style.Brick,Roof.Gable,12,4,SpatialCityScenery.Part.Trim,true,null,ShopRooms.Fit.Church),
            D(Sort.Flats,2,18,13,2.5f,3.2f,12,7,SpatialCityScenery.Style.Apartment,Roof.Flat,14,0,SpatialCityScenery.Part.Trim,true,null,ShopRooms.Fit.Flats),
            D(Sort.Metro,MetroLine.Small,24,17,1.5f,4,0,9,SpatialCityScenery.Style.Glass,Roof.Flat,1,1,SpatialCityScenery.Part.Panel,false,null,ShopRooms.Fit.Metro,ShopRooms.Fit.Platform),
            D(Sort.Market,3,16,14,1.2f,3.2f,2,1,SpatialCityScenery.Style.Brick,Roof.Flat,9,6,SpatialCityScenery.Part.RoofGreen,false,null,ShopRooms.Fit.Market),
            D(Sort.Garage,1,16,13,4,4.6f,0,6,SpatialCityScenery.Style.Tile,Roof.Flat,15,54-46,SpatialCityScenery.Part.LineYellow,true,new[]{new Gap(3.6f,1.8f,3.6f,false),new Gap(8.3f,1.8f,3.6f,false),new Gap(12.6f,.8f,2.35f)},ShopRooms.Fit.Garage),
            D(Sort.Bank,2,14,13,1,3.6f,4,0,SpatialCityScenery.Style.Glass,Roof.Flat,11,7,SpatialCityScenery.Part.Panel,false,null,ShopRooms.Fit.Bank),
            D(Sort.Terrace,3,14,12,5,3.6f,0,17,SpatialCityScenery.Style.Brick,Roof.Flat,54,0,SpatialCityScenery.Part.Dark,false,null,ShopRooms.Fit.Kitchen),
            D(Sort.Korean,1,15,13,3,3.4f,0,20,SpatialCityScenery.Style.Brick,Roof.Hip,50,4,SpatialCityScenery.Part.Wood,true,null,ShopRooms.Fit.Korean),
            D(Sort.Cafe,3,13,13,1,3.4f,0,16,SpatialCityScenery.Style.Brick,Roof.Flat,13,0,SpatialCityScenery.Part.Dark,false,null,ShopRooms.Fit.Coffee,ShopRooms.Fit.CoffeeUp),
            D(Sort.Books,2,12,14,1,3.4f,0,18,SpatialCityScenery.Style.Brick,Roof.Gable,12,6,SpatialCityScenery.Part.Wood,false,null,ShopRooms.Fit.BookCafe,ShopRooms.Fit.BookUp),
            D(Sort.Fashion,2,13,14,1,3.6f,1,19,SpatialCityScenery.Style.Glass,Roof.Flat,0,0,SpatialCityScenery.Part.Dark,false,null,ShopRooms.Fit.Fashion,ShopRooms.Fit.FashionUp),
            D(Sort.Rooftop,2,11,13,1,3.4f,0,21,SpatialCityScenery.Style.Brick,Roof.Deck,10,2,SpatialCityScenery.Part.Trim,false,null,ShopRooms.Fit.Coffee,ShopRooms.Fit.Roof),
        };
        // The way of the cars around a burger house, from the kerb: how far back it stands and where the lanes lie.
        public const float LotBack=5,LaneSide=10.4f,LaneBack=21.9f,LotDeep=25,LotHalf=14,LaneHalf=1.75f,StopBack=12,BoothCounter=.26f,BoothStand=.46f;
        public sealed class Site
        {
            public int Id,Side,Seed,Block;public Design Design;
            // The how manieth of its kind, and the sign with its own name.
            public int Number,Board;
            // The walls of the house, and the line of the pavement before it.
            public float X0,X1,Z0,Z1,Kerb;
            public Sort Sort=>Design.Sort;
            public float Plane=>Side==0?X0:Side==1?X1:Side==2?Z0:Z1;
            public float A0=>Side<2?Z0:X0;public float A1=>Side<2?Z1:X1;
            public Vector3 Out=>MapBuilder.Normal(Side);
            public Vector3 Into=>Out*-1;
            private bool Turned=>Side==0||Side==3;
            public Vector3 Right=>Side<2?new Vector3(0,0,Turned?-1:1):new Vector3(Turned?-1:1,0,0);
            public float HallWide=>Design.Wide-2*Sides;
            // Deep in the ground the platform goes on beyond the house, to the right of whoever comes in: it is as long as a train.
            public float WideAt(int level)=>!Sunk?HallWide:level>=1?MetroLine.Platform:MetroLine.Concourse;
            public float PlatformWide=>WideAt(1);
            public float HallDeep=>Design.Deep-Front-Behind;
            // The left corner of the lowest hall for somebody who comes in. That of a station lies behind its stairs, deep in the ground.
            public Vector3 Corner=>Plot(0,Sunk&&!Loose?SpatialCityEntrances.Behind:0);
            // The same from the front of the plot in the street.
            public Vector3 Plot(float x,float z){float a=Turned?A1-Sides:A0+Sides,p=Plane+(Side%2==0?Front:-Front);return (Side<2?new Vector3(p,Low,a):new Vector3(a,Low,p))+Right*x+Into*z;}
            // A station right under a crossing, which has no plot of its own.
            public bool Loose;
            // Out in the land around the city, where no street goes past.
            public bool Far;
            // Its way down on the other side of the street; null where there is no room for one.
            public Opposite Across;
            public const float Low=SpatialCityScenery.Base+.02f;
            // From the left, up, and into the house, all from the corner of the hall.
            public Vector3 At(float x,float z,float y=0)=>Corner+Right*x+Into*z+Vector3.up*y;
            public Vector3 Turn(Vector3 way)=>Right*way.x+Into*way.z;
            // The station lies under the ground, with a passage above the ticket hall.
            public bool Sunk=>Sort==Sort.Metro;
            public int Storeys=>Design.Roof==Roof.Deck||Sunk?1:Design.Halls.Length;
            public float LevelY(int level)=>Sunk?-SpatialCityEntrances.Deep-.02f-level*(Design.Tall+ShopRooms.Slab):level*(Design.Tall+ShopRooms.Slab);
            // Height of what belongs to the public; the floors above begin there.
            public float Public=>Sunk?0:.02f+Storeys*(Design.Tall+ShopRooms.Slab);
            public Vector3 Door=>Loose?Mouth:Plot(Design.Doors[Design.Doors.Length>2?2:0].X,-.9f);
            // Before the first of its ways down.
            public Vector3 Mouth;
            public Vector3 Middle=>new Vector3((X0+X1)*.5f,0,(Z0+Z1)*.5f);
            // Everything it covers, with the ground before it.
            public float GX0,GX1,GZ0,GZ1;
            public bool Lot=>Sort==Sort.Burger;
            // A place on the lot of a burger house, from the kerb and to the north.
            // Where the clerk stands behind the counter of a window of the lane, and which way the cars are.
            public Vector3 Booth(bool pay)=>pay?OnLot(LaneBack-LaneHalf-.08f-BoothStand,0):OnLot(StopBack,-LaneSide+LaneHalf+.08f+BoothStand);
            public static Vector3 BoothOut(bool pay)=>pay?Vector3.left:Vector3.back;
            public Vector3 OnLot(float back,float north)=>new Vector3(Kerb-back,0,(Z0+Z1)*.5f+north);
            public double Walk;
            public readonly List<ShopRooms.Point> Outside=new List<ShopRooms.Point>();
            private Hall[] halls;
            public Hall[] Halls{get{if(halls==null)halls=Make();return halls;}}
            private Hall[] Make()
            {
                var list=new List<Hall>();var d=Design;if(Sunk){int down=MetroLine.Storeys(Number);for(int i=0;i<=down;i++)list.Add(new Hall(this,i,i==0?ShopRooms.Fit.Metro:ShopRooms.Fit.Platform,LevelY(i),d.Tall,i>0,i<down));return list.ToArray();}for(int i=0;i<d.Halls.Length;i++)list.Add(new Hall(this,i,d.Halls[i],LevelY(i),d.Tall,i+1<d.Halls.Length,i>0));
                // Somebody lives further up.
                if(Sort==Sort.Flats)list.Add(new Hall(this,1,ShopRooms.Fit.Home,Public+4*SpatialCityScenery.FloorHeight+.02f,SpatialCityScenery.FloorHeight-ShopRooms.Slab,false,false));
                return list.ToArray();
            }
        }
        public sealed class Opposite{public float X,Z,Corridor;public bool AlongZ;public int Way,Block;public float X0,X1,Z0,Z1;}
        public sealed class Hall
        {
            public readonly Site Site;public readonly int Level;public readonly ShopRooms.Fit Fit;public readonly float Y,Tall;public readonly bool Up,Down;
            public Hall(Site site,int level,ShopRooms.Fit fit,float y,float tall,bool up,bool down){Site=site;Level=level;Fit=fit;Y=y;Tall=tall;Up=up;Down=down;}
            public ShopRooms Fill(bool plan=false)=>new ShopRooms(Fit,Site.WideAt(Level),Site.HallDeep,Tall,Site.Seed+Level*31,Site.Sunk?MetroLine.Stop(Site):Site.Design.Sign,Up,Down,plan,Level);
        }
        private static Site[] all;
        private static bool laying;
        // Empty only for those who ask while they lay them out themselves; anybody else waits until all are there.
        public static Site[] All
        {
            get
            {
                var there=Volatile.Read(ref all);if(there!=null)return there;
                lock(TownLock.Key()){if(all==null&&!laying){laying=true;try{Volatile.Write(ref all,Lie());}finally{laying=false;}}return all??Array.Empty<Site>();}
            }
        }
        internal static void Forget(){all=null;SpatialCityEntrances.Forget();}
        // Which one a place belongs to, -1 for none.
        public static int Of(double x,double z,double room=0){var list=All;for(int i=0;i<list.Length;i++){var s=list[i];if(x>s.GX0-room&&x<s.GX1+room&&z>s.GZ0-room&&z<s.GZ1+room)return i;}return -1;}
        public static Site Of(SpatialCityScenery.Building h)=>h.Venue;
        // Where stairs go down into the ground, as they lie on the map.
        public static (float X0,float X1,float Z0,float Z1)[] Wells()
        {
            return new List<(float,float,float,float)>(SpatialCityEntrances.Wells()).ToArray();
        }
        public static Site Nearest(Sort sort,double x,double z){Site found=null;double best=double.MaxValue;foreach(var s in All){double dx=s.Door.x-x,dz=s.Door.z-z,d=dx*dx+dz*dz;if(s.Sort==sort&&d<best){best=d;found=s;}}return found;}

        private static bool Taken(float x0,float x1,float z0,float z1,float room)
        {
            foreach(var s in SpatialCityStation.Sites)if(x1>s.X0-room&&x0<s.Edge+room&&z1>s.Z0-room&&z0<s.Z1+room)return true;
            foreach(var s in SpatialCityParking.Sites)if(x1>s.X0-room&&x0<s.Edge+room&&z1>s.Middle-s.Half-room&&z0<s.Middle+s.Half+room)return true;return false;
        }
        // Schools do not stand among the shops.
        public static bool Taught(Sort sort)=>sort==Sort.School||sort==Sort.Middle||sort==Sort.High||sort==Sort.University;
        private static bool Apart(double x,double z,double y,double w)=>Math.Abs(x-y)<w;
        private static Site[] Lie()
        {
            var list=new List<Site>();uint state=977;float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            var hearts=SpatialCity.Hearts;
            // The direction of travel is the right axis of each platform. Keep the tangents
            // in ring order so the approach tracks do not double back through the stations.
            var route=SpatialCity.Seoul
                // Once round the city against the clock, each at a corner with crossings, where the way from shops and homes is shortest.
                ?new[]{(0,-200,2),(311,-132,2),(953,-132,2),(1262,75,1),(658,277,3),(-289,-132,2),(1842,-322,2),(1781,-36,0),(1930,142,2),(2148,80,3),(2146,-138,2)}
                :new[]{(0,-160,2),(340,-170,2),(490,80,1),(120,260,3),(-310,260,3),(-460,0,0)};
            // The schools have grounds of their own; the line is laid next in the city, and everything else around it.
            foreach(var c in SpatialCitySchools.Lay())Campus(c);
            if(SpatialCity.Seoul)for(int turn=0;turn<MetroLine.Airport;turn++)if(turn>5&&turn<9)Set(Array.Find(Designs,d=>d.Sort==Sort.Metro),turn);else Settle(Array.Find(Designs,d=>d.Sort==Sort.Metro),turn);
            for(int turn=0;turn<9;turn++)foreach(var d in Designs)if(!Taught(d.Sort)&&(!SpatialCity.Seoul||d.Sort!=Sort.Metro))Settle(d,turn);
            if(SpatialCity.Seoul)foreach(var s in list)if(s.Sort==Sort.Metro){Under(s);break;}
            foreach(var s in list)if(s.Sunk&&!s.Loose)s.Across=Beyond(s,list);if(SpatialCity.Seoul)AtTerminal(Array.Find(Designs,d=>d.Sort==Sort.Metro));
            return list.ToArray();
            // The last one lies beyond the sea, under the forecourt of the airport, with two ways down before its doors.
            void AtTerminal(Design d)
            {
                float front=-5272.5f+(float)OuterLand.AirportShiftX,from=-23+(float)OuterLand.AirportShiftZ;var s=new Site{Design=d,Side=1,Block=-1,Walk=4,Kerb=front,X0=front-d.Deep,X1=front,Z0=from,Z1=from+d.Wide,Far=true};s.GX0=s.X0;s.GX1=front+d.Setback;s.GZ0=from;s.GZ1=s.Z1+16;
                float z=from+Sides+34.3f;s.Across=new Opposite{X=front-2.2f,Z=z,AlongZ=true,Way=1,Corridor=26,Block=-1,X0=front-4.4f,X1=front,Z0=z-8,Z1=z+6};
                s.Id=list.Count;s.Seed=1000+s.Id*37;foreach(var o in list)if(o.Sort==d.Sort)s.Number++;s.Board=SpatialCityNames.Board(d,s.Number);list.Add(s);
            }
            void Campus(SpatialCitySchools.Campus c)
            {
                var d=Array.Find(Designs,q=>q.Sort==c.Sort);var b=SpatialCity.Blocks[c.Block];Vector3 p=c.At(c.Gate-d.Wide*.5f,c.Front),q=c.At(c.Gate+d.Wide*.5f,c.Front+d.Deep),g=c.At(c.Gate-d.Wide*.5f,c.Front-d.Setback);
                var s=new Site{Design=d,Side=c.Side,Block=b.Id,Walk=b.Walk,X0=Math.Min(p.x,q.x),X1=Math.Max(p.x,q.x),Z0=Math.Min(p.z,q.z),Z1=Math.Max(p.z,q.z),Kerb=(float)(c.Side==0?b.X0:c.Side==1?b.X1:c.Side==2?b.Z0:b.Z1)};
                s.GX0=Math.Min(s.X0,g.x);s.GX1=Math.Max(s.X1,g.x);s.GZ0=Math.Min(s.Z0,g.z);s.GZ1=Math.Max(s.Z1,g.z);if(c.Side<2){s.GZ0=s.Z0;s.GZ1=s.Z1;}else{s.GX0=s.X0;s.GX1=s.X1;}
                s.Id=list.Count;s.Seed=1000+s.Id*37;foreach(var o in list)if(o.Sort==d.Sort)s.Number++;s.Board=SpatialCityNames.Board(d,s.Number);list.Add(s);
            }
            // The stops before the great station, the city hall and the palace have their places there, which those grounds leave free.
            void Set(Design d,int turn)
            {
                var (x,z,side)=route[turn];var b=SpatialCity.BlockAt(x,z);float x0=(float)(b.X0+b.Walk),z0=(float)(b.Z0+b.Walk),deep=d.Deep+d.Setback;var s=new Site{Design=d,Side=side,Block=b.Id,Walk=b.Walk,Kerb=(float)(side==0?b.X0:b.Z0)};
                if(side==0){s.GX0=x0;s.GX1=x0+deep;s.GZ0=s.Z0=z-d.Wide*.5f;s.GZ1=s.Z1=z+d.Wide*.5f;s.X0=x0+d.Setback;s.X1=s.GX1;}else{s.GZ0=z0;s.GZ1=z0+deep;s.GX0=s.X0=x-d.Wide*.5f;s.GX1=s.X1=x+d.Wide*.5f;s.Z0=z0+d.Setback;s.Z1=s.GZ1;}
                s.Id=list.Count;s.Seed=1000+s.Id*37;foreach(var o in list)if(o.Sort==d.Sort)s.Number++;s.Board=SpatialCityNames.Board(d,s.Number);list.Add(s);
            }
            void Settle(Design d,int turn)
            {
                // The city has three times as many of everything, in turns in the middle, in the old town and in the new centre; both maps share the same line.
                if(d.Sort==Sort.Metro?turn>=MetroLine.Here:turn>=d.Count*(SpatialCity.Seoul?hearts.Length:1))return;var heart=hearts[d.Sort==Sort.Metro?turn/2%hearts.Length:turn%hearts.Length];Site best=null;double most=double.MinValue;bool lot=d.Sort==Sort.Burger;float wide=lot?LotHalf*2:d.Wide,deep=lot?LotDeep:d.Deep+d.Setback;
                foreach(var b in SpatialCity.Blocks)
                {
                    if(b.Use==SpatialCity.District.Park||b.Use==SpatialCity.District.Garden||b.Use==SpatialCity.District.School||b.Use==SpatialCity.District.Towers||b.Use==SpatialCity.District.Landmark||b.Use==SpatialCity.District.Estate&&SpatialCity.OldTown(b))continue;
                    float x0=(float)(b.X0+b.Walk),x1=(float)(b.X1-b.Walk),z0=(float)(b.Z0+b.Walk),z1=(float)(b.Z1-b.Walk);
                    for(int side=0;side<4;side++)
                    {
                        if(lot&&side!=1)continue;int line=side==0?b.I0:side==1?b.I1:side==2?b.J0:b.J1;var road=side<2?SpatialCity.KindX(line):SpatialCity.KindZ(line);
                        double busy=road==SpatialCity.Road.Lane?-6:road==SpatialCity.Road.Street?5:road==SpatialCity.Road.Ring?-50:9;if(lot&&SpatialCity.Bay(road)>0)continue;if(road==SpatialCity.Road.Lane&&d.Sort!=Sort.Flats&&d.Sort!=Sort.Church&&d.Sort!=Sort.School)continue;
                        float from=side<2?z0:x0,to=side<2?z1:x1;float corner=lot?6:2.5f;if(to-from<wide+corner*2||(side<2?x1-x0:z1-z0)<deep+1)continue;
                        for(float a=from+corner;a+wide<=to-corner+.01f;a+=3.5f)
                        {
                            float n0=side==0?x0:side==1?x1-deep:side==2?z0:z1-deep,n1=n0+deep;float gx0=side<2?n0:a,gx1=side<2?n1:a+wide,gz0=side<2?a:n0,gz1=side<2?a+wide:n1;
                            if(Taken(gx0-(side==0?6:0),gx1+(side==1?6:0),gz0-(side==2?6:0),gz1+(side==3?6:0),1.5f))continue;double near=90;bool free=true;double mx=(gx0+gx1)*.5,mz=(gz0+gz1)*.5;
                            foreach(var s in list){if(gx1>s.GX0-8&&gx0<s.GX1+8&&gz1>s.GZ0-8&&gz0<s.GZ1+8){free=false;break;}double dx=s.Middle.x-mx,dz=s.Middle.z-mz,far=Math.Sqrt(dx*dx+dz*dz);near=Math.Min(near,s.Sort==d.Sort?far*.35:far);}
                            if(!free)continue;double away=Math.Sqrt((mx-heart.X)*(mx-heart.X)+(mz-heart.Z)*(mz-heart.Z)),score=busy+near*.30-away*.05+Next()*7;if(d.Sort==Sort.Metro)
                            {
                                var (x,z,face)=route[turn];
                                score=busy-Math.Sqrt((mx-x)*(mx-x)+(mz-z)*(mz-z))-(side==face?0:250);
                            }
                            if(score<=most)continue;most=score;
                            var s2=best=new Site{Design=d,Side=side,Block=b.Id,Walk=b.Walk,GX0=gx0,GX1=gx1,GZ0=gz0,GZ1=gz1};float inner=lot?d.Deep:0;
                            if(lot){float edge=(float)b.X1,m=(float)mz;s2.Kerb=edge;s2.X1=edge-Math.Max(LotBack,(float)b.Walk+.6f);s2.X0=s2.X1-d.Deep;s2.Z0=m-d.Wide*.5f;s2.Z1=m+d.Wide*.5f;s2.GX1=x1;s2.GX0=edge-LotDeep;}
                            else{s2.X0=side==0?gx0+d.Setback:gx0;s2.X1=side==1?gx1-d.Setback:gx1;s2.Z0=side==2?gz0+d.Setback:gz0;s2.Z1=side==3?gz1-d.Setback:gz1;s2.Kerb=(float)(side==0?b.X0:side==1?b.X1:side==2?b.Z0:b.Z1);}
                        }
                    }
                }
                if(best==null)return;best.Id=list.Count;best.Seed=1000+best.Id*37;foreach(var o in list)if(o.Sort==d.Sort)best.Number++;best.Board=SpatialCityNames.Board(d,best.Number);list.Add(best);
            }
        }
        // Room for stairs along the pavement on the other side of the street, near a crossing; a corridor leads from their foot under the street.
        private static Opposite Beyond(Site s,List<Site> all)
        {
            Opposite best=null;double most=double.MinValue;bool alongZ=s.Side<2;var zero=s.Plot(0,0);float r=alongZ?s.Right.z:s.Right.x,origin=alongZ?zero.z:zero.x;const float deep=4.4f,run=SpatialCityEntrances.End-SpatialCityEntrances.Front+2.4f;
            foreach(var b in SpatialCity.Blocks)
            {
                if(b.Use==SpatialCity.District.Towers||b.Use==SpatialCity.District.School||b.Use==SpatialCity.District.Landmark)continue;double gap=s.Side==0?s.Kerb-b.X1:s.Side==1?b.X0-s.Kerb:s.Side==2?s.Kerb-b.Z1:b.Z0-s.Kerb;if(gap<3||gap>50)continue;
                float walk=(float)b.Walk,from=(float)(alongZ?b.Z0:b.X0)+walk+2.5f,to=(float)(alongZ?b.Z1:b.X1)-walk-2.5f,near=s.Side==0?(float)b.X1-walk:s.Side==1?(float)b.X0+walk:s.Side==2?(float)b.Z1-walk:(float)b.Z0+walk,back=near+(s.Side%2==0?-deep:deep),mid=near+(s.Side%2==0?-2.2f:2.2f);
                foreach(int way in new[]{1,-1})for(float c=14;c<=26;c+=.5f)
                {
                    // The stairs go down along the street towards the corridor; before them there is room to turn.
                    float x=c-way*run,a=origin+r*(x-way*8),e=origin+r*(x+way*4.1f),lo=Math.Min(a,e),hi=Math.Max(a,e);if(lo<from||hi>to)continue;
                    var o=new Opposite{X=alongZ?mid:origin+r*x,Z=alongZ?origin+r*x:mid,AlongZ=alongZ,Way=-way*(int)Math.Round(r),Corridor=c,Block=b.Id};
                    if(alongZ){o.X0=Math.Min(near,back);o.X1=Math.Max(near,back);o.Z0=lo;o.Z1=hi;}else{o.X0=lo;o.X1=hi;o.Z0=Math.Min(near,back);o.Z1=Math.Max(near,back);}
                    if(Taken(o.X0,o.X1,o.Z0,o.Z1,1.5f))continue;bool free=true;foreach(var v in all)if(v!=s&&o.X1>v.GX0-2&&o.X0<v.GX1+2&&o.Z1>v.GZ0-2&&o.Z0<v.GZ1+2){free=false;break;}
                    if(!free)continue;double score=-Math.Min(lo-from,to-hi)-gap*2;if(score>most){most=score;best=o;}
                }
            }
            return best;
        }
        // The first station lies under the crossing of the boulevards, between the stairs at its corners; the plot it was given goes back to the town.
        private static void Under(Site s)
        {
            float x=0,z=0;int n=0;foreach(var c in SpatialCityEntrances.Corners()){x+=c.X;z+=c.Z;n++;}if(n==0)return;x/=n;z/=n;var first=SpatialCityEntrances.Corners()[0];
            s.Loose=true;s.Side=2;s.X0=x-MetroLine.Concourse*.5f-Sides;s.X1=s.X0+s.Design.Wide;s.Z0=z-6-Front;s.Z1=s.Z0+s.Design.Deep;
            s.Mouth=new Vector3(first.X,Site.Low,first.Z)+(first.AlongZ?new Vector3(0,0,first.Way):new Vector3(first.Way,0,0))*(SpatialCityEntrances.Front+1);
            s.GX0=s.GX1=s.Mouth.x;s.GZ0=s.GZ1=s.Mouth.z;var b=SpatialCity.BlockAt(first.X,first.Z);if(b!=null){s.Block=b.Id;s.Walk=b.Walk;}s.Kerb=s.Z0;
        }
    }

    public static partial class SpatialCityScenery
    {
        private static void Venues(SpatialCity.Block b,Before since)
        {
            foreach(var s in SpatialCityVenues.All)
            {
                if(s.Block!=b.Id||s.Loose)continue;float front=.05f;Vacate(s.GX0-(s.Side==0?front:.2f),s.GX1+(s.Side==1?front:.2f),s.GZ0-(s.Side==2?front:.2f),s.GZ1+(s.Side==3?front:.2f),since);
                var h=House(s.X0,s.X1,s.Z0,s.Z1,s.Design.Floors,s.Design.Style,0,0);h.Venue=s;h.Seed=s.Seed;s.Outside.Clear();if(s.Sunk){h.Solid=false;Paved(s);foreach(var e in SpatialCityEntrances.All)if(e.Station==s&&!e.Across)Subway(e);}else Forecourt(s);
            }
            // Stairs of stations on the other side of the street.
            foreach(var e in SpatialCityEntrances.All)
            {
                if(!e.Across)continue;var o=e.Station.Across;if(o.Block!=b.Id)continue;Vacate(o.X0-.1f,o.X1+.1f,o.Z0-.1f,o.Z1+.1f,since,true);sheets.Add((o.X0,o.X1,o.Z0,o.Z1,Base+.018f,Part.Pavement));Subway(e);
            }
        }
        // What lies before the house: a terrace, a yard, trees, or the way for the cars.
        private static void Forecourt(SpatialCityVenues.Site s)
        {
            var d=s.Design;float w=s.HallWide,deep=d.Setback;
            // From the left end of the hall and out of the house.
            Vector3 P(float x,float out_,float y=0)=>new Vector3(s.At(x,-SpatialCityVenues.Front-out_).x,Base+y,s.At(x,-SpatialCityVenues.Front-out_).z);
            void Block(float x0,float x1,float o0,float o1,float y0,float y1,Part part,bool solid=true){var p=P(x0,o0);var q=P(x1,o1);Slab(p.x,q.x,y0,y1,p.z,q.z,part,solid);}
            void Ground(float x0,float x1,float o0,float o1,Part part,float y=.012f){var p=P(x0,o0);var q=P(x1,o1);sheets.Add((Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),Base+y,part));}
            void Tub(float x,float o){Block(x-.55f,x+.55f,o-.25f,o+.25f,0,.45f,Part.Wood);for(int i=0;i<3;i++)bushes.Add((P(x-.36f+i*.36f,o,.66f),.34f));}
            void Set(float x,float o,bool shade)
            {
                // A table with four chairs, out in the air.
                Block(x-.42f,x+.42f,o-.42f,o+.42f,.70f,.735f,Part.Wood);bars.Add((P(x,o),P(x,o,.70f),.035f,.035f,Part.Metal,8));s.Outside.Add(new ShopRooms.Point(ShopRooms.Use.Table,P(x,o,.735f),Vector3.up,0));
                foreach(int i in new[]{-1,1}){float c=x+i*.78f;Block(c-.2f,c+.2f,o-.2f,o+.2f,.42f,.46f,Part.Wood);Block(c+i*.18f-.02f,c+i*.18f+.02f,o-.2f,o+.2f,.46f,.86f,Part.Wood,false);foreach(float a in new[]{-.17f,.17f})foreach(float e in new[]{-.17f,.17f})bars.Add((P(c+a,o+e),P(c+a,o+e,.43f),.014f,.014f,Part.Metal,5));s.Outside.Add(new ShopRooms.Point(ShopRooms.Use.Seat,P(c,o),s.Turn(new Vector3(-i,0,0)),0));}
                if(!shade)return;bars.Add((P(x,o,.70f),P(x,o,2.35f),.025f,.025f,Part.Metal,8));var m=P(x,o);hips.Add((m.x-1.25f,m.x+1.25f,m.z-1.25f,m.z+1.25f,Base+2.15f,.42f,s.Seed%2==0?Part.Red:Part.Trim));
            }
            float door=d.Doors[d.Doors.Length-1].X;
            switch(s.Sort)
            {
                case SpatialCityVenues.Sort.Terrace:
                    Ground(-.2f,w+.2f,0,deep-.1f,Part.Wood,.02f);foreach(float x in new[]{2.0f,w-2.0f})for(int k=0;k<2;k++)Set(x,1.3f+k*2.2f,k==1);
                    for(float x=1;x<w;x+=1.35f)if(Math.Abs(x-door)>1.9f)Tub(x,deep-.4f);foreach(float x in new[]{door-1.35f,door+1.35f})Block(x-.05f,x+.05f,deep-.5f,deep-.4f,0,2.3f,Part.Dark);break;
                case SpatialCityVenues.Sort.Korean:
                    Ground(0,w,0,deep,Part.Cobbles);foreach(float x in new[]{1.4f,w-1.4f}){Tub(x,.5f);var t=P(x,deep-1.0f);Plant(t.x,t.z,3.4f);}foreach(float x in new[]{door-1.5f,door+1.5f})Block(x-.1f,x+.1f,.6f,.8f,0,2.7f,Part.Wood);Block(door-1.8f,door+1.8f,.3f,1.1f,2.7f,2.85f,Part.RoofTile,false);break;
                case SpatialCityVenues.Sort.School:case SpatialCityVenues.Sort.Middle:case SpatialCityVenues.Sort.High:case SpatialCityVenues.Sort.University:
                    Ground(-.2f,w+.2f,0,deep,Part.Pavement);Ground(door-3,door+3,0,deep,Part.Cobbles,.02f);foreach(int i in new[]{-1,1})for(int k=0;k<4;k++)Tub(door+i*(4.4f+k*2.6f),.7f);
                    // A roof on posts before the door.
                    foreach(int i in new[]{-1,1})Block(door+i*2.6f-.22f,door+i*2.6f+.22f,3.4f,3.84f,0,2.9f,Part.Trim);Block(door-3.2f,door+3.2f,.02f,4.2f,2.9f,3.25f,Part.Trim,false);break;
                case SpatialCityVenues.Sort.Police:case SpatialCityVenues.Sort.Fire:case SpatialCityVenues.Sort.Garage:
                    Ground(-.2f,w+.2f,0,deep,Part.Road);if(s.Sort==SpatialCityVenues.Sort.Police)for(int i=0;i<2;i++){Ground(1+i*2.6f,1.08f+i*2.6f,.2f,deep-.2f,Part.LineWhite,.02f);Tub(w-1.4f-i*2,.6f);}
                    if(s.Sort!=SpatialCityVenues.Sort.Garage){foreach(int i in new[]{0,1}){var f=P(w-.6f-i*.8f,deep-.9f);bars.Add((f,f+Vector3.up*6,.05f,.035f,Part.Metal,8));}}break;
                case SpatialCityVenues.Sort.Church:
                    Ground(0,w,0,deep,Part.Cobbles);foreach(float x in new[]{1.6f,w-1.6f}){var t=P(x,deep-1.2f);Plant(t.x,t.z,4.4f);Tub(x+(x<w*.5f?1.9f:-1.9f),.5f);}break;
                case SpatialCityVenues.Sort.Flats:Ground(0,w,0,deep,Part.Cobbles);foreach(float x in new[]{2.0f,w-2.0f}){Tub(x,.6f);Tub(x+(x<w*.5f?1.5f:-1.5f),.6f);}break;
                case SpatialCityVenues.Sort.Burger:Lane(s);break;
                default:if(deep>0)Ground(-.2f,w+.2f,0,deep,Part.Pavement,.004f);if(d.Food||s.Sort==SpatialCityVenues.Sort.Bank){Tub(.8f,.4f);Tub(w-.8f,.4f);}break;
            }
        }
        // Where the cars go round: in from the street in the north, along the back, out in the south.
        private static void Lane(SpatialCityVenues.Site s)
        {
            float m=(s.Z0+s.Z1)*.5f,e=s.Kerb;const float side=SpatialCityVenues.LaneSide,back=SpatialCityVenues.LaneBack,half=SpatialCityVenues.LaneHalf,end=SpatialCityVenues.LotDeep;
            sheets.Add((s.GX0,s.GX1,s.GZ0,s.GZ1,Base+.006f,Part.Yard));
            void Road(float b0,float b1,float n0,float n1)=>sheets.Add((e-b1,e-b0,m+n0,m+n1,Base+.012f,Part.Road));
            Road((float)s.Walk,end-.2f,side-half-.5f,side+half+.5f);Road((float)s.Walk,end-.2f,-side-half-.5f,-side+half+.5f);Road(back-half-.5f,end-.2f,-side+half+.5f,side-half-.5f);
            Slab(s.GX0-.05f,s.GX0+.15f,0,1.5f,s.GZ0,s.GZ1,Part.Wall,true);foreach(float n in new[]{-14f,14f})Slab(s.GX0,s.GX1-1,0,1.1f,m+n-.1f,m+n+.1f,Part.Wall,true);
            // An edge along the house keeps wheels off its walls; arrows on the ground show the way.
            foreach(int i in new[]{-1,1})for(float b=8;b<18;b+=4)sheets.Add((e-b-1.6f,e-b,m+i*side-.07f,m+i*side+.07f,Base+.02f,Part.LineWhite));for(float n=-6;n<7;n+=4)sheets.Add((e-back-.07f,e-back+.07f,m+n-.8f,m+n+.8f,Base+.02f,Part.LineWhite));
            // The board to order from, the two windows with a roof over each, and a mast with the name at the street.
            float ob=SpatialCityVenues.StopBack;Slab(e-ob-1.5f,e-ob+1.0f,.55f,2.35f,m+side-half-.62f,m+side-half-.5f,Part.Dark,true);foreach(float x in new[]{-1.2f,.7f})Slab(e-ob+x-.06f,e-ob+x+.06f,0,.55f,m+side-half-.6f,m+side-half-.52f,Part.Metal,true);
            Slab(e-ob-2.3f,e-ob-2.05f,0,1.25f,m+side-half-.65f,m+side-half-.4f,Part.Red,true);
            // A counter, low walls beside it and a lit back: the clerk stands in between.
            void Window(float x0,float x1,float z0,float z1,bool rear)
            {
                const float deep=SpatialCityVenues.BoothCounter;if(rear){Slab(x0,x0+deep,0,1.02f,z0,z1,Part.Trim,true);foreach(float z in new[]{z0,z1-.08f})Slab(x0+deep,x1,0,1.02f,z,z+.08f,Part.Trim,true);Slab(x1-.04f,x1,0,2.15f,z0,z1,Part.Trim,false);Slab(x0+.3f,x1-.1f,2.12f,2.15f,z0+.3f,z1-.3f,Part.Lamp,false);}
                else{Slab(x0,x1,0,1.02f,z0,z0+deep,Part.Trim,true);foreach(float x in new[]{x0,x1-.08f})Slab(x,x+.08f,0,1.02f,z0+deep,z1,Part.Trim,true);Slab(x0,x1,0,2.15f,z1-.04f,z1,Part.Trim,false);Slab(x0+.3f,x1-.3f,2.12f,2.15f,z0+.3f,z1-.1f,Part.Lamp,false);}
                Slab(x0,x1,2.15f,2.6f,z0,z1,Part.Red,false);Slab(x0-(rear?1.1f:0),x1,2.6f,2.72f,z0-(rear?0:1.1f),z1,Part.Dark,false);foreach(float x in new[]{x0+.05f,x1-.05f})foreach(float z in new[]{z0+.05f,z1-.05f})Slab(x-.05f,x+.05f,1.02f,2.15f,z-.05f,z+.05f,Part.Dark,false);
            }
            Window(e-back+half+.08f,s.X0,m-1,m+1,true);Window(e-ob-1,e-ob+1,m-side+half+.08f,s.Z0,false);
            var mast=s.OnLot((float)s.Walk+1.2f,-6.5f);bars.Add((new Vector3(mast.x,Base,mast.z),new Vector3(mast.x,Base+6.4f,mast.z),.13f,.11f,Part.Metal,12));poles.Add(new StaticBoxContact(new Vector3(mast.x-.13f,-.5f,mast.z-.13f),new Vector3(mast.x+.13f,3,mast.z+.13f)));Slab(mast.x-1.7f,mast.x+1.7f,5.1f,6.7f,mast.z-.14f,mast.z+.14f,Part.Red,false);
        }

        // ---- The house itself ----

        private static Vector3 SignAt(int sign,bool right,bool top)=>new Vector3(SpatialCityNames.Column(sign)+(right?.24925f:.00075f),1-(SpatialCityNames.Row(sign)+(top?.004f:.996f))/SpatialCityNames.Rows,0);
        private static void VenueName(MapBuilder b,int side,float plane,float middle,float y,float wide,int sign){float high=wide/6.5f,u0=SignAt(sign,false,false).x,u1=SignAt(sign,true,false).x,v0=SignAt(sign,false,false).y,v1=SignAt(sign,false,true).y;b.Picture(side,plane,middle-wide*.5f,middle+wide*.5f,y-high*.5f,y+high*.5f,u0,u1,v0,v1);}
        // Pavement from the street to the stairs and around them, never over the opening.
        private static void Paved(SpatialCityVenues.Site s)
        {
            const float half=SpatialCityEntrances.Half+.36f,open=1+SpatialCityEntrances.From,back=1+SpatialCityEntrances.Open;
            void Ground(float x0,float x1,float z0,float z1){var p=s.Plot(x0,z0);var q=s.Plot(x1,z1);sheets.Add((Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),Base+.006f,Part.Pavement));}
            float wide=s.HallWide,at=-.2f;Ground(-.2f,wide+.2f,-SpatialCityVenues.Front-s.Design.Setback-.05f,open-.02f);foreach(var e in SpatialCityEntrances.All){if(e.Station!=s||e.Across)continue;var c=s.Plot(0,0);float x=(e.X-c.x)*s.Right.x+(e.Z-c.z)*s.Right.z;Ground(at,x-half,open-.02f,back+1.6f);Ground(x-half,x+half,back+.02f,back+1.6f);at=x+half;}Ground(at,wide+.2f,open-.02f,back+1.6f);Square(s);
        }
        // The hall and the platform of a station, and those who work there.
        private static void Underground(SpatialCityVenues.Site s)
        {
            var dice=new Dice(s.Seed);foreach(var hall in s.Halls)
            {
                float w=s.WideAt(hall.Level),along=s.Side<2?s.Corner.z:s.Corner.x;bool turned=s.Side==0||s.Side==3;
                var room=new ShopSpace{Side=s.Side,Sign=s.Design.Sign,Seed=s.Seed+hall.Level,Lo=turned?along-w:along,Hi=turned?along:along+w,Inner=s.Side<2?s.Corner.x:s.Corner.z,Depth=s.HallDeep,Hall=hall};room.L=room.Lo;room.R=room.Hi;lock(rooms)rooms.Add(room);
                var spots=room.Fill(true).Spots;
                lock(guests)foreach(var p in spots){if(!p.Staff)continue;var way=room.Turn(p.Way);guests.Add(new Guest(room.At(p.X,p.Z),Math.Atan2(way.z,way.x),(int)(dice.Next()*997),p.Kind,true));}
            }
        }
        private static void DrawVenue(Building h,Func<Part,float,float,MapBuilder> on)
        {
            var s=h.Venue;var d=s.Design;int side=s.Side;float plane=s.Plane,a0=s.A0,a1=s.A1,cx=(h.X0+h.X1)*.5f,cz=(h.Z0+h.Z1)*.5f,upper=Base+s.Public,top=h.Top,sign=side%2==0?-1:1;MapBuilder B(Part p)=>on(p,cx,cz);var shop=B(Part.Storefront);
            bool turned=side==0||side==3;float inner=plane-sign*SpatialCityVenues.Front;float Along(float x)=>turned?a1-SpatialCityVenues.Sides-x:a0+SpatialCityVenues.Sides+x;
            if(s.Sunk){Underground(s);return;}
            var dice=new Dice(h.Seed);int levels=s.Storeys;
            foreach(var hall in s.Halls)
            {
                var room=new ShopSpace{Side=side,Sign=d.Sign,Seed=s.Seed+hall.Level,L=a0+SpatialCityVenues.Sides,R=a1-SpatialCityVenues.Sides,Lo=a0+SpatialCityVenues.Sides,Hi=a1-SpatialCityVenues.Sides,Inner=inner,Depth=s.HallDeep,Hall=hall};lock(rooms)rooms.Add(room);if(hall.Level<levels)FarHall(room,B(Part.Shop));
                var spots=room.Fill(true).Spots;
                lock(guests)foreach(var p in spots){var at=room.At(p.X,p.Z);bool free=true;foreach(var g in guests)if((g.Position-at).sqrMagnitude<.42f)free=false;if(!free)continue;var way=room.Turn(p.Way);int look=(int)(dice.Next()*997);if(p.Staff)guests.Add(new Guest(at,Math.Atan2(way.z,way.x),look,p.Kind,true));}
            }
            // The front, storey by storey: fields of glass or of wall with a window between slim posts.
            for(int level=0;level<levels;level++)
            {
                float y0=Base+.02f+s.LevelY(level),y1=y0+d.Tall+ShopRooms.Slab,head=Math.Min(y0+d.Tall-.2f,y0+3.1f);var cuts=new List<(float A,float B,bool Door,float High,bool Glass)>();float at=0;
                void Fill(float to){float room=to-at;int n=Math.Max(1,(int)Math.Round(room/2.6f));if(room>.05f)for(int i=0;i<n;i++)cuts.Add((at+room*i/n,at+room*(i+1)/n,false,0,true));at=to;}
                if(level==0)foreach(var g in d.Doors){Fill(g.X-g.Half);cuts.Add((g.X-g.Half,g.X+g.Half,true,g.High,g.Glass));at=g.X+g.Half;}Fill(s.HallWide);int k=0;
                foreach(var c in cuts)
                {
                    float p=Math.Min(Along(c.A),Along(c.B)),q=Math.Max(Along(c.A),Along(c.B));foreach(float e in new[]{p,q})Clad(shop,side,inner,e-.035f,e+.035f,y0,head,-.06f,.08f,d.Frame);
                    if(c.Door){Clad(shop,side,inner,p,q,y0+c.High,Math.Max(head,y0+c.High+.1f),-.06f,.08f,c.Glass?d.Frame:15,c.Glass?0:1.2f);if(!c.Glass)B(Part.Metal).Rod(On(side,inner,p,-.35f,y0+c.High+.25f),On(side,inner,q,-.35f,y0+c.High+.25f),.24f,.24f,12);continue;}
                    float sill=d.Walled?.9f:k%4==0&&level==0?.35f:.06f,over=d.Walled?Math.Min(head,y0+2.4f):head;bool blank=d.Walled&&(c.B-c.A<1.4f);k++;if(blank)sill=over;
                    // From inside the wall is white.
                    void Panel(float l,float r,float lo,float hi){if(hi-lo<.02f||r-l<.02f)return;Clad(shop,side,inner,l,r,lo,hi,-.02f,.20f,d.Wall,1.2f);Clad(shop,side^1,inner,l,r,lo,hi,.02f,.05f,2,0,false);}
                    Panel(p,q,y0,y0+sill);if(over<head-.05f)Panel(p,q,over,head);float inset=d.Walled&&!blank?(q-p)*.12f:0;if(inset>0){Panel(p,p+inset,y0+sill,over);Panel(q-inset,q,y0+sill,over);}
                    if(blank)continue;var pane=B(Part.ShopGlass);foreach(int way in new[]{side,side^1})pane.Quad(On(side,inner,p+inset,.01f,y0+sill),On(side,inner,p+inset,.01f,over),On(side,inner,q-inset,.01f,over),On(side,inner,q-inset,.01f,y0+sill),MapBuilder.Normal(way));
                    Clad(shop,side,inner,p+inset,q-inset,over-.05f,over,-.04f,.05f,d.Frame);Clad(shop,side,inner,p+inset,q-inset,y0+sill,y0+sill+.05f,-.05f,.08f,d.Frame);
                }
                // The band over it, as thick as the floor, and the ends of the side walls.
                Clad(shop,side,plane,a0,a1,head,y1-.004f,-SpatialCityVenues.Front-.02f,.02f,d.Wall,1.2f);Clad(shop,side^1,inner,a0,a1,head,y0+d.Tall,.02f,.05f,2,0,false);
                foreach(float e in new[]{a0,a1-SpatialCityVenues.Sides})Clad(shop,side,plane,e,e+SpatialCityVenues.Sides,Base-.05f+(level>0?y0-Base:0),head,-SpatialCityVenues.Front,0,d.Wall,1.2f);
                if(level==0)Clad(shop,side,inner,a0,a1,Base-.05f,Base+.019f,-.05f,.30f,14,1.2f,false);
            }
            // The other three walls.
            for(int other=0;other<4;other++)
            {
                if(other==side)continue;float p=other==0?h.X0:other==1?h.X1:other==2?h.Z0:h.Z1,b0=other<2?h.Z0:h.X0,b1=other<2?h.Z1:h.X1;Clad(shop,other,p,b0,b1,Base-.05f,upper,-.02f,0,d.Wall,1.2f,false);B(Part.Trim).Ledge(other,p,b0,b1,upper-.16f,upper+.04f,0,.08f);
                for(int level=0;level<levels;level++)for(float a=b0+2.2f;a+1.5f<b1;a+=4.2f){float y=Base+s.LevelY(level)+1.3f;Clad(shop,other,p,a,a+1.4f,y,y+1.1f,0,.05f,d.Frame);B(Part.Glass).Wall(other,p+(other%2==0?-.055f:.055f),a+.06f,a+1.34f,y+.06f,y+1.04f,.02f,.1f,.02f,.1f);}
            }
            if(d.Floors>0)
            {
                var front=(h.Seed%5<2?Part.OfficeTwo:Part.Office)+(int)h.Style;int slip=dice.Index(4),lift=dice.Index(4);
                for(int o=0;o<4;o++){float p=o==0?h.X0:o==1?h.X1:o==2?h.Z0:h.Z1,b0=o<2?h.Z0:h.X0,b1=o<2?h.Z1:h.X1;int bays=Math.Max(2,(int)Math.Round((b1-b0)/BayWidth));Front(B(front),B(Part.Trim),h.Style,o,p,b0,b1,upper,h.Floors,bays,(slip+o)/4f,lift/4f);for(int f=3;f<=h.Floors;f+=3)B(Part.Trim).Ledge(o,p,b0,b1,upper+f*FloorHeight-.14f,upper+f*FloorHeight+.05f,0,.12f);}
            }
            // The name, on a board of its own along the top of the open floors.
            float wide=Math.Min(d.Wide*.72f,d.Sort==SpatialCityVenues.Sort.Hyper?17:9.5f),tall=wide/6.5f,my=d.Roof==SpatialCityVenues.Roof.Deck?upper-.35f:d.Floors>0?upper+.25f:d.Roof==SpatialCityVenues.Roof.Flat?upper+.55f:d.Sort==SpatialCityVenues.Sort.Church?Base+3.9f:upper-.32f,mid=(a0+a1)*.5f;if(d.Roof==SpatialCityVenues.Roof.Hip||d.Roof==SpatialCityVenues.Roof.Deck){wide=Math.Min(wide,5.6f);tall=wide/6.5f;}
            if(d.Roof==SpatialCityVenues.Roof.Flat)B(d.Band).Ledge(side,plane,a0,a1,my-tall*.5f-.18f,my+tall*.5f+.18f,-.05f,.16f);Clad(shop,side,plane,mid-wide*.5f-.07f,mid+wide*.5f+.07f,my-tall*.5f-.07f,my+tall*.5f+.07f,.10f,.26f,0);VenueName(B(Part.VenueSign),side,plane+sign*.266f,mid,my,wide,s.Board);
            // A roof over the way in, with light in it.
            foreach(var g in d.Doors)
            {
                if(!g.Glass||d.Sort==SpatialCityVenues.Sort.Korean)continue;float c=Along(g.X),half=g.Half+.5f,y=Base+2.72f,deep=Math.Min(1.5f,Math.Max(.6f,d.Setback));B(d.Band).Ledge(side,plane,c-half,c+half,y,y+.16f,0,deep);B(Part.Lamp).Ledge(side,plane,c-half+.3f,c+half-.3f,y-.012f,y-.002f,.25f,deep-.2f);
            }
            Landmarks(s,h,B,plane,sign,Along,upper);
            RoofOver(s,h,B,top,dice);
            if(s.Lot)
            {
                // Somebody at each window of the lane.
                lock(guests)foreach(bool pay in new[]{true,false}){var way=SpatialCityVenues.Site.BoothOut(pay);guests.Add(new Guest(s.Booth(pay)+Vector3.up*(Base+.01f),Math.Atan2(way.z,way.x),(s.Seed&0xffff)%499*2+(pay?3:8),TownPeople.Kind.Idle,true));}
                // Names at the stops of the lane and on the mast.
                float m=(s.Z0+s.Z1)*.5f,e=s.Kerb;var names=B(Part.VenueSign);float bz=m+SpatialCityVenues.LaneSide-SpatialCityVenues.LaneHalf-.5f;VenueName(names,3,bz+.004f,e-SpatialCityVenues.StopBack-.25f,Base+2.15f,2.2f,39);
                for(int k=0;k<3;k++)Clad(shop,3,bz,e-SpatialCityVenues.StopBack-1.4f+k*.8f,e-SpatialCityVenues.StopBack-.65f+k*.8f,Base+.65f,Base+1.85f,0,.006f,new[]{33,30,29}[k],0,false,0);
                VenueName(names,0,e-SpatialCityVenues.LaneBack+SpatialCityVenues.LaneHalf+.075f,m,Base+2.37f,1.8f,40);VenueName(names,2,m-SpatialCityVenues.LaneSide+SpatialCityVenues.LaneHalf+.075f,e-SpatialCityVenues.StopBack,Base+2.37f,1.8f,41);
                var mast=s.OnLot((float)s.Walk+1.2f,-6.5f);foreach(int o in new[]{2,3})VenueName(names,o,mast.z+(o==2?-.145f:.145f),mast.x,Base+6.15f,3.2f,15);foreach(int o in new[]{2,3})VenueName(names,o,mast.z+(o==2?-.145f:.145f),mast.x,Base+5.5f,3.2f,38);
            }
        }
        private static void Landmarks(SpatialCityVenues.Site s,Building h,Func<Part,MapBuilder> B,float plane,float sign,Func<float,float> Along,float upper)
        {
            int side=s.Side;float mid=(s.A0+s.A1)*.5f,w=s.Design.Wide;
            switch(s.Sort)
            {
                case SpatialCityVenues.Sort.Hospital:{float a=s.A0+2.2f,y=h.Top-2.2f;B(Part.Trim).Ledge(side,plane,a-1.5f,a+1.5f,y-1.5f,y+1.5f,.05f,.25f);foreach(var (hx,hy) in new[]{(1.1f,.36f),(.36f,1.1f)})B(Part.Red).Ledge(side,plane,a-hx,a+hx,y-hy,y+hy,.25f,.32f);break;}
                case SpatialCityVenues.Sort.Police:B(Part.Panel).Ledge(side,plane,s.A0,s.A1,h.Top-1.0f,h.Top-.3f,.02f,.10f);foreach(int i in new[]{-1,1})B(i<0?Part.Red:Part.Panel).Ledge(side,plane,mid+i*.45f-.4f,mid+i*.45f+.4f,Base+2.9f,Base+3.08f,.9f,1.2f);break;
                case SpatialCityVenues.Sort.Fire:
                {
                    // The tower where hoses dry.
                    float a=Along(s.HallWide-1.6f),y0=h.Top,y1=h.Top+5.5f;var p=On(side,plane,a,-2.4f,0);B(Part.Wall).Box(p.x-1.6f,p.x+1.6f,y0,y1,p.z-1.6f,p.z+1.6f);B(Part.Red).Box(p.x-1.75f,p.x+1.75f,y1,y1+.5f,p.z-1.75f,p.z+1.75f,true);break;
                }
                case SpatialCityVenues.Sort.Church:
                {
                    var p=On(side,plane,mid,-2.0f,0);float y=upper+2.4f;B(Part.Wall).Box(p.x-1.5f,p.x+1.5f,upper-.5f,y+3,p.z-1.5f,p.z+1.5f);Hip(B(Part.RoofTile),p.x-1.7f,p.x+1.7f,p.z-1.7f,p.z+1.7f,y+3,4.2f);var c=new Vector3(p.x,y+7.1f,p.z);
                    B(Part.Lamp).Rod(c,c+Vector3.up*2.2f,.07f,.07f,8);var along=side<2?Vector3.forward:Vector3.right;B(Part.Lamp).Rod(c+Vector3.up*1.5f-along*.65f,c+Vector3.up*1.5f+along*.65f,.07f,.07f,8);break;
                }
                case SpatialCityVenues.Sort.School:case SpatialCityVenues.Sort.Middle:case SpatialCityVenues.Sort.High:case SpatialCityVenues.Sort.University:
                    B(Part.Trim).Disc(On(side,plane,mid,.14f,h.Top-1.3f),MapBuilder.Normal(side),1.0f,28);B(Part.Dark).Ledge(side,plane,mid-.03f,mid+.03f,h.Top-1.3f,h.Top-.62f,.145f,.16f);B(Part.Dark).Ledge(side,plane,mid-.5f,mid,h.Top-1.33f,h.Top-1.27f,.145f,.16f);break;
                case SpatialCityVenues.Sort.Metro:
                    foreach(float e in new[]{s.A0+1.2f,s.A1-1.2f}){B(Part.Metal).Rod(On(side,plane,e,1.2f,Base),On(side,plane,e,1.2f,Base+4.6f),.09f,.09f,10);B(Part.Panel).Ledge(side,plane,e-.7f,e+.7f,Base+3.6f,Base+4.7f,1.1f,1.3f);VenueName(B(Part.VenueSign),side,plane+sign*1.306f,e,Base+4.15f,1.3f,9);}
                    break;
                case SpatialCityVenues.Sort.Garage:
                    for(int k=0;k<4;k++)B(Part.Dark).Rod(On(side,plane,Along(15.0f),.5f,Base+k*.22f),On(side,plane,Along(15.0f),.5f,Base+k*.22f+.2f),.33f,.33f,14);break;
                case SpatialCityVenues.Sort.Burger:case SpatialCityVenues.Sort.Cafe:case SpatialCityVenues.Sort.Fashion:
                    // An edge of light under the band.
                    B(Part.Lamp).Ledge(side,plane,s.A0+.1f,s.A1-.1f,Base+3.52f,Base+3.56f,.02f,.05f);break;
                case SpatialCityVenues.Sort.Terrace:
                    for(float a=s.A0+.3f;a<s.A1;a+=(w-.6f)/3){B(Part.Dark).Rod(On(side,plane,a,2.6f,Base),On(side,plane,a,2.6f,Base+2.95f),.05f,.05f,8);}B(Part.Dark).Ledge(side,plane,s.A0+.2f,s.A1-.2f,Base+2.92f,Base+3.04f,2.52f,2.68f);for(float a=s.A0+.3f;a<s.A1-.2f;a+=.62f)B(Part.Wood).Ledge(side,plane,a,a+.07f,Base+3.04f,Base+3.16f,0,2.9f);break;
            }
        }
        private static void RoofOver(SpatialCityVenues.Site s,Building h,Func<Part,MapBuilder> B,float top,Dice dice)
        {
            switch(s.Design.Roof)
            {
                case SpatialCityVenues.Roof.Hip:B(Part.Trim).Box(h.X0-1,h.X1+1,top-.16f,top+.02f,h.Z0-1,h.Z1+1,true);Hip(B(Part.RoofTile),h.X0-1,h.X1+1,h.Z0-1,h.Z1+1,top+.02f,3.0f);return;
                case SpatialCityVenues.Roof.Gable:
                {
                    // The ridge runs from the street to the back.
                    bool alongX=s.Side<2;float e=.5f,lo=alongX?h.Z0:h.X0,hi=alongX?h.Z1:h.X1,m=(lo+hi)*.5f,rise=(hi-lo)*.42f,b0=(alongX?h.X0:h.Z0)-e,b1=(alongX?h.X1:h.Z1)+e;Vector3 P(float across,float along,float y)=>alongX?new Vector3(along,y,across):new Vector3(across,y,along);var roof=B(s.Sort==SpatialCityVenues.Sort.Church?Part.RoofTile:Part.RoofRed);
                    foreach(int i in new[]{-1,1})
                    {
                        float edge=i<0?lo-e:hi+e,y=top-e*rise/((hi-lo)*.5f);var n=(P(i*rise,0,(hi-lo)*.5f)).normalized;float slope=(float)Math.Sqrt(rise*rise+(hi-lo)*(hi-lo)*.25f);roof.Quad(P(edge,b0,y),P(edge,b1,y),P(m,b1,top+rise),P(m,b0,top+rise),n,Vector3.zero,new Vector3(b1-b0,0,0),new Vector3(b1-b0,slope,0),new Vector3(0,slope,0));B(Part.Dark).Quad(P(edge,b0,y-.05f),P(edge,b1,y-.05f),P(m,b1,top+rise-.05f),P(m,b0,top+rise-.05f),n*-1);
                        float w0=i<0?b0+e:b1-e;B(Part.Wall).Quad(P(lo,w0,top),P(m,w0,top+rise),P((m+hi)*.5f,w0,top+rise*.5f),P(hi,w0,top),alongX?new Vector3(i,0,0):new Vector3(0,0,i));
                    }
                    B(Part.Yard).Quad(new Vector3(h.X0,top,h.Z0),new Vector3(h.X0,top,h.Z1),new Vector3(h.X1,top,h.Z1),new Vector3(h.X1,top,h.Z0),Vector3.up);return;
                }
                case SpatialCityVenues.Roof.Deck:
                {
                    // Lamps on strings over the deck, which comes with its hall.
                    var c=new[]{new Vector3(h.X0+.3f,0,h.Z0+.3f),new Vector3(h.X1-.3f,0,h.Z0+.3f),new Vector3(h.X1-.3f,0,h.Z1-.3f),new Vector3(h.X0+.3f,0,h.Z1-.3f)};for(int k=0;k<4;k++){var p=c[k]+Vector3.up*top;B(Part.Metal).Rod(p,p+Vector3.up*3,.04f,.03f,8);var q=c[(k+2)%4]+Vector3.up*(top+2.9f);p+=Vector3.up*2.9f;if(k<2)for(int i=1;i<12;i++){float t=i/12f;var at=p*(1-t)+q*t-Vector3.up*(4*t*(1-t)*.6f);B(Part.Lamp).Box(at.x-.04f,at.x+.04f,at.y-.05f,at.y+.05f,at.z-.04f,at.z+.04f,true);}}
                    return;
                }
            }
            B(Part.Yard).Quad(new Vector3(h.X0,top,h.Z0),new Vector3(h.X0,top,h.Z1),new Vector3(h.X1,top,h.Z1),new Vector3(h.X1,top,h.Z0),Vector3.up);const float wall=.22f,curb=.95f;var rim=B(Part.Wall);
            rim.Box(h.X0,h.X1,top-.1f,top+curb,h.Z0,h.Z0+wall);rim.Box(h.X0,h.X1,top-.1f,top+curb,h.Z1-wall,h.Z1);rim.Box(h.X0,h.X0+wall,top-.1f,top+curb,h.Z0+wall,h.Z1-wall);rim.Box(h.X1-wall,h.X1,top-.1f,top+curb,h.Z0+wall,h.Z1-wall);
            for(int k=0;k<4+dice.Index(4);k++){float x=dice.Range(h.X0+1.5f,h.X1-1.5f),z=dice.Range(h.Z0+1.5f,h.Z1-1.5f);B(Part.Metal).Box(x-.55f,x+.55f,top,top+1.2f,z-.3f,z+.3f);}
            if(h.Floors>2){float x=(h.X0+h.X1)*.5f,z=(h.Z0+h.Z1)*.5f;B(Part.Wall).Box(x-2.4f,x+2.4f,top,top+2.8f,z-2.1f,z+2.1f);}
        }
        // From far away: the picture of a like shop, repeated along the back wall. The hall itself covers it near the eye.
        private static void FarHall(ShopSpace m,MapBuilder shop)
        {
            const float g=.03f;int fit=LikeOf(m.Fit),n=Math.Max(1,(int)Math.Round((m.Hi-m.Lo)/5.5f));float y0=Base+.02f+m.Hall.Y-g*.6f,y1=y0+m.Hall.Tall+g*1.2f,deep=m.Depth+g,cu=fit%4/4f+.004f,cv=1-(fit/4+1)/4f+.004f,w=(m.Hi-m.Lo)/n;var front=MapBuilder.Normal(m.Side);var right=m.Side<2?Vector3.forward:Vector3.right;bool turned=m.Side==0||m.Side==3;
            Vector3 V(float d,float a,float y)=>On(m.Side,m.Inner,a,-d,y);Vector3 T(float u,float v)=>new Vector3(cu+(turned?1-u:u)*.242f,cv+v*.242f,0);
            for(int i=0;i<n;i++){float a=m.Lo+i*w,b=a+w;shop.Quad(V(deep,a,y0),V(deep,a,y1),V(deep,b,y1),V(deep,b,y0),front,T(.12f,.10f),T(.12f,.82f),T(.88f,.82f),T(.88f,.10f));}
            foreach(int e in new[]{0,1}){float a=e==0?m.Lo-g:m.Hi+g;shop.Quad(V(0,a,y0),V(0,a,y1),V(deep,a,y1),V(deep,a,y0),e==0?right:right*-1,T(.02f,.10f),T(.02f,.82f),T(.16f,.82f),T(.16f,.10f));}
            // Floor and ceiling leave out the stairs.
            float s0=ShopRooms.StairFrom-g,s1=ShopRooms.StairFrom+ShopRooms.StairLong+g,cut=ShopRooms.StairWide+g,full=m.Hi-m.Lo;
            foreach(bool up in new[]{false,true})
            {
                bool open=up?m.Hall.Up:m.Hall.Down;float y=up?y1:y0;void Part(float x0,float x1,float z0,float z1){float a=turned?m.Hi-x1:m.Lo+x0,b=turned?m.Hi-x0:m.Lo+x1;var way=up?Vector3.down:Vector3.up;float v0=up?.94f:.01f,v1=up?.86f:.09f;shop.Quad(V(z0,a,y),V(z1,a,y),V(z1,b,y),V(z0,b,y),way,T(.1f,v0),T(.1f,v1),T(.9f,v1),T(.9f,v0));}
                if(!open)Part(0,full,0,deep);else{Part(cut,full,0,deep);Part(0,cut,0,s0);Part(0,cut,s1,deep);}
            }
        }
        // The picture of Shop.png that comes nearest to a hall.
        private static int LikeOf(ShopRooms.Fit fit)
        {
            switch(fit)
            {
                case ShopRooms.Fit.Market:case ShopRooms.Fit.Hyper:return 8;case ShopRooms.Fit.Burger:case ShopRooms.Fit.BurgerUp:case ShopRooms.Fit.FoodCourt:case ShopRooms.Fit.Kitchen:case ShopRooms.Fit.Korean:return 3;case ShopRooms.Fit.Coffee:case ShopRooms.Fit.CoffeeUp:return 1;
                case ShopRooms.Fit.BookCafe:case ShopRooms.Fit.BookUp:case ShopRooms.Fit.School:case ShopRooms.Fit.Campus:return 2;case ShopRooms.Fit.Fashion:case ShopRooms.Fit.FashionUp:return 5;case ShopRooms.Fit.Clinic:return 7;case ShopRooms.Fit.Bank:case ShopRooms.Fit.Police:case ShopRooms.Fit.ClassRoom:case ShopRooms.Fit.Lecture:return 4;default:return 15;
            }
        }
    }
}
