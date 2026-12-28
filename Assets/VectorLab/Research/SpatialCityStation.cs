using System;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The petrol stations: where they lie, their ways in and out over a lowered kerb, their pumps and
    // the workshop beside each. All are the same; the first one gives the numbers, the others are moved.
    public static class SpatialCityStation
    {
        // The first one of the town lies west of the street on the line 10, between the lines 2 and 4;
        // in Seoul all of them take the place of houses.
        public static int Column=>SpatialCity.Seoul?-1:9;
        public const int Row=2;
        // Its kerb, from which all numbers here are taken.
        public const double EdgeX=294.75-3.9;
        // One of them, by how far it lies from the first, with the width of the pavement in front of it.
        public readonly struct Site
        {
            public readonly double DX,DZ,Walk;public Site(double dx,double dz,double walk){DX=dx;DZ=dz;Walk=walk;}
            public double Edge=>EdgeX+DX;
            public double Middle=>MiddleZ+DZ;
            public Vector3 Move(float x,float y,float z)=>new Vector3(x+(float)DX,y,z+(float)DZ);
            // The ground it covers behind the pavement.
            public float X0=>252+(float)DX;
            public float X1=>(float)(Edge-Walk);
            public float Z0=>(float)Middle-17.7f;
            public float Z1=>(float)Middle+17.7f;
        }
        // The offices in the south east, the homes in the west, the centre in the north, the offices in the north east.
        private static Site[] Lie()
        {
            // By the street in the east and the middle.
            Site At(int road,double middle,double walk)=>new Site(SpatialCity.RoadX[road]-SpatialCity.Half(SpatialCity.KindX(road))-EdgeX,middle-MiddleZ,walk);
            return SpatialCity.Seoul?new[]{At(8,-112,SpatialCity.PavementWidth),At(2,-112,SpatialCity.NarrowPavement),At(10,-21,SpatialCity.PavementWidth),At(10,348,SpatialCity.PavementWidth),
                    At(19,168,SpatialCity.PavementWidth),At(15,-18,SpatialCity.NarrowPavement),At(20,-295,SpatialCity.PavementWidth),At(19,348,SpatialCity.PavementWidth),
                    At(23,-107,SpatialCity.PavementWidth),At(28,40,SpatialCity.PavementWidth)}:
                new[]{new Site(0,0,SpatialCity.PavementWidth),
                    new Site(SpatialCity.RoadX[5]-SpatialCity.RoadX[10],0,SpatialCity.NarrowPavement),
                    new Site(SpatialCity.RoadX[9]-SpatialCity.RoadX[10],159,SpatialCity.PavementWidth),
                    new Site(0,279,SpatialCity.PavementWidth)};
        }
        public static Site[] Sites{get;private set;}=Lie();
        internal static void Relay(){Sites=Lie();Drives=AllWays();Pumps=Place();yards=null;}
        // Which one a place belongs to, with some room around it; -1 for none.
        public static int Of(double x,double z,double room=0)
        {
            for(int i=0;i<Sites.Length;i++){var s=Sites[i];if(x>s.X0-room&&x<s.Edge+room&&z>s.Z0-room&&z<s.Z1+room)return i;}
            return SpatialCityParking.Of(x,z,room)>=0?Sites.Length:-1;
        }
        // Every way over the pavement: those of the stations and those of the car parks.
        public readonly struct Drive{public readonly double Edge,Z,Walk;public Drive(double edge,double z,double walk){Edge=edge;Z=z;Walk=walk;}}
        public static Drive[] Drives{get;private set;}=AllWays();
        private static Drive[] AllWays()
        {
            var list=new List<Drive>();foreach(var s in Sites)foreach(double off in new[]{12.0,-12.0})list.Add(new Drive(s.Edge,MiddleZ+off+s.DZ,s.Walk));
            foreach(var s in SpatialCityParking.Sites)foreach(double e in new[]{1.0,-1.0})list.Add(new Drive(s.Edge,s.Middle+e*s.Way,s.Walk));
            foreach(var s in SpatialCityVenues.All)if(s.Lot)foreach(float e in new[]{SpatialCityVenues.LaneSide,-SpatialCityVenues.LaneSide})list.Add(new Drive(s.Kerb,s.OnLot(0,e).z,s.Walk));return list.ToArray();
        }
        // Where a car stands in the workshop, with its nose to the west.
        public const float ShopX=255.6f,ShopZ=(float)MiddleZ+12;
        public static Vector3 Workshop(int site)=>Sites[site].Move(ShopX,0,ShopZ);
        // The middle of the workshop that somebody is in.
        public static bool InWorkshop(Vector3 at,out Vector3 middle)
        {
            for(int i=0;i<Sites.Length;i++){middle=Sites[i].Move(256.4f,0,ShopZ);if(Math.Abs(at.x-middle.x)<4.2f&&Math.Abs(at.z-middle.z)<3.6f&&at.y>-1&&at.y<3)return true;}
            middle=at;return false;
        }
        // Height of the islands of the pumps.
        public const float Island=.16f;
        public const double MiddleZ=-39,HalfWay=3.4,Lip=.02;
        // Drivers come from the north, on their right.
        public static readonly double[] Ways={MiddleZ+12,MiddleZ-12};
        // Four at each.
        public const int Each=4;
        public static Vector3[] Pumps{get;private set;}=Place();
        private static Vector3[] Place()
        {
            var list=new List<Vector3>();foreach(var s in Sites)foreach(float x in new[]{274,267.4f})foreach(float z in new[]{4.5f,-4.5f})list.Add(s.Move(x,0,(float)MiddleZ+z));
            return list.ToArray();
        }
        // How much of the lowered kerb there is at a place, 0 to 1, over the whole pavement.
        public static double Way(double x,double z)
        {
            double most=0;foreach(var s in Drives)if(x>=s.Edge-s.Walk&&x<=s.Edge+.6)most=Math.Max(most,Math.Min(1,Math.Max(0,HalfWay+.9-Math.Abs(z-s.Z))/.9));
            return most;
        }
        // Where cars turn in and out: the ways, and the first metres of the yard behind them. Who walks round a waiting car there must still be seen.
        public static bool Driven(double x,double z){foreach(var s in Drives)if(x>=s.Edge-s.Walk-5&&x<=s.Edge+.6&&Math.Abs(z-s.Z)<HalfWay+.9)return true;return false;}
        // Height of the pavement there, given what it would be.
        public static double Lowered(double x,double z,double height)
        {
            double k=Way(x,z);if(k<=0)return height;
            var here=Drives[0];foreach(var s in Drives)if(x>=s.Edge-s.Walk&&x<=s.Edge+.6&&Math.Abs(z-s.Z)<HalfWay+1)here=s;
            double up=Math.Max(0,Math.Min(1,(here.Edge-x)/here.Walk)),low=height/SpatialCity.CurbHeight*Lip+(SpatialCity.CurbHeight-Lip)*up;return height+(low-height)*k;
        }
        // For checks and pictures: from the street in the south, heading north, to the pump on the left of the car.
        public static float Look=7.4f;
        public const float StartX=296.7f,StartZ=(float)MiddleZ-33,BayX=269.95f,StopZ=(float)MiddleZ+6.35f,WayZ=(float)MiddleZ-12;
        private static readonly Vector3[] Path={new Vector3(StartX,0,StartZ),new Vector3(StartX,0,WayZ),new Vector3(BayX,0,WayZ),new Vector3(BayX,0,(float)MiddleZ+16)};
        public static void DriveIn(Vector3 center,Vector3 heading,float speed,out float gas,out float brake,out float steer,out bool there)
        {
            // Towards the place some metres on along the way.
            float best=float.MaxValue,along=0,sum=0;for(int i=0;i+1<Path.Length;i++)
            {
                var way=Path[i+1]-Path[i];float l=way.magnitude,t=Math.Max(0,Math.Min(l,Vector3.Dot(center-Path[i],way/l)));var gap=center-(Path[i]+way/l*t);gap.y=0;
                if(gap.magnitude<best){best=gap.magnitude;along=sum+t;}sum+=l;
            }
            float want=along+(center.x<BayX+.9f&&heading.z>.85f?4:Look);var to=Path[Path.Length-1];for(int i=0;i+1<Path.Length;i++){var way=Path[i+1]-Path[i];float l=way.magnitude;if(want<=l){to=Path[i]+way/l*want;break;}want-=l;}
            to-=center;to.y=0;heading.y=0;steer=(float)Math.Atan2(heading.z*to.x-heading.x*to.z,heading.x*to.x+heading.z*to.z)*2.4f;steer=Math.Max(-1,Math.Min(1,steer));
            float left=center.x>BayX+3?99:StopZ-center.z,pace=Math.Min(3.2f,(float)Math.Sqrt(Math.Max(0,left)*2*.9f));there=left<.12f&&Math.Abs(speed)<.05f;
            gas=speed<pace-.3f?.3f:0;brake=left<.12f?.6f:speed>pace+.15f?.25f:0;
        }
        // Before the doors through which cars drive into a house, as far as the kerb.
        private static List<(double X0,double X1,double Z0,double Z1)> yards;
        private static List<(double X0,double X1,double Z0,double Z1)> Yards()
        {
            var list=new List<(double,double,double,double)>();foreach(var v in SpatialCityVenues.All)foreach(var g in v.Design.Doors)
            {
                if(g.Glass)continue;var a=v.At(g.X-g.Half,0);var b=v.At(g.X+g.Half,-v.Design.Setback-(float)SpatialCity.PavementWidth-1.2f);list.Add((Math.Min(a.x,b.x)-1.2,Math.Max(a.x,b.x)+1.2,Math.Min(a.z,b.z)-1.2,Math.Max(a.z,b.z)+1.2));
            }
            return list;
        }
        // Nothing may stand in the way of cars.
        public static bool Clear(double x,double z)
        {foreach(var y in Volatile.Read(ref yards)??TownLock.Once(ref yards,Yards))if(x>y.X0&&x<y.X1&&z>y.Z0&&z<y.Z1)return true;foreach(var s in Drives)if(x>=s.Edge-s.Walk-1&&x<=s.Edge+1&&Math.Abs(z-s.Z)<HalfWay+11.2)return true;return false;}
        // A way in or out within reach of a place at the kerb.
        public static bool Beside(double x,double z,double reach)
        {foreach(var s in Drives)if(x>s.Edge-s.Walk-1-reach&&x<s.Edge+1+reach&&Math.Abs(z-s.Z)<HalfWay+1+reach)return true;return false;}
    }

    public static partial class SpatialCityScenery
    {
        // How many things there were before something else was built.
        private readonly struct Before
        {
            public readonly int Bits,Poles,Bars,Hips,Sheets,Pools,Bushes,Things;
            public Before(bool now){Bits=bits.Count;Poles=poles.Count;Bars=bars.Count;Hips=hips.Count;Sheets=sheets.Count;Pools=pools.Count;Bushes=bushes.Count;Things=things.Count;}
        }
        // Takes away what was built since then on a piece of ground (its floor stays if "ground" is set), and shortens what reaches onto it.
        private static void Vacate(float x0,float x1,float z0,float z1,Before since,bool ground=false)
        {
            // The largest rest of a rectangle beside that ground, false when nothing worth keeping is left.
            bool Cut(ref float a,ref float b,ref float c,ref float d,float least)
            {
                if(b<=x0||a>=x1||d<=z0||c>=z1)return true;
                float west=x0-a,east=b-x1,south=z0-c,north=d-z1,most=Math.Max(Math.Max(west*(d-c),east*(d-c)),Math.Max(south*(b-a),north*(b-a)));if(most<=0)return false;
                if(west>0&&west*(d-c)==most)b=x0;else if(east>0&&east*(d-c)==most)a=x1;else if(south>0&&south*(b-a)==most)d=z0;else c=z1;
                return b-a>=least&&d-c>=least;
            }
            bool In(float x,float z,float r)=>x+r>x0&&x-r<x1&&z+r>z0&&z-r<z1;
            for(int i=houses.Count-1;i>=0;i--){var h=houses[i];if(!Cut(ref h.X0,ref h.X1,ref h.Z0,ref h.Z1,7))houses.RemoveAt(i);}
            trees.RemoveAll(t=>In(t.Foot.x,t.Foot.z,1));
            for(int i=bits.Count-1;i>=since.Bits;i--)
            {
                var (at,size,part)=bits[i];float a=at.x-size.x*.5f,b=at.x+size.x*.5f,c=at.z-size.z*.5f,d=at.z+size.z*.5f;if(!Cut(ref a,ref b,ref c,ref d,.02f)){bits.RemoveAt(i);continue;}
                bits[i]=(new Vector3((a+b)*.5f,at.y,(c+d)*.5f),new Vector3(b-a,size.y,d-c),part);
            }
            for(int i=poles.Count-1;i>=since.Poles;i--)
            {
                var p=poles[i];float a=p.Min.x,b=p.Max.x,c=p.Min.z,d=p.Max.z;if(!(b>x0&&a<x1&&d>z0&&c<z1))continue;
                if(Cut(ref a,ref b,ref c,ref d,.02f))poles[i]=new StaticBoxContact(new Vector3(a,p.Min.y,c),new Vector3(b,p.Max.y,d));
                // Buried: poles that can break are known by their number.
                else poles[i]=new StaticBoxContact(new Vector3(p.Min.x,-6,p.Min.z),new Vector3(p.Max.x,-5.9f,p.Max.z));
            }
            foreach(var l in lanterns)if(In(l.Foot.x,l.Foot.z,.2f))throw new InvalidOperationException("A lamp in the way of a station");
            if(!ground)for(int i=sheets.Count-1;i>=since.Sheets;i--){var s=sheets[i];float a=s.X0,b=s.X1,c=s.Z0,d=s.Z1;if(Cut(ref a,ref b,ref c,ref d,.05f))sheets[i]=(a,b,c,d,s.Y,s.Part);else sheets.RemoveAt(i);}
            for(int i=hips.Count-1;i>=since.Hips;i--){var s=hips[i];if(s.X1>x0&&s.X0<x1&&s.Z1>z0&&s.Z0<z1)hips.RemoveAt(i);}
            for(int i=bars.Count-1;i>=since.Bars;i--)if(In(bars[i].A.x,bars[i].A.z,.1f)||In(bars[i].B.x,bars[i].B.z,.1f))bars.RemoveAt(i);
            for(int i=pools.Count-1;i>=since.Pools;i--)if(In(pools[i].X,pools[i].Z,pools[i].R))pools.RemoveAt(i);
            for(int i=bushes.Count-1;i>=since.Bushes;i--)if(In(bushes[i].Center.x,bushes[i].Center.z,.3f))bushes.RemoveAt(i);
            for(int i=things.Count-1;i>=since.Things;i--)if(In(things[i].At.x,things[i].At.z,.5f))things.RemoveAt(i);
        }
        // The stations that take the place of what a block would have there.
        private static void Stations(SpatialCity.Block b,Before since)
        {
            for(int k=SpatialCityStation.Column<0?0:1;k<SpatialCityStation.Sites.Length;k++)
            {
                var s=SpatialCityStation.Sites[k];float mx=(s.X0+s.X1)*.5f,mz=(s.Z0+s.Z1)*.5f;if(mx<b.X0||mx>b.X1||mz<b.Z0||mz>b.Z1)continue;
                if(s.X0<b.X0+b.Walk||s.Z0<b.Z0+b.Walk||s.Z1>b.Z1-b.Walk||Math.Abs(b.X1-s.Edge)>.01)throw new InvalidOperationException("No room for station "+k);
                Vacate(s.X0-.2f,(float)b.X1,s.Z0-.2f,s.Z1+.2f,since);Station(s);
            }
        }
        private static void Station(SpatialCityStation.Site site)
        {
            // Built where the first one lies, then moved.
            var from=new Before(true);StationHere((float)site.Walk);if(site.DX==0&&site.DZ==0)return;
            var by=site.Move(0,0,0);
            for(int i=from.Bits;i<bits.Count;i++)bits[i]=(bits[i].Center+by,bits[i].Size,bits[i].Part);
            for(int i=from.Poles;i<poles.Count;i++)poles[i]=new StaticBoxContact(poles[i].Min+by,poles[i].Max+by);
            for(int i=from.Bars;i<bars.Count;i++){var r=bars[i];bars[i]=(r.A+by,r.B+by,r.Ra,r.Rb,r.Part,r.Sides);}
            for(int i=from.Sheets;i<sheets.Count;i++){var r=sheets[i];sheets[i]=(r.X0+by.x,r.X1+by.x,r.Z0+by.z,r.Z1+by.z,r.Y,r.Part);}
            for(int i=from.Bushes;i<bushes.Count;i++)bushes[i]=(bushes[i].Center+by,bushes[i].R);
        }
        private static void StationHere(float walk)
        {
            float mz=(float)SpatialCityStation.MiddleZ,x1=(float)SpatialCityStation.EdgeX-walk;const float x0=252;
            sheets.Add((x0,x1,mz-17.5f,mz+17.5f,Base+.008f,Part.Road));
            // Concrete under the roof.
            sheets.Add((261,280,mz-10.5f,mz+10.5f,Base+.014f,Part.Yard));
            // Low walls towards the neighbours, a hedge at the street between the two ways.
            Slab(x0-.2f,x0,0,1.7f,mz-17.5f,mz+17.5f,Part.Wall,true);Slab(x0,x1-1,0,1.7f,mz-17.7f,mz-17.5f,Part.Wall,true);Slab(x0,x1-1,0,1.7f,mz+17.5f,mz+17.7f,Part.Wall,true);
            float wa=(float)SpatialCityStation.Ways[1]+4.6f,wb=(float)SpatialCityStation.Ways[0]-4.6f;
            Slab(x1-1.5f,x1-.3f,0,.35f,wa,wb,Part.Curb,true);sheets.Add((x1-1.4f,x1-.4f,wa+.1f,wb-.1f,Base+.36f,Part.Grass));for(float z=wa+.7f;z<wb-.4f;z+=.85f)bushes.Add((new Vector3(x1-.9f,Base+.62f,z),.46f));
            // The roof on four columns, lamps in its underside.
            foreach(float x in new[]{274f,267.4f})
            {
                Slab(x-.55f,x+.55f,0,.16f,mz-7.4f,mz+7.4f,Part.Curb,true);
                foreach(float s in new[]{-1f,1f})
                {
                    Slab(x-.19f,x+.19f,.16f,5.1f,mz+s*1.6f-.19f,mz+s*1.6f+.19f,Part.Trim,true);
                    // Hoops keep bumpers off the pumps.
                    foreach(float w in new[]{-.42f,.42f})bars.Add((new Vector3(x+w,Base+.1f,mz+s*7.1f),new Vector3(x+w,Base+.95f,mz+s*7.1f),.045f,.045f,Part.Metal,10));
                    bars.Add((new Vector3(x-.42f,Base+.95f,mz+s*7.1f),new Vector3(x+.42f,Base+.95f,mz+s*7.1f),.045f,.045f,Part.Metal,10));poles.Add(new StaticBoxContact(new Vector3(x-.47f,-.5f,mz+s*7.1f-.05f),new Vector3(x+.47f,Base+1,mz+s*7.1f+.05f)));
                }
                for(float z=mz-7.5f;z<mz+8;z+=5)foreach(float w in new[]{-1.9f,1.9f})bits.Add((new Vector3(x+w,Base+5.07f,z),new Vector3(.62f,.05f,1.25f),Part.Lamp));
            }
            Slab(261,280.4f,5.1f,5.35f,mz-10.5f,mz+10.5f,Part.Trim,false);
            void Band(float a,float b,float c,float d){Slab(a,b,5.0f,5.95f,c,d,Part.Trim,false);Slab(a-.02f,b+.02f,5.18f,5.42f,c-.02f,d+.02f,Part.Red,false);}
            Band(260.9f,261.1f,mz-10.6f,mz+10.6f);Band(280.3f,280.5f,mz-10.6f,mz+10.6f);Band(261.1f,280.3f,mz-10.6f,mz-10.4f);Band(261.1f,280.3f,mz+10.4f,mz+10.6f);
            // The pumps themselves are drawn by CityView.
            for(int i=0;i<SpatialCityStation.Each;i++){var p=SpatialCityStation.Pumps[i]-SpatialCityStation.Sites[0].Move(0,0,0);poles.Add(new StaticBoxContact(new Vector3(p.x-.31f,-.5f,p.z-.6f),new Vector3(p.x+.31f,Base+2.3f,p.z+.6f)));}
            Workshop(mz);
            // Shop with a glass front.
            Slab(253,258.6f,0,3.5f,mz-7,mz+7,Part.Trim,true);Slab(258.6f,258.68f,.12f,2.75f,mz-6.4f,mz+6.4f,Part.Glass,false);
            for(float z=mz-6.4f;z<mz+6.5f;z+=1.6f)Slab(258.6f,258.74f,0,2.8f,z-.035f,z+.035f,Part.Metal,false);
            Slab(258.6f,259.7f,2.85f,3.3f,mz-6.9f,mz+6.9f,Part.Red,false);for(float z=mz-5.5f;z<mz+6;z+=2.75f)bits.Add((new Vector3(259.2f,Base+2.83f,z),new Vector3(.4f,.03f,1.1f),Part.Lamp));
            Prices(x1-4.4f,mz+16.2f);
        }
        // Beside the shop: a hall open to the street, straight ahead of the way in, where cars are mended.
        public const float HallHigh=Base+4.1f;
        internal const int Mechanic=11;
        // Somebody works in every hall, before the bench.
        private static void Mechanics(){foreach(var s in SpatialCityStation.Sites)guests.Add(new Guest(s.Move(SpatialCityStation.ShopX-2.15f,Base+.02f,SpatialCityStation.ShopZ-1.7f),.35,Mechanic,TownPeople.Kind.Waiting,true));}
        private static void Workshop(float mz)
        {
            const float x0=252.2f,x1=260.6f,high=4.1f;float z0=mz+8.4f,z1=mz+15.6f;
            Slab(x0,x0+.2f,0,high,z0,z1,Part.Trim,true);Slab(x0,x1,0,high,z0,z0+.2f,Part.Trim,true);Slab(x0,x1,0,high,z1-.2f,z1,Part.Trim,true);
            Slab(x0-.1f,x1+.25f,high,high+.22f,z0-.1f,z1+.1f,Part.Trim,false);Slab(x1+.02f,x1+.3f,high-.75f,high+.3f,z0-.12f,z1+.12f,Part.Red,false);
            sheets.Add((x0+.2f,x1,z0+.2f,z1-.2f,Base+.016f,Part.Yard));foreach(float z in new[]{z0+.24f,z1-.32f})sheets.Add((x0+.3f,x1+1.4f,z,z+.08f,Base+.02f,Part.LineYellow));
            // The rolled up door, lamps along the ceiling, a bench with tools, shelves, a stack of tyres and the two posts of the lift.
            bars.Add((new Vector3(x1-.3f,Base+high-.35f,z0+.2f),new Vector3(x1-.3f,Base+high-.35f,z1-.2f),.24f,.24f,Part.Metal,12));
            foreach(float x in new[]{x0+2,x0+5.6f})foreach(float z in new[]{z0+1.5f,z1-1.5f})bits.Add((new Vector3(x,Base+high-.05f,z),new Vector3(1.3f,.05f,.16f),Part.Lamp));
            Slab(x0+.2f,x0+.8f,.82f,.9f,z0+1,z1-2.6f,Part.Wood,false);foreach(float z in new[]{z0+1.1f,z1-2.7f})Slab(x0+.25f,x0+.75f,0,.82f,z-.04f,z+.04f,Part.Metal,false);
            Slab(x0+.2f,x0+.26f,1.25f,2.35f,z0+1,z1-2.6f,Part.Dark,false);for(int k=0;k<9;k++)Slab(x0+.26f,x0+.29f,1.45f+(k%3)*.25f,1.65f+(k%3)*.25f,z0+1.3f+k*.31f,z0+1.36f+k*.31f,Part.Metal,false);
            Slab(x0+.3f,x0+.75f,.9f,1.12f,z0+1.4f,z0+2,Part.Red,false);
            for(int k=0;k<4;k++)bars.Add((new Vector3(x0+.62f,Base+k*.2f,z1-.75f),new Vector3(x0+.62f,Base+k*.2f+.19f,z1-.75f),.33f,.33f,Part.Dark,16));
            foreach(float z in new[]{z0+.55f,z1-.55f}){Slab(SpatialCityStation.ShopX-.16f,SpatialCityStation.ShopX+.16f,0,3.2f,z-.14f,z+.14f,Part.Red,true);Slab(SpatialCityStation.ShopX-.22f,SpatialCityStation.ShopX+.22f,0,.05f,z-.22f,z+.22f,Part.Metal,false);}
        }
        // Lit figures of seven strokes. Way points to the right as they are read.
        private static void Digits(string text,Vector3 middle,Vector3 way,float tall)=>Figures(text,tall,.82f,(x,y,w,h)=>bits.Add((middle+way*x+Vector3.up*y,new Vector3(Math.Abs(way.x)*w+.006f,h,Math.Abs(way.z)*w+.006f),Part.Lamp)));
        // The strokes from the middle of the text: x, y, width, height.
        public static void Figures(string text,float tall,float spacing,Action<float,float,float,float> Stroke)
        {
            float wide=tall*.55f,step=tall*spacing,at=0;foreach(char c in text)at+=c=='.'||c==','?step*.4f:step;at=-at*.5f;float t=tall*.13f;
            foreach(char c in text)
            {
                if(c==' '){at+=step;continue;}if(c=='.'||c==','){Stroke(at+step*.2f,-tall*.5f,t,t);at+=step*.4f;continue;}
                int on=new[]{0x3F,0x06,0x5B,0x4F,0x66,0x6D,0x7D,0x07,0x7F,0x6F,0x73,0x71}[c=='P'?10:c=='F'?11:c-'0'];float m=at+step*.5f,h=wide*.5f,q=tall*.25f;at+=step;
                if((on&1)!=0)Stroke(m,q*2,wide,t);if((on&2)!=0)Stroke(m+h,q,t,q*2);if((on&4)!=0)Stroke(m+h,-q,t,q*2);if((on&8)!=0)Stroke(m,-q*2,wide,t);if((on&16)!=0)Stroke(m-h,-q,t,q*2);if((on&32)!=0)Stroke(m-h,q,t,q*2);if((on&64)!=0)Stroke(m,0,wide,t);
            }
        }
        // Price board, read from both directions of the street.
        private static void Prices(float x,float z)
        {
            Slab(x-1.05f,x+1.05f,0,5.4f,z-.16f,z+.16f,Part.Trim,true);Slab(x-1.07f,x+1.07f,4.5f,5.42f,z-.18f,z+.18f,Part.Red,false);
            string[] rows={FuelVisit.Price.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture),"1,558","1,945"};
            for(int k=0;k<rows.Length;k++)
            {
                float y=3.85f-k*1.0f;Slab(x-.95f,x+.95f,y-.38f,y+.38f,z-.175f,z+.175f,Part.Dark,false);
                foreach(float s in new[]{-1f,1f})Digits(rows[k],new Vector3(x,Base+y,z+s*.18f),new Vector3(-s,0,0),.5f);
            }
        }
    }
}
