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
            // Keep the turning aprons clear. Short white corners mark the three
            // vehicle bays, yellow hatching keeps feet clear of island ends.
            foreach(float lane in new[]{264.1f,270.7f,277.3f})
            foreach(float sign in new[]{-1f,1f})
            foreach(float side in new[]{-1f,1f})
            {
                float edge=lane+side*1.52f,end=mz+sign*7.55f;
                sheets.Add((edge-.05f,edge+.05f,end-1.05f,end+1.05f,Base+.024f,Part.LineWhite));
                sheets.Add((edge-.34f-side*.29f,edge+.34f-side*.29f,end-.05f,end+.05f,Base+.024f,Part.LineWhite));
            }
            // Low walls towards the neighbours, a hedge at the street between the two ways.
            Slab(x0-.2f,x0,0,1.7f,mz-17.5f,mz+17.5f,Part.Wall,true);Slab(x0,x1-1,0,1.7f,mz-17.7f,mz-17.5f,Part.Wall,true);Slab(x0,x1-1,0,1.7f,mz+17.5f,mz+17.7f,Part.Wall,true);
            float wa=(float)SpatialCityStation.Ways[1]+4.6f,wb=(float)SpatialCityStation.Ways[0]-4.6f;
            Slab(x1-1.5f,x1-.3f,0,.35f,wa,wb,Part.Curb,true);sheets.Add((x1-1.4f,x1-.4f,wa+.1f,wb-.1f,Base+.36f,Part.Grass));for(float z=wa+.7f;z<wb-.4f;z+=.85f)bushes.Add((new Vector3(x1-.9f,Base+.62f,z),.46f));
            // The roof on four columns, lamps in its underside.
            foreach(float x in new[]{274f,267.4f})
            {
                Slab(x-.55f,x+.55f,0,.16f,mz-7.4f,mz+7.4f,Part.Curb,true);
                foreach(float side in new[]{-1f,1f})
                {
                    float edge=x+side*.58f;
                    sheets.Add((edge-.045f,edge+.045f,mz-7.45f,mz+7.45f,Base+.026f,Part.LineYellow));
                }
                foreach(float s in new[]{-1f,1f})
                {
                    float nozzle=mz+s*4.5f;
                    int number=(x>270?1:3)+(s<0?1:0);
                    // Suspended identification panels, readable on either approach.
                    foreach(float offset in new[]{-.52f,.52f})
                        Slab(x+offset-.035f,x+offset+.035f,4.38f,5.1f,nozzle-.04f,nozzle+.04f,Part.Metal,false);
                    Slab(x-.75f,x+.75f,3.32f,4.42f,nozzle-.09f,nozzle+.09f,Part.Dark,false);
                    Slab(x-.76f,x+.76f,3.31f,3.43f,nozzle-.10f,nozzle+.10f,Part.Red,false);
                    foreach(float face in new[]{-1f,1f})
                        Digits(number.ToString(),new Vector3(x,Base+3.92f,nozzle+face*.105f),new Vector3(-face,0,0),.62f);
                    for(int k=0;k<4;k++)
                    {
                        float stripe=mz+s*(7.65f+k*.32f);
                        sheets.Add((x-.57f+k*.10f,x+.57f-k*.10f,stripe-.075f,stripe+.075f,Base+.026f,Part.LineYellow));
                    }
                    Slab(x-.19f,x+.19f,.16f,5.1f,mz+s*1.6f-.19f,mz+s*1.6f+.19f,Part.Trim,true);
                    float post=mz+s*1.6f;
                    Slab(x-.21f,x+.21f,.16f,1.1f,post-.21f,post+.21f,Part.Dark,false);
                    Slab(x-.202f,x+.202f,2.3f,2.55f,post-.202f,post+.202f,Part.Red,false);
                    Slab(x-.203f,x+.203f,2.55f,2.62f,post-.203f,post+.203f,Part.Lamp,false);
                    // Hoops keep bumpers off the pumps.
                    foreach(float w in new[]{-.42f,.42f})bars.Add((new Vector3(x+w,Base+.1f,mz+s*7.1f),new Vector3(x+w,Base+.95f,mz+s*7.1f),.045f,.045f,Part.Metal,10));
                    bars.Add((new Vector3(x-.42f,Base+.95f,mz+s*7.1f),new Vector3(x+.42f,Base+.95f,mz+s*7.1f),.045f,.045f,Part.Metal,10));poles.Add(new StaticBoxContact(new Vector3(x-.47f,-.5f,mz+s*7.1f-.05f),new Vector3(x+.47f,Base+1,mz+s*7.1f+.05f)));
                }
                for(float z=mz-7.5f;z<mz+8;z+=5)foreach(float w in new[]{-1.9f,1.9f})bits.Add((new Vector3(x+w,Base+5.07f,z),new Vector3(.62f,.05f,1.25f),Part.Lamp));
            }
            Slab(261,280.4f,5.1f,5.35f,mz-10.5f,mz+10.5f,Part.Trim,false);
            void Band(float a,float b,float c,float d)
            {
                Slab(a,b,5,5.95f,c,d,Part.Dark,false);
                Slab(a-.03f,b+.03f,5.22f,5.72f,c-.03f,d+.03f,Part.Red,false);
                Slab(a-.02f,b+.02f,5.10f,5.17f,c-.02f,d+.02f,Part.Lamp,false);
                Slab(a-.04f,b+.04f,5.89f,6.01f,c-.04f,d+.04f,Part.Trim,false);
            }
            Band(260.9f,261.1f,mz-10.6f,mz+10.6f);Band(280.3f,280.5f,mz-10.6f,mz+10.6f);Band(261.1f,280.3f,mz-10.6f,mz-10.4f);Band(261.1f,280.3f,mz+10.4f,mz+10.6f);
            // The pumps themselves are drawn by CityView.
            for(int i=0;i<SpatialCityStation.Each;i++){var p=SpatialCityStation.Pumps[i]-SpatialCityStation.Sites[0].Move(0,0,0);poles.Add(new StaticBoxContact(new Vector3(p.x-.31f,-.5f,p.z-.6f),new Vector3(p.x+.31f,Base+2.3f,p.z+.6f)));}
            Workshop(mz);
            StationMarket(mz);
            StationBoundary(mz,x1);
            Prices(x1-4.4f,mz+16.2f);
        }
        private static void StationMarket(float m)
        {
            // A recessed display behind the original shop collision plane.
            Slab(253,257.6f,0,3.75f,m-7,m+7,Part.Trim,true);
            Slab(257.6f,258.65f,0,.32f,m-7,m+7,Part.Dark,true);
            Slab(258.63f,258.66f,.32f,2.78f,m-6.4f,m+6.4f,Part.ShopGlass,false);
            poles.Add(new StaticBoxContact(new Vector3(257.6f,Base+.3f,m-7),new Vector3(258.68f,Base+3.75f,m+7)));
            Slab(257.61f,257.65f,.3f,2.75f,m-6.4f,m+6.4f,Part.Dark,false);
            foreach(int side in new[]{-1,1})
            {
                float z=m+side*6.7f;
                Slab(257.6f,258.78f,0,3.55f,z-.3f,z+.3f,Part.Ashlar,false);
                Slab(258.78f,258.82f,.45f,2.56f,z-.04f,z+.04f,Part.Lamp,false);
                float center=m+side*4;
                for(int row=0;row<3;row++)
                {
                    float y=.54f+row*.49f;
                    Slab(257.7f,258.32f,y,y+.06f,center-2.3f,center+2.3f,Part.Wood,false);
                    for(int j=0;j<9;j++)
                    {
                        float item=center-2+j*.5f;
                        int kind=(j*5+row*3+side+1)%7;
                        Part color=kind<2?Part.Red:kind<4?Part.Blue:kind<6?Part.LineWhite:Part.LineYellow;
                        Slab(257.96f,258.26f,y+.06f,y+.27f+kind*.022f,item-.19f,item+.19f,color,false);
                    }
                }
                Slab(257.75f,258.42f,2.64f,2.7f,center-2.28f,center+2.28f,Part.Lamp,false);
                foreach(float y in new[]{.85f,1.50f})
                    Slab(258.66f,258.81f,y,y+.04f,m+side*.13f-.026f,m+side*.13f+.026f,Part.Metal,false);
                Rod(new Vector3(258.8f,Base+.82f,m+side*.13f),new Vector3(258.8f,Base+1.56f,m+side*.13f),.026f,.026f,Part.Metal);
            }
            for(int i=-4;i<=4;i++)
            {
                float z=m+i*1.6f;
                Slab(258.62f,258.74f,0,2.8f,z-.042f,z+.042f,Part.Metal,false);
            }
            Slab(258.67f,258.7f,1.07f,1.13f,m-6.4f,m+6.4f,Part.Red,false);
            Slab(257.6f,259.78f,2.77f,3.8f,m-7.1f,m+7.1f,Part.Dark,false);
            Slab(259.78f,259.82f,2.94f,3.66f,m-7,m+7,Part.Red,false);
            Slab(259.78f,259.84f,2.81f,2.87f,m-7,m+7,Part.Lamp,false);
            Slab(252.9f,259.87f,3.8f,3.91f,m-7.15f,m+7.15f,Part.Metal,false);
            for(int i=-2;i<=2;i++)Slab(259,259.38f,2.73f,2.78f,m+i*2.7f-.63f,m+i*2.7f+.63f,Part.Lamp,false);
            sheets.Add((258.75f,260.6f,m-6.85f,m+6.85f,Base+.023f,Part.Plaza));
            sheets.Add((258.76f,259.82f,m-1.49f,m+1.49f,Base+.033f,Part.Dark));
        }
        private static void StationBoundary(float m,float front)
        {
            foreach(int side in new[]{-1,1})
            {
                float z=m+side*17.38f;
                for(float x=261.8f;x<front-2;x+=5.6f)
                {
                    Slab(x-.12f,x+.12f,.22f,1.86f,z-.12f,z+.12f,Part.Ashlar,false);
                    Slab(x-.16f,x+.16f,1.72f,1.86f,z-.15f,z+.15f,Part.Lamp,false);
                    Slab(x-.18f,x+.18f,1.86f,1.92f,z-.17f,z+.17f,Part.Dark,false);
                }
                // Low illuminated markers stay inside the planted median.
                float cx=front-.89f,cz=m+side*6.7f;
                Slab(cx-.32f,cx+.32f,.34f,1.48f,cz-.16f,cz+.16f,Part.Dark,false);
                Slab(cx-.33f,cx+.33f,1.22f,1.38f,cz-.17f,cz+.17f,side>0?Part.Blue:Part.Red,false);
                Slab(cx-.34f,cx+.34f,1.4f,1.45f,cz-.18f,cz+.18f,Part.Lamp,false);
                for(int i=0;i<7;i++)
                {
                    float a=front-1.45f+i*.23f;
                    sheets.Add((a,a+.13f,m+side*12-2.8f,m+side*12+2.8f,Base+.028f,Part.LineWhite));
                }
            }
            // Covered air and vacuum point on the rear apron, complete with air & vacuum units and night lighting.
            float rear=m-17.16f;
            foreach(float x in new[]{261.45f,266.35f})
                Slab(x-.08f,x+.08f,0,2.57f,rear-.09f,rear+.09f,Part.Metal,true);
            Slab(261.2f,266.6f,2.56f,2.75f,rear-.24f,rear+1.33f,Part.Dark,false);
            Slab(261.2f,266.6f,2.58f,2.71f,rear+1.33f,rear+1.37f,Part.Red,false);
            Slab(261.55f,266.25f,2.52f,2.56f,rear+.72f,rear+.83f,Part.Lamp,false);
            foreach(var (ux,tone) in new[]{(262.85f,Part.Blue),(264.95f,Part.Red)})
            {
                Slab(ux-.36f,ux+.36f,0,1.42f,rear-.04f,rear+.54f,tone,true);
                Slab(ux-.26f,ux+.26f,.92f,1.26f,rear+.54f,rear+.58f,Part.Dark,false);
                Slab(ux-.20f,ux+.20f,1.28f,1.38f,rear+.54f,rear+.58f,Part.Lamp,false);
                bars.Add((new Vector3(ux+.34f,Base+1.15f,rear+.25f),new Vector3(ux+.42f,Base+.45f,rear+.45f),.03f,.03f,Part.Dark,6));
            }
            sheets.Add((261.25f,266.55f,rear-.1f,rear+1.53f,Base+.025f,Part.Yard));
            lanterns.Add(new Lantern(new Vector3(266.5f,Base,m),Vector3.left,4.6f,1.5f));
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
            // Frame the open service door. Keep the lift and mechanic's route clear.
            Slab(x1+.01f,x1+.36f,4.3f,4.46f,z0-.18f,z1+.18f,Part.Dark,false);
            Slab(x1+.12f,x1+.32f,3.28f,3.35f,z0,z1,Part.Lamp,false);
            foreach(int side in new[]{-1,1})
            {
                float z=mz+12+side*3.48f;
                Slab(x1-.12f,x1+.14f,0,3.35f,z-.12f,z+.12f,Part.Dark,false);
                for(int i=0;i<4;i++)
                    Slab(x1+.14f,x1+.16f,.18f+i*.29f,.32f+i*.29f,z-.12f,z+.12f,Part.LineYellow,false);
                float wall=z-side*.10f;
                Slab(x0+.2f,x1-.13f,.05f,.95f,wall-.02f,wall+.02f,Part.Dark,false);
                Slab(x0+.2f,x1-.13f,1,1.13f,wall-.025f,wall+.025f,Part.Red,false);
                for(int k=0;k<4;k++)
                {
                    float beam=x0+1.4f+k*1.92f;
                    Slab(beam-.06f,beam+.06f,1.13f,4.06f,wall-.06f,wall+.06f,Part.Metal,false);
                }
                float rail=mz+12+side*1.12f;
                sheets.Add((253.6f,260.4f,rail-.09f,rail+.09f,Base+.028f,Part.Dark));
                for(int k=0;k<5;k++)
                    sheets.Add((260.9f+k*.85f,261.38f+k*.85f,rail-.055f,rail+.055f,Base+.026f,Part.LineWhite));
            }
            // Drawer units under the worktop, task light, sockets and spanners.
            foreach(float center in new[]{z0+1.68f,z0+3.87f})
            {
                Slab(252.51f,252.96f,.09f,.81f,center-.47f,center+.47f,Part.Red,false);
                for(int i=0;i<4;i++)Slab(252.96f,253,.19f+i*.16f,.22f+i*.16f,center-.37f,center+.37f,Part.Metal,false);
            }
            Slab(252.42f,252.84f,2.36f,2.45f,z0+.93f,z1-2.55f,Part.Dark,false);
            Slab(252.65f,252.81f,2.33f,2.36f,z0+1,z1-2.65f,Part.Lamp,false);
            for(int i=0;i<8;i++)
            {
                float z=z0+1.28f+i*.32f,y=1.45f+(i%3)*.25f;
                Rod(new Vector3(252.51f,Base+y+.20f,z+.03f),new Vector3(252.51f,Base+y+.20f,z+.031f)+Vector3.right*.035f,.059f,.059f,Part.Metal);
                Slab(252.49f,252.54f,y-.04f,y+.05f,z-.012f,z+.073f,i%2==0?Part.Red:Part.Blue,false);
            }
            // Service stock behind the lift along the far wall.
            for(int tier=0;tier<3;tier++)
            {
                float y=.26f+tier*.65f;
                Slab(252.45f,252.98f,y,y+.07f,z1-2.38f,z1-1.25f,Part.Metal,false);
                for(int i=0;i<4;i++)
                {
                    float z=z1-2.23f+i*.25f;
                    Slab(252.56f,252.91f,y+.07f,y+.44f,z-.10f,z+.10f,tier==1?Part.Blue:Part.LineYellow,false);
                    Slab(252.68f,252.83f,y+.44f,y+.49f,z-.06f,z+.06f,Part.Dark,false);
                }
            }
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
            Slab(x-1.14f,x+1.14f,0,.39f,z-.27f,z+.27f,Part.Ashlar,false);
            Slab(x-1.11f,x+1.11f,5.42f,5.55f,z-.22f,z+.22f,Part.Dark,false);
            Slab(x-1.07f,x+1.07f,4.42f,4.5f,z-.19f,z+.19f,Part.Lamp,false);
            foreach(int side in new[]{-1,1})
            {
                float edge=x+side*1.03f;
                Slab(edge-.055f,edge+.055f,.39f,4.42f,z-.2f,z+.2f,Part.Dark,false);
                Digits("24",new Vector3(x,Base+.91f,z+side*.18f),new Vector3(-side,0,0),.52f);
            }
            string[] rows={FuelVisit.Price.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture),"1,558","1,945"};
            for(int k=0;k<rows.Length;k++)
            {
                float y=3.85f-k*1.0f;Slab(x-.95f,x+.95f,y-.38f,y+.38f,z-.175f,z+.175f,Part.Dark,false);
                Slab(x-.94f,x+.94f,y-.44f,y-.38f,z-.178f,z+.178f,k==0?Part.LineYellow:k==1?Part.Blue:Part.Red,false);
                foreach(float s in new[]{-1f,1f})Digits(rows[k],new Vector3(x,Base+y,z+s*.18f),new Vector3(-s,0,0),.5f);
            }
        }
    }
}
