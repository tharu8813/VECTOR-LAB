using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The villages of the countryside: low houses under tiled and coloured roofs in walled yards, barns, silos, a hall for all and a
    // pavilion under the great tree, tractors and bales of straw. Every thing is made in a frame of its own, its front towards +z.
    public static partial class SpatialCityScenery
    {
        public enum Rural { House, OldHouse, Barn, Hall, Pavilion, Silo, Bales, Tractor, Greenhouse, Market, BusStop }
        public sealed class OuterBuilding
        {
            public Rural Kind;public Vector3 At;public float Turn,Wide,Deep,High;public int Seed;
            public Vector3 To(float x,float y,float z){float c=(float)Math.Cos(Turn),s=(float)Math.Sin(Turn);return At+new Vector3(x*c+z*s,y,-x*s+z*c);}
            public Vector3 Along{get{var p=To(1,0,0)-At;return p;}}
        }
        private static readonly List<OuterBuilding> outerBuildings=new List<OuterBuilding>();
        public static IReadOnlyList<OuterBuilding> OuterBuildings=>outerBuildings;
        private static readonly List<(Vector3 A,Vector3 B,float High,Part Of)> yardWalls=new List<(Vector3,Vector3,float,Part)>();
        private static readonly List<Vector3> powerPoles=new List<Vector3>();
        private static bool HomeNear(double x,double z,double room){foreach(var b in outerBuildings)if(Math.Abs(b.At.x-x)<room&&Math.Abs(b.At.z-z)<room)return true;return false;}
        private static bool InVillage(double x,double z)=>
            x>OuterLand.SunnyX-320&&x<OuterLand.SunnyX+280&&z>OuterLand.SunnyZ-240&&z<OuterLand.SunnyZ+180
            ||x>OuterLand.PineX-260&&x<OuterLand.PineX+340&&z>OuterLand.PineZ-220&&z<OuterLand.PineZ+340;
        private static void LayVillages()
        {
            yardWalls.Clear();powerPoles.Clear();var d=new Dice(9127);
            foreach(var w in OuterLand.Ways)
            {
                if(w.Name!="Sunny"&&w.Name!="Pine")continue;bool sunny=w.Name=="Sunny";int count=0;double lastPole=-99;
                double hx0=sunny?OuterLand.SunnyX:OuterLand.PineX,hz0=sunny?OuterLand.SunnyZ:OuterLand.PineZ;
                for(int side=-1;side<=1;side+=2)for(double s=60;s<w.Length-60;)
                {
                    OuterLand.At(w,s,0,out double mx,out double mz,out _,out _,out _);if(!InVillage(mx,mz)){s+=6;continue;}
                    // The middle belongs to the hall, the pavilion and the great tree.
                    double hub=Math.Sqrt((mx-hx0)*(mx-hx0)+(mz-hz0)*(mz-hz0));if(side>0&&hub<34){s+=6;continue;}
                    float wide=d.Range(9,13.5f),deep=d.Range(7,9);var kind=d.Next()<.28f?Rural.Barn:d.Next()<.45f?Rural.OldHouse:Rural.House;if(kind==Rural.Barn){wide=d.Range(11,17);deep=d.Range(8,11);}float yard=d.Range(6,10);
                    if(House(w,s+wide*.5+3,side,yard+deep*.5,kind,wide,deep,d)){count++;s+=wide+d.Range(9,17);}else s+=7;
                    // A second row behind the first here and there.
                    if(d.Next()<.45f)House(w,s-14,side,yard+deep+d.Range(15,22),d.Next()<.5f?Rural.House:Rural.Barn,d.Range(9,13),d.Range(7,9),d);
                }
                // Hall, pavilion, village market, rural bus stop, and great zelkova tree.
                double at=0,near=1e9;for(double s=0;s<w.Length;s+=2){OuterLand.At(w,s,0,out double x,out double z,out _,out _,out _);double far=(x-hx0)*(x-hx0)+(z-hz0)*(z-hz0);if(far<near){near=far;at=s;}}
                House(w,at-13,1,15,Rural.Hall,14,9,d);House(w,at+12,1,10,Rural.Pavilion,4.6f,4.6f,d);
                House(w,at-34,-1,12.5,Rural.Market,11.5f,7.5f,d);
                House(w,at+28,-1,4.6,Rural.BusStop,4.4f,2.2f,d);
                {OuterLand.At(w,at+21,w.Half+13,out double x,out double z,out _,out _,out _);if(OuterLand.Edge(x,z,out _,out _)>5)OuterTree(x,z,15,TreeShape.Kind.Zelkova,d);}
                for(double s=30;s<w.Length-26;s+=42)
                {
                    OuterLand.At(w,s,-(w.Half+1.5),out double x,out double z,out _,out _,out _);if(OuterLand.Edge(x,z,out _,out _)<1||s-lastPole>60&&powerPoles.Count>0)powerPoles.Add(new Vector3(float.NaN,0,0));if(OuterLand.Edge(x,z,out _,out _)<1)continue;
                    lastPole=s;powerPoles.Add(new Vector3((float)x,(float)OuterLand.Rise(x,z),(float)z));
                }
                powerPoles.Add(new Vector3(float.NaN,0,0));
            }
            // Scenic cherry & zelkova tree avenue and roadside rural bus stops along outer country roads.
            foreach(var w in OuterLand.Ways)
            {
                if(w.Kind!=OuterLand.Kind.Country||w.Name=="Airport")continue;
                double fromS=w.Name=="East"&&w.A.Gate>=0?715:w.A.Gate>=0?80:35;
                for(double s=fromS;s<w.Length-35;s+=28)
                    foreach(int side in new[]{-1,1})
                    {
                        OuterLand.At(w,s,side*(w.Half+5.2),out double tx,out double tz,out _,out _,out _);
                        if(OuterLand.Edge(tx,tz,out _,out _)>3.2&&!HomeNear(tx,tz,9))
                            OuterTree(tx,tz,d.Range(6.8f,10.5f),d.Next()<.45f?TreeShape.Kind.Cherry:TreeShape.Kind.Zelkova,d,false);
                    }
                if(w.A.Gate<0&&w.Length>200&&(w.Name=="East"||w.Name=="SouthEast"))House(w,w.Length*.45,1,5.2,Rural.BusStop,4.4f,2.2f,d);
            }
            // Silos, greenhouses, bales and tractors at the edges of the fields.
            for(int k=0;k<1800&&d.Next()>=0;k++)
            {
                int have=0;foreach(var b in outerBuildings)if(b.Kind>=Rural.Silo&&b.Kind<=Rural.Greenhouse)have++;if(have>=68)break;
                double x=2300+d.Next()*2200,z=-2150+d.Next()*3650;if(!OuterLand.Beyond(x,z))continue;double edge=OuterLand.Edge(x,z,out double gx,out double gz);if(edge<5||edge>34||!Wood(x,z)||HomeNear(x,z,16)||Steep(x,z,6))continue;
                var kind=have%6==0?Rural.Silo:(have%6==1||have%6==4)?Rural.Greenhouse:have%6==2?Rural.Tractor:Rural.Bales;
                float w_=kind==Rural.Silo?4.4f:kind==Rural.Greenhouse?6.4f:kind==Rural.Tractor?1.9f:5;
                float dp_=kind==Rural.Silo?4.4f:kind==Rural.Greenhouse?18f:kind==Rural.Tractor?3.4f:2.6f;
                // Leave full AABB corner radius clear of the carriageway, regardless of yaw.
                if(edge<Math.Sqrt(w_*w_+dp_*dp_)*.75+3.0)continue;
                float h_=kind==Rural.Silo?d.Range(7,10):kind==Rural.Greenhouse?3.0f:kind==Rural.Tractor?2.3f:1.25f;
                Put_(kind,x,z,Math.Atan2(-gx,-gz)+(d.Next()-.5)*.8,w_,dp_,h_,d);
            }
            void PutModel(string name,Vector3 at,Vector3 way,float scale=1){if(!OldStreets&&SpatialCity.Curb(at.x,at.z,out _,out _)<-.2)models.Add(new Model(name,at,way,scale));}
            // Attach 3D street asset models to village power poles and farmhouse yards.
            int poleIdx=0;
            foreach(var p in powerPoles)if(!float.IsNaN(p.x))
            {
                outerSolids.Add(new StaticBoxContact(p-new Vector3(.15f,1,.15f),p+new Vector3(.15f,4,.15f)));
                var along=Vector3.forward;var side=Vector3.right;
                PutModel("Insulators",p+Vector3.up*7.85f,along,1.35f);
                if(poleIdx%3==0)PutModel("Transformer",p+Vector3.up*6.7f+side*.35f,side,1.25f);
                if(poleIdx%2==0)PutModel("CableBox",p+Vector3.up*6.1f-side*.16f,-side,1.5f);
                if(poleIdx%4==1)PutModel("PowerBox",p+Vector3.up*1.7f+side*.18f,side,1.05f);
                poleIdx++;
            }
            foreach(var b in outerBuildings)
            {
                if(b.Kind!=Rural.House&&b.Kind!=Rural.OldHouse&&b.Kind!=Rural.Hall)continue;
                var front=b.To(0,0,1)-b.At;var right=b.To(1,0,0)-b.At;float hx=b.Wide*.5f,hz=b.Deep*.5f;
                Vector3 OnGround(float lx,float lz){var q=b.To(lx,0,lz);q.y=(float)OuterLand.Rise(q.x,q.z);return q;}
                // Yard pots, crates, outdoor chairs, planters and older AC units from the 3D asset library.
                PutModel("Pot",OnGround(-hx+.8f,hz+.55f),front,2.1f);
                if(b.Seed%2==0)PutModel("Pot",OnGround(hx-.8f,hz+.55f),front,1.8f);
                if(b.Kind==Rural.House){PutModel("AirconOld",OnGround(hx+.35f,-hz*.2f),right,.95f);PutModel("Planter",OnGround(-hx*.45f,hz+1.65f),front);}
                if(b.Kind==Rural.OldHouse||b.Seed%3==0){PutModel("Crate",OnGround(-hx-.55f,hz*.3f),-right);PutModel("Box",OnGround(-hx-.55f,hz*.3f-.75f),-right,.95f);}
                if(b.Kind==Rural.Hall){PutModel("Planter",OnGround(-hx*.6f,hz+2.1f),front);PutModel("Planter",OnGround(hx*.6f,hz+2.1f),front);PutModel("Chair",OnGround(-2.8f,hz+1.1f),front,.95f);PutModel("Chair",OnGround(2.8f,hz+1.1f),front,.95f);}
                else if(b.Seed%2==1){PutModel("Chair",OnGround(hx*.45f,hz+1.25f),front,.92f);}
                // Yard trees (zelkova / cherry) beside houses where space allows.
                if(b.Seed%2==0){var tp=b.To((b.Seed%4==0?1:-1)*(hx+3.4f),0,-hz*.2f);if(OuterLand.Edge(tp.x,tp.z,out _,out _)>3.5)OuterTree(tp.x,tp.z,d.Range(5.5f,8.5f),b.Seed%3==0?TreeShape.Kind.Cherry:TreeShape.Kind.Zelkova,d,false);}
            }
            foreach(var (a,b,high,_) in yardWalls){var way=b-a;outerSolids.Add(StaticBoxContact.Turned((a+b)*.5f+Vector3.up*(high*.5f-.3f),new Vector3(way.magnitude*.5f,high*.5f+.3f,.13f),new Vector3(way.x,0,way.z).normalized));}
        }
        private static bool Steep(double x,double z,double r)=>Math.Abs(OuterLand.Rise(x+r,z)-OuterLand.Rise(x-r,z))+Math.Abs(OuterLand.Rise(x,z+r)-OuterLand.Rise(x,z-r))>r*.34;
        private static void Put_(Rural kind,double x,double z,double turn,float wide,float deep,float high,Dice d)
        {
            // On the lowest of its corners' ground, with a plinth under the rest.
            var b=new OuterBuilding{Kind=kind,Turn=(float)turn,Wide=wide,Deep=deep,High=high,Seed=d.Index(9999),At=new Vector3((float)x,0,(float)z)};double top=-99;foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=b.To(i*wide*.5f,0,j*deep*.5f);top=Math.Max(top,OuterLand.Rise(p.x,p.z));}b.At=new Vector3((float)x,(float)top+(kind<=Rural.Hall?.18f:0),(float)z);
            outerBuildings.Add(b);if(kind==Rural.Pavilion||kind==Rural.BusStop){foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=b.To(i*(wide*.5f-.3f),0,j*(deep*.5f-.3f));outerSolids.Add(new StaticBoxContact(p-new Vector3(.13f,.6f,.13f),p+new Vector3(.13f,3,.13f)));}return;}
            outerSolids.Add(StaticBoxContact.Turned(b.At+Vector3.up*(high*.5f-.5f),new Vector3(wide*.5f,high*.5f+.5f,deep*.5f),b.Along));
        }
        private static bool House(OuterLand.Way w,double s,int side,double off,Rural kind,float wide,float deep,Dice d)
        {
            if(s<40||s>w.Length-40)return false;OuterLand.At(w,s,side*(w.Half+off),out double x,out double z,out _,out double tx,out double tz);double reach=Math.Max(wide,deep)*.5,diag=Math.Sqrt(wide*wide+deep*deep)*.5;
            if(OuterLand.Edge(x,z,out _,out _)<diag*1.45+2.0||Steep(x,z,reach)||!Wood(x,z))return false;foreach(var o in outerBuildings){double far=(o.At.x-x)*(o.At.x-x)+(o.At.z-z)*(o.At.z-z),room=reach+Math.Max(o.Wide,o.Deep)*.5+2.6;if(far<room*room)return false;}
            // Its front towards the road.
            double fx=side*tz,fz=-side*tx;float high=kind==Rural.House?d.Next()<.3f?5.9f:3.1f:kind==Rural.Barn?d.Range(3.6f,4.6f):kind==Rural.Hall?3.6f:kind==Rural.Pavilion?2.7f:2.8f;Put_(kind,x,z,Math.Atan2(fx,fz),wide,deep,high,d);
            if(kind!=Rural.House&&kind!=Rural.OldHouse||off>deep*.5+12)return true;
            // A low wall round the yard, open in front of the door.
            var b=outerBuildings[outerBuildings.Count-1];float front=(float)off-1.9f,half=wide*.5f+2.2f,gate=1.9f;var of=kind==Rural.OldHouse?Part.Ashlar:d.Next()<.45f?Part.WallRedBrick:Part.WallPlaster;
            void Fence(float ax,float az,float bx,float bz){var p=b.To(ax,0,az);var q=b.To(bx,0,bz);int n=Math.Max(1,(int)Math.Ceiling((q-p).magnitude/4));for(int k=0;k<n;k++){var u=p+(q-p)*(k/(float)n);var v=p+(q-p)*((k+1)/(float)n);var m=(u+v)*.5f;if(OuterLand.Edge(m.x,m.z,out _,out _)<1.1)continue;bool taken=false;foreach(var o in outerBuildings)if(o!=b&&(o.At-m).magnitude<Math.Max(o.Wide,o.Deep)*.5f+1.4f)taken=true;if(taken)continue;u.y=(float)OuterLand.Rise(u.x,u.z);v.y=(float)OuterLand.Rise(v.x,v.z);yardWalls.Add((u,v,1.15f,of));}}
            Fence(-half,front,-gate,front);Fence(gate,front,half,front);Fence(-half,-deep*.5f,-half,front);Fence(half,-deep*.5f,half,front);return true;
        }

        // ---- as shapes ----

        private static void DrawVillages(OuterBuild on)
        {
            foreach(var b in outerBuildings)
            {
                var own=new Dictionary<Part,MapBuilder>();MapBuilder B(Part p){if(!own.TryGetValue(p,out var m))own.Add(p,m=new MapBuilder());return m;}
                DrawRural(b,B);foreach(var pair in own)on.On(pair.Key,pair.Key==Part.Dark||pair.Key==Part.Glass||pair.Key==Part.Wood&&b.Kind!=Rural.Pavilion?See.Near:b.Kind>=Rural.Bales?See.Near:See.Middle,b.At.x,b.At.z).Append(pair.Value,b.At,b.Turn,1,1);
            }
            foreach(var (a,b,high,of) in yardWalls)
            {
                var side=Vector3.Cross(Vector3.up,b-a).normalized*.12f;var up=Vector3.up*high;var low=Vector3.up*-.5f;var m=on.On(of,See.Near,a.x,a.z);foreach(int q in new[]{-1,1})m.Quad(a+side*q+low,a+side*q+up,b+side*q+up,b+side*q+low,side*q);
                // Photographed Korean giwa tiles along the top of the yard wall.
                var cap=on.On(Part.Giwa,See.Near,a.x,a.z);foreach(int q in new[]{-1,1})cap.Quad(a+up+Vector3.up*.14f,a+up+side*(q*2.1f),b+up+side*(q*2.1f),b+up+Vector3.up*.14f,side*q+up);
                foreach(var (e,way) in new[]{(a,a-b),(b,b-a)})m.Quad(e-side+low,e-side+up,e+side+up,e+side+low,way);
            }
            Vector3 last=default;bool joined=false;int poleLamp=0;foreach(var p in powerPoles)
            {
                if(float.IsNaN(p.x)){joined=false;continue;}var post=on.On(Part.Curb,See.Near,p.x,p.z);post.Rod(p-Vector3.up*.5f,p+Vector3.up*8.4f,.16f,.11f,8);var metal=on.On(Part.Metal,See.Near,p.x,p.z);metal.Box(p.x-.8f,p.x+.8f,p.y+7.7f,p.y+7.8f,p.z-.05f,p.z+.05f,true);
                if(poleLamp++%2==0){metal.Rod(p+Vector3.up*6.4f,p+new Vector3(.9f,6.7f,0),.035f,.03f,5);on.On(Part.Lamp,See.Near,p.x,p.z).Box(p.x+.75f,p.x+1.15f,p.y+6.60f,p.y+6.72f,p.z-.16f,p.z+.16f,true);}
                if(joined)foreach(float o in new[]{-.7f,.7f})for(int k=0;k<6;k++)
                {Vector3 P(int i){float t=i/6f;return last+(p-last)*t+new Vector3(o,7.85f-4*1.1f*t*(1-t),0);}on.On(Part.Cable,See.Near,p.x,p.z).Rod(P(k),P(k+1),.015f,.015f,3,false);}
                last=p;joined=true;
            }
        }
        private static void Gable(MapBuilder roof,MapBuilder end,float hx,float hz,float y,float rise,float over)
        {
            // The ridge runs along x.
            const float thick=.16f;float slope=rise/hz,low=y-over*slope;var top=y+rise;
            foreach(int q in new[]{-1,1})
            {
                var n=new Vector3(0,hz,q*rise);var a=new Vector3(-hx-over,low,q*(hz+over));var b=new Vector3(-hx-over,top,0);var c=new Vector3(hx+over,top,0);var e=new Vector3(hx+over,low,q*(hz+over));var t=Vector3.up*thick;
                roof.Quad(a+t,b+t,c+t,e+t,n);roof.Quad(a,b,c,e,-n);roof.Quad(a,a+t,e+t,e,new Vector3(0,0,q));foreach(var (u,v,x) in new[]{(a,b,-1),(e,c,1)})roof.Quad(u,u+t,v+t,v,new Vector3(x,0,0));
                // Half of each end wall under it.
                foreach(int x in new[]{-1,1})end.Quad(new Vector3(x*hx,y,0),new Vector3(x*hx,y,q*hz),new Vector3(x*hx,y+rise*.5f,q*hz*.5f),new Vector3(x*hx,y+rise,0),new Vector3(x,0,0));
            }
        }
        private static void DrawRural(OuterBuilding b,Func<Part,MapBuilder> B)
        {
            float hx=b.Wide*.5f,hz=b.Deep*.5f,y=b.High;var d=new Dice(b.Seed);const float under=-1.4f;
            void Pane(float x0,float x1,float y0,float y1,float z,int way)
            {
                // Deep-framed window: glass recessed behind jambs, projecting stone sill, lintel, mullion and transom.
                float g=z+way*.018f,jamb=z+way*.085f,lintel=z+way*.095f,sill=z+way*.125f;
                float z0j=Math.Min(z,jamb),z1j=Math.Max(z,jamb),z0l=Math.Min(z,lintel),z1l=Math.Max(z,lintel),z0s=Math.Min(z,sill),z1s=Math.Max(z,sill);
                B(Part.LitGlass).Quad(new Vector3(x0,y0,g),new Vector3(x0,y1,g),new Vector3(x1,y1,g),new Vector3(x1,y0,g),new Vector3(0,0,way));
                B(Part.Trim).Box(x0-.08f,x0+.015f,y0,y1,z0j,z1j,true);B(Part.Trim).Box(x1-.015f,x1+.08f,y0,y1,z0j,z1j,true);
                B(Part.Trim).Box(x0-.11f,x1+.11f,y1-.01f,y1+.095f,z0l,z1l,true);
                B(Part.Ashlar).Box(x0-.13f,x1+.13f,y0-.085f,y0+.015f,z0s,z1s,true);
                float m=(x0+x1)*.5f,tr=y0+(y1-y0)*.68f,m0=Math.Min(g,z+way*.055f),m1=Math.Max(g,z+way*.055f);
                B(Part.Trim).Box(m-.026f,m+.026f,y0,y1,m0,m1,true);
                if(y1-y0>1.1f)B(Part.Trim).Box(x0,x1,tr-.02f,tr+.02f,m0,m1,true);
            }
            void SidePane(float z0,float z1,float y0,float y1,float x,int way)
            {
                float g=x+way*.018f,jamb=x+way*.08f,sill=x+way*.115f;
                float x0j=Math.Min(x,jamb),x1j=Math.Max(x,jamb),x0s=Math.Min(x,sill),x1s=Math.Max(x,sill);
                B(Part.LitGlass).Quad(new Vector3(g,y0,z0),new Vector3(g,y1,z0),new Vector3(g,y1,z1),new Vector3(g,y0,z1),new Vector3(way,0,0));
                B(Part.Trim).Box(x0j,x1j,y0,y1,z0-.075f,z0+.015f,true);B(Part.Trim).Box(x0j,x1j,y0,y1,z1-.015f,z1+.075f,true);
                B(Part.Trim).Box(x0j,x1j,y1-.01f,y1+.085f,z0-.095f,z1+.095f,true);
                B(Part.Ashlar).Box(x0s,x1s,y0-.08f,y0+.015f,z0-.11f,z1+.11f,true);
                float m=(z0+z1)*.5f,m0=Math.Min(g,x+way*.05f),m1=Math.Max(g,x+way*.05f);
                B(Part.Trim).Box(m0,m1,y0,y1,m-.024f,m+.024f,true);
            }
            switch(b.Kind)
            {
                case Rural.House:
                {
                    var wall=b.Seed%4==0?Part.WallRedBrick:b.Seed%4==1?Part.WallStucco:b.Seed%4==2?Part.WallPlaster:Part.WallDarkBrick;
                    B(wall).Box(-hx,hx,under,y,-hz,hz);B(Part.Ashlar).Box(-hx-.35f,hx+.35f,under,-.02f,-hz-.35f,hz+1.5f);
                    // Corner pilasters and ground water-table plinth soften the raw box silhouette.
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                        B(Part.Trim).Box(sx*hx-(sx>0?.12f:.045f),sx*hx+(sx>0?.045f:.12f),-.02f,y,sz*hz-(sz>0?.12f:.045f),sz*hz+(sz>0?.045f:.12f),true);
                    B(Part.Ashlar).Box(-hx-.06f,hx+.06f,-.02f,.36f,-hz-.06f,hz+.06f,true);
                    var roof=b.Seed%4==0?Part.Giwa:b.Seed%4==1?Part.RoofRed:b.Seed%4==2?Part.Blue:Part.RoofGreen;
                    if(b.Seed%7==0){B(Part.RoofGreen).Box(-hx-.3f,hx+.3f,y,y+.22f,-hz-.3f,hz+.3f,true);B(Part.Blue).Rod(new Vector3(hx*.5f,y+.2f,-hz*.3f),new Vector3(hx*.5f,y+1.9f,-hz*.3f),.8f,.7f,12);}
                    else if(b.Seed%2==0)Hip(B(roof),-hx-.75f,hx+.75f,-hz-.75f,hz+.75f,y+.02f,hz*.62f);else Gable(B(roof),B(wall),hx,hz,y,hz*.55f,.68f);
                    B(Part.Trim).Box(-hx-.7f,hx+.7f,y-.12f,y+.03f,-hz-.7f,hz+.7f,true);
                    // Small chimney on pitched roofs.
                    if(b.Seed%3==0&&b.Seed%7!=0){float cx=-hx*.55f,cz=-hz*.25f;B(Part.WallRedBrick).Box(cx-.26f,cx+.26f,y+.2f,y+hz*.52f+.85f,cz-.26f,cz+.26f,true);B(Part.Trim).Box(cx-.31f,cx+.31f,y+hz*.52f+.85f,y+hz*.52f+.94f,cz-.31f,cz+.31f,true);}
                    // Rooftop solar panel on some modern rural homes.
                    if(b.Seed%3==1&&b.Seed%7!=0){B(Part.Dark).Box(-1.6f,1.6f,y+hz*.26f,y+hz*.32f,hz*.25f,hz*.72f,true);B(Part.Metal).Box(-1.66f,1.66f,y+hz*.24f,y+hz*.27f,hz*.22f,hz*.75f,true);}
                    int floors=y>4?2:1;for(int f=0;f<floors;f++)
                    {
                        float at=f*2.85f;
                        Pane(-hx+.9f,-hx+3.1f,at+.7f,at+2.2f,hz,1);Pane(hx-3.1f,hx-.9f,at+.4f,at+2.3f,hz,1);
                        Pane(-hx+1.2f,-hx+2.7f,at+1,at+2.1f,-hz,-1);Pane(hx-2.8f,hx-1.4f,at+1,at+2.1f,-hz,-1);
                        if(hz>2.8f){SidePane(-.85f,.85f,at+.95f,at+2.1f,hx,1);SidePane(-.85f,.85f,at+.95f,at+2.1f,-hx,-1);}
                    }
                    // Recessed door surround (jambs + lintel), porch steps, downspout and optional low yard wall.
                    B(Part.Wood).Box(-.55f,.55f,0,2.1f,hz+.02f,hz+.085f);
                    B(Part.Trim).Box(-.66f,-.55f,0,2.1f,hz,hz+.12f,true);B(Part.Trim).Box(.55f,.66f,0,2.1f,hz,hz+.12f,true);
                    B(Part.Trim).Box(-.70f,.70f,2.1f,2.22f,hz,hz+.135f,true);
                    B(Part.Ashlar).Box(-1.15f,1.15f,-.28f,-.14f,hz+1.5f,hz+1.92f,true);B(Part.Ashlar).Box(-1.15f,1.15f,-.42f,-.28f,hz+1.92f,hz+2.28f,true);
                    B(Part.Metal).Rod(new Vector3(hx+.06f,-.02f,hz+.06f),new Vector3(hx+.06f,y-.08f,hz+.06f),.038f,.038f,6,false);
                    if(b.Seed%2==0){B(Part.Ashlar).Box(hx+.35f,hx+2.4f,under,1.05f,hz+1.1f,hz+1.34f,true);B(Part.Trim).Box(hx+.30f,hx+2.45f,1.05f,1.13f,hz+1.06f,hz+1.38f,true);}
                    B(Part.Lamp).Box(-.18f,.18f,2.24f,2.34f,hz+.04f,hz+.14f,true);B(Part.Metal).Box(-1.3f,1.3f,2.38f,2.46f,hz,hz+1.35f,true);foreach(int q in new[]{-1,1})B(Part.Metal).Rod(new Vector3(q*1.2f,0,hz+1.25f),new Vector3(q*1.2f,2.38f,hz+1.25f),.03f,.03f,5,false);break;
                }
                case Rural.OldHouse:
                {
                    // Traditional hanok farmhouse: dressed stone plinth, plastered walls, timber maru porch, photographed giwa roof and jangdokdae jars.
                    B(Part.Ashlar).Box(-hx-.55f,hx+.55f,under,0,-hz-.55f,hz+.55f);B(Part.WallPlaster).Box(-hx,hx,0,y,-hz,hz-1.3f);B(Part.Wood).Box(-hx,hx,.05f,.44f,hz-1.3f,hz,true);int n=Math.Max(3,(int)(b.Wide/2.6f));
                    for(int k=0;k<=n;k++){float x=-hx+.1f+(b.Wide-.2f)*k/n;B(Part.Wood).Box(x-.11f,x+.11f,0,y,hz-.22f,hz);B(Part.Wood).Box(x-.11f,x+.11f,0,y,hz-1.33f,hz-1.27f);B(Part.Wood).Box(x-.11f,x+.11f,0,y,-hz-.03f,-hz);if(k<n){float x1=x+(b.Wide-.2f)/n;B(Part.LitGlass).Quad(new Vector3(x+.4f,.5f,hz-1.25f),new Vector3(x+.4f,2.15f,hz-1.25f),new Vector3(x1-.4f,2.15f,hz-1.25f),new Vector3(x1-.4f,.5f,hz-1.25f),Vector3.forward);for(int g=1;g<4;g++){float u=x+.4f+(x1-x-.8f)*g/4;B(Part.Wood).Box(u-.02f,u+.02f,.5f,2.15f,hz-1.28f,hz-1.23f);}B(Part.Wood).Box(x+.4f,x1-.4f,1.3f,1.35f,hz-1.28f,hz-1.23f);}}
                    B(Part.Wood).Box(-hx-.1f,hx+.1f,y-.25f,y,hz-.22f,hz+.02f,true);Hip(B(Part.Giwa),-hx-1.2f,hx+1.2f,-hz-1.2f,hz+1.2f,y+.05f,hz*.74f);B(Part.Wood).Box(-hx-1.15f,hx+1.15f,y-.06f,y+.05f,-hz-1.15f,hz+1.15f,true);
                    // Jangdokdae terrace and soy sauce jars beside the house.
                    B(Part.Ashlar).Box(hx+.55f,hx+1.9f,-.15f,.18f,-hz+.2f,-hz+3.6f,true);
                    for(int k=0;k<5;k++){float x=hx+.9f+(k%2)*.55f,z=-hz+.6f+k*.6f;B(Part.Soil).Rod(new Vector3(x,.18f,z),new Vector3(x,.60f,z),.2f,.27f,9,false);B(Part.Soil).Rod(new Vector3(x,.60f,z),new Vector3(x,.82f,z),.27f,.15f,9);}break;
                }
                case Rural.Barn:
                {
                    var skin=b.Seed%2==0?Part.Cladding:Part.Blue;B(skin).Box(-hx,hx,under,y,-hz,hz);Gable(B(b.Seed%3==0?Part.RoofRed:Part.Cladding),B(skin),hx,hz,y,hz*.42f,.4f);
                    // Structural corner posts, eaves trim, and framed sliding barn door.
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})B(Part.Metal).Box(sx*hx-.07f,sx*hx+.07f,0,y,sz*hz-.07f,sz*hz+.07f,true);
                    B(Part.Metal).Box(-hx-.42f,hx+.42f,y-.12f,y+.02f,-hz-.42f,hz+.42f,true);
                    float dw=hx*.45f,dh=y*.82f;B(Part.Dark).Box(-dw,dw,0,dh,hz,hz+.04f);
                    B(Part.Metal).Box(-dw-.06f,dw+.06f,dh-.06f,dh+.04f,hz+.03f,hz+.08f,true);B(Part.Metal).Box(-dw-.06f,-dw+.04f,0,dh,hz+.03f,hz+.08f,true);B(Part.Metal).Box(dw-.04f,dw+.06f,0,dh,hz+.03f,hz+.08f,true);
                    B(Part.Metal).Box(-dw,dw,dh*.48f-.03f,dh*.48f+.03f,hz+.03f,hz+.07f,true);B(Part.Metal).Box(-.03f,.03f,0,dh,hz+.03f,hz+.07f,true);
                    B(Part.Metal).Box(-hx*.48f,hx*.95f,dh+.04f,dh+.10f,hz,hz+.11f,true);
                    B(Part.Ashlar).Box(-hx*.5f,hx*.5f,under,.0f,hz,hz+1.2f);Pane(hx*.55f,hx*.86f,1.4f,2.2f,hz,1);break;
                }
                case Rural.Hall:
                {
                    B(Part.WallGranite).Box(-hx-.6f,hx+.6f,under,0,-hz-.6f,hz+2.6f);B(Part.WallRedBrick).Box(-hx,hx,0,y,-hz,hz);
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})B(Part.WallGranite).Box(sx*hx-.18f,sx*hx+.18f,0,y,sz*hz-.18f,sz*hz+.18f,true);
                    B(Part.Trim).Box(-hx-.25f,hx+.25f,y-.22f,y+.02f,-hz-.25f,hz+.25f,true);
                    Gable(B(Part.Giwa),B(Part.WallStucco),hx,hz,y,2.1f,.95f);Pane(-hx+1,-hx+3.6f,.8f,2.4f,hz,1);Pane(hx-3.6f,hx-1,.8f,2.4f,hz,1);Pane(-1.2f,1.2f,0,2.3f,hz,1);
                    if(hz>3.2f){SidePane(-1.4f,1.4f,.9f,2.3f,hx,1);SidePane(-1.4f,1.4f,.9f,2.3f,-hx,-1);}
                    B(Part.WallGranite).Box(-2,2,2.6f,2.82f,hz,hz+2.2f,true);B(Part.Lamp).Box(-.6f,.6f,2.52f,2.60f,hz+1.0f,hz+1.3f,true);foreach(int q in new[]{-1,1})B(Part.WallGranite).Box(q*1.8f-.14f,q*1.8f+.14f,0,2.6f,hz+1.9f,hz+2.16f);
                    B(Part.WallGranite).Box(-2.1f,2.1f,-.26f,-.12f,hz+2.6f,hz+3.05f,true);B(Part.WallGranite).Box(-2.1f,2.1f,-.40f,-.26f,hz+3.05f,hz+3.45f,true);
                    // A flag pole and wooden pyeongsang benches.
                    B(Part.Metal).Rod(new Vector3(-hx-.9f,-.5f,hz+2),new Vector3(-hx-.9f,7.5f,hz+2),.05f,.03f,8);B(Part.LineYellow).Quad(new Vector3(-hx-.9f,7.3f,hz+2),new Vector3(-hx-.9f,6.4f,hz+2),new Vector3(-hx+.4f,6.4f,hz+2),new Vector3(-hx+.4f,7.3f,hz+2),Vector3.forward);B(Part.LineYellow).Quad(new Vector3(-hx-.9f,7.3f,hz+1.99f),new Vector3(-hx-.9f,6.4f,hz+1.99f),new Vector3(-hx+.4f,6.4f,hz+1.99f),new Vector3(-hx+.4f,7.3f,hz+1.99f),Vector3.back);
                    foreach(int q in new[]{-1,1})B(Part.Wood).Box(q*4-1.2f,q*4+1.2f,.38f,.48f,hz+.35f,hz+1.15f,true);break;
                }
                case Rural.Pavilion:
                {
                    // Traditional Korean jeongja pavilion with stone plinth, lacquered pillars, dancheong eaves and giwa roof.
                    B(Part.Ashlar).Box(-hx-.3f,hx+.3f,under,.15f,-hz-.3f,hz+.3f,true);
                    foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})B(Part.Lacquer).Rod(new Vector3(i*(hx-.3f),.1f,j*(hz-.3f)),new Vector3(i*(hx-.3f),y,j*(hz-.3f)),.13f,.12f,10,false);B(Part.Wood).Box(-hx,hx,.44f,.56f,-hz,hz,true);
                    foreach(int q in new[]{-1,1}){B(Part.Wood).Box(-hx+.2f,hx-.2f,.95f,1.02f,q*(hz-.1f)-.04f,q*(hz-.1f)+.04f,true);B(Part.Dancheong).Box(-hx,hx,y-.24f,y,q*(hz-.3f)-.11f,q*(hz-.3f)+.11f,true);}B(Part.Dancheong).Box(-hx-.85f,hx+.85f,y-.02f,y+.12f,-hz-.85f,hz+.85f,true);Hip(B(Part.Giwa),-hx-1.05f,hx+1.05f,-hz-1.05f,hz+1.05f,y+.12f,1.65f);break;
                }
                case Rural.Greenhouse:
                {
                    // Iconic Korean rural arched vinyl greenhouse with steel ribs and end doors.
                    const int arc=10;var skin=new Vector3[2,arc+1];
                    for(int k=0;k<=arc;k++){double a=Math.PI*k/arc;float px=-(float)Math.Cos(a)*hx,py=(float)Math.Sin(a)*y;skin[0,k]=new Vector3(px,py,-hz);skin[1,k]=new Vector3(px,py,hz);}
                    B(Part.White).Sheet(skin,Vector3.up);
                    for(float rz=-hz;rz<=hz+.01f;rz+=2.2f)for(int k=0;k<arc;k++){double a0=Math.PI*k/arc,a1=Math.PI*(k+1)/arc;B(Part.Metal).Rod(new Vector3(-(float)Math.Cos(a0)*hx,(float)Math.Sin(a0)*y,rz),new Vector3(-(float)Math.Cos(a1)*hx,(float)Math.Sin(a1)*y,rz),.035f,.035f,5,false);}
                    foreach(int q in new[]{-1,1})
                    {
                        // Close the full semicircular arch end-wall cleanly without crescent gaps.
                        for(int k=0;k<arc;k++){double a0=Math.PI*k/arc,a1=Math.PI*(k+1)/arc;float x0=-(float)Math.Cos(a0)*hx,y0=(float)Math.Sin(a0)*y,x1=-(float)Math.Cos(a1)*hx,y1=(float)Math.Sin(a1)*y;B(Part.White).Quad(new Vector3(0,0,q*hz),new Vector3(x0,y0,q*hz),new Vector3(x1,y1,q*hz),new Vector3(x1,y1,q*hz),Vector3.forward*q);}
                        B(Part.Dark).Box(-.75f,.75f,0,1.95f,q*hz-.07f,q*hz+.07f);
                    }break;
                }
                case Rural.Silo:B(Part.Cladding).Rod(new Vector3(0,under,0),new Vector3(0,y,0),hx,hx,20,false);B(Part.Metal).Rod(new Vector3(0,y,0),new Vector3(0,y+1.7f,0),hx+.1f,.25f,20);for(int k=0;k<(int)(y/.6f);k++)B(Part.Metal).Box(-.25f,.25f,.6f+k*.6f,.64f+k*.6f,hz+.05f,hz+.12f,true);foreach(int q in new[]{-1,1})B(Part.Metal).Box(q*.27f-.02f,q*.27f+.02f,.3f,y,hz+.02f,hz+.14f);break;
                case Rural.Bales:for(int k=0;k<5;k++){float x=k<3?-1.65f+k*1.65f:-.8f+(k-3)*1.65f,h=k<3?.62f:1.72f;if(k>=3&&b.Seed%2==0)continue;B(Part.White).Rod(new Vector3(x,h,-.7f),new Vector3(x,h,.7f),.62f,.62f,14);}break;
                case Rural.Tractor:
                {
                    var paint=b.Seed%2==0?Part.Red:Part.Blue;B(paint).Box(-.36f,.36f,.75f,1.35f,.1f,1.65f,true);B(Part.Dark).Box(-.34f,.34f,.55f,.78f,-1.2f,1.55f,true);B(Part.Dark).Box(-.3f,.3f,.8f,1.28f,1.65f,1.67f);foreach(int q in new[]{-1,1}){B(Part.Dark).Rod(new Vector3(q*.52f,.72f,-.85f),new Vector3(q*.92f,.72f,-.85f),.72f,.72f,18);B(Part.LineYellow).Rod(new Vector3(q*.90f,.72f,-.85f),new Vector3(q*.94f,.72f,-.85f),.36f,.36f,12);B(Part.Dark).Rod(new Vector3(q*.52f,.42f,1.15f),new Vector3(q*.80f,.42f,1.15f),.42f,.42f,14);B(Part.LineYellow).Rod(new Vector3(q*.78f,.42f,1.15f),new Vector3(q*.82f,.42f,1.15f),.2f,.2f,10);B(paint).Box(q*.72f-.24f,q*.72f+.24f,1.46f,1.52f,-1.5f,-.25f,true);
                    foreach(float z in new[]{-1.35f,-.15f})B(Part.Dark).Rod(new Vector3(q*.5f,1.3f,z),new Vector3(q*.5f,2.25f,z),.035f,.035f,5,false);}B(paint).Box(-.62f,.62f,2.25f,2.32f,-1.5f,.05f,true);B(Part.Dark).Box(-.25f,.25f,1.1f,1.2f,-1.05f,-.6f,true);B(Part.Dark).Box(-.25f,.25f,1.2f,1.7f,-1.1f,-1.02f);B(Part.Metal).Rod(new Vector3(.25f,1.3f,1.1f),new Vector3(.25f,2,1.1f),.035f,.035f,6);break;
                }
                case Rural.Market:
                {
                    // Korean rural supermarket / Nonghyup village store: concrete apron, tiled wall, wide glass storefront, striped awning, roof sign, and produce crates.
                    B(Part.Ashlar).Box(-hx-.7f,hx+.7f,under,0,-hz-.5f,hz+2.4f,true);
                    B(Part.WallWhiteTile).Box(-hx,hx,0,y+.5f,-hz,hz);
                    B(Part.RoofGreen).Box(-hx-.25f,hx+.25f,y+.5f,y+.78f,-hz-.25f,hz+.25f,true);
                    // Prominent blue/white signboard fascia along front parapet.
                    B(Part.Blue).Box(-hx+.15f,hx-.15f,y+.52f,y+1.48f,hz+.02f,hz+.18f,true);
                    B(Part.Lamp).Box(-hx+.45f,hx-.45f,y+.72f,y+1.28f,hz+.18f,hz+.22f,true);
                    // Wide storefront windows + central sliding glass entrance.
                    Pane(-hx+.65f,-1.15f,.45f,2.25f,hz,1);Pane(1.15f,hx-.65f,.45f,2.25f,hz,1);Pane(-.95f,.95f,0,2.25f,hz,1);
                    // Sloped striped sun awning & outdoor drink cooler / produce display.
                    B(Part.Awning).Box(-hx+.1f,hx-.1f,2.35f,2.52f,hz,hz+1.35f,true);
                    B(Part.Red).Box(-hx+.55f,-hx+1.45f,0,1.65f,hz+.12f,hz+.78f,true);
                    B(Part.Wood).Box(hx-2.2f,hx-.55f,0,.72f,hz+.12f,hz+.92f,true);
                    break;
                }
                case Rural.BusStop:
                {
                    // Rural Korean roadside bus shelter: paved pad, steel posts, sloped blue roof, back windbreak glass, wooden bench, and blue stop pole.
                    B(Part.Ashlar).Box(-hx-.35f,hx+.35f,under,.08f,-hz-.25f,hz+.65f,true);
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                        B(Part.Metal).Rod(new Vector3(sx*(hx-.22f),.06f,sz*(hz-.22f)),new Vector3(sx*(hx-.22f),2.45f,sz*(hz-.22f)),.055f,.055f,8,false);
                    B(Part.Blue).Box(-hx-.25f,hx+.25f,2.42f,2.58f,-hz-.25f,hz+.35f,true);
                    B(Part.LitGlass).Box(-hx+.22f,hx-.22f,.35f,2.25f,-hz+.14f,-hz+.20f,true);
                    B(Part.Wood).Box(-hx+.55f,hx-.55f,.42f,.52f,-hz+.28f,-hz+.82f,true);
                    B(Part.Metal).Rod(new Vector3(hx+.55f,0,hz+.15f),new Vector3(hx+.55f,2.55f,hz+.15f),.04f,.04f,8,false);
                    B(Part.Blue).Box(hx+.30f,hx+.80f,1.95f,2.52f,hz+.10f,hz+.20f,true);
                    B(Part.Lamp).Box(hx+.36f,hx+.74f,2.10f,2.42f,hz+.20f,hz+.23f,true);
                    break;
                }
            }
        }
    }
}
