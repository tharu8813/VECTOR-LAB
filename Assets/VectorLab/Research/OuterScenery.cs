using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace VectorLab.Research
{
    // What one sees of the land outside: the ground, finer towards the roads, the roads with their lines and rails, the bridge,
    // the sea, the circuit, the proving ground and the runways. Everything lies in tiles that are drawn only from as far as it matters.
    public static partial class SpatialCityScenery
    {
        private const float OuterTile=240,LandTile=576,LandCell=36,Asphalt=.014f;
        // How far away it is still drawn: small things, houses and trees, large things, the land itself.
        private enum See { Near, Middle, Wide, Always }
        private static float Sees(See s)=>s==See.Near?420:s==See.Middle?1150:s==See.Wide?2700:5200;
        private sealed class OuterBuild
        {
            public readonly Dictionary<(Part,See,int,int),MapBuilder> Made=new Dictionary<(Part,See,int,int),MapBuilder>();
            public MapBuilder On(Part part,See see,float x,float z,float tile=OuterTile)
            {
                var key=(part,see,(int)Math.Floor(x/tile),(int)Math.Floor(z/tile));if(!Made.TryGetValue(key,out var b))Made.Add(key,b=new MapBuilder());return b;
            }
        }
        private static readonly List<StaticBoxContact> outerSolids=new List<StaticBoxContact>();
        private static readonly List<Piece> readyOuter=new List<Piece>();
        // What of the land outside is solid, and its lamps. Once, together with the city.
        private static void OuterThings()
        {
            outerSolids.Clear();outerLamps.Clear();outerBuildings.Clear();if(!OuterLand.Here)return;
            foreach(var w in OuterLand.Ways)Fences(w,(a,b,part)=>
            {
                var way=b-a;float l=way.magnitude;if(l<.1f)return;float drop=Math.Abs(b.y-a.y);bool wall=part==Part.Wall;outerSolids.Add(StaticBoxContact.Turned((a+b)*.5f+Vector3.up*(wall?.4f:.35f),new Vector3(l*.5f+.05f,(wall?.75f:.5f)+drop*.5f,wall?.2f:.12f),new Vector3(way.x,0,way.z).normalized));
            });
            // The things of the circuit and of the proving ground stand there as on maps of their own.
            var field=CircuitScenery.CreateField();
            for(int i=0;i<field.Count;i++)
            {
                var b=field.Box(i);OuterLand.FromCircuit(b.Max.x,b.Max.z,out double x0,out double z0);OuterLand.FromCircuit(b.Min.x,b.Min.z,out double x1,out double z1);if(Cleared((x0+x1)*.5,(z0+z1)*.5))continue;
                outerSolids.Add(new StaticBoxContact(new Vector3((float)x0,b.Min.y+Lift0,(float)z0),new Vector3((float)x1,b.Max.y+Lift0,(float)z1)));
            }
            var shift=new Vector3((float)OuterLand.ProvingX,Lift0,(float)OuterLand.ProvingZ);foreach(var b in new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea).Obstacles)outerSolids.Add(new StaticBoxContact(b.Min+shift,b.Max+shift));
            foreach(var p in Piers())outerSolids.Add(new StaticBoxContact(new Vector3(p.x-1.6f,(float)OuterLand.Sea-4,p.z-1.6f),new Vector3(p.x+1.6f,p.y,p.z+1.6f)));
            var end=new Vector3((float)OuterLand.RunwayX,0,(float)OuterLand.IslandZ);foreach(int s in new[]{-1,1}){float z=end.z+s*(float)(OuterLand.RunwayHalfLength+56);outerSolids.Add(new StaticBoxContact(new Vector3(end.x-26,-.5f,z-.8f),new Vector3(end.x+26,2.2f,z+.8f)));}
            OuterLights();OuterPlaces();RoadInfraThings();poles.AddRange(outerSolids);
        }
        private const float Lift0=(float)OuterLand.PadY;
        // On the way from the paddock to the course nothing may stand.
        private static bool Cleared(double x,double z){foreach(var p in OuterLand.Pads)if(p.Sloped&&x>p.X0-3&&x<p.X1+3&&z>p.Z0-3&&z<p.Z1+3)return true;return OuterLand.Edge(x,z,out _,out _)<3.5&&!(Math.Abs(x-OuterLand.CircuitX)<60&&z>OuterLand.CircuitZ-280);}

        // ---- lamps ----

        private static readonly List<(Vector3 Foot,Vector3 Way,float Tall,float Reach)> outerLamps=new List<(Vector3,Vector3,float,float)>();
        private static void OuterLamp(double x,double y,double z,Vector3 way,float tall,float reach)
        {
            var foot=new Vector3((float)x,(float)y,(float)z);outerLamps.Add((foot,way,tall,reach));lanterns.Add(new Lantern(foot,way,tall,reach));outerSolids.Add(new StaticBoxContact(foot-new Vector3(.12f,.6f,.12f),foot+new Vector3(.12f,3,.12f)));
        }
        private static void OuterLights()
        {
            foreach(var w in OuterLand.Ways)
            {
                bool town=w.Name=="Airport"||w.Name=="Terminal",high=w.Kind==OuterLand.Kind.Highway;double step=high?48:town?40:w.Kind==OuterLand.Kind.Drive?36:0;
                // Out in the country only near the crossings.
                for(double s=w.A.Gate>=0?54:26;s<w.Length-24;s+=step>0?step:34)
                {
                    if(w.Elevated&&w.OnBridge(s))continue;
                    if(step==0&&s>130&&s<w.Length-130)continue;int side=(int)Math.Round(s/34)%2==0?1:-1;
                    foreach(int k in high?new[]{-1,1}:new[]{side})
                    {OuterLand.At(w,s,k*(w.Half+(w.OnBridge(s)?.75:1.7)),out double x,out double z,out double y,out double tx,out double tz);if(OuterLand.Edge(x,z,out _,out _)<.4)continue;OuterLamp(x,w.OnBridge(s)?y:OuterLand.Rise(x,z),z,new Vector3((float)(tz*k),0,(float)(-tx*k)),high?10:7.4f,high?2.6f:1.8f);}
                }
            }
        }

        // ---- rails and walls along the roads ----

        // Concrete walls on the bridge and between the two ways of the wide road, steel rails where the town still stands close by.
        private static void Fences(OuterLand.Way w,Action<Vector3,Vector3,Part> bar)
        {
            const double step=8;Vector3 At(double s,double left){OuterLand.At(w,s,left,out double x,out double z,out double y,out _,out _);return new Vector3((float)x,(float)(w.OnBridge(s)?y:Math.Max(y-.02,OuterLand.Rise(x,z))),(float)z);}
            bool town=w.A.Gate>=0;double mouth=SpatialCity.Half(SpatialCity.Road.Ring)+OuterLand.Mouth,from=town?mouth:30;
            // Round the two corners at the ring, from the end of its rail on.
            if(town)foreach(int q in new[]{-1,1})
            {
                double r=OuterLand.Mouth-1.3,z=w.Half+OuterLand.Mouth;Vector3 last=At(mouth-r-.1,q*(z+7));for(int k=0;k<=10;k++){double a=k*Math.PI*.05;var next=At(mouth-r*Math.Cos(a),q*(z-r*Math.Sin(a)));bar(last,next,Part.Metal);last=next;}
            }
            for(double s=from;s<w.Length-26;s+=step)
            {
                double e=Math.Min(w.Length-26,s+step);var p=w.Points[(int)(s/w.Pace)];
                if(w.Kind==OuterLand.Kind.Highway&&s>70)bar(At(s,0),At(e,0),Part.Wall);
                bool bridge=w.OnBridge(s)||w.OnBridge(e);if(!bridge&&!(town&&(p.X<3070||w.Kind==OuterLand.Kind.Highway)))continue;
                foreach(int side in new[]{-1,1})bar(At(s,side*(w.Half+(bridge?.35:1.1))),At(e,side*(w.Half+(bridge?.35:1.1))),bridge?Part.Wall:Part.Metal);
            }
        }
        private static void DrawRiverBridge(OuterBuild on)
        {
            foreach(var way in OuterLand.Ways)
            {
                if(way.Elevated)continue;
                if((way.Name!="East"||way.A.Gate<0)&&way.Name!="SouthEast")continue;
                double centre=0,nearest=double.PositiveInfinity;
                for(double s=0;s<way.Length;s+=4)
                {
                    OuterLand.At(way,s,0,out double x,out double z,out _,out _,out _);double d=Math.Abs(x-OuterLand.RiverX(z));
                    if(d<nearest){nearest=d;centre=s;}
                }
                if(nearest>way.Half+2)continue;
                double start=Math.Max(0,centre-56),end=Math.Min(way.Length,centre+56);
                OuterLand.At(way,centre,0,out double rx,out double rz,out _,out _,out _);
                foreach(int side in new[]{-1,1})
                {
                    Vector3 At(double s,float up)
                    {
                        OuterLand.At(way,s,side*(way.Half+.45),out double x,out double z,out double y,out _,out _);
                        return new Vector3((float)x,(float)y+up,(float)z);
                    }
                    var rail=on.On(Part.Metal,See.Middle,(float)rx,(float)rz);
                    for(double s=start;s<end;s+=10)
                    {
                        double next=Math.Min(end,s+10);var foot=At(s,.08f);var tip=At(s,1.05f);
                        rail.Rod(foot,tip,.065f,.055f,6,false);
                        rail.Rod(tip,At(next,1.05f),.055f,.045f,6,false);
                    }
                    foreach(double s in new[]{start,end})
                    {
                        var p=At(s,0);on.On(Part.Ashlar,See.Middle,p.x,p.z).Rod(p-Vector3.up*1.6f,p+Vector3.up*.25f,.42f,.34f,8);
                    }
                }
            }
        }

        // ---- all of it as meshes ----

        private static List<Piece> CreateOuter()
        {
            var list=new List<Piece>();if(!OuterLand.Here)return list;
            var sw=System.Diagnostics.Stopwatch.StartNew();double Mark(){double ms=sw.Elapsed.TotalMilliseconds;sw.Restart();return ms;}
            var all=new OuterBuild();Roads(all);Bridge(all);DrawRoadInfra(all);Airfield(all);Proving(all);OuterDraw(all);double propsMs=Mark();
            // The land in strips side by side.
            int i0=(int)Math.Floor(OuterLand.West/LandTile),i1=(int)Math.Ceiling(OuterLand.East/LandTile);var strips=new OuterBuild[i1-i0];Parallel.For(0,strips.Length,k=>{var b=strips[k]=new OuterBuild();Land(b,i0+k);});double landMs=Mark();
            readyOuter.Clear();Course(readyOuter);double courseMs=Mark();
            // Faces of all materials that lie in one plane, as in the city.
            if(Layered){var every=new List<MapBuilder>();foreach(var b in all.Made.Values)if(b.Corners>0)every.Add(b);foreach(var s in strips)foreach(var b in s.Made.Values)if(b.Corners>0)every.Add(b);MapBuilder.Settle(every);
                var sets=new List<FaceLayers.Set>();foreach(var p in readyOuter)sets.Add(new FaceLayers.Set(new List<Vector3>(p.Mesh.Vertices),new List<Vector3>(p.Mesh.Normals),new List<int>(p.Mesh.High)));FaceLayers.Settle(sets);for(int i=0;i<sets.Count;i++)sets[i].Points.CopyTo(readyOuter[i].Mesh.Vertices);}
            double settleMs=Mark();
            void Take(OuterBuild from,float tile)
            {
                foreach(var pair in from.Made)
                {
                    if(pair.Value.Corners==0)continue;var (part,see,u,v)=pair.Key;var mesh=pair.Value.ToPlainMesh();bool land=tile!=OuterTile;
                    list.Add(new Piece{Part=part,Mesh=mesh,Far=land||part==Part.Road,Center=new Vector3((u+.5f)*tile,0,(v+.5f)*tile),Reach=Sees(see),Outer=true});
                }
            }
            Take(all,OuterTile);foreach(var s in strips)Take(s,LandTile);list.AddRange(readyOuter);SeaPlane(list);double takeMs=Mark();
            #if UNITY_5_3_OR_NEWER
            Debug.Log(FormattableString.Invariant($"VECTOR LAB OUTER PROFILE | total={propsMs+landMs+courseMs+settleMs+takeMs:F0}ms props={propsMs:F0} land={landMs:F0} course={courseMs:F0} settle={settleMs:F0} take={takeMs:F0} pieces={list.Count}"));
            #endif
            return list;
        }
        private static void SeaPlane(List<Piece> list)
        {
            // In squares, so that what is behind the camera is not drawn. Under the shore it goes on for a while.
            const float size=1500;float y=(float)OuterLand.Sea;
            float w0=(float)(OuterLand.IslandX-150),w1=(float)(OuterLand.IslandX+100),s0=(float)(OuterLand.IslandZ-250),s1=(float)(OuterLand.IslandZ+250);
            for(float x=-13500;x<-750;x+=size)for(float z=-6000;z<6000;z+=size)
            {
                float x1=Math.Min(-700,x+size);var b=new MapBuilder();void Sheet(float a0,float a1,float c0,float c1)
                {
                    // None in the middle of the island, where people walk through the station below.
                    if(a0<w1&&a1>w0&&c0<s1&&c1>s0){if(w0>a0)Sheet(a0,w0,c0,c1);if(w1<a1)Sheet(w1,a1,c0,c1);float m0=Math.Max(a0,w0),m1=Math.Min(a1,w1);if(s0>c0)Sheet(m0,m1,c0,s0);if(s1<c1)Sheet(m0,m1,s1,c1);return;}
                    b.Quad(new Vector3(a0,y,c0),new Vector3(a0,y,c1),new Vector3(a1,y,c1),new Vector3(a1,y,c0),Vector3.up);
                }
                Sheet(x,x1,z,z+size);list.Add(new Piece{Part=Part.Sea,Mesh=b.ToPlainMesh(),Far=true,Center=new Vector3(x+size*.5f,0,z+size*.5f),Reach=float.PositiveInfinity,Outer=true});
            }
            var pond=new MapBuilder();float px=(float)OuterLand.PondX,pz=(float)OuterLand.PondZ,r=(float)OuterLand.PondR+4,py=(float)OuterLand.PondLevel;
            for(int k=0;k<36;k++){double a=k*Math.PI/18,c=(k+1)*Math.PI/18;pond.Quad(new Vector3(px,py,pz),new Vector3(px+r*(float)Math.Cos(a),py,pz+r*(float)Math.Sin(a)),new Vector3(px+r*(float)Math.Cos((a+c)*.5),py,pz+r*(float)Math.Sin((a+c)*.5)),new Vector3(px+r*(float)Math.Cos(c),py,pz+r*(float)Math.Sin(c)),Vector3.up);}
            list.Add(new Piece{Part=Part.Sea,Mesh=pond.ToPlainMesh(),Far=true,Center=new Vector3(px,0,pz),Reach=Sees(See.Wide),Outer=true});
            for(double chunk=OuterLand.South;chunk<OuterLand.North;chunk+=360)
            {
                var river=new MapBuilder();double limit=Math.Min(OuterLand.North,chunk+360);
                for(double z=chunk;z<limit;z+=18)
                {
                    double end=Math.Min(limit,z+18);
                    double x0=OuterLand.RiverX(z),x1=OuterLand.RiverX(end);
                    double mx=(x0+x1)*.5-OuterLand.PondX,mz=(z+end)*.5-OuterLand.PondZ;
                    if(mx*mx+mz*mz<(OuterLand.PondR-8)*(OuterLand.PondR-8))continue;
                    double slope=(OuterLand.RiverX(z+1)-OuterLand.RiverX(z-1))*.5,norm=Math.Sqrt(1+slope*slope);
                    double sx=OuterLand.RiverHalfWidth/norm,sz=-slope*sx;
                    var a=new Vector3((float)(x0+sx),(float)OuterLand.RiverLevel,(float)(z+sz));
                    var b=new Vector3((float)(x0-sx),(float)OuterLand.RiverLevel,(float)(z-sz));
                    var c=new Vector3((float)(x1-sx),(float)OuterLand.RiverLevel,(float)(end-sz));
                    var d=new Vector3((float)(x1+sx),(float)OuterLand.RiverLevel,(float)(end+sz));
                    river.Quad(a,b,c,d,Vector3.up);
                }
                list.Add(new Piece{Part=Part.Sea,Mesh=river.ToPlainMesh(),Far=true,Center=new Vector3((float)OuterLand.RiverX((chunk+limit)*.5),0,(float)((chunk+limit)*.5)),Reach=Sees(See.Wide),Outer=true});
            }
        }

        // ---- the ground ----

        // The hills of the city end here; its squares near the two roads out are ours.
        private static void HillGrid(out float ox,out float oz,out int nx,out int nz)
        {const float beyond=620;nx=(int)((SpatialCity.EdgeMaxX-SpatialCity.EdgeMinX+2*beyond)/LandCell)+1;nz=(int)((SpatialCity.EdgeMaxZ-SpatialCity.EdgeMinZ+2*beyond)/LandCell)+1;ox=(float)SpatialCity.EdgeMinX-beyond;oz=(float)SpatialCity.EdgeMinZ-beyond;}
        // Both terrain builders use this same 36 m grid. Keep the whole ridge
        // on the outer height field, including the slopes beyond the road strip.
        internal static bool OuterOwns(double x,double z)=>OuterLand.Here&&
            (x>2540&&Math.Abs(z)<1850
            ||z<OuterLand.RingSouth-55
            ||(x>OuterLand.RingEast+OuterLand.Rim-18||x<OuterLand.RingWest-OuterLand.Rim+18)&&Math.Abs(z-OuterLand.GateZ)<74
            ||z<OuterLand.RingSouth-OuterLand.Rim+18&&Math.Abs(x-OuterLand.SouthGateX)<74);
        private static double SoilAt(double x,double z)
        {
            bool bridge=OuterLand.Find(x,z,out var w,out double s,out _)&&w.OnBridge(s);double y=bridge?OuterLand.Ground(x,z):OuterLand.Rise(x,z);if(bridge)return y;
            // A hair below the lawn of the city where both meet.
            if(Math.Abs(z-OuterLand.GateZ)<90&&Math.Max(x-OuterLand.RingEast,OuterLand.RingWest-x)<46)y-=.008*(1-OuterLand.Smooth((Math.Max(x-OuterLand.RingEast,OuterLand.RingWest-x)-30)/14));
            if(Math.Abs(x-OuterLand.SouthGateX)<90&&OuterLand.RingSouth-z<46&&OuterLand.RingSouth-z>0)y-=.008*(1-OuterLand.Smooth((OuterLand.RingSouth-z-30)/14));
            // Below everything that is paved it dips away, so that it never shows through.
            double d=OuterLand.Edge(x,z,out _,out _);if(d<0)y-=Math.Min(.4,.05+.12*-d);
            if(OuterLand.OnCircuit(x,z)){OuterLand.ToCircuit(x,z,out double lx,out double lz);if(Circuit.InPit(lx,lz)||Circuit.Nearest(lx,lz,out var at)&&Math.Abs(at.Side)<10)y-=.14;}
            return y;
        }
        // The verge of the ring belongs to the city.
        private const double RingVerge=11.8;
        private static bool AtRing(double x,double z,double size)=>
            x-size*.5<OuterLand.RingEast+RingVerge&&x+size*.5>OuterLand.RingEast
            ||x+size*.5>OuterLand.RingWest-RingVerge&&x-size*.5<OuterLand.RingWest
            ||z+size*.5>OuterLand.RingSouth-RingVerge&&z-size*.5<OuterLand.RingSouth&&Math.Abs(x-OuterLand.SouthGateX)<90;
        private static bool Finer(double x,double z,double size,int kind)
        {
            if(size<=2.3)return false;if(AtRing(x,z,size))return true;bool bridge=OuterLand.Find(x,z,out var w,out double s,out _)&&w.OnBridge(s);double d=OuterLand.Edge(x,z,out _,out _);if(!bridge&&Math.Abs(d)<size*.72+1.5)return true;
            if(size>4.6&&OuterLand.OnCircuit(x,z)){OuterLand.ToCircuit(x,z,out double lx,out double lz);if(Circuit.Nearest(lx,lz,out var at)&&Math.Abs(at.Side)<20+size*.7)return true;}
            // The edges of fields and of woods, the shore and the rim of the reservoir are round.
            if(size>4.6&&!bridge)
            {
                if(kind>0&&Math.Abs(d-6)<size*.72)return true;double h=size*.5;if(size>9.1||x<-1100){var one=Cover(x-h,z-h,d,kind);if(Cover(x+h,z-h,d,kind)!=one||Cover(x-h,z+h,d,kind)!=one||Cover(x+h,z+h,d,kind)!=one)return true;}
                if(Math.Abs(Math.Sqrt((x-OuterLand.PondX)*(x-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ))-OuterLand.PondR-2)<size*.72||Math.Abs(OuterLand.RiverDistance(x,z)-OuterLand.RiverHalfWidth)<size*.72)return true;
            }
            // Where the hills bend.
            bool ridge=x>2540&&x<3340&&Math.Abs(z)<1640;
            // The mesh is two triangles, not a bilinear patch. A saddle can
            // agree at the centre yet leave a visible straight cut along its diagonal.
            if(ridge&&size>9.1)return true;
            double minCell=ridge?(Math.Abs(z-OuterLand.GateZ)<240?2.3:4.6):9.1;
            if(size>minCell&&(x>2400||x<-760&&x>-1300||z<-900)&&!bridge)            {
                double h=size*.5,a=OuterLand.Rise(x-h,z-h),b=OuterLand.Rise(x+h,z-h),c=OuterLand.Rise(x-h,z+h),e=OuterLand.Rise(x+h,z+h);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){double u=.5+i*.28,v=.5+j*.28;if(Math.Abs(OuterLand.Rise(x+(2*u-1)*h,z+(2*v-1)*h)-(a*(1-u)+b*u)*(1-v)-(c*(1-u)+e*u)*v)>.5)return true;}
            }
            // The banks of the reservoir and the slope of the shore of the island.
            return size>9.1&&Math.Abs(Math.Sqrt((x-OuterLand.PondX)*(x-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ))-OuterLand.PondR)<30;
        }
        private static void Land(OuterBuild on,int strip)
        {
            HillGrid(out float ox,out float oz,out int nx,out int nz);float hx=ox+nx*LandCell,hz=oz+nz*LandCell;
            // The squares lie on the grid of the hills, so that both meet corner to corner.
            int From(double v,float o)=>(int)Math.Floor((v-o)/LandCell);float left=strip*LandTile;int c0=(int)Math.Ceiling((left-ox)/LandCell-1e-4),c1=(int)Math.Ceiling((left+LandTile-ox)/LandCell-1e-4);
            var known=new Dictionary<(int,int),(Vector3 At,Vector3 Up)>();var splits=new Dictionary<(int,int,int),bool>();
            (Vector3 At,Vector3 Up) Corner(double x,double z)
            {
                var key=((int)Math.Round((x-ox)*8),(int)Math.Round((z-oz)*8));if(known.TryGetValue(key,out var c))return c;double y=SoilAt(x,z);
                // The light falls on the land, not on the dip under the road.
                double y0=OuterLand.Edge(x,z,out _,out _)<0?0:y,ax=0,az=0;if(y0!=0){ax=SoilAt(x+3,z)-SoilAt(x-3,z);az=SoilAt(x,z+3)-SoilAt(x,z-3);if(Math.Abs(ax)>4)ax=4*Math.Sign(ax);if(Math.Abs(az)>4)az=4*Math.Sign(az);}
                c=(new Vector3((float)x,(float)y,(float)z),new Vector3((float)(-ax/6),1,(float)(-az/6)).normalized);known.Add(key,c);return c;
            }
            bool Split(double x0,double z0,double size)
            {var key=((int)Math.Round((x0-ox)*8),(int)Math.Round((z0-oz)*8),(int)Math.Round(size*8));if(!splits.TryGetValue(key,out bool b))splits.Add(key,b=Finer(x0+size*.5,z0+size*.5,size,FieldNear(x0+size*.5,z0+size*.5)));return b;}
            for(int i=c0;i<c1;i++)for(int j=From(OuterLand.South,oz);j<=From(OuterLand.North,oz);j++)
            {
                float x=ox+i*LandCell,z=oz+j*LandCell,mx=x+LandCell*.5f,mz=z+LandCell*.5f;if(mx<OuterLand.West||mx>OuterLand.East)continue;
                if(i>=0&&i<nx&&j>=0&&j<nz&&!OuterOwns(mx,mz))continue;
                // Nothing of the ground deep under the sea.
                if(mx<-1100&&OuterLand.Ground(mx,mz)<OuterLand.Sea-1.6&&OuterLand.Ground(x,z)<OuterLand.Sea-1.6&&OuterLand.Ground(x+LandCell,z+LandCell)<OuterLand.Sea-1.6)continue;
                int kind=FieldAt(i,j,mx,mz);Lay(x,z,LandCell,kind,false);if(kind>0)Ridges(on,x,z,kind);
            }
            void Lay(double x0,double z0,double size,int kind,bool below)
            {
                double mx=x0+size*.5,mz=z0+size*.5;
                if(Split(x0,z0,size)){double h=size*.5;Lay(x0,z0,h,kind,true);Lay(x0+h,z0,h,kind,true);Lay(x0,z0+h,h,kind,true);Lay(x0+h,z0+h,h,kind,true);return;}
                if(AtRing(mx,mz,size))return;bool bridge=OuterLand.Find(mx,mz,out var w,out double s,out _)&&w.OnBridge(s);double d=OuterLand.Edge(mx,mz,out _,out _);if(!bridge&&d<-size*.75)return;
                // Nor over the stairs to the railway.
                if(d<0)foreach(var hole in wells)if(mx+size*.5>hole.X0-.5&&mx-size*.5<hole.X1+.5&&mz+size*.5>hole.Z0-.5&&mz-size*.5<hole.Z1+.5)return;
                var a=Corner(x0,z0);var b=Corner(x0,z0+size);var c=Corner(x0+size,z0+size);var e=Corner(x0+size,z0);var part=Cover(mx,mz,d,kind);on.On(part,See.Always,(float)mx,(float)mz,LandTile).Smooth(a.At,b.At,c.At,e.At,a.Up,b.Up,c.Up,e.Up);

                // Beside a larger square the edge gets a hem that hangs down.
                double big=size*2,px=ox+Math.Floor((x0-ox)/big+1e-6)*big,pz=oz+Math.Floor((z0-oz)/big+1e-6)*big;bool west=x0-px<.1,south=z0-pz<.1;
                bool Differs(int i,int j)=>size>2.3&&Split(x0+i*size,z0+j*size,size)||below&&(i<0?west:i>0?!west:j<0?south:!south)&&!Split(px+i*big,pz+j*big,big);
                // Lit like the ground above it, so that one does not see it.
                void Hem((Vector3 At,Vector3 Up) u,(Vector3 At,Vector3 Up) v,Vector3 way)
                {var down=Vector3.up*-.5f;on.On(part,See.Always,(float)mx,(float)mz,LandTile).Hem(u.At,v.At,v.At+down,u.At+down,way,u.Up,v.Up);}
                if(Differs(-1,0))Hem(a,b,Vector3.left);if(Differs(1,0))Hem(e,c,Vector3.right);if(Differs(0,-1))Hem(a,e,Vector3.back);if(Differs(0,1))Hem(b,c,Vector3.forward);
            }
        }
        // 0 no field, 1 rice, 2 ripe rice, 3 rows of vegetables, 4 glass houses.
        private static int FieldAt(int i,int j,double x,double z)
        {
            if(x<3130||x>5380||Math.Abs(z)>1330||OuterLand.OnCircuit(x,z)||Math.Abs(x-OuterLand.CircuitX)<OuterLand.CircuitHalfX+50&&z>OuterLand.CircuitZ-OuterLand.CircuitSouth-40||Math.Abs(x-OuterLand.ProvingX)<350&&z<-360)return 0;
            double pond=Math.Sqrt((x-OuterLand.PondX)*(x-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ));if(pond<OuterLand.PondR+45||OuterLand.RiverDistance(x,z)<120||HomeNear(x,z,46))return 0;double y=OuterLand.Ground(x,z);if(y>10||Math.Abs(OuterLand.Ground(x+18,z)-OuterLand.Ground(x-18,z))>1.9||Math.Abs(OuterLand.Ground(x,z+18)-OuterLand.Ground(x,z-18))>1.9)return 0;
            // Fields of a kind lie together, with a wood here and there between them.
            double wild=Math.Sin(x/173+1)*Math.Sin(z/151+2)+.5*Math.Sin((x-z)/97);if(wild<-.55)return 0;int q=Math.Abs((i/2)*7919^(j/3)*104729)%20;return q<11?1:q<15?2:q<18?3:4;
        }
        internal static int FieldNear(double x,double z){HillGrid(out float ox,out float oz,out _,out _);int i=(int)Math.Floor((x-ox)/LandCell),j=(int)Math.Floor((z-oz)/LandCell);return FieldAt(i,j,ox+(i+.5)*LandCell,oz+(j+.5)*LandCell);}
        private static Part Cover(double x,double z,double edge,int kind)
        {
            if(x<-1100)
            {
                double y=OuterLand.Ground(x,z);if(OuterLand.IslandEdge(x,z)<20)return y<-.6?Part.Sand:Part.Grass;return y<.12?Part.Sand:y>7?Part.Forest:Part.Grass;
            }
            if(kind>0&&edge>6)return kind==1?Part.Crop:kind==2?Part.Ripe:kind==3?Part.Soil:Part.Grass;
            double d=Math.Sqrt((x-OuterLand.PondX)*(x-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ));if(d<OuterLand.PondR+2)return Part.Soil;
            double high=OuterLand.Ground(x,z);return high>13&&!OuterLand.OnCircuit(x,z)?Part.Forest:Part.Grass;
        }
        // The banks between the fields, and what grows on them.
        private static void Ridges(OuterBuild on,float x,float z,int kind)
        {
            float mx=x+LandCell*.5f,mz=z+LandCell*.5f;Vector3 P(float px,float pz,float up){return new Vector3(px,(float)OuterLand.Rise(px,pz)+up,pz);}
            if(OuterLand.Edge(mx,mz,out _,out _)<34)return;
            void Bank(float ax,float az,float bx,float bz)
            {
                var b=on.On(Part.Grass,See.Middle,mx,mz,LandTile);bool alongX=Math.Abs(bx-ax)>Math.Abs(bz-az);float w=.45f,t=.95f;Vector3 S(float px,float pz,float o,float up)=>alongX?P(px,pz+o,up):P(px+o,pz,up);
                // In pieces, so that it follows the ground.
                for(int k=0;k<4;k++)Piece_(ax+(bx-ax)*k*.25f,az+(bz-az)*k*.25f,ax+(bx-ax)*(k+1)*.25f,az+(bz-az)*(k+1)*.25f);
                void Piece_(float ax,float az,float bx,float bz){b.Quad(S(ax,az,-w,.28f),S(ax,az,w,.28f),S(bx,bz,w,.28f),S(bx,bz,-w,.28f),Vector3.up);var side=alongX?Vector3.forward:Vector3.right;b.Quad(S(ax,az,w,.28f),S(ax,az,t,-.05f),S(bx,bz,t,-.05f),S(bx,bz,w,.28f),side+Vector3.up);b.Quad(S(ax,az,-w,.28f),S(ax,az,-t,-.05f),S(bx,bz,-t,-.05f),S(bx,bz,-w,.28f),Vector3.up-side);}
            }
            Bank(x,z,x+LandCell,z);Bank(x,z,x,z+LandCell);
            var dice=new Dice((int)x*31+(int)z*17);
            if(kind==3)for(float o=1.8f;o<LandCell-1;o+=2.4f)
            {
                // Rows of green on dark earth.
                var b=on.On(Part.Crop,See.Middle,mx,mz,LandTile);for(int k=0;k<3;k++){float c=(LandCell-4)/3;var p0=P(x+o,z+2+k*c,.05f);var p1=P(x+o,z+2+(k+1)*c,.05f);b.Quad(p0+Vector3.left*.45f,p0+Vector3.up*.45f,p1+Vector3.up*.45f,p1+Vector3.left*.45f,new Vector3(-1,1,0));b.Quad(p0+Vector3.right*.45f,p0+Vector3.up*.45f,p1+Vector3.up*.45f,p1+Vector3.right*.45f,new Vector3(1,1,0));}
            }
            if(kind==4)for(int k=0;k<4;k++)
            {
                // Long tunnels under white foil.
                float cx=x+4.6f+k*8.8f,half=3.2f,z0=z+3,z1=z+LandCell-3;var b=on.On(Part.White,See.Middle,mx,mz,LandTile);float y=(float)Math.Min(OuterLand.Rise(cx,z0),OuterLand.Rise(cx,z1));Vector3 R(double a,float pz)=>new Vector3(cx-half*(float)Math.Cos(a),y+3.1f*(float)Math.Sin(a)-.1f,pz);
                for(int q=0;q<8;q++){double a=Math.PI*q/8,c=Math.PI*(q+1)/8;b.Quad(R(a,z0),R(c,z0),R(c,z1),R(a,z1),new Vector3(-(float)Math.Cos((a+c)*.5),(float)Math.Sin((a+c)*.5),0));foreach(float e in new[]{z0,z1})b.Quad(new Vector3(cx,y-.1f,e),R(a,e),R((a+c)*.5,e),R(c,e),e==z0?Vector3.back:Vector3.forward);}

            }
        }
        private static void OuterFoil()
        {
            HillGrid(out float ox,out float oz,out _,out _);for(int i=(int)((3130-ox)/LandCell);i<=(int)((5380-ox)/LandCell);i++)for(int j=(int)Math.Floor((-1330-oz)/LandCell);j<=(int)((1330-oz)/LandCell);j++)
            {
                float x=ox+i*LandCell,z=oz+j*LandCell,mx=x+LandCell*.5f,mz=z+LandCell*.5f;if(FieldAt(i,j,mx,mz)!=4||OuterLand.Edge(mx,mz,out _,out _)<34)continue;
                for(int k=0;k<4;k++){float cx=x+4.6f+k*8.8f,y=(float)OuterLand.Rise(cx,mz);outerSolids.Add(new StaticBoxContact(new Vector3(cx-3.2f,y-1,z+3),new Vector3(cx+3.2f,y+2.6f,z+LandCell-3)));}
            }
        }

        // ---- roads ----

        private static Vector3 OuterAt(OuterLand.Way w,double s,double left,float up){OuterLand.At(w,s,left,out double x,out double z,out double y,out _,out _);return new Vector3((float)x,(float)y+up,(float)z);}
        // Longer pieces where the road is straight and even.
        private static List<double> Cuts_(OuterLand.Way w,double from,double to)
        {
            var list=new List<double>{from};double s=from;while(s<to-.01)
            {
                double best=Math.Min(to,s+6);foreach(double step in new[]{12.0,24,48})
                {
                    double e=Math.Min(to,s+step);OuterLand.At(w,s,0,out double x0,out double z0,out double y0,out _,out _);OuterLand.At(w,e,0,out double x1,out double z1,out double y1,out _,out _);bool fits=true;
                    foreach(double t in new[]{.25,.5,.75}){OuterLand.At(w,s+(e-s)*t,0,out double x,out double z,out double y,out _,out _);double off=Math.Abs(x-x0-(x1-x0)*t)+Math.Abs(z-z0-(z1-z0)*t);fits&=off<.12&&Math.Abs(y-y0-(y1-y0)*t)<.015;}
                    if(!fits)break;best=e;
                }
                list.Add(best);s=best;
            }
            return list;
        }
        private static void Roads(OuterBuild on)
        {
            foreach(var w in OuterLand.Ways)
            {
                double begin=w.A.Gate>=0?Math.Max(0,SpatialCity.Half(SpatialCity.Road.Ring)-4):0,h=w.Half;var cuts=Cuts_(w,begin,w.Length);
                for(int k=0;k+1<cuts.Count;k++)
                {
                    double s=cuts[k],e=cuts[k+1];var m=OuterAt(w,(s+e)*.5,0,0);var road=on.On(Part.Road,See.Wide,m.x,m.z);
                    // In halves, so that a bend stays round on its outer side.
                    road.Quad(OuterAt(w,s,-h,Asphalt),OuterAt(w,s,0,Asphalt),OuterAt(w,e,0,Asphalt),OuterAt(w,e,-h,Asphalt),Vector3.up);road.Quad(OuterAt(w,s,0,Asphalt),OuterAt(w,s,h,Asphalt),OuterAt(w,e,h,Asphalt),OuterAt(w,e,0,Asphalt),Vector3.up);
                    if(!w.OnBridge(s))foreach(int q in new[]{-1,1})on.On(Part.Curb,See.Near,m.x,m.z).Quad(OuterAt(w,s,q*h,Asphalt),OuterAt(w,s,q*(h+.12),-.12f),OuterAt(w,e,q*(h+.12),-.12f),OuterAt(w,e,q*h,Asphalt),Vector3.up);
                }
                bool many(OuterLand.Node n){int c=0;foreach(var o in OuterLand.Ways)c+=(o.A==n?1:0)+(o.B==n?1:0);return c>2;}
                double ClearAt(OuterLand.Node n)
                {
                    if(n.Gate>=0)return 34;
                    if(!many(n))return 4;
                    double otherHalf=0;
                    foreach(var o in OuterLand.Ways)if(o!=w&&(o.A==n||o.B==n))otherHalf=Math.Max(otherHalf,o.Half);
                    return Math.Max(8.0,otherHalf+4.0);
                }
                double from=ClearAt(w.A),to=w.Length-ClearAt(w.B);
                void Line(Part part,double left,double wide,double a,double b,See see=See.Middle)
                {
                    if(b<=a+.05)return;
                    // The tunnel overlay paints its own lines. Clip at the actual
                    // portals, including dashes which straddle a portal.
                    foreach(var tube in outerTunnelSpecs)
                    {
                        if(b<=tube.From||a>=tube.To||w!=FindOuterTunnelWay(tube))continue;
                        if(a<tube.From)Line(part,left,wide,a,tube.From,see);
                        if(b>tube.To)Line(part,left,wide,tube.To,b,see);
                        return;
                    }
                    var c=Cuts_(w,a,b);for(int k=0;k+1<c.Count;k++){var m=OuterAt(w,(c[k]+c[k+1])*.5,left,0);on.On(part,see,m.x,m.z).Quad(OuterAt(w,c[k],left-wide*.5,.03f),OuterAt(w,c[k],left+wide*.5,.03f),OuterAt(w,c[k+1],left+wide*.5,.03f),OuterAt(w,c[k+1],left-wide*.5,.03f),Vector3.up);}
                }
                void OuterArrow(double sAt,double laneLeft,double dir,bool goes,bool leftTurn,bool rightTurn)
                {
                    if(sAt<from+2||sAt>to-2)return;
                    OuterLand.At(w,sAt,laneLeft,out double cx,out double cz,out double cy,out double tx,out double tz);
                    double fx=tx*dir,fz=tz*dir,rx=fz,rz=-fx;
                    var m=on.On(Part.LineWhite,See.Middle,(float)cx,(float)cz);
                    float y=(float)cy+.034f;
                    void Bar(double localRight,double localFwd,double bw,double bl,double deg)
                    {
                        double rad=deg*Math.PI/180,cs=Math.Cos(rad),sn=Math.Sin(rad);
                        double bx=fx*cs+rx*sn,bz=fz*cs+rz*sn;
                        double px=rx*cs-fx*sn,pz=rz*cs-fz*sn;
                        double ox=cx+rx*localRight+fx*localFwd,oz=cz+rz*localRight+fz*localFwd;
                        double hw=bw*.5,hl=bl*.5;
                        Vector3 P(double du,double dv)=>new Vector3((float)(ox+px*du+bx*dv),y,(float)(oz+pz*du+bz*dv));
                        m.Quad(P(-hw,-hl),P(-hw,hl),P(hw,hl),P(hw,-hl),Vector3.up);
                    }
                    Bar(0,-1.1,.18,goes?3.4:1.6,0);
                    if(goes)foreach(int e in new[]{-1,1})Bar(e*.22,.45,.16,.88,-e*32);
                    foreach(int e in new[]{-1,1})
                    {
                        if(!(e<0?leftTurn:rightTurn))continue;
                        Bar(e*.44,-.35,.18,1.0,e*90);
                        foreach(int q in new[]{-1,1})Bar(e*.75,-.35+q*.22,.16,.72,e*(90+q*36));
                    }
                }
                void ApproachMarks(OuterLand.Node n,double stopS,double dir)
                {
                    if(!many(n)||n.Gate>=0)return;
                    OuterLand.At(w,stopS,0,out _,out _,out _,out double tx,out double tz);
                    double fx=tx*dir,fz=tz*dir;
                    bool straight=false,leftTurn=false,rightTurn=false;
                    foreach(var o in OuterLand.Ways)
                    {
                        if(o==w)continue;
                        double ox,oz;
                        if(o.A==n){ox=o.Points[0].Dx;oz=o.Points[0].Dz;}
                        else if(o.B==n){var p=o.Points[o.Points.Length-1];ox=-p.Dx;oz=-p.Dz;}
                        else continue;
                        double dot=fx*ox+fz*oz,cross=fx*oz-fz*ox;
                        if(dot>.55)straight=true;
                        else if(cross>.4)leftTurn=true;
                        else if(cross<-.4)rightTurn=true;
                    }
                    if(!straight&&!leftTurn&&!rightTurn)return;
                    // Right-hand traffic: dir > 0 (towards B) uses left < 0; dir < 0 (towards A) uses left > 0.
                    int side=dir>0?-1:1;
                    double roadSpan=w.Lanes*w.Lane;
                    // White stop line across the approaching half of the road.
                    double s0=Math.Min(stopS-.22,stopS+.22),s1=Math.Max(stopS-.22,stopS+.22);
                    var sm=OuterAt(w,stopS,side*roadSpan*.5,0);
                    on.On(Part.LineWhite,See.Middle,sm.x,sm.z).Quad(
                        OuterAt(w,s0,side*.20,.033f),OuterAt(w,s0,side*(roadSpan-.12),.033f),
                        OuterAt(w,s1,side*(roadSpan-.12),.033f),OuterAt(w,s1,side*.20,.033f),Vector3.up);
                    // Directional lane arrows at 7m and 19m before the stop line.
                    var backs=to-from>=48?new[]{7.0,19.0}:new[]{7.0};
                    foreach(double back in backs)
                        for(int l=0;l<w.Lanes;l++)
                        {
                            bool goes=straight,toLeft=leftTurn&&l==0,toRight=rightTurn&&l==w.Lanes-1;
                            OuterArrow(stopS-dir*back,side*(l+.5)*w.Lane,dir,goes,toLeft,toRight);
                        }
                }
                foreach(int q in new[]{-1,1})
                {
                    if(w.Kind!=OuterLand.Kind.Drive)Line(Part.LineYellow,q*(w.Lanes>1?.36:.1),w.Lanes>1?.14:.1,from,to);
                    if(w.Kind!=OuterLand.Kind.Village||w.Name=="Airport")Line(Part.LineWhite,q*(w.Lanes*w.Lane-.05),.14,from,to);
                    for(int l=1;l<w.Lanes;l++)
                    {
                        bool solidA=many(w.A)&&w.A.Gate<0&&q>0&&to-from>44;
                        bool solidB=many(w.B)&&w.B.Gate<0&&q<0&&to-from>44;
                        double d0=solidA?from+18:from+3,d1=solidB?to-18:to;
                        if(solidA)Line(Part.LineWhite,q*l*w.Lane,.13,from,d0);
                        for(double a=d0;a+5<d1;a+=13)Line(Part.LineWhite,q*l*w.Lane,.13,a,a+5);
                        if(solidB)Line(Part.LineWhite,q*l*w.Lane,.13,d1,to);
                    }
                }
                if(w.Kind==OuterLand.Kind.Drive)for(double a=from+3;a+3<to;a+=8)Line(Part.LineWhite,0,.11,a,a+3);
                ApproachMarks(w.B,to,1);
                ApproachMarks(w.A,from,-1);
                Fences(w,(a,b,part)=>
                {
                    var m=(a+b)*.5f;if(part==Part.Wall)
                    {
                        var side=Vector3.Cross(Vector3.up,b-a).normalized;var c=on.On(Part.Wall,See.Middle,m.x,m.z);foreach(int q in new[]{-1,1}){c.Quad(a+side*(q*.22f),a+side*(q*.1f)+Vector3.up*.95f,b+side*(q*.1f)+Vector3.up*.95f,b+side*(q*.22f),side*q);}c.Quad(a+side*.1f+Vector3.up*.95f,a-side*.1f+Vector3.up*.95f,b-side*.1f+Vector3.up*.95f,b+side*.1f+Vector3.up*.95f,Vector3.up);return;
                    }
                    var r=on.On(Part.Metal,See.Near,m.x,m.z);r.Rod(a+Vector3.up*.62f,b+Vector3.up*.62f,.09f,.09f,5,false);r.Rod(a+Vector3.up*.4f,b+Vector3.up*.4f,.06f,.06f,5,false);r.Rod(a-Vector3.up*.2f,a+Vector3.up*.7f,.06f,.06f,5,false);var half=(a+b)*.5f;r.Rod(half-Vector3.up*.2f,half+Vector3.up*.7f,.06f,.06f,5,false);
                });
            }
            // Round corners, center patches, and smooth width tapers where outer roads meet (prevents any asphalt gaps on airport/country roads).
            foreach(var n in OuterLand.Nodes)
            {
                var arms=new List<(double Dx,double Dz,double Half)>();foreach(var w in OuterLand.Ways){if(w.A==n)arms.Add((w.Points[0].Dx,w.Points[0].Dz,w.Half));if(w.B==n){var p=w.Points[w.Points.Length-1];arms.Add((-p.Dx,-p.Dz,w.Half));}}
                double maxHalf=0;foreach(var a in arms)maxHalf=Math.Max(maxHalf,a.Half);
                if(n.Gate<0&&arms.Count>=2&&maxHalf>0)
                {
                    float cx=(float)n.X,cz=(float)n.Z,cy=(float)n.Y+Asphalt,mh=(float)maxHalf+1.2f;
                    var patch=on.On(Part.Road,See.Wide,cx,cz);
                    patch.Quad(new Vector3(cx-mh,cy,cz-mh),new Vector3(cx-mh,cy,cz+mh),new Vector3(cx+mh,cy,cz+mh),new Vector3(cx+mh,cy,cz-mh),Vector3.up);
                }
                double r=12;if(n.Gate>=0){r=OuterLand.Mouth;arms.Add((0,1,SpatialCity.Half(SpatialCity.Road.Ring)));arms.Add((0,-1,SpatialCity.Half(SpatialCity.Road.Ring)));}
                for(int i=0;i<arms.Count;i++)for(int k=i+1;k<arms.Count;k++)
                {
                    var a=arms[i];var b=arms[k];
                    double dot=a.Dx*b.Dx+a.Dz*b.Dz;
                    // Smooth asphalt taper where two collinear roads of different widths meet (e.g. 3-lane Bridge into 2-lane Airport road).
                    if(dot<-.95&&Math.Abs(a.Half-b.Half)>.5)
                    {
                        var narrow=a.Half<b.Half?a:b;double big=Math.Max(a.Half,b.Half),small=narrow.Half,taper=28;
                        double lx=-narrow.Dz,lz=narrow.Dx;float ny=(float)n.Y+Asphalt;
                        var tp=on.On(Part.Road,See.Wide,(float)n.X,(float)n.Z);
                        foreach(int q in new[]{-1,1})
                        {
                            var p0=new Vector3((float)(n.X+lx*q*small),ny,(float)(n.Z+lz*q*small));
                            var p1=new Vector3((float)(n.X+lx*q*big),ny,(float)(n.Z+lz*q*big));
                            var p2=new Vector3((float)(n.X+narrow.Dx*taper+lx*q*small),ny,(float)(n.Z+narrow.Dz*taper+lz*q*small));
                            tp.Quad(p0,p1,p2,p0,Vector3.up);
                        }
                        continue;
                    }
                    if(Math.Abs(dot)>.1)continue;double cx=n.X+a.Dx*b.Half+b.Dx*a.Half,cz=n.Z+a.Dz*b.Half+b.Dz*a.Half,mx=cx+(a.Dx+b.Dx)*r,mz=cz+(a.Dz+b.Dz)*r;
                    Vector3 C(int q){double t=Math.PI*.5*q/8;return new Vector3((float)(mx-r*(a.Dx*Math.Cos(t)+b.Dx*Math.Sin(t))),(float)n.Y+Asphalt,(float)(mz-r*(a.Dz*Math.Cos(t)+b.Dz*Math.Sin(t))));}
                    var corner=new Vector3((float)cx,(float)n.Y+Asphalt,(float)cz);for(int q=0;q<8;q++)on.On(Part.Road,See.Wide,(float)cx,(float)cz).Quad(corner,C(q),(C(q)+C(q+1))*.5f,C(q+1),Vector3.up);
                }
            }
            foreach(var p in OuterLand.Pads)Paving(on,p);
        }
        private static void Paving(OuterBuild on,OuterLand.Pad p)
        {
            // In squares of the tiles; the round corners are cut in slices.
            float x0=(float)p.X0,x1=(float)p.X1,z0=(float)p.Z0,z1=(float)p.Z1,r=(float)p.Round;var part=p.Name=="Runway"||p.Name=="FarRunway"||p.Name=="Taxiway"||p.Name=="Apron"&&false?Part.Road:p.Walk?Part.Pavement:p.Name=="Apron"?Part.Yard:Part.Road;float up=p.Sloped?Asphalt+.004f:Asphalt+.002f;
            Vector3 P(float x,float z)=>new Vector3(x,(p.Sloped?(float)OuterLand.Rise(x,z):Lift0)+up,z);float step=p.Sloped?6:OuterTile;
            void Fill(float a0,float a1,float b0,float b1)
            {
                // Open where stairs go down.
                if(p.Walk)foreach(var h in SpatialCityEntrances.Wells())if(h.X0<a1-.01f&&h.X1>a0+.01f&&h.Z0<b1-.01f&&h.Z1>b0+.01f){if(h.X0>a0)Fill(a0,h.X0,b0,b1);if(h.X1<a1)Fill(h.X1,a1,b0,b1);float m0=Math.Max(a0,h.X0),m1=Math.Min(a1,h.X1);if(h.Z0>b0)Fill(m0,m1,b0,h.Z0);if(h.Z1<b1)Fill(m0,m1,h.Z1,b1);return;}
                for(float x=a0;x<a1-.001f;){float xe=Math.Min(a1,(float)(Math.Floor(x/step+1e-4)+1)*step);for(float z=b0;z<b1-.001f;){float ze=Math.Min(b1,(float)(Math.Floor(z/step+1e-4)+1)*step);on.On(part,See.Wide,(x+xe)*.5f,(z+ze)*.5f).Quad(P(x,z),P(x,ze),P(xe,ze),P(xe,z),Vector3.up);z=ze;}x=xe;}
            }
            Fill(x0+r,x1-r,z0,z1);Fill(x0,x0+r,z0+r,z1-r);Fill(x1-r,x1,z0+r,z1-r);
            foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            {
                float cx=sx<0?x0+r:x1-r,cz=sz<0?z0+r:z1-r;Vector3 C(int q){double t=Math.PI*.5*q/6;return P(cx+sx*r*(float)Math.Cos(t),cz+sz*r*(float)Math.Sin(t));}
                for(int q=0;q<6;q++)on.On(part,See.Wide,cx,cz).Quad(P(cx,cz),C(q),(C(q)+C(q+1))*.5f,C(q+1),Vector3.up);
            }
            // Where a road runs into it the corners are round as well: small squares, only as large as the gap.
            const float fine=.5f;float reach=9;
            void Gaps(float a0,float a1,float b0,float b1)
            {
                for(float x=a0;x<a1;x+=fine)for(float z=b0;z<b1;z+=fine)
                {
                    float mx=x+fine*.5f,mz=z+fine*.5f;if(mx>x0&&mx<x1&&mz>z0&&mz<z1||OuterLand.Edge(mx,mz,out _,out _)>0)continue;bool covered=OuterLand.Find(mx,mz,out var w,out double s,out double left)&&Math.Abs(left)<w.Half&&s>0&&s<w.Length;foreach(var o in OuterLand.Pads)covered|=mx>o.X0&&mx<o.X1&&mz>o.Z0&&mz<o.Z1;if(covered)continue;
                    float y(float a,float b)=>(float)OuterLand.Rise(a,b)+Asphalt;on.On(Part.Road,See.Wide,mx,mz).Quad(new Vector3(x,y(x,z),z),new Vector3(x,y(x,z+fine),z+fine),new Vector3(x+fine,y(x+fine,z+fine),z+fine),new Vector3(x+fine,y(x+fine,z),z),Vector3.up);
                }
            }
            if(p.Name=="Taxiway"||p.Name=="Runway"||p.Name=="FarRunway")return;Gaps(x0-reach,x1+reach,z0-reach,z0);Gaps(x0-reach,x1+reach,z1,z1+reach);Gaps(x0-reach,x0,z0,z1);Gaps(x1,x1+reach,z0,z1);
        }

        // ---- the bridge ----

        private static OuterLand.Way BridgeWay(){foreach(var w in OuterLand.Ways)if(w.Name=="Bridge")return w;return null;}
        private static double SpanAt(OuterLand.Way w){double s=0;for(int i=0;i<w.Points.Length;i++)if(w.Points[i].X>OuterLand.SpanX)s=i*w.Pace;return s;}
        // Two columns under the deck every seventy metres, but not between the towers.
        private static List<Vector3> Piers()
        {
            var list=new List<Vector3>();var w=BridgeWay();double m=SpanAt(w);
            for(double s=w.BridgeFrom+20;s<w.BridgeTo-10;s+=70){if(Math.Abs(s-m)<OuterLand.SpanHalf+30)continue;foreach(int q in new[]{-1,1})list.Add(OuterAt(w,s,q*7.6,-3));}
            foreach(int t in new[]{-1,1})foreach(int q in new[]{-1,1})list.Add(OuterAt(w,m+t*OuterLand.SpanHalf,q*(w.Half+2.6),-3));return list;
        }
        private static void Bridge(OuterBuild on)
        {
            var w=BridgeWay();double h=w.Half+.75,m=SpanAt(w);var cuts=Cuts_(w,w.BridgeFrom,w.BridgeTo);
            for(int k=0;k+1<cuts.Count;k++)
            {
                double s=cuts[k],e=cuts[k+1];var c=OuterAt(w,(s+e)*.5,0,0);var b=on.On(Part.Curb,See.Always,c.x,c.z);
                foreach(int q in new[]{-1,1})
                {
                    OuterLand.At(w,s,0,out _,out _,out _,out double tx,out double tz);var side=new Vector3((float)(-tz*q),0,(float)(tx*q));
                    // The edge of the deck, its slanting underside and the box below.
                    b.Quad(OuterAt(w,s,q*(h-.75),.005f),OuterAt(w,s,q*h,.005f),OuterAt(w,e,q*h,.005f),OuterAt(w,e,q*(h-.75),.005f),Vector3.up);b.Quad(OuterAt(w,s,q*h,.005f),OuterAt(w,s,q*h,-.7f),OuterAt(w,e,q*h,-.7f),OuterAt(w,e,q*h,.005f),side);
                    b.Quad(OuterAt(w,s,q*h,-.7f),OuterAt(w,s,q*6,-3),OuterAt(w,e,q*6,-3),OuterAt(w,e,q*h,-.7f),side+Vector3.down);
                }
                b.Quad(OuterAt(w,s,-6,-3),OuterAt(w,s,6,-3),OuterAt(w,e,6,-3),OuterAt(w,e,-6,-3),Vector3.down);
            }
            var piers=Piers();float sea=(float)OuterLand.Sea-2;for(int i=0;i<piers.Count;i++)
            {
                var p=piers[i];bool tower=i>=piers.Count-4;var b=on.On(Part.Wall,See.Always,p.x,p.z);if(!tower)b.Rod(new Vector3(p.x,sea,p.z),p,1.5f,1.3f,10,false);b.Rod(new Vector3(p.x,sea,p.z),new Vector3(p.x,sea+3.2f,p.z),tower?6:3,tower?6:3,12);
            }
            // The towers lean together over the road; the cables run from their heads to both edges of the deck.
            foreach(int t in new[]{-1,1})
            {
                double s=m+t*OuterLand.SpanHalf;var head=OuterAt(w,s,0,82);var b=on.On(Part.White,See.Always,head.x,head.z);var top=new Vector3[2];
                foreach(int q in new[]{-1,1})
                {
                    var foot=OuterAt(w,s,q*(w.Half+2.6),0);foot.y=sea;var knee=OuterAt(w,s,q*(w.Half+4.2),0);top[(q+1)/2]=OuterAt(w,s,q*1.6,64);b.Rod(foot,knee,2.6f,2.2f,8,false);b.Rod(knee,top[(q+1)/2],2.2f,1.6f,8,false);b.Rod(top[(q+1)/2],OuterAt(w,s,q*1.2,88),1.6f,1.2f,8);
                }
                b.Rod(OuterAt(w,s,-(w.Half+4.2),-4.4f),OuterAt(w,s,w.Half+4.2,-4.4f),1.5f,1.5f,8,false);
                foreach(int d in new[]{-1,1})for(int k=1;k<=13;k++)foreach(int q in new[]{-1,1})
                {var from=OuterAt(w,s,q*1.4,60+k*2f);var to=OuterAt(w,s+d*(14+k*15.2),q*(w.Half+.55),.1f);var mid=(from+to)*.5f;on.On(Part.White,See.Wide,mid.x,mid.z).Rod(from,to,.11f,.11f,4,false);}
                on.On(Part.Red,See.Always,head.x,head.z).Rod(OuterAt(w,s,0,88),OuterAt(w,s,0,90.5f),.35f,.2f,6);
            }
        }

        // ---- runways ----

        private static void Marks(OuterBuild on,IEnumerable<RefinedDrivingTrack.Mark> marks,double x,double z,Func<RefinedDrivingTrack.Mark,bool> keep,See see)
        {
            foreach(var m in marks)
            {
                if(!keep(m))continue;var part=m.Kind==RefinedDrivingTrack.MarkKind.White?Part.LineWhite:m.Kind==RefinedDrivingTrack.MarkKind.Blue?Part.Blue:m.Kind==RefinedDrivingTrack.MarkKind.Orange?Part.Red:Part.LineYellow;double a=m.Yaw*Math.PI/180;var along=new Vector3((float)Math.Sin(a),0,(float)Math.Cos(a));var across=new Vector3(along.z,0,-along.x);
                int cuts=Math.Max(1,(int)Math.Ceiling(m.Size.z/OuterTile));for(int k=0;k<cuts;k++)
                {var c=new Vector3((float)(m.Center.x+x),Lift0+.03f,(float)(m.Center.z+z))+along*(m.Size.z*((k+.5f)/cuts-.5f));var u=along*(m.Size.z*.5f/cuts);var v=across*(m.Size.x*.5f);on.On(part,see,c.x,c.z).Quad(c-u-v,c+u-v,c+u+v,c-u+v,Vector3.up);}
            }
        }
        private static void Airfield(OuterBuild on)
        {
            var marks=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).Markings;double z0=OuterLand.IslandZ,z=z0-OuterLand.RunwayHalfLength;
            // On the far runway aircraft land: no lines for test drives there.
            Marks(on,marks,OuterLand.RunwayX,z,m=>Math.Abs(m.Center.x)<26&&m.Kind!=RefinedDrivingTrack.MarkKind.Blue&&m.Size.x<100,See.Wide);Marks(on,marks,OuterLand.FarRunwayX,z,m=>Math.Abs(m.Center.x)<26&&m.Kind==RefinedDrivingTrack.MarkKind.White&&m.Size.x<100,See.Wide);
            float taxi=(float)OuterLand.TaxiX,end=(float)OuterLand.RunwayHalfLength,fz0=(float)z0;for(float a=-end;a<end;a+=OuterTile)on.On(Part.LineYellow,See.Middle,taxi,fz0+a+OuterTile*.5f).Quad(new Vector3(taxi-.15f,Lift0+.03f,fz0+a),new Vector3(taxi+.15f,Lift0+.03f,fz0+a),new Vector3(taxi+.15f,Lift0+.03f,fz0+Math.Min(end,a+OuterTile)),new Vector3(taxi-.15f,Lift0+.03f,fz0+Math.Min(end,a+OuterTile)),Vector3.up);
            foreach(double x in new[]{OuterLand.RunwayX,OuterLand.FarRunwayX})
            {
                void Light(double lx,double lz,Part part){float cx=(float)(x+lx),cz=(float)(z+lz);on.On(part,See.Wide,cx,cz).Box(cx-.16f,cx+.16f,Lift0,Lift0+.34f,cz-.16f,cz+.16f);}
                for(double a=0;a<=2*end;a+=60){Light(-29,a,Part.Lamp);Light(29,a,Part.Lamp);}for(int i=-10;i<=10;i++){Light(2.2*i,-32,Part.Lamp);Light(2.2*i,2*end+32,Part.Red);}
            }
            foreach(int s in new[]{-1,1}){float x=(float)OuterLand.RunwayX,cz=fz0+s*(end+56);on.On(Part.Wall,See.Middle,x,cz).Box(x-26,x+26,0,2.2f,cz-.8f,cz+.8f);on.On(Part.Red,See.Middle,x,cz).Box(x-26.02f,x+26.02f,1.3f,1.8f,cz-.82f,cz+.82f);}
        }

        // ---- the proving ground ----

        private static void Proving(OuterBuild on)
        {
            double x=OuterLand.ProvingX,z=OuterLand.ProvingZ;var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea,wide:true);Marks(on,track.Markings,x,z,m=>true,See.Middle);
            foreach(var b in track.Obstacles){var a=b.Min+new Vector3((float)x,Lift0,(float)z);var c=b.Max+new Vector3((float)x,Lift0,(float)z);on.On(Part.Orange,See.Wide,a.x,a.z).Box(a.x,c.x,a.y-.1f,c.y,a.z,c.z);}
            var ramps=SpatialDrivingRoadPreset.CreateRampMesh(track.CreateRoad());Moved(readyRamps,ramps,Part.Curb,p=>p+new Vector3((float)x,Lift0+Asphalt,(float)z),n=>n,See.Wide);
            // The courses to practise on, each on a part of the asphalt of its own.
            foreach(var (course,cx,cz) in Courses)Marks(on,new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course).Markings,x+cx,z+cz,m=>m.Kind==RefinedDrivingTrack.MarkKind.Blue||m.Kind==RefinedDrivingTrack.MarkKind.Orange,See.Middle);
        }
        // Where the practice courses begin, seen from the start of the proving ground.
        public static readonly (RefinedDrivingTrack.DriftCourse Course,double X,double Z)[] Courses={(RefinedDrivingTrack.DriftCourse.Skidpad,-190,200),(RefinedDrivingTrack.DriftCourse.FigureEight,-190,300),(RefinedDrivingTrack.DriftCourse.Slalom,160,210)};
        private static readonly List<Piece> readyRamps=new List<Piece>();
        private static void Moved(List<Piece> to,SpatialDrivingRoadPreset.SurfaceMesh from,Part part,Func<Vector3,Vector3> at,Func<Vector3,Vector3> turn,See see,bool far=false,Func<Vector3,bool> keep=null)
        {
            if(from.Vertices.Length==0)return;var v=new Vector3[from.Vertices.Length];var n=new Vector3[v.Length];var lo=new Vector3(1e9f,0,1e9f);var hi=new Vector3(-1e9f,0,-1e9f);for(int i=0;i<v.Length;i++){v[i]=at(from.Vertices[i]);n[i]=turn(from.Normals[i]);lo=new Vector3(Math.Min(lo.x,v[i].x),0,Math.Min(lo.z,v[i].z));hi=new Vector3(Math.Max(hi.x,v[i].x),0,Math.Max(hi.z,v[i].z));}
            var high=from.High;if(keep!=null){var list=new List<int>();for(int i=0;i+2<high.Length;i+=3)if(keep((v[high[i]]+v[high[i+1]]+v[high[i+2]])*(1f/3)))list.AddRange(new[]{high[i],high[i+1],high[i+2]});high=list.ToArray();if(high.Length==0)return;}
            // Never sooner gone than its farthest corner.
            to.Add(new Piece{Part=part,Mesh=new SpatialDrivingRoadPreset.SurfaceMesh(v,n,high,Array.Empty<int>(),from.Uv),Far=far,Center=(lo+hi)*.5f,Reach=Sees(see)+(hi-lo).magnitude*.5f,Outer=true});
        }
        // The circuit, turned by half a circle.
        private static void Course(List<Piece> list)
        {
            list.AddRange(readyRamps);readyRamps.Clear();float cx=(float)OuterLand.CircuitX,cz=(float)OuterLand.CircuitZ;
            // Its boards at the side of the course.
            var signs=CourseSigns.Racing();Part[] looks={Part.Metal,Part.LineYellow,Part.Dark,Part.White,Part.Forest,Part.Red};
            foreach(CourseSigns.Part part in Enum.GetValues(typeof(CourseSigns.Part)))Moved(list,signs.CreateMesh(part),looks[(int)part],v=>new Vector3(cx-v.x,v.y+Lift0,cz-v.z),n=>new Vector3(-n.x,n.y,-n.z),See.Middle,keep:v=>!Cleared(v.x,v.z));
            foreach(var p in CircuitScenery.CreateMeshes())
            {
                if(p.Part==CircuitScenery.Part.Grass)continue;Part part;See see=See.Middle;
                switch(p.Part)
                {
                    case CircuitScenery.Part.Verge:part=Part.Grass;break;case CircuitScenery.Part.Road:part=Part.Road;see=See.Wide;break;case CircuitScenery.Part.Gravel:part=Part.Sand;break;case CircuitScenery.Part.White:part=Part.LineWhite;break;case CircuitScenery.Part.Red:part=Part.Red;break;
                    case CircuitScenery.Part.Yellow:part=Part.LineYellow;break;case CircuitScenery.Part.Black:case CircuitScenery.Part.Tyre:part=Part.Dark;break;case CircuitScenery.Part.Concrete:part=Part.Curb;see=See.Wide;break;case CircuitScenery.Part.Cladding:part=Part.Cladding;see=See.Wide;break;case CircuitScenery.Part.Roof:part=Part.RoofTile;see=See.Wide;break;
                    case CircuitScenery.Part.Glass:part=Part.LitGlass;break;case CircuitScenery.Part.Steel:part=Part.Metal;break;case CircuitScenery.Part.Blue:part=Part.Blue;break;case CircuitScenery.Part.Lamp:part=Part.Lamp;break;case CircuitScenery.Part.Trunk:part=Part.Bark;see=See.Near;break;default:part=Part.Clump;break;
                }
                bool tree=p.Part==CircuitScenery.Part.Trunk||p.Part==CircuitScenery.Part.Leaves,verge=p.Part==CircuitScenery.Part.Verge;
                Moved(list,p.Mesh,part,v=>new Vector3(cx-v.x,v.y+Lift0,cz-v.z),n=>new Vector3(-n.x,n.y,-n.z),see,p.Flat,tree?v=>!Cleared(v.x,v.z)&&OuterLand.Edge(v.x,v.z,out _,out _)>3.5:verge?v=>OuterLand.Edge(v.x,v.z,out _,out _)>.05:(Func<Vector3,bool>)null);
            }
        }
    }
}
