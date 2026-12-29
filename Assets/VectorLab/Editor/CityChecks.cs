using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The town: its ground, its houses, its traffic and its people.
    public static class CityChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Town: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        internal static RefinedSpatialDrivingSession Drive(CityLife life=null,bool houses=true)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),breakable:true,
                experimentalAbs:true,experimentalTcs:true,obstacleField:houses?SpatialCityScenery.CreateField():null,car:CarSpec.Gourami,movingSlots:life==null?0:6);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;return s;
        }
        // The same for Seoul, and back to the town afterwards.
        private static void InSeoul(Action check){SpatialCity.Use(SpatialCity.Plan.Seoul);try{check();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        public static void SeoulMap()=>InSeoul(()=>
        {
            Map();
            // What makes it another city: ten lanes, towers in great number, and arrows for the left turns.
            int tall=0;float top=0;foreach(var h in SpatialCityScenery.Buildings)if(h.Solid){if(h.Floors>=20)tall++;top=Math.Max(top,h.Top);}
            int arrows=0;foreach(var c in SpatialCity.Crossings)arrows+=c.Arrows?1:0;
            Require(SpatialCity.Lanes(SpatialCity.KindX(SpatialCity.AvenueX))==5&&tall>100&&top>200&&arrows>15,F($"Seoul stands tall: {tall} towers up to {top:F0} m, {arrows} arrows"));
        });
        // What people need lies near: the underground, places to park at the shops, and something green.
        public static void SeoulLayout()=>InSeoul(()=>
        {
            double Away(double x,double z)=>Math.Sqrt(x*x+z*z);var exits=SpatialCityEntrances.All;Require(exits.Length>0,"Stations");
            foreach(var e in exits)
            {
                double best=1e9;var p=e.At(0,-1);foreach(var c in SpatialCity.Crossings)for(int k=0;k<4;k++)if(c.Crossable(k))foreach(int s in new[]{-1,1})
                {double m=k<2?c.CrosswalkMiddle:-c.CrosswalkMiddle;best=Math.Min(best,k%2==0?Away(c.X+m-p.x,c.Z+s*c.HalfZ-p.z):Away(c.X+s*c.HalfX-p.x,c.Z+m-p.z));}
                Require(e.Station.Far||best<32,F($"Exit {e.Number} at {e.X:F0} {e.Z:F0} is {best:F0} m from a crossing"));foreach(var t in SpatialCityScenery.Trees)Require(!SpatialCityEntrances.Before(t.Foot.x,t.Foot.z),"A tree before an exit at "+t.Foot);
            }
            double Mean(List<double> l,out double far){l.Sort();far=l[(int)(l.Count*.9)];return l[l.Count/2];}
            var metro=new List<double>();var park=new List<double>();var green=new List<double>();
            foreach(var p in SpatialCityPlaces.All)
            {
                if(p.Kind!=SpatialCityPlaces.Kind.Shop)continue;metro.Add(exits.Min(e=>Away(e.X-p.At.x,e.Z-p.At.z)));park.Add(SpatialCityParking.Sites.Min(s=>Away((s.X0+s.X1)*.5-p.At.x,s.Middle-p.At.z)));
            }
            foreach(var h in SpatialCityScenery.Buildings)
            {
                double x=(h.X0+h.X1)*.5,z=(h.Z0+h.Z1)*.5;var b=h.Solid?SpatialCity.BlockAt(x,z):null;if(b==null||b.Use!=SpatialCity.District.Homes&&b.Use!=SpatialCity.District.Estate)continue;
                green.Add(SpatialCity.Blocks.Where(g=>g.Use==SpatialCity.District.Park||g.Use==SpatialCity.District.Garden).Min(g=>Away(Math.Max(0,Math.Max(g.X0-x,x-g.X1)),Math.Max(0,Math.Max(g.Z0-z,z-g.Z1)))));
            }
            double m0=Mean(metro,out double m1),p0=Mean(park,out double p1),g0=Mean(green,out double g1);string all=F($"shops to the underground {m0:F0} m, nine of ten within {m1:F0}; to a car park {p0:F0}, {p1:F0}; homes to a park {g0:F0}, {g1:F0}");
            Require(m0<230&&m1<360&&p0<190&&p1<300&&g0<130&&g1<220,all);var fuel=SpatialCityStation.Sites;for(int i=0;i<fuel.Length;i++)for(int k=0;k<i;k++)Require(Away(fuel[i].Edge-fuel[k].Edge,fuel[i].Middle-fuel[k].Middle)>170,"Two petrol stations side by side");
            CarParkChecks.Ways();Debug.Log("VECTOR LAB TOWN LAYOUT PASS | "+all);
        });
        public static void SeoulTraffic()=>InSeoul(Traffic);
        public static void SeoulRing()=>InSeoul(Ring);
        public static void SeoulErrands()=>InSeoul(TrafficMannersChecks.Errands);
        // The town is the same before and after Seoul was there.
        public static void Switch()
        {
            string Sum(){double s=0;foreach(var h in SpatialCityScenery.Buildings)s+=h.X0*3+h.Z1*7+h.Top+h.Seed;foreach(var p in SpatialCityPlaces.All)s+=p.At.x+p.At.z*2;foreach(var p in SpatialCityStation.Pumps)s+=p.x+p.z;return F($"{s:F2} {SpatialCityScenery.Trees.Count} {SpatialCityScenery.CreateField().Count} {CityLife.Streets().Lanes.Count} {SpatialCityParking.Spaces.Length}");}
            string town=Sum(),seoul="";InSeoul(()=>seoul=Sum());Require(town==Sum()&&town!=seoul,"One town at a time: "+town+" / "+seoul+" / "+Sum());
            // Work beside the game asks for the new town as soon as it is there, all at once.
            string Parts(int first)
            {
                var asked=new Func<int>[]{()=>SpatialCityVenues.All.Length,()=>SpatialCityEntrances.All.Length,()=>SpatialCityEntrances.Ways.Length,()=>SpatialCityScenery.Buildings.Count,()=>SpatialCityPlaces.All.Count,()=>MetroTrack.Current==null?0:MetroTrack.Current.Stops.Length};
                var said=new int[asked.Length];for(int i=0;i<asked.Length;i++){int k=(first+i)%asked.Length;said[k]=asked[k]();}return string.Join(" ",said);
            }
            string here=Parts(0),there="";InSeoul(()=>there=Parts(0));
            for(int turn=0;turn<6;turn++)
            {
                bool big=turn%2==0;SpatialCity.Use(big?SpatialCity.Plan.Seoul:SpatialCity.Plan.Town);
                try
                {
                    var said=new string[8];var threads=new System.Threading.Thread[said.Length];
                    using(var start=new System.Threading.Barrier(said.Length))
                    {
                        for(int i=0;i<said.Length;i++){int k=i;threads[i]=new System.Threading.Thread(()=>{start.SignalAndWait();try{said[k]=Parts(k);}catch(Exception e){said[k]=e.GetType().Name;}},16<<20){IsBackground=true};threads[i].Start();}
                        foreach(var t in threads)Require(t.Join(30000),"Two wait for each other");
                    }
                    foreach(var s in said)Require(s==(big?there:here),F($"Asked by several at once: {s}, not {(big?there:here)}"));
                }
                finally{SpatialCity.Use(SpatialCity.Plan.Town);}
            }
            Debug.Log("VECTOR LAB TOWN SWITCH PASS | "+town+" | "+seoul+" | "+here+" | "+there);
        }
        public static void Map()
        {
            var terrain=SpatialTerrain.CreateCity();var random=new System.Random(4);double steep=0;int level=0;
            for(int i=0;i<40000;i++)
            {
                // Half of them near a crossing, where kerbs of several kinds meet.
                double x=SpatialCity.EdgeMinX-15+random.NextDouble()*(SpatialCity.EdgeMaxX-SpatialCity.EdgeMinX+30),z=SpatialCity.EdgeMinZ-15+random.NextDouble()*(SpatialCity.EdgeMaxZ-SpatialCity.EdgeMinZ+30);
                if(i%2==0){var c=SpatialCity.Crossings[random.Next(SpatialCity.Crossings.Length)];x=c.X+(random.NextDouble()-.5)*50;z=c.Z+(random.NextDouble()-.5)*50;}
                if(SpatialCityHill.Around(x,z))continue;
                double y=terrain.Height(x,z,out double dx,out double dz);const double e=1e-5;
                double nx=(terrain.Height(x+e,z,out _,out _)-terrain.Height(x-e,z,out _,out _))/(2*e),nz=(terrain.Height(x,z+e,out _,out _)-terrain.Height(x,z-e,out _,out _))/(2*e);
                Require(y>=0&&y<=SpatialCity.CurbHeight&&Math.Abs(nx-dx)<.01&&Math.Abs(nz-dz)<.01,F($"Slope at {x} {z}: {dx} {dz} / {nx} {nz}"));
                steep=Math.Max(steep,Math.Sqrt(dx*dx+dz*dz));
                double reach=random.NextDouble()*3;if(!terrain.TryLocalPlane(x,z,reach,out double flat,out _,out _,out _))continue;
                level++;double a=random.NextDouble()*6.283;
                Require(terrain.Height(x+Math.Cos(a)*reach,z+Math.Sin(a)*reach,out _,out _)==flat,F($"Level within {reach} of {x} {z}"));
            }
            Require(steep<1&&steep>.4&&level>20000,"Kerbs are steep but can be climbed: "+steep+", level "+level);
            Require(terrain.Height(0,0,out _,out _)==0&&SpatialCity.Curb(0,0,out _,out _)>1.5,"The start is on the road");
            // Nothing solid on the road, and nobody can leave between the houses.
            foreach(var h in SpatialCityScenery.Buildings)
                if(h.Solid)foreach(double x in new[]{h.X0,h.X1})foreach(double z in new[]{h.Z0,h.Z1})Require(SpatialCity.Curb(x,z,out _,out _)<(SpatialCity.BlockAt(x,z)?.Walk<3?-1.4:-4),"House clear of the road at "+x+" "+z);
            foreach(var t in SpatialCityScenery.Trees)Require(SpatialCity.Curb(t.Foot.x,t.Foot.z,out _,out _)<-.35,"Tree on the pavement at "+t.Foot);
            foreach(var l in SpatialCityScenery.Lanterns)if(l.Tall==SpatialCityScenery.PathLamp)Require(SpatialCity.Curb(l.Foot.x,l.Foot.z,out _,out _)<-3,"Lamp in the park at "+l.Foot);else if(OuterLand.Beyond(l.Foot.x,l.Foot.z)){double e=OuterLand.Edge(l.Foot.x,l.Foot.z,out _,out _);Require(e>.3&&OuterLand.Edge(l.Head.x,l.Head.z,out _,out _)<e-1,"Lamp reaches over the road outside at "+l.Foot);}else Require(SpatialCity.Curb(l.Foot.x,l.Foot.z,out _,out _)<-.35&&SpatialCity.Curb(l.Head.x,l.Head.z,out _,out _)>.2,"Lamp reaches over the road at "+l.Foot);
            var field=SpatialCityScenery.CreateField();var ids=new int[SpatialObstacleField.Slots];
            // The rail outside the ring has no gap all the way round.
            for(double s=0;s<SpatialCity.RingLength;s+=.1)
            {
                SpatialCity.RingPoint(s,SpatialCity.Half(SpatialCity.Road.Ring)+SpatialCityScenery.Barrier,out double x,out double z,out _,out _);if((SpatialCityHill.Around(x,z)||OuterLand.AtGate(x,z))&&SpatialCity.Curb(x,z,out _,out _)>-1.25||OuterLand.AtGate(x,z)&&OuterLand.Edge(x,z,out _,out _)<1.25)continue;bool shut=false;int n=field.Select(x,z,.5f,ids);
                for(int k=0;k<n;k++){var b=field.Box(ids[k]);shut|=x>b.Min.x&&x<b.Max.x&&z>b.Min.z&&z<b.Max.z&&b.Max.y>.8f;}
                Require(shut,F($"The rail is closed at {x} {z}"));
            }
            for(int k=0;k<field.Count;k++)
            {
                var b=field.Box(k);int nx=(int)((b.Max.x-b.Min.x)/2)+1,nz=(int)((b.Max.z-b.Min.z)/2)+1;
                for(int i=0;i<=nx;i++)for(int j=0;j<=nz;j++)
                {
                    if(i>0&&i<nx&&j>0&&j<nz)continue;double x=b.Min.x+(b.Max.x-b.Min.x)*i/nx,z=b.Min.z+(b.Max.z-b.Min.z)*j/nz;
                    // What stands outside has a check of its own.
                    Require(OuterLand.Beyond(x,z)||SpatialCity.Curb(x,z,out _,out _)<-.05,F($"Nothing solid on the road at {x} {z}, {b.Min} to {b.Max}"));
                }
            }
            Roads();
            int shops=0,signs=0;foreach(var h in SpatialCityScenery.Buildings)if(h.Shops!=0)shops++;foreach(var h in SpatialCityScenery.Heads)signs+=h.Walkers?1:0;
            var pieces=SpatialCityScenery.CreateMeshes();int triangles=0;var parts=new HashSet<SpatialCityScenery.Part>();
            foreach(var p in pieces)
            {
                triangles+=p.Mesh.High.Length/3;parts.Add(p.Part);int turned=0;
                foreach(var v in p.Mesh.Vertices)Require(!float.IsNaN(v.x+v.y+v.z),"Shapes are finite");
                for(int k=0;k<p.Mesh.High.Length;k+=3)
                {
                    Vector3 a=p.Mesh.Vertices[p.Mesh.High[k]],b=p.Mesh.Vertices[p.Mesh.High[k+1]],c=p.Mesh.Vertices[p.Mesh.High[k+2]];
                    // Modelled things are shaded round over their edges, so single corners may lean away.
                    if(p.Part==SpatialCityScenery.Part.Street){var n=p.Mesh.Normals;if(Vector3.Dot(Vector3.Cross(b-a,c-a),n[p.Mesh.High[k]]+n[p.Mesh.High[k+1]]+n[p.Mesh.High[k+2]])<0)turned++;}
                    else if(p.Part!=SpatialCityScenery.Part.Leaves&&p.Part!=SpatialCityScenery.Part.Clump&&p.Part!=SpatialCityScenery.Part.TreeLine)Require(Vector3.Dot(Vector3.Cross(b-a,c-a),p.Mesh.Normals[p.Mesh.High[k]])>=-1e-4f,"Faces point outward: "+p.Part+" at "+a);
                }
                Require(turned<=p.Mesh.High.Length/3*.02f,"Modelled things point outward: "+turned+" of "+p.Mesh.High.Length/3);
            }
            foreach(SpatialCityScenery.Part part in Enum.GetValues(typeof(SpatialCityScenery.Part)))Require(parts.Contains(part)||(part==SpatialCityScenery.Part.GuideSign||part==SpatialCityScenery.Part.TowerGlazing||part>=SpatialCityScenery.Part.WallLongTile)&&!SpatialCity.Seoul,"Every material is used: "+part);
            int posts=0;foreach(var c in SpatialCity.Crossings)if(c.Walkers)posts+=2*c.Arms;
            Require(signs==posts&&shops>200,"Signals and shops: "+signs+" "+posts+" "+shops);
            if(!SpatialCity.Seoul)for(int c=0;c<3;c++)Require(SpatialCityScenery.CreateLamps(SpatialCity.CrossingAt(SpatialCity.AvenueX,SpatialCity.AvenueZ).Id,true,false,c).High.Length==4*14*3,"Two lamps for each way on the avenue");
            Covered(pieces);
            // Those who work in the shops stand in houses, apart from each other; nobody else is there all day.
            var inside=SpatialCityScenery.Guests;Require(inside.Count>100,"People in shops: "+inside.Count);foreach(var g in inside)Require(g.Staff,"A customer who never leaves: "+g.Position);
            for(int k=0;k<inside.Count;k++)
            {
                var at=inside[k].Position;bool housed=SpatialCityTower.Near(at.x,at.z,-3);for(int w=0;w<SpatialCityStation.Sites.Length;w++)housed|=(SpatialCityStation.Workshop(w)-at).magnitude<5;foreach(var s in SpatialCityVenues.All)if(s.Lot)foreach(bool pay in new[]{true,false}){var stand=s.Booth(pay)-at;stand.y=0;housed|=stand.magnitude<.05f;}if(at.y<-2)foreach(var r in SpatialCityScenery.Rooms){if(r.Hall==null||!r.Hall.Site.Sunk||Math.Abs(r.Corner.y-at.y)>.3f)continue;var gap=at-r.Corner;var right=r.Turn(Vector3.right);float a=gap.x*right.x+gap.z*right.z,b=gap.x*r.Into.x+gap.z*r.Into.z;housed|=a>.3f&&a<r.Hall.Site.WideAt(r.Hall.Level)-.3f&&b>.3f&&b<r.Depth-.2f;}foreach(var h in SpatialCityScenery.Buildings)if((h.Shops!=0||h.Venue!=null)&&at.x>h.X0+.5f&&at.x<h.X1-.5f&&at.z>h.Z0+.5f&&at.z<h.Z1-.5f)housed=true;Require(housed,"Somebody stands outside a shop: "+at);
                for(int q=k+1;q<inside.Count;q++)Require((inside[q].Position-at).magnitude>.6f,"Two in one place: "+at+inside[q].Position+inside[k].Kind+inside[q].Kind);
            }
            Debug.Log(F($"VECTOR LAB TOWN MAP PASS | {SpatialCity.Length/1000:F1} km of road, {SpatialCity.RingLength/1000:F1} km of it the ring, {SpatialCityScenery.Buildings.Count} houses, {shops} with shops, {SpatialCityScenery.Trees.Count} trees, {SpatialCityScenery.Lanterns.Count} lamps, {pieces.Count} meshes, {triangles} triangles, kerb slope {steep:F2}"));
        }
        // The town before had 4.25 km of road. Every lane leads to every other one.
        private static void Roads()
        {
            Require(SpatialCity.Length>3*4250,"Road length "+SpatialCity.Length);
            foreach(SpatialCity.District d in Enum.GetValues(typeof(SpatialCity.District)))Require(Array.Exists(SpatialCity.Blocks,b=>b.Use==d)==(d!=SpatialCity.District.Towers&&d!=SpatialCity.District.Landmark||SpatialCity.Seoul),"District "+d);
            double bend=0;for(double s=0;s<SpatialCity.RingLength;s+=5)
            {
                bend=Math.Max(bend,Math.Abs(SpatialCity.RingCurvature(s)));
                foreach(double across in new[]{-9.0,-3,0,5,9})
                {
                    SpatialCity.RingPoint(s,across,out double x,out double z,out double dx,out double dz);double back=SpatialCity.RingAt(x,z,out double at,out double nx,out double nz);double off=Math.Abs(at-s);
                    Require(Math.Abs(back-across)<1e-6&&Math.Min(off,SpatialCity.RingLength-off)<1e-6&&Math.Abs(nx-dz)<1e-6&&Math.Abs(nz+dx)<1e-6,F($"The ring at {s} {across}: {at} {back}"));
                }
            }
            // At its limit nobody is pushed aside harder than 3 m/s2.
            double limit=SpatialCity.Limit(SpatialCity.Road.Ring);Require(bend*limit*limit<3,"Bends of the ring are gentle: "+bend*limit*limit);
            var net=new CityLife(0,0,parked:false).World.Network;
            foreach(bool forward in new[]{true,false})
            {
                var seen=new HashSet<int>{0};var next=new Queue<int>();next.Enqueue(0);
                while(next.Count>0){var lane=net.Lanes[next.Dequeue()];foreach(int n in forward?lane.Successors:lane.Predecessors)if(seen.Add(n))next.Enqueue(n);
                    foreach(int n in new[]{lane.Left,lane.Right})if(n>=0&&seen.Add(n))next.Enqueue(n);}
                Require(seen.Count==net.Lanes.Count,"Every street can be reached "+(forward?"from":"back to")+" the start: "+seen.Count+" of "+net.Lanes.Count);
            }
            // Traffic keeps to the drawn road.
            double tight=9;string worst="";foreach(var lane in net.Lanes)
            {
                double least=9;for(double s=0;s<lane.Length;s+=.5){var p=lane.PointAt(s);least=Math.Min(least,SpatialCity.Curb(p.X,p.Z,out _,out _));}
                if(least<1.3&&worst.Length<1500)worst+=F($" {lane.Turn} at {(lane.IsConnector?net.Intersections[lane.Intersection].Center.X:0):F0} {(lane.IsConnector?net.Intersections[lane.Intersection].Center.Z:0):F0}: {least:F2};");tight=Math.Min(tight,least);
            }
            Require(tight>1.15,"Lanes keep clear of the kerbs: "+tight+worst);
        }
        // The drawn ground lies where the wheels feel it, everywhere up to the rail.
        private static void Covered(List<SpatialCityScenery.Piece> pieces)
        {
            const float cell=8;var at=new Dictionary<(int,int),List<(Vector3,Vector3,Vector3,SpatialCityScenery.Part)>>();
            foreach(var p in pieces)
            {
                if(p.Part==SpatialCityScenery.Part.Leaves||p.Part>=SpatialCityScenery.Part.Forest)continue;var v=p.Mesh.Vertices;var t=p.Mesh.High;
                for(int k=0;k<t.Length;k+=3)
                {
                    Vector3 a=v[t[k]],b=v[t[k+1]],c=v[t[k+2]];if(Math.Max(a.y,Math.Max(b.y,c.y))>.2f||p.Mesh.Normals[t[k]].y<.9f)continue;
                    int x0=(int)Math.Floor(Math.Min(a.x,Math.Min(b.x,c.x))/cell),x1=(int)Math.Floor(Math.Max(a.x,Math.Max(b.x,c.x))/cell),z0=(int)Math.Floor(Math.Min(a.z,Math.Min(b.z,c.z))/cell),z1=(int)Math.Floor(Math.Max(a.z,Math.Max(b.z,c.z))/cell);
                    for(int i=x0;i<=x1;i++)for(int j=z0;j<=z1;j++){if(!at.TryGetValue((i,j),out var list))at.Add((i,j),list=new List<(Vector3,Vector3,Vector3,SpatialCityScenery.Part)>());list.Add((a,b,c,p.Part));}
                }
            }
            var wells=SpatialCityVenues.Wells();var random=new System.Random(8);int bad=0;string where="";
            for(int n=0;n<60000;n++)
            {
                double x=SpatialCity.EdgeMinX-10+random.NextDouble()*(SpatialCity.EdgeMaxX-SpatialCity.EdgeMinX+20),z=SpatialCity.EdgeMinZ-10+random.NextDouble()*(SpatialCity.EdgeMaxZ-SpatialCity.EdgeMinZ+20);
                if(n%2==0){var c=SpatialCity.Crossings[random.Next(SpatialCity.Crossings.Length)];x=c.X+(random.NextDouble()-.5)*50;z=c.Z+(random.NextDouble()-.5)*50;}
                if(SpatialCity.RingAt(x,z,out _,out _,out _)>40||Array.Exists(wells,w=>x>w.X0-.05&&x<w.X1+.05&&z>w.Z0-.05&&z<w.Z1+.05)||Math.Abs(SpatialCity.Curb(x,z,out _,out _))<.21)continue;
                double want=SpatialCity.Height(x,z,out _,out _);float top=-9;var part=SpatialCityScenery.Part.Road;
                if(at.TryGetValue(((int)Math.Floor(x/cell),(int)Math.Floor(z/cell)),out var near))foreach(var (a,b,c,of) in near)
                {
                    double area=(b.x-a.x)*(double)(c.z-a.z)-(c.x-a.x)*(double)(b.z-a.z);if(Math.Abs(area)<1e-9)continue;
                    double u=((x-a.x)*(c.z-a.z)-(c.x-a.x)*(z-a.z))/area,w=((b.x-a.x)*(z-a.z)-(x-a.x)*(b.z-a.z))/area;if(u<-1e-6||w<-1e-6||u+w>1+1e-6)continue;
                    float y=(float)(a.y+u*(b.y-a.y)+w*(c.y-a.y));if(y>top){top=y;part=of;}
                }
                if(Math.Abs(top-want)>.055){bad++;if(bad<7)where+=F($" {x:F1} {z:F1} {part} drawn {top:F2} felt {want:F2};");}
            }
            Require(bad==0,"The ground is drawn everywhere, "+bad+" gaps:"+where);
        }
        // The vehicles out of the model packs: what the traffic counts with is what is drawn.
        private static void Fleet(Action<TownCar,string,int> good,System.Text.StringBuilder log)
        {
            const string at="Assets/VectorLab/Game/City/Resources/Fleet/";var fleet=TownFleet.Parse(System.IO.File.ReadAllBytes(at+"Fleet.bytes"));
            Require(fleet.Entries.Length==TownFleet.Saloon,"Twelve vehicles "+fleet.Entries.Length);
            for(int i=0;i<fleet.Entries.Length;i++)
            {
                var e=fleet.Entries[i];var m=TownFleet.Models[i];Require(e.Name==m.Name,"Order of the fleet "+e.Name);
                var whole=TownCar.Join(e.Body,e.Wheel,0);var small=TownCar.Join(e.Body,e.Wheel,.16f);good(whole,e.Name,9000);good(small,e.Name+" far",4000);
                Vector3 lo=Vector3.one*9,hi=-lo;foreach(var v in whole.Vertices)for(int k=0;k<3;k++){lo[k]=Math.Min(lo[k],v[k]);hi[k]=Math.Max(hi[k],v[k]);}
                Require(Math.Abs(hi.z-lo.z-m.Length)<.03&&Math.Abs(hi.y-m.High)<.03&&Math.Abs(lo.y)<.02&&hi.x-lo.x>m.Width-.02&&hi.x-lo.x<m.Width+.45,F($"{e.Name} is as large as it counts: {hi-lo}"));
                var h=e.Body.Hubs;Require(h[0].x<0&&h[1].x>0&&h[0].z>0&&h[2].z<0&&Math.Abs(h[0].y-e.Body.Radius)<.02f&&Math.Abs(h[0].x+h[1].x)<.03f&&Math.Abs(h[0].z-h[1].z)<.03f,F($"{e.Name} stands on its wheels {h[0]} {h[1]} {h[2]} {h[3]}"));
                // Lamps: white ones in front, red ones behind.
                float Mean(TownCar.Look look){float z=0;var list=e.Body.Indices[(int)look];foreach(int c in list)z+=e.Body.Vertices[c].z;return list.Length==0?0:z/list.Length;}
                Require(Mean(TownCar.Look.Head)>Mean(TownCar.Look.Tail)+1.2f&&Mean(TownCar.Look.Tail)<-.8f,F($"{e.Name} looks ahead: {Mean(TownCar.Look.Head):F2} {Mean(TownCar.Look.Tail):F2}"));
                Require(System.IO.File.Exists(at+e.Name+".jpg")&&(!e.OwnWheel||System.IO.File.Exists(at+e.Name+"_wheel.jpg")),"Pictures of "+e.Name);
            }
            var things=TownFleet.Parse(System.IO.File.ReadAllBytes(at+"Props.bytes"));foreach(string name in new[]{"Pump","HungLeft","HungRight","HoseLeft","HoseRight","Nozzle","Umbrella"})Require(things.Find(name)?.Body.Triangles>500,"Thing "+name);
            var seen=new int[TownFleet.Models.Length];foreach(var car in new CityLife(100,0,7).Cars)seen[car.Model]++;int kinds=0;foreach(int n in seen)if(n>0)kinds++;Require(kinds>=11,"Many kinds in the town: "+string.Join(" ",seen));log.Append(" | seen "+string.Join(" ",seen));
        }
        // Light car bodies, people and the camera between houses.
        public static void Shapes()
        {
            var model=CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes"));var s=Drive(houses:false);
            var log=new System.Text.StringBuilder();var hubs=new Vector3[4];
            for(int i=0;i<4;i++)hubs[i]=s.Rig.HubPosition((RefinedSuspensionSupport.Corner)i);
            Require(Math.Abs(hubs[0].z-TownCar.FrontAxle)<.05f&&Math.Abs(hubs[2].z-TownCar.RearAxle)<.05f&&Math.Abs(hubs[1].x-TownCar.Track)<.05f,"Axles of the drivable car "+hubs[0]+hubs[1]+hubs[2]);
            var at=TownCar.HubsOf(TownCar.Track,TownCar.FrontAxle,TownCar.RearAxle,.35f);
            void Good(TownCar car,string name,int most)
            {
                int wrong=0,all=0;Vector3 lo=Vector3.one*9,hi=-lo;foreach(var v in car.Vertices)for(int k=0;k<3;k++){lo[k]=Math.Min(lo[k],v[k]);hi[k]=Math.Max(hi[k],v[k]);}
                foreach(var list in car.Indices)for(int k=0;k<list.Length;k+=3)
                {
                    Vector3 a=car.Vertices[list[k]],b=car.Vertices[list[k+1]],c=car.Vertices[list[k+2]];all++;
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),car.Normals[list[k]]+car.Normals[list[k+1]]+car.Normals[list[k+2]])<0)wrong++;
                }
                Require(all>200&&all<=most&&wrong<=all/5&&hi.z-lo.z>3.4f&&hi.z-lo.z<5.6f&&lo.y>-.05f&&hi.x-lo.x<2.4f,F($"{name}: {all} triangles, {wrong} turned, {lo}..{hi}"));
                log.Append(F($" {name} {all} {lo.z:F2}..{hi.z:F2} x{hi.x:F2} y{hi.y:F2}"));
                // A knock on the nose pushes only the nose.
                var bent=(Vector3[])car.Vertices.Clone();TownCar.Dent(bent,new Vector3(0,.6f,hi.z),new Vector3(0,0,-9000));float most_=0,back=0;
                for(int i=0;i<bent.Length;i++){float d=(bent[i]-car.Vertices[i]).magnitude;most_=Math.Max(most_,d);if(car.Vertices[i].z<0)back=Math.Max(back,d);}
                Require(most_>.1f&&most_<.6f&&back==0,name+" dent "+most_+" "+back);
            }
            Good(TownCar.From(model,at,.35f,.02f,false),"near",120000);Good(TownCar.From(model,at,.35f,.11f,true),"middle",26000);Good(TownCar.From(model,at,.35f,.2f,true),"far",12500);
            Fleet(Good,log);
            People(log);
            // Nothing between the car and a camera behind it on the street, a wall on the pavement.
            Require(SpatialCityScenery.Sight(new Vector3(0,1,0),new Vector3(0,3,-7))==1,"Free sight on the street");
            float part=SpatialCityScenery.Sight(new Vector3(4,1,-25),new Vector3(12,3,-25));Require(part<.4f&&part>0,"A house blocks the sight "+part);
            Debug.Log("VECTOR LAB TOWN SHAPES PASS | triangles"+log);
        }
        private static void People(System.Text.StringBuilder log)
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var turns=new TownPeople.Turn[TownPeople.Bones];
            Require(all.People.Length==16,"Sixteen people");int dry=0;for(int i=0;i<200;i++)if(CityUmbrellas.Opens(i)<.5f)dry++;Require(dry>130&&dry<180,"Umbrellas "+dry);double lowest=9,highest=-9,slide=0;int fine=0,far=0;
            foreach(var p in all.People)
            {
                foreach(var shape in p.Shapes)
                {
                    float top=0,low=9;foreach(var v in shape.Vertices){top=Math.Max(top,v.y);low=Math.Min(low,v.y);}
                    int wrong=0,count=0;foreach(var list in shape.Triangles)for(int k=0;k<list.Length;k+=3)
                    {
                        Vector3 a=shape.Vertices[list[k]],b=shape.Vertices[list[k+1]],c=shape.Vertices[list[k+2]];count++;
                        if(Vector3.Dot(Vector3.Cross(b-a,c-a),shape.Normals[list[k]]+shape.Normals[list[k+1]]+shape.Normals[list[k+2]])<0)wrong++;
                    }
                    Require(top>1.6f&&top<1.95f&&low>-.02f&&low<.05f&&wrong<count/8,F($"{p.Name} stands from {low} to {top}, {wrong} of {count} turned"));
                    for(int i=0;i<shape.Vertices.Length;i++)Require(shape.Shares[i*4]+shape.Shares[i*4+1]+shape.Shares[i*4+2]+shape.Shares[i*4+3]==255,p.Name+" weights");
                    if(shape==p.Shapes[0])fine=Math.Max(fine,count);if(shape==p.Shapes[2])far=Math.Max(far,count);
                }
                Require(p.Joints[(int)TownPeople.Bone.LeftHand].x<-.15f&&p.Joints[(int)TownPeople.Bone.LeftToe].z>p.Joints[(int)TownPeople.Bone.LeftFoot].z+.05f,p.Name+" faces forward");
                Vector3 Toe(double stride,double speed,TownPeople.Bone bone){all.Pose(p,stride,speed,1,0,turns,out var pelvis);return TownPeople.Reach(p,turns,pelvis,bone,out _);}
                float toe=p.Joints[(int)TownPeople.Bone.LeftToe].y;
                foreach(double speed in new[]{0,1.2,1.6})for(int i=0;i<64;i++)
                {
                    var l=Toe(i/64.0,speed,TownPeople.Bone.LeftToe);var r=Toe(i/64.0,speed,TownPeople.Bone.RightToe);double foot=Math.Min(l.y,r.y)-toe;
                    lowest=Math.Min(lowest,foot);highest=Math.Max(highest,foot);if(speed==0)continue;
                    // The foot on the ground stays where it is while the body moves on.
                    var after=Toe((i+1)/64.0,speed,l.y<r.y?TownPeople.Bone.LeftToe:TownPeople.Bone.RightToe);double back=(l.y<r.y?l:r).z-after.z;
                    slide+=(back*64/TownPeople.Cycle(speed)-1)/(64*2*all.People.Length);
                }
                foreach(double speed in new[]{0,1.4})for(int i=0;i<16;i++)
                {
                    all.Pose(p,i/16.0,speed,1,0,turns,out var middle);CityUmbrellas.Hold(p,turns,middle,out var palm,out var way);var hand=TownPeople.Reach(p,turns,middle,TownPeople.Bone.RightHand,out _);var elbow=TownPeople.Reach(p,turns,middle,TownPeople.Bone.RightForearm,out _);var head=TownPeople.Reach(p,turns,middle,TownPeople.Bone.Head,out _);
                    var rim=palm+way*(CityUmbrellas.Stick-CityUmbrellas.Drop)-head;var top=palm+way*CityUmbrellas.Stick-head;
                    Require(Math.Abs((palm-hand).magnitude-.075f)<.004f&&hand.z>elbow.z&&elbow.y<hand.y+.12f&&rim.y>.16f&&Math.Abs(top.x)<.12f&&Math.Abs(top.z)<.2f,F($"{p.Name} is dry: palm {palm} hand {hand} elbow {elbow} head {head} rim {rim}"));
                }
                // Down and up again: on the ground all the way, without a jump, flat in the end.
                foreach(bool rising in new[]{false,true})
                {
                    var was=new Vector3[TownPeople.Bones];int count=rising?300:81;
                    for(int i=0;i<=count;i++)
                    {
                        double l=rising?1-i/(double)count:i/(double)count;all.Pose(p,0,0,2,l,turns,out var hip,TownPeople.Kind.Idle,rising);float low=9;
                        for(int b=0;b<TownPeople.Bones;b++)
                        {
                            var at=TownPeople.Reach(p,turns,hip,(TownPeople.Bone)b,out _);low=Math.Min(low,at.y);double step=(at-was[b]).magnitude;was[b]=at;
                            Require(at.y>-.01f&&(i==0||step<.085),F($"{p.Name} {(rising?"gets up":"falls")} {i}: {(TownPeople.Bone)b} at {at}, step {step}"));
                        }
                        Require(low<.11f,F($"{p.Name} floats {low} at {i}"));float head=was[(int)TownPeople.Bone.Head].y;
                        if(l==1)Require(head<.35f&&hip.y<.3f,"Lies flat: head "+head);if(l==0)Require(head>1.3f,"Stands: head "+head);
                    }
                }
            }
            log.Append(F($" | people {fine}, far {far} triangles, toes {lowest*100:F1}..{highest*100:F1} cm, foot slip {slide*100:F0} %"));
            Require(lowest>-.06&&highest<.07&&Math.Abs(slide)<.12,"Feet on the ground:"+log);
        }
        // Over the kerb and along the streets with the real car.
        public static void Kerb()
        {
            var s=Drive(houses:false);float lowest=9,highest=-9;int t=0;
            for(;t<120*20&&s.Center.x<9;t++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<6,steer:t>120&&t<230?1:0));
                lowest=Math.Min(lowest,s.Center.y);highest=Math.Max(highest,s.Center.y);
            }
            Require(s.Rig.DetachedWheelCount==0&&s.Rig.BrokenGuideCount==0,"The car survives a kerb at walking pace");
            Require(highest-lowest>.06&&highest-lowest<.4,F($"It climbs the kerb: {lowest} to {highest} at {s.Center}"));
            var again=Drive();for(int i=0;i<600;i++)again.Step(default);
            Require(again.Center.magnitude<1.5f&&Math.Abs(again.ForwardSpeed)<.02f,"Stands still at the start "+again.Center);
            Debug.Log(F($"VECTOR LAB TOWN KERB PASS | body {lowest:F2} to {highest:F2} m, ends at {s.Center}"));
        }
        // The real car out of town and along the ring, then against the rail in a bend.
        public static void Ring()
        {
            // In the outer lane all the way.
            double sharp=0;for(double s_=0;s_<SpatialCity.RingLength;s_+=5)sharp=Math.Max(sharp,Math.Abs(SpatialCity.RingCurvature(s_)));
            double outer=(SpatialCity.Lanes(SpatialCity.Road.Ring)-.5)*SpatialCity.LaneWidth;
            var s=Drive();var gate=Array.Find(SpatialCity.Gates,g=>g.Side==1&&g.At==SpatialCity.RoadX[SpatialCity.AvenueX]);double worst=0,along=0,top=0,out_=-99,kerb=9;bool there=false;int t=0,since=0;double start=0;string trace="";
            for(;t<120*110&&since<120*7;t++)
            {
                var c=s.Center;double v=s.ForwardSpeed,lat=SpatialCity.RingAt(c.x,c.z,out double at,out _,out _);var to=new Vector3(0,0,c.z+12);double want=14;
                if(!there&&c.z>gate.Out.Z-19){there=true;start=at;}
                if(there)
                {
                    along=at-start;if(along<-9)along+=SpatialCity.RingLength;SpatialCity.RingPoint(at+6+v*.5,outer,out double x,out double z,out _,out _);to=new Vector3((float)x,0,(float)z);want=along<30?6:18;
                    if(along>60&&since==0){worst=Math.Max(worst,Math.Abs(lat-outer));top=Math.Max(top,v);kerb=Math.Min(kerb,SpatialCity.Curb(c.x,c.z,out _,out _));}
                    // In the sharpest bend it leaves the road.
                    if(along>560&&Math.Abs(SpatialCity.RingCurvature(at))>sharp*.91)since++;
                }
                else if(c.z>gate.Out.Z-60)want=6;
                if(since>0)out_=Math.Max(out_,lat);if(since>0&&since%60==0)trace+=F($" {v*3.6:F0}@{lat:F1}");
                var h=s.Heading;to-=c;double off=Math.Atan2(Vector3.Dot(to,Vector3.Cross(Vector3.up,h)),Vector3.Dot(to,h));
                s.Step(since>0?new RefinedSpatialDrivingSession.Input(.5f,0f,0f,.12f):new RefinedSpatialDrivingSession.Input(v<want?Mathf.Clamp01((float)(want-v)):0f,0f,v>want+.5?.5f:0f,Mathf.Clamp((float)off*2.2f,-1,1)));
            }
            double limit=SpatialCity.Half(SpatialCity.Road.Ring)+SpatialCityScenery.Barrier;string all=F($"{along:F0} m at up to {top*3.6:F0} km/h, {worst:F2} m off its lane, {kerb:F1} m from the kerb, then {out_:F1} m out of {limit:F1} at the rail, km/h and place every half second{trace}");
            Require(s.ForwardSpeed>9,"It slides along the rail and drives on: "+all);
            Require(since>=120*7&&top>15&&worst<1.6&&kerb>.7,"The car follows the ring: "+all);Require(out_>6.5&&out_<limit+.3,"The rail holds it: "+all);
            Debug.Log("VECTOR LAB TOWN RING PASS | "+all);
        }
        private static bool RedBefore(CityLife life,int lane)
        {foreach(var x in life.World.Network.Intersections)if(x.Connectors.Contains(lane))return x.ColorAt(lane,life.World.Time-2.5)==SignalColor.Red;return false;}
        // Ten minutes without the player.
        public static void Traffic()
        {
            var life=new CityLife();double minutes=10;int crossings=0,onRed=0,waiting=0,wet=0;var before=new CityLife.Doing[life.People.Count];
            life.Player.Position=new TrafficVector(4000,4000);string where="",quick="",stood="";double far=0,wheels=0,walked=0;double worst=0;
            for(int i=0;i<minutes*60/CityLife.Dt;i++)
            {
                life.Step();
                for(int k=0;k<life.People.Count;k++)
                {
                    var p=life.People[k];if(p.Doing==CityLife.Doing.Cross&&before[k]!=CityLife.Doing.Cross)crossings++;if(p.Doing==CityLife.Doing.Wait)waiting++;
                    if(p.Doing==CityLife.Doing.Walk&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>.1){wet++;if(where=="")where=F($"{p.Position.X:F1} {p.Position.Z:F1} number {k} at {life.World.Time:F1} s, {p.Act} {p.Aim} bicycle {p.Bike!=null&&p.Bike.On} runs {p.Runner} friend {p.Friend!=null} speed {p.Velocity.Length:F1}, {p.Path.Count} to go");}
                    before[k]=p.Doing;walked+=(p.Position-p.Before).Length;double pace=(p.Position-p.Before).Length/CityLife.Dt;if(p.Bike!=null&&p.Bike.On)wheels=Math.Max(wheels,pace);else if(pace>far){far=pace;quick=F($" ({p.Doing} {p.Act} runs {p.Runner} friend {p.Friend!=null} aboard {p.Ride!=null})");}
                }
                foreach(var car in life.Cars)
                {
                    if(car.Owned||car.Hidden)continue;
                    var lane=life.World.Network.Lanes[car.Body.Lane];if(car.Body.StoppedTime>worst){worst=car.Body.StoppedTime;stood=F($" at {car.Body.Position.X:F0} {car.Body.Position.Z:F0}, {car.Body.Wait}, {(car.Unit!=null?"truck":car.Kind.ToString())} {car.Body.Driver?.Errand?.Purpose} {car.Body.Driver?.Errand?.Now}");}
                    // To the right one may go at red after a full stop, and the tow truck may when nobody comes.
                    bool red=lane.IsConnector&&lane.Turn!=TurnKind.Right&&car.Unit==null&&life.World.Arbiter.Color(lane.Id)==SignalColor.Red&&RedBefore(life,lane.Id);
                    // Those who passed the line on yellow may still roll through.
                    if(red&&car.Body.LaneDistance<car.Body.Speed*CityLife.Dt){onRed++;where+=F($" on red at {car.Body.Position.X:F0} {car.Body.Position.Z:F0}, {car.Body.Speed:F1} m/s, {car.Body.Length:F1} m long");}
                }
            }
            string all=F($"{life.World.Collisions} touches ({life.World.FirstCollision}), {life.World.DeadlocksUnresolved} jams, mean {life.World.MeanSpeed*3.6:F0} km/h, longest stop {worst:F0} s{stood}, {crossings} crossings on foot, {onRed} on red, off the pavement {wet} {where}, walked {walked:F0} m, fastest {far:F2} m/s{quick}, on a bicycle {wheels:F1}");
            Require(life.World.Collisions==0&&life.World.DeadlocksUnresolved==0,"Nobody touches: "+all);
            // The light before the hill is red for 92 s: whoever turns left there and finds no gap waits through two of them.
            Require(onRed==0&&life.World.MeanSpeed>3&&worst<200,"Traffic flows and stops at red: "+all);
            Require(crossings>120&&wet==0&&waiting>0&&far<(SpatialCity.Seoul?4.5:4)&&wheels<6.5&&life.Fallen==0,"People cross at the signals: "+all);
            Debug.Log("VECTOR LAB TOWN TRAFFIC PASS | "+all);
        }
        // Into the back of a car standing on the avenue, and at people in the way.
        // Where the car leaves its lane for the pole.
        private static Vector3 Gate(SpatialCityScenery.Stand s)
        =>new Vector3(s.Foot.x-Mathf.Sign(s.Foot.x)*3.5f,0,s.Foot.z-34);
        // Cars at the kerb: clear of traffic, asleep until somebody runs into them, and put back later.
        public static void Parking()
        {
            var life=new CityLife(0,0);var bays=SpatialCityScenery.CreateBays();var parked=life.Cars.FindAll(c=>c.Parked&&SpatialCityParking.Of(c.Home.X,c.Home.Z)<0);int away=life.Cars.Count-parked.Count,before=life.World.Vehicles.Count;
            Require(life.Cars.TrueForAll(c=>c.Parked)&&away>40&&parked.Count>bays.Count*.45&&parked.Count<bays.Count*.7,"Bays are about half full: "+parked.Count+" of "+bays.Count);
            foreach(var c in parked)
            {
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                {var at=c.Body.Position+c.Body.Forward*(a*c.Body.Length*.5)+c.Body.Forward.Left*(b*c.Body.Width*.5);double d=SpatialCity.Curb(at.X,at.Z,out _,out _);Require(d>.02&&d<2.4,F($"Parked between kerb and lane, {d:F2} m at {at.X:F1} {at.Z:F1}"));}
                foreach(var o in parked)Require(o==c||!TrafficVehicle.Overlap(o.Body,c.Body),"Parked cars do not touch");
            }
            // One brought in front of the player's car.
            var s=Drive(life);var target=parked[0];var home=target.Home;target.Body.Position=target.Before=new TrafficVector(0,38);target.Body.Heading=target.HeadingBefore=Math.PI*.5;
            for(int t=0;t<120*14&&!(target.Dents.Count>0&&s.ForwardSpeed<.1f&&target.Velocity.Length<.01);t++)
            {life.Before(s);s.Step(new RefinedSpatialDrivingSession.Input(gas:target.Dents.Count==0&&s.ForwardSpeed<11,brake:target.Dents.Count>0));life.After(s);}
            double moved=target.Body.Position.Z-38;string all=F($"{parked.Count} of {bays.Count} bays, pushed {moved:F1} m, {target.Dents.Count} dents");
            Require(!target.Parked&&moved>.8&&target.Dents.Count>0&&life.World.Vehicles.Count==before+1&&life.World.Vehicles.Contains(target.Body),"A parked car is pushed away: "+all);
            foreach(var c in parked)Require(c==target||c.Parked,"The others stay asleep");
            life.Player.Position=new TrafficVector(4000,4000);life.Player.Speed=0;for(int i=0;i<16/CityLife.Dt;i++)life.Step();
            Require(target.Parked&&(target.Body.Position-home).Length<.01&&target.Dents.Count==0,"It is back in its bay when the player has left");
            Debug.Log("VECTOR LAB TOWN PARKING PASS | "+all);
        }
        // Drives from the start to a pole and holds the speed until the blow.
        private static string Ram(int stand,double speed,out bool broken,out double before,out double after,out CityLife life,out float dent)
        {
            life=new CityLife(0,0,parked:false);var s=Drive(life);var pole=SpatialCityScenery.Stands[stand];before=after=0;
            // This driver was tuned on 26 degrees of lock: the same angles as before, so the same blow.
            float lockShare=RefinedDrivingHandling.MaximumSteering/s.Car.SteeringLock;
            // Only this pole and the houses: trees and other poles are out of the way.
            for(int i=0;i<s.ObstacleField.Count;i++)if(i!=pole.Solid&&s.ObstacleField.Box(i).Max.y<=3)s.ObstacleField.Remove(i);
            int since=0;
            for(int t=0;t<120*45&&since<120*16&&(since<120*4||!life.Poles.Fallen.TrueForAll(p=>p.Asleep));t++)
            {
                var c=s.Center;var to=pole.Foot-c;var gate=Gate(pole)-c;if(gate.z>1&&since==0)to=gate;to.y=0;var h=s.Heading;h.y=0;h=h.normalized;double v=s.ForwardSpeed,off=Math.Atan2(Vector3.Dot(to,Vector3.Cross(Vector3.up,h)),Vector3.Dot(to,h));
                double want=(pole.Foot-c).magnitude>16?Math.Max(8,speed):speed;bool struck=since>0||(pole.Foot-c).magnitude<4&&v<before-.25;if(!struck)before=(pole.Foot-c).magnitude<6?Math.Max(before,v):v;else since++;
                if(since==60)after=v;
                life.Before(s);s.Step(struck?new RefinedSpatialDrivingSession.Input(0f,0f,since>60?1f:0f,0f):new RefinedSpatialDrivingSession.Input(v<want?Mathf.Clamp01((float)(want-v)):0f,0f,v>want+.3?.4f:0f,Mathf.Clamp((float)off*2.2f,-1,1)*lockShare));
                life.After(s);
            }
            broken=life.Poles.IsBroken(stand);dent=0;var node=s.Rig.Solver;var model=s.Rig.Model;
            for(int i=0;i<43;i++)for(int j=0;j<i;j++)dent=Math.Max(dent,Math.Abs((node.Position(i)-node.Position(j)).magnitude-(model.Node(i).Position-model.Node(j).Position).magnitude));
            string down="";foreach(var p in life.Poles.Fallen){float top=0,low=9;foreach(var q in p.Points){float y=p.At(q).y;top=Math.Max(top,y);low=Math.Min(low,y);}down+=F($" [{p.Number} mass {p.Mass:F0} foot went {(p.Foot-p.Stand.Foot).magnitude:F1} m, lies {low:F2}..{top:F2}, asleep {p.Asleep} ({p.Velocity.magnitude:F2} m/s, {p.Spin.magnitude:F2}/s) after {p.Age:F1} s]");}
            return F($"\n  limit {pole.Limit} at {before:F1} m/s -> {after:F1}, broken {broken}, dent {dent*100:F0} cm, left {(s.Center-pole.Foot).magnitude:F1} m{down}");
        }
        // Poles that come down across a car: they give a few swings and lie still.
        public static void PolesRest()
        {
            var stands=SpatialCityScenery.Stands;var picks=new List<int>();
            for(int kind=0;kind<3;kind++)for(int k=0;k<stands.Count;k++){var s=stands[k];if(s.Boards.Count>0||s.Lantern<0&&s.Heads.Count==0||s.Foot.z<80||Math.Abs(s.Foot.x)>14)continue;if((s.Lantern>=0?1:s.Heads[0].Walkers?0:2)==kind){picks.Add(k);break;}}
            var jobs=(from k in picks from way in Enumerable.Range(0,8) from off in new[]{1.8f,3f,4.5f} from head in new[]{0,.7,1.57} select (k,way:way*Math.PI/4,off,head)).ToArray();var took=new double[jobs.Length];
            System.Threading.Tasks.Parallel.For(0,jobs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},n=>
            {
                var (k,way,off,head)=jobs[n];var all=new TownPoles();var dir=new Vector3((float)Math.Cos(way),0,(float)Math.Sin(way));var pole=all.Break(k,dir*900);var at=stands[k].Foot+dir*off;int t=0;
                for(;t<120*30&&!pole.Asleep;t++){all.ClearCars();all.Car(new TrafficVector(at.x,at.z),head,default,0);all.Step();}took[n]=t/120.0;
            });
            double worst=took.Max(),usual=took.OrderBy(x=>x).ElementAt(took.Length/2);Require(worst<10&&usual<6,F($"Poles on a parked car lie still after {usual:F1} s, at most {worst:F1} s"));
            Debug.Log("VECTOR LAB TOWN POLE REST PASS | "+F($"{jobs.Length} poles on a parked car lie still after {usual:F1} s, at most {worst:F1} s"));
        }
        public static void Poles()
        {
            var stands=SpatialCityScenery.Stands;var pick=new[]{-1,-1,-1};double[] best={1e9,1e9,1e9};var kinds=new int[3];
            for(int k=0;k<stands.Count;k++)
            {
                var s=stands[k];if(s.Boards.Count>0||s.Lantern<0&&s.Heads.Count==0)continue;int kind=s.Lantern>=0?1:s.Heads[0].Walkers?0:2;kinds[kind]++;
                if(s.Foot.z<80||Math.Abs(s.Foot.x)>14)continue;double d=s.Foot.z;if(d>=best[kind])continue;
                best[kind]=d;pick[kind]=k;
            }
            Require(kinds[0]>0&&kinds[1]==SpatialCityScenery.Lanterns.Count&&kinds[2]>0&&Array.IndexOf(pick,-1)<0,"Lamps and both kinds of signals can be reached: "+string.Join(" ",pick));
            var runs=new[]{(0,1.5),(0,7),(1,3),(1,11),(2,6),(2,15)};var text=new string[runs.Length];var broken=new bool[runs.Length];var before=new double[runs.Length];var after=new double[runs.Length];var lives=new CityLife[runs.Length];
            System.Threading.Tasks.Parallel.For(0,runs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=4},n=>text[n]=Ram(pick[runs[n].Item1],runs[n].Item2,out broken[n],out before[n],out after[n],out lives[n],out _));
            string all=stands.Count+" poles"+string.Concat(text);
            for(int n=0;n<runs.Length;n++)
            {
                Require(Math.Abs(before[n]-runs[n].Item2)<1.5,"Speed at the blow, run "+n+": "+all);Require(broken[n]==(n%2==1),"Only a real blow breaks a pole, run "+n+": "+all);
                if(!broken[n]){Require(after[n]<before[n]*.75,"A pole that stands holds the car: "+all);continue;}
                Require(after[n]<before[n]-.3&&(n==5||after[n]>before[n]*.2),"Breaking it costs speed: "+all);
                foreach(var p in lives[n].Poles.Fallen)
                {
                    float low=9;for(int q=0;q<p.Points.Length;q++){var at=p.At(p.Points[q]);low=Math.Min(low,at.y-(float)SpatialCity.Height(at.x,at.z,out _,out _));}
                    bool onCar=TrafficVector.Dot(lives[n].Player.Position-new TrafficVector(p.Position.x,p.Position.z),lives[n].Player.Position-new TrafficVector(p.Position.x,p.Position.z))<49;
                    Require(low>0&&low<(onCar?1.6f:.4f)&&p.Asleep&&(p.Turned*Vector3.up).y<.75f&&(p.Foot-p.Stand.Foot).magnitude<30,F($"It ends lying on the ground: low {low:F2} on car {onCar} asleep {p.Asleep} up {(p.Turned*Vector3.up).y:F2} away {(p.Foot-p.Stand.Foot).magnitude:F1} | ")+all);
                    Require(lives[n].Poles.IsBroken(p.Number),"It is marked broken");
                }
            }
            Debug.Log("VECTOR LAB TOWN POLES PASS | "+all);
        }
        public static void Crash()
        {
            var life=new CityLife(6,0,parked:false);var s=Drive(life);var target=life.Cars[0];
            // Everybody else far off, the target ahead in our lane.
            foreach(var car in life.Cars)
            {
                life.World.Release(car.Body);car.Loose=true;car.Velocity=default;car.Body.Speed=0;car.Body.Heading=car.HeadingBefore=Math.PI*.5;
                car.Body.Position=car.Before=car==target?new TrafficVector(0,38):new TrafficVector(-3.5,-60-9*life.Cars.IndexOf(car));
            }
            double most=0,hit=0;int t=0;
            for(;t<120*12;t++)
            {
                life.Before(s);float v=s.ForwardSpeed;s.Step(new RefinedSpatialDrivingSession.Input(gas:life.Knocks==0&&v<13,brake:life.Knocks>0));life.After(s);
                if(life.Knocks>0&&hit==0)hit=v;most=Math.Max(most,target.Velocity.Length);
                if(life.Knocks>0&&s.ForwardSpeed<.1f&&target.Velocity.Length<.1)break;
            }
            double moved=target.Body.Position.Z-38;var node=s.Rig.Solver;float dent=0;var model=s.Rig.Model;
            for(int i=0;i<43;i++)for(int j=0;j<i;j++)dent=Math.Max(dent,Math.Abs((node.Position(i)-node.Position(j)).magnitude-(model.Node(i).Position-model.Node(j).Position).magnitude));
            string all=F($"hit at {hit:F1} m/s, the other car reached {most:F1} m/s and went {moved:F1} m, own dent {dent*100:F0} cm, {target.Dents.Count} dents of {(target.Dents.Count>0?target.Dents[0].Push.magnitude:0):F0} Ns, gap {target.Body.Position.Z-s.Center.z:F1} m");
            Require(target.Dents.Count>0&&most>hit*.35&&most<hit*.95,"The struck car takes part of the speed: "+all);
            Require(moved>1&&dent>.03f&&target.Body.Position.Z-s.Center.z>3.4,"Both are pushed and dented: "+all);
            // People step out of the way of a car that comes at them, and get up again when it was too late.
            var town=new CityLife(0,40,parked:false);int down=0,up=0;double x=0;
            for(int i=0;i<60/CityLife.Dt;i++)
            {
                var p=town.People[i/400%40];town.Player.Heading=p.Heading;town.Player.Speed=i%800<400?6:14;x=(400-i%400)*CityLife.Dt*town.Player.Speed-3;
                town.Player.Position=i%400==0||x>0?new TrafficVector(0,0)+p.Position-town.Player.Forward*Math.Max(0,x):town.Player.Position;
                town.Step();foreach(var q in town.People){if(q.Doing==CityLife.Doing.Down)down++;if(q.Doing==CityLife.Doing.Rise)up++;}
            }
            Require(town.Fallen>0&&down>0&&up>0,"Somebody run down lies and gets up: "+town.Fallen+" "+down+" "+up);
            town.Player.Position=new TrafficVector(4000,4000);town.Player.Speed=0;for(int i=0;i<20/CityLife.Dt;i++)town.Step();
            foreach(var p in town.People)Require(p.Doing!=CityLife.Doing.Down&&p.Doing!=CityLife.Doing.Rise&&p.Lying==0,F($"Everybody walks again: {town.People.IndexOf(p)} {p.Doing} {p.Act} lies {p.Lying:F2} within {p.Within} aim {p.Aim}"));
            Debug.Log("VECTOR LAB TOWN CRASH PASS | "+all+F($" | {town.Fallen} people fell and got up"));
        }
    }
}
