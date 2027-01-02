using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What lies on the ground: asphalt, kerbs, paving, grass, the ring road with its
    // lines and rails, and the hills behind.
    public static partial class SpatialCityScenery
    {
        private const float Stone=.16f;
        // The ground is open where stairs lead down to the trains.
        private static (float X0,float X1,float Z0,float Z1)[] wells=Array.Empty<(float,float,float,float)>();
        private static void Flat(MapBuilder b,float x0,float x1,float z0,float z1,float y)
        {
            if(y<Base+.1f)foreach(var w in wells)
            {
                if(x1<=w.X0||x0>=w.X1||z1<=w.Z0||z0>=w.Z1)continue;float a=Math.Max(x0,w.X0),c=Math.Min(x1,w.X1);
                if(a>x0)Flat(b,x0,a,z0,z1,y);if(c<x1)Flat(b,c,x1,z0,z1,y);if(w.Z0>z0)Flat(b,a,c,z0,w.Z0,y);if(w.Z1<z1)Flat(b,a,c,w.Z1,z1,y);return;
            }
            b.Quad(new Vector3(x0,y,z0),new Vector3(x0,y,z1),new Vector3(x1,y,z1),new Vector3(x1,y,z0),Vector3.up);
        }
        private static void Ground(Func<Part,float,float,MapBuilder> on)
        {
            // Asphalt under everything up to the far side of the ring.
            const float cell=40;double ring=SpatialCity.Half(SpatialCity.Road.Ring);
            for(float z=(float)SpatialCity.EdgeMinZ-20;z<SpatialCity.EdgeMaxZ+20;z+=cell)for(float x=(float)SpatialCity.EdgeMinX-20;x<SpatialCity.EdgeMaxX+20;x+=cell)
            {
                float mx=x+cell*.5f,mz=z+cell*.5f;if(SpatialCity.RingAt(mx,mz,out _,out _,out _)>ring+cell*.71||SpatialCity.Curb(mx,mz,out _,out _)<-cell*.72)continue;
                Flat(on(Part.Road,mx,mz),x,x+cell,z,z+cell,0);
            }
            foreach(var b in SpatialCity.Blocks)
            {
                float walk=(float)b.Walk,x0=(float)b.X0+walk,x1=(float)b.X1-walk,z0=(float)b.Z0+walk,z1=(float)b.Z1-walk;
                Rim(b,on);bool green=b.Use==SpatialCity.District.Park||b.Use==SpatialCity.District.Garden||b.Use==SpatialCity.District.Estate||b.Use==SpatialCity.District.School;
                Flat(on(green?Part.Grass:Part.Yard,(x0+x1)*.5f,(z0+z1)*.5f),x0,x1,z0,z1,Base);
            }
            Outside(on);Turf(on);Hills(on);HillGround(on);
        }
        // Kerb stone and paving around a block with round corners.
        private static void Rim(SpatialCity.Block b,Func<Part,float,float,MapBuilder> on)
        {
            float x0=(float)b.X0,x1=(float)b.X1,z0=(float)b.Z0,z1=(float)b.Z1,r=(float)SpatialCity.Corner,walk=(float)b.Walk;
            var around=new List<(float X,float Z,float Nx,float Nz)>();const int arc=6;
            for(int q=0;q<4;q++)
            {
                float cx=q==0||q==3?x1-r:x0+r,cz=q<2?z1-r:z0+r;
                for(int k=0;k<=arc;k++){double t=Math.PI*.5*(q+k/(double)arc);around.Add((cx,cz,(float)Math.Cos(t),(float)Math.Sin(t)));}
            }
            Vector3 At((float X,float Z,float Nx,float Nz) p,float inset,float y)
            {
                float left=r-inset;if(left>=0)return new Vector3(p.X+p.Nx*left,y,p.Z+p.Nz*left);
                return new Vector3(p.X+Math.Sign(p.X-(x0+x1)*.5f)*left,y,p.Z+Math.Sign(p.Z-(z0+z1)*.5f)*left);
            }
            for(int k=0;k<around.Count;k++)
            {
                var p=around[k];var q=around[(k+1)%around.Count];Band(on,(i,y)=>At(p,i,y),(i,y)=>At(q,i,y),new Vector3(p.Nx+q.Nx,0,p.Nz+q.Nz),walk,Part.Pavement);
            }
        }
        // One stretch of kerb with what lies behind it. Long ones are cut, so that every part belongs to its own tile.
        private static void Band(Func<Part,float,float,MapBuilder> on,Func<float,float,Vector3> p,Func<float,float,Vector3> q,Vector3 street,float wide,Part behind)
        {
            float length=(p(0,0)-q(0,0)).magnitude;int cuts=Math.Max(1,(int)(length/40));var at=new List<float>();for(int c=0;c<=cuts;c++)at.Add(c/(float)cuts);
            // Where the kerb is lowered for cars, it is cut at the ends of the slopes.
            Vector3 e0=p(0,0),e1=q(0,0);
            foreach(var site in SpatialCityStation.Drives)if(Math.Abs(e0.x-site.Edge)<.01&&Math.Abs(e1.x-e0.x)<.01&&length>10)
                foreach(double off in new[]{-SpatialCityStation.HalfWay-.9,-SpatialCityStation.HalfWay,SpatialCityStation.HalfWay,SpatialCityStation.HalfWay+.9})
                {float t=(float)(site.Z+off-e0.z)/(e1.z-e0.z);if(t>0&&t<1)at.Add(t);}
            at.Sort();
            for(int c=0;c+1<at.Count;c++)
            {
                float t0=at[c],t1=at[c+1];
                Vector3 L(float inset,float y,float t){var u=p(inset,y);u=u+(q(inset,y)-u)*t;double k=inset<0||y<Base-.05f?0:SpatialCityStation.Way(u.x,u.z);if(k>0)u.y=Math.Max(0,(float)SpatialCityStation.Lowered(u.x,u.z,SpatialCity.CurbHeight)+(y-Base));return u;}
                void Lay(Part part,float a,float b,float y){var m=L(a,y,(t0+t1)*.5f);on(part,m.x,m.z).Quad(L(a,y,t0),L(b,y,t0),L(b,y,t1),L(a,y,t1),Vector3.up);}
                // Chamfered granite kerb nose catches daylight instead of reading as a razor-sharp 90° box edge.
                const float bevel=.025f;float curbTop=Base+.004f,curbLip=curbTop-bevel;
                Lay(Part.Curb,bevel,Stone,curbTop);Lay(behind,Stone,wide,Base);if(behind==Part.Pavement&&wide>3)Lay(Part.Tactile,2.05f,2.35f,Base+.006f);
                var middle=L(0,0,(t0+t1)*.5f);var kerb=on(Part.Curb,middle.x,middle.z);
                kerb.Quad(L(0,0,t0),L(0,curbLip,t0),L(0,curbLip,t1),L(0,0,t1),street);
                kerb.Quad(L(0,curbLip,t0),L(bevel,curbTop,t0),L(bevel,curbTop,t1),L(0,curbLip,t1),(street.normalized+Vector3.up).normalized);
                // The cast gutter in front of it, with a grate now and then for the water. Its picture runs from the kerb outwards.
                const float drain=-(float)GroundWater.GutterWidth,top=.0035f;float run=length*(t1-t0),v0=length*t0/8,v1=length*t1/8;var m=L(drain*.5f,0,(t0+t1)*.5f);
                on(Part.Gutter,m.x,m.z).Quad(L(0,top,t0),L(drain,top,t0),L(drain,top,t1),L(0,top,t1),Vector3.up,new Vector3(0,v0,0),new Vector3(1,v0,0),new Vector3(1,v1,0),new Vector3(0,v1,0));
                if(run<16)continue;
                void Plate(Part part,float a,float b,float from,float to,float y){float s0=t0+from/length,s1=t0+to/length;on(part,m.x,m.z).Quad(L(a,y,s0),L(b,y,s0),L(b,y,s1),L(a,y,s1),Vector3.up);}
                float grate=run*.5f-.3f;Plate(Part.Dark,-.02f,drain+.01f,grate,grate+.6f,.005f);for(int k=0;k<7;k++)Plate(Part.Metal,-.02f,drain+.01f,grate+.03f+k*.085f,grate+.06f+k*.085f,.0065f);
            }
        }
        // Kerbs of the land between the town and the ring, and beyond the ring.
        private static void Outside(Func<Part,float,float,MapBuilder> on)
        {
            // As wide as the round corners allow; straight parts reach up to the houses.
            const float walk=(float)SpatialCity.Corner;double ring=SpatialCity.Half(SpatialCity.Road.Ring),r=SpatialCity.Corner,far=SpatialCity.OuterCorner;
            void Line(List<(double X,double Z,double Nx,double Nz)> line,float wide,Part behind)
            {
                for(int k=0;k+1<line.Count;k++)
                {
                    var p=line[k];var q=line[k+1];
                    Band(on,(i,y)=>new Vector3((float)(p.X+p.Nx*i),y,(float)(p.Z+p.Nz*i)),(i,y)=>new Vector3((float)(q.X+q.Nx*i),y,(float)(q.Z+q.Nz*i)),new Vector3((float)-(p.Nx+q.Nx),0,(float)-(p.Nz+q.Nz)),wide,behind);
                    if(behind!=Part.Pavement||p.Nx*q.Nx+p.Nz*q.Nz<.9999)continue;
                    Vector3 V((double X,double Z,double Nx,double Nz) c,double i)=>new Vector3((float)(c.X+c.Nx*i),Base,(float)(c.Z+c.Nz*i));
                    on(behind,(float)(p.X+q.X)*.5f,(float)(p.Z+q.Z)*.5f).Quad(V(p,wide),V(p,wide+.25),V(q,wide+.25),V(q,wide),Vector3.up);
                }
            }
            void Along(List<(double,double,double,double)> line,double from,double to,double lat,int land)
            {
                for(double s=from;;)
                {
                    SpatialCity.RingPoint(s,lat,out double x,out double z,out double dx,out double dz);line.Add((x,z,dz*land,-dx*land));if(s>=to)break;
                    s=Math.Min(to,s+(SpatialCity.RingCurvature(s+.01)==0&&SpatialCity.RingCurvature(s+12)==0?12:3));
                }
            }
            // Gates against the clock, from the east.
            var gates=new List<SpatialCity.Gate>(SpatialCity.Gates);double Turn(SpatialCity.Gate g)=>(Math.Atan2(g.Out.Z-SpatialCity.MiddleZ,g.Out.X-SpatialCity.MiddleX)+2*Math.PI)%(2*Math.PI);gates.Sort((a,b)=>Turn(a).CompareTo(Turn(b)));
            for(int k=0;k<gates.Count;k++)
            {
                var g=gates[k];var h=gates[(k+1)%gates.Count];var line=new List<(double,double,double,double)>();
                // The side of a street from the ring to the town, on the left when leaving it (one) or on the right.
                List<(double,double,double,double)> Side(SpatialCity.Gate t,int hand)
                {
                    var list=new List<(double,double,double,double)>();bool z=t.Side%2==1;int up=t.Side<2?1:-1;
                    // Out of town, and across towards this land.
                    double ox=z?0:up,oz=z?up:0,ax=-oz*hand,az=ox*hand,rim=z?up>0?SpatialCity.MaxZ:SpatialCity.MinZ:up>0?SpatialCity.MaxX:SpatialCity.MinX,line_=z?t.Out.Z:t.Out.X;
                    double end=Math.Abs(line_-rim)-ring;
                    void Put(double a,double o,double na,double no)=>list.Add(((z?t.At:rim)+ax*a+ox*o,(z?rim:t.At)+az*a+oz*o,ax*na+ox*no,az*na+oz*no));
                    for(int i=0;i<=6;i++){double q=Math.PI*.5*i/6;Put(t.Half+r-r*Math.Sin(q),end-r+r*Math.Cos(q),Math.Sin(q),-Math.Cos(q));}
                    for(int i=0;i<=6;i++){double q=Math.PI*.5*i/6;Put(t.Half+r-r*Math.Cos(q),r-r*Math.Sin(q),Math.Cos(q),Math.Sin(q));}
                    return list;
                }
                line.AddRange(Side(g,1));
                // Corners of the last streets between the two.
                for(int c=0;c<4;c++)
                {
                    double cx=c==0||c==3?SpatialCity.MaxX-far:SpatialCity.MinX+far,cz=c<2?SpatialCity.MaxZ-far:SpatialCity.MinZ+far,at=(Math.Atan2(cz-SpatialCity.MiddleZ,cx-SpatialCity.MiddleX)+2*Math.PI)%(2*Math.PI),a=Turn(g),b=Turn(h);
                    if(b<=a){b+=2*Math.PI;}if(at<a)at+=2*Math.PI;if(at>b)continue;
                    for(int i=0;i<=10;i++){double q=Math.PI*.5*(c+i/10.0);line.Add((cx+far*Math.Cos(q),cz+far*Math.Sin(q),Math.Cos(q),Math.Sin(q)));}
                }
                var back=Side(h,-1);back.Reverse();line.AddRange(back);Line(line,walk,Part.Pavement);
                var inner=new List<(double,double,double,double)>();SpatialCity.RingAt(g.Out.X,g.Out.Z,out double s0,out _,out _);SpatialCity.RingAt(h.Out.X,h.Out.Z,out double s1,out _,out _);if(s1<s0)s1+=SpatialCity.RingLength;
                Along(inner,s0+g.Half+r,s1-h.Half-r,-ring,-1);Line(inner,3,Part.Grass);
            }
            // Open where a road goes on: up the hill and into the land outside, with round corners.
            var ways=new List<(double At,double Room)>();if(SpatialCityHill.Here){SpatialCity.RingAt(SpatialCityHill.GateX,SpatialCityHill.GateZ,out double at,out _,out _);ways.Add((at,SpatialCityHill.Half+SpatialCityHill.Mouth));}
            foreach(var n in OuterLand.Nodes)if(n.Gate>=0){SpatialCity.RingAt(n.X,n.Z,out double at,out _,out _);double half=0;foreach(var w in OuterLand.Ways)if(w.A==n||w.B==n)half=w.Half;ways.Add((at,half+OuterLand.Mouth));}
            ways.Sort((a,b)=>a.At.CompareTo(b.At));if(ways.Count==0)ways.Add((0,0));
            for(int k=0;k<ways.Count;k++){var a=ways[k];var b=ways[(k+1)%ways.Count];double to=b.At+(k+1==ways.Count?SpatialCity.RingLength:0);var outer=new List<(double,double,double,double)>();Along(outer,a.At+a.Room,to-b.Room,ring,1);Line(outer,3,Part.Grass);}
            // Round into the two roads that lead out, and along them until the city ends.
            foreach(var w in OuterLand.Ways)if(w.A.Gate>=0)foreach(int q in new[]{-1,1})
            {
                const double turn=OuterLand.Mouth;double way=w.Points[0].Dx;var edge=new List<(double,double,double,double)>();
                for(int i=0;i<=8;i++){double t=Math.PI*i/16,nx=Math.Cos(t),nz=Math.Sin(t);edge.Add((w.A.X+way*(ring+turn-turn*nx),w.A.Z+q*(w.Half+turn-turn*nz),way*nx,q*nz));}
                edge.Add((w.A.X+way*(OuterLand.Rim+3),w.A.Z+q*w.Half,0,q));Line(edge,3,Part.Grass);
            }
        }
        // Grass on all land outside the town, in squares that get smaller towards the kerbs.
        private static void Turf(Func<Part,float,float,MapBuilder> on)
        {
            const float y=Base-.02f;
            void Lay(float x,float z,float size)
            {
                float half=size*.5f,mx=x+half,mz=z+half,reach=half*1.4143f;
                if(x>=SpatialCity.MinX&&x+size<=SpatialCity.MaxX&&z>=SpatialCity.MinZ&&z+size<=SpatialCity.MaxZ)return;
                if(NearHill(mx,mz,reach)&&!OuterLand.AtGate(mx,mz)){if(size<3||SpatialCity.RingAt(mx,mz,out _,out _,out _)>44)return;foreach(float a in new[]{0,half})foreach(float b in new[]{0,half})Lay(x+a,z+b,half);return;}
                double d=SpatialCity.Curb(mx,mz,out _,out _);if(d>reach)return;
                if(d>-1&&size<2)return;
                if(SpatialCity.RingAt(mx,mz,out _,out _,out _)>62+reach)return;
                bool mixed=x<SpatialCity.MaxX&&x+size>SpatialCity.MinX&&z<SpatialCity.MaxZ&&z+size>SpatialCity.MinZ;
                if(d<-reach-.1&&!mixed){Flat(on(Part.Grass,mx,mz),x,x+size,z,z+size,y);return;}
                if(size<2){if(d<-reach-.1)Flat(on(Part.Grass,mx,mz),x,x+size,z,z+size,y);return;}
                foreach(float a in new[]{0,half})foreach(float b in new[]{0,half})Lay(x+a,z+b,half);
            }
            for(float z=(float)SpatialCity.EdgeMinZ-80;z<SpatialCity.EdgeMaxZ+80;z+=40)for(float x=(float)SpatialCity.EdgeMinX-80;x<SpatialCity.EdgeMaxX+80;x+=40)Lay(x,z,40);
        }
        // Wooded hills: high in the west and the south, low where the town goes on.
        public static float Hill(double x,double z)
        {
            double lat=SpatialCity.RingAt(x,z,out _,out _,out _);if(lat<44)return Base-.5f;
            if(SpatialCity.Seoul)return SeoulHill(x,z,lat);
            double Smooth(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
            double town=Smooth((x+140)/260)*Smooth((z+150)/200),rise=Smooth((lat-40)/330),high=120*(1-town)*rise+town*(16*Smooth((lat-330)/150)+58*Smooth((lat-410)/190));
            return (float)(Base-.5+Math.Min(1,(lat-44)/30)*.6+high*(.62+.24*Math.Sin(x*.0071+z*.0043+1)+.16*Math.Sin(x*.0163-z*.0127)+.10*Math.Sin(z*.031+x*.017)));
        }
        // The summit has individual trees. Keep the aerial forest texture beyond their clearing
        // on both mesh resolutions, so it cannot cut through the grass beside the tower.
        private static Part HillCover(float x,float z)
        {
            if(!SpatialCityHill.Here)return Part.Forest;
            double dx=x-SpatialCityHill.PeakX,dz=z-SpatialCityHill.PeakZ;
            if(dx*dx+dz*dz<210*210||NearHill(x,z,30))return Part.Grass;
            return Part.Forest;
        }
        private static void Hills(Func<Part,float,float,MapBuilder> on)
        {
            const float cell=36,beyond=620;int nx=(int)((SpatialCity.EdgeMaxX-SpatialCity.EdgeMinX+2*beyond)/cell)+1,nz=(int)((SpatialCity.EdgeMaxZ-SpatialCity.EdgeMinZ+2*beyond)/cell)+1;
            float ox=(float)SpatialCity.EdgeMinX-beyond,oz=(float)SpatialCity.EdgeMinZ-beyond;var at=new Vector3[nx+1,nz+1];var up=new Vector3[nx+1,nz+1];
            for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++)
            {
                float x=ox+i*cell,z=oz+j*cell;at[i,j]=new Vector3(x,Hill(x,z),z);up[i,j]=new Vector3((Hill(x-8,z)-Hill(x+8,z))/16,1,(Hill(x,z-8)-Hill(x,z+8))/16).normalized;
            }
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++)
            {
                float x=ox+(i+.5f)*cell,z=oz+(j+.5f)*cell;if(SpatialCity.RingAt(x,z,out _,out _,out _)<44-cell*.71f)continue;
                if(OuterOwns(x,z))continue;
                if(NearHill(x,z,cell)){FineHill(on,ox+i*cell,oz+j*cell,cell,(u,w)=>NearHill(u,w,cell));continue;}
                on(HillCover(x,z),x,z).Smooth(at[i,j],at[i,j+1],at[i+1,j+1],at[i+1,j],up[i,j],up[i,j+1],up[i+1,j+1],up[i+1,j]);
            }
            // Edges of the wood along the slopes, so that the hills do not look shaved. They take the light of the slope they stand on.
            Vector3 Slope(Vector3 p)=>new Vector3((Hill(p.x-8,p.z)-Hill(p.x+8,p.z))/16,1,(Hill(p.x,p.z-8)-Hill(p.x,p.z+8))/16).normalized;
            var dice=new Dice(77);
            for(int strip=0;strip<420;strip++)
            {
                double s=dice.Next()*SpatialCity.RingLength,far=52+430*Math.Pow(dice.Next(),1.5);SpatialCity.RingPoint(s,far,out double x,out double z,out double dx,out double dz);
                double heading=Math.Atan2(dz,dx)+(dice.Next()-.5)*1.1,curve=(dice.Next()-.5)*.12;float u=dice.Next(),tall=11+7*dice.Next();int steps=5+dice.Index(12);bool joined=false;Vector3 last=default;
                for(int k=0;k<=steps;k++)
                {
                    bool keep=!NearHill(x,z,16)&&!(SpatialCityHill.Here&&(x-SpatialCityHill.PeakX)*(x-SpatialCityHill.PeakX)+(z-SpatialCityHill.PeakZ)*(z-SpatialCityHill.PeakZ)<210*210)&&SpatialCity.RingAt(x,z,out _,out _,out _)>50&&(SpatialCity.Seoul?Hill(x,z)>9:!(x>-60&&z>-60));var foot=new Vector3((float)x,Hill(x,z)-1.2f,(float)z);
                    if(keep&&joined)on(Part.TreeLine,(foot.x+last.x)*.5f,(foot.z+last.z)*.5f).Card(last,foot,tall,tall,u+(k-1)*.25f,u+k*.25f,Slope(last),Slope(foot));
                    joined=keep;last=foot;heading+=curve;x+=Math.Cos(heading)*15;z+=Math.Sin(heading)*15;
                }
            }
        }

        // ---- on top of the ground ----

        private static void DrawExtras(Func<Part,float,float,MapBuilder> on)
        {
            foreach(var b in bars)on(b.Part,(b.A.x+b.B.x)*.5f,(b.A.z+b.B.z)*.5f).Rod(b.A,b.B,b.Ra,b.Rb,Math.Abs(b.Sides),b.Part!=Part.Cable&&b.Sides>0);
            foreach(var h in hips)Hip(on(h.Part,(h.X0+h.X1)*.5f,(h.Z0+h.Z1)*.5f),h.X0,h.X1,h.Z0,h.Z1,h.Y,h.Rise);
            foreach(var s in sheets)Flat(on(s.Part,(s.X0+s.X1)*.5f,(s.Z0+s.Z1)*.5f),s.X0,s.X1,s.Z0,s.Z1,s.Y);
            foreach(var b in bushes){var dice=new Dice((int)(b.Center.x*90)*7919^(int)(b.Center.z*90));on(Part.Leaves,b.Center.x,b.Center.z).Bush(b.Center,b.R,b.R*.95f,dice.Next);}
            foreach(var p in pools)
            {
                int sides=Math.Max(20,(int)(p.R*4));var c=new Vector3(p.X,Base,p.Z);on(Part.Curb,p.X,p.Z).Rod(c-Vector3.up*.1f,c+Vector3.up*.45f,p.R,p.R-.05f,sides);
                on(Part.Water,p.X,p.Z).Rod(c+Vector3.up*.45f,c+Vector3.up*.46f,p.R-.4f,p.R-.4f,sides);
                if(p.R<6){on(Part.Curb,p.X,p.Z).Rod(c+Vector3.up*.3f,c+Vector3.up*1.7f,.45f,.25f,14);on(Part.Curb,p.X,p.Z).Rod(c+Vector3.up*1.45f,c+Vector3.up*1.7f,.3f,1.1f,18);}
            }
            RingLines(on);RingRails(on);
        }
        // A strip along the ring, bent with it.
        private static void Strip(Func<Part,float,float,MapBuilder> on,Part part,double from,double to,double across,double width,float y)
        {
            for(double s=from;s<to-1e-6;)
            {
                double e=Math.Min(to,s+(SpatialCity.RingCurvature(s+.01)==0&&SpatialCity.RingCurvature(s+24)==0?24:3));
                Vector3 P(double t,double a){SpatialCity.RingPoint(t,a,out double x,out double z,out _,out _);return new Vector3((float)x,y,(float)z);}
                var m=P((s+e)*.5,across);on(part,m.x,m.z).Quad(P(s,across-width*.5),P(s,across+width*.5),P(e,across+width*.5),P(e,across-width*.5),Vector3.up);s=e;
            }
        }
        private static void RingLines(Func<Part,float,float,MapBuilder> on)
        {
            const float y=.006f;double wide=SpatialCity.LaneWidth,edge=SpatialCity.Half(SpatialCity.Road.Ring)-.32;
            foreach(var b in SpatialCity.Bends)
            {
                double from=b.From+b.A.Stop,to=b.To-b.B.Stop;
                foreach(int s in new[]{-1,1})
                {
                    Strip(on,Part.LineYellow,from,to,s*.12,.12,y);
                    Strip(on,Part.LineWhite,from,to,s*edge,.13,y);for(int n=1;n<SpatialCity.Lanes(SpatialCity.Road.Ring);n++)for(double a=from+2;a+5<to;a+=12)Strip(on,Part.LineWhite,a,a+5,s*wide*n,.13,y);
                }
                // The outer edge goes on past the street that ends there.
                Strip(on,Part.LineWhite,b.To-b.B.Stop,b.To+b.B.Stop,edge,.13,y);
            }
        }
        // Steel rail with posts, or a wall with panels against the noise.
        private static void RingRails(Func<Part,float,float,MapBuilder> on)
        {
            double half=SpatialCity.Half(SpatialCity.Road.Ring);const double step=4;int n=(int)Math.Round(SpatialCity.RingLength/step);double each=SpatialCity.RingLength/n;
            foreach(int side in new[]{1,-1})for(int k=0;k<n;k++)
            {
                double s=k*each,m=s+each*.5;if(side<0&&!Railed(m))continue;if(side>0){SpatialCity.RingPoint(m,half+Barrier,out double hx,out double hz,out _,out _);if(SpatialCity.Curb(hx,hz,out _,out _)>-1.2)continue;}
                double lat=side*(half+Barrier);
                Vector3 P(double t,double across,float y){SpatialCity.RingPoint(t,across,out double x,out double z,out _,out _);return new Vector3((float)x,Base+y,(float)z);}
                var c=P(m,lat,0);var a=P(s,lat,0);
                // Upright faces towards the road and away from it, and the top between them.
                void Bar(Part part,double depth,double back,float y0,float y1)
                {
                    double f=lat-side*depth,g=lat+side*back;var way=P(m,lat-side,0)-c;var b=on(part,c.x,c.z);
                    b.Quad(P(s,f,y0),P(s,f,y1),P(s+each,f,y1),P(s+each,f,y0),way);b.Quad(P(s,g,y0),P(s,g,y1),P(s+each,g,y1),P(s+each,g,y0),-way);
                    b.Quad(P(s,f,y1),P(s,g,y1),P(s+each,g,y1),P(s+each,f,y1),Vector3.up);
                }
                if(side>0&&Screened(m))
                {
                    Bar(Part.Wall,.14,.16,-.14f,1);Bar(Part.Panel,.05,.05,1,3.9f);Bar(Part.Metal,.08,.08,3.9f,4);
                    on(Part.Metal,c.x,c.z).Rod(a,a+Vector3.up*4.1f,.09f,.09f,6);
                }
                else
                {
                    // Two waves of the steel band.
                    Bar(Part.Trim,.14,-.07,.42f,.55f);Bar(Part.Trim,.10,-.07,.55f,.63f);Bar(Part.Trim,.14,-.07,.63f,.76f);
                    on(Part.Metal,c.x,c.z).Rod(a-Vector3.up*.1f,a+Vector3.up*.78f,.06f,.06f,6);
                }
            }
        }
    }
}
