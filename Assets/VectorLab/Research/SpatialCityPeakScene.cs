using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What one sees at the top of Namsan about the tower: the round road, the car park, the terrace with its pavilion, and the railing round it all.
    public static partial class SpatialCityScenery
    {
        private static float PeakY=>(float)SpatialCityHill.Top;
        private static Vector3 PeakAt(double a,double r,float y=0)=>new Vector3((float)(SpatialCityHill.PeakX+r*Math.Cos(a)),PeakY+Base+y,(float)(SpatialCityHill.PeakZ+r*Math.Sin(a)));
        private static double PeakGate{get{var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];return Math.Atan2(-end.Dz,-end.Dx);}}
        private static double Turned(double a,double from)=>Math.Abs(Math.IEEERemainder(a-from,2*Math.PI));
        // Two ways over the round road: from the car park and from the terrace.
        private static readonly double[] PeakWalks={Math.PI+.30,SpatialCityPeak.TerraceTurn};

        private static void PeakGround(Func<Part,float,float,MapBuilder> on,List<(double X,double Z)> left,List<(double X,double Z)> right,Action<List<(double,double)>> along)
        {
            const double isle=SpatialCityHill.Island,round=SpatialCityHill.Round,cx=SpatialCityHill.PeakX;float top=PeakY;
            void Quad(Part part,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 way){var m=(a+c)*.5f;on(part,m.x,m.z).Quad(a,b,c,d,way);}
            Vector3 Out(double a,double r,float y)=>PeakAt(a,r,y-Base);
            // The outer kerb, from one side of the road round to the other.
            {var a=left[left.Count-1];var b=right[right.Count-1];var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];along(SpatialCityPeak.Thin(SpatialCityPeak.Follow((x,z)=>SpatialCityHill.Edge(x,z,out _,out _),0,a.X,a.Z,end.Dx,end.Dz,b.X,b.Z),3,.11));}
            const int parts=240;for(int i=0;i<parts;i++)
            {
                double a=i*2*Math.PI/parts,b=(i+1)*2*Math.PI/parts;Quad(Part.Road,Out(a,isle,.006f),Out(b,isle,.006f),Out(b,30,.006f),Out(a,30,.006f),Vector3.up);Quad(Part.Road,Out(a,30,.006f),Out(b,30,.006f),Out(b,Rim(b,0,8),.006f),Out(a,Rim(a,0,8),.006f),Vector3.up);
            }
            for(int i=0;i<96;i++)
            {
                double a=i*Math.PI/48,b=a+Math.PI/48,m=(a+b)*.5;Quad(Part.Curb,Out(a,isle,0),Out(a,isle,Base+.004f),Out(b,isle,Base+.004f),Out(b,isle,0),Out(a,isle+1,0)-Out(a,isle,0));Quad(Part.Curb,Out(a,isle,Base+.004f),Out(a,isle-.16,Base+.004f),Out(b,isle-.16,Base+.004f),Out(b,isle,Base+.004f),Vector3.up);
                Quad(Part.Cobbles,Out(a,isle-.16,Base),Out(a,12,Base),Out(b,12,Base),Out(b,isle-.16,Base),Vector3.up);
                bool walk=false;foreach(double w in PeakWalks)walk|=Turned(m,w)<.11;if(walk)continue;
                if(i%2==0)Quad(Part.LineWhite,Out(a,27,.014f),Out(b,27,.014f),Out(b,27.12,.014f),Out(a,27.12,.014f),Vector3.up);Quad(Part.LineYellow,Out(a,isle+.35,.014f),Out(b,isle+.35,.014f),Out(b,isle+.47,.014f),Out(a,isle+.47,.014f),Vector3.up);
                if(Turned(m,PeakGate)>.32&&Turned(m,Math.PI)>.24)Quad(Part.LineWhite,Out(a,33.6,.014f),Out(b,33.6,.014f),Out(b,33.74,.014f),Out(a,33.74,.014f),Vector3.up);
            }
            // The ways over the road, their stripes along the way of the cars.
            foreach(double w in PeakWalks)for(double r=isle+.7;r<round-.6;r+=1.05){double k=1.9/r;Quad(Part.LineWhite,Out(w-k,r,.015f),Out(w-k,r+.5,.015f),Out(w+k,r+.5,.015f),Out(w+k,r,.015f),Vector3.up);}
            foreach(double w in PeakWalks){double k=3.3/30,j=k+.4/30;Quad(Part.LineWhite,Out(w-j,27.4,.015f),Out(w-k,27.4,.015f),Out(w-k,33.4,.015f),Out(w-j,33.4,.015f),Vector3.up);}
            // Places for taxis at the kerb.
            var rank=SpatialCityPeak.Rank();for(int i=0;i<rank.Count;i++)
            {
                double a=Math.Atan2(rank[i].Z-SpatialCityHill.PeakZ,rank[i].X-cx),k=2.95/36;foreach(int e in new[]{-1,1}){double c=a+e*k;var s=new Vector3((float)-Math.Sin(c),0,(float)Math.Cos(c))*.06f;Quad(Part.LineYellow,Out(c,33.75,.014f)-s,Out(c,33.75,.014f)+s,Out(c,36.7,.014f)+s,Out(c,36.7,.014f)-s,Vector3.up);}
            }
            // The car park: asphalt in slices, its strip of green, lines and arrows.
            float cz=(float)SpatialCityPeak.LotZ,front=(float)(SpatialCityPeak.LotX+SpatialCityPeak.LotHalfX),back=(float)(SpatialCityPeak.LotX-SpatialCityPeak.LotHalfX);
            double Half(double x){double lo=0,hi=SpatialCityPeak.LotHalfZ+.2;for(int k=0;k<20;k++){double m=(lo+hi)*.5;if(SpatialCityPeak.Lot(x,cz+m,out _,out _)<0)lo=m;else hi=m;}return lo;}
            for(float x=(float)cx-43.4f;x>back+.001f;)
            {
                float step=x>front-1.6f?.4f:x<back+1.61f?.3f:3,e=Math.Max(back,x-step);if(x>front+.001f&&e<front)e=front;float h0=(float)Half(x-.0005),h1=(float)Half(e+.0005);
                for(int k=0;k<4;k++){float t0=-1+k*.5f,t1=t0+.5f;Quad(Part.Road,new Vector3(x,top+.005f,cz+h0*t0),new Vector3(x,top+.005f,cz+h0*t1),new Vector3(e,top+.005f,cz+h1*t1),new Vector3(e,top+.005f,cz+h1*t0),Vector3.up);}x=e;
            }
            void Flat(Part part,double x0,double x1,double z0,double z1,float y=.014f)=>Quad(part,new Vector3((float)x0,top+y,(float)z0),new Vector3((float)x0,top+y,(float)z1),new Vector3((float)x1,top+y,(float)z1),new Vector3((float)x1,top+y,(float)z0),Vector3.up);
            foreach(var p in SpatialCityPeak.Places())
            {
                double half=SpatialCityPeak.Bay*.5,mid=SpatialCityPeak.BayLong*.5;foreach(int s in new[]{-1,1})Flat(Part.LineWhite,p.X-mid,p.X+mid,p.Z+s*half-.05,p.Z+s*half+.05);
                double nose=p.X+p.NoseX*(mid-.62);on(Part.Curb,(float)nose,(float)p.Z).Box((float)nose-.07f,(float)nose+.07f,top,top+.10f,(float)p.Z-.85f,(float)p.Z+.85f);
            }
            void Arrow(double x,double z,double dx,double dz)
            {
                Vector3 P(double f,double s)=>new Vector3((float)(x+dx*f-dz*s),top+.015f,(float)(z+dz*f+dx*s));Quad(Part.LineWhite,P(-1.4,-.09),P(-1.4,.09),P(.5,.09),P(.5,-.09),Vector3.up);Quad(Part.LineWhite,P(.5,-.38),P(1.5,-.02),P(1.5,.02),P(.5,.38),Vector3.up);
            }
            // Keep right: in on the north side, round the strip, out on the south side.
            double lane=front-8,far=back+8;Arrow(front+4,cz+2.1,-1,0);Arrow(front+4,cz-2.1,1,0);foreach(double z in new[]{12.0,-9.0})Arrow(lane+1.4,cz+z,0,1);foreach(double z in new[]{12.0,-9.0})Arrow(lane-1.4,cz+z,0,-1);foreach(double z in new[]{10.0,-10.0}){Arrow(far+1.4,cz+z,0,1);Arrow(far-1.4,cz+z,0,-1);}
            Flat(Part.LineYellow,front+.5,front+8.5,cz-.06,cz+.06);Flat(Part.LineWhite,front-.4,front-.1,cz-4.0,cz-.3);
            var edge=new List<(double X,double Z)>();for(int i=0;i<=28;i++){bool up=i<14;double a=(up?i/13.0:(i-14)/13.0)*Math.PI+(up?0:Math.PI);if(i==28)a=0;edge.Add((SpatialCityPeak.LotX+.95*Math.Cos(a),cz+(up||i==28?1:-1)*(SpatialCityPeak.StripZ-.95)+.95*Math.Sin(a)));}
            for(int i=0;i+1<edge.Count;i++)
            {
                Vector3 E(int k,float y,double inwards){double mz=Math.Max(cz-SpatialCityPeak.StripZ+.95,Math.Min(cz+SpatialCityPeak.StripZ-.95,edge[k].Z)),dx=edge[k].X-SpatialCityPeak.LotX,dz=edge[k].Z-mz,l=Math.Max(.01,Math.Sqrt(dx*dx+dz*dz));return new Vector3((float)(edge[k].X-dx/l*inwards),top+y,(float)(edge[k].Z-dz/l*inwards));}
                var way=E(i,0,-1)+E(i+1,0,-1)-E(i,0,0)-E(i+1,0,0);Quad(Part.Curb,E(i,-.02f,0),E(i,Base+.004f,0),E(i+1,Base+.004f,0),E(i+1,-.02f,0),way);Quad(Part.Curb,E(i,Base+.004f,0),E(i,Base+.004f,.15),E(i+1,Base+.004f,.15),E(i+1,Base+.004f,0),Vector3.up);
                Quad(Part.Grass,E(i,Base,.15),E(i,Base,.95),E(i+1,Base,.95),E(i+1,Base,.15),Vector3.up);
            }
            // The terrace: stones in rings, wood under the pavilion, and the edge of it.
            Vector3 T(double a,double r,float y)=>new Vector3((float)(SpatialCityPeak.TerraceX+r*Math.Cos(a)),top+Base+y,(float)(SpatialCityPeak.TerraceZ+r*Math.Sin(a)));const double wide=SpatialCityPeak.TerraceWide;
            for(int i=0;i<64;i++)
            {
                double a=i*Math.PI/32,b=a+Math.PI/32;Quad(Part.Curb,T(a,5.0,.014f),T(b,5.0,.014f),T(b,5.3,.014f),T(a,5.3,.014f),Vector3.up);Quad(Part.Cobbles,T(a,5.3,.012f),T(b,5.3,.012f),T(b,wide-.3,.012f),T(a,wide-.3,.012f),Vector3.up);Quad(Part.Curb,T(a,wide-.3,.014f),T(b,wide-.3,.014f),T(b,wide,.014f),T(a,wide,.014f),Vector3.up);
                Quad(Part.Curb,T(a,wide,.014f),T(b,wide,.014f),T(b,wide,-.5f),T(a,wide,-.5f),T((a+b)*.5,wide+1,0)-T((a+b)*.5,wide,0));Quad(Part.Grass,T(a,wide,-.03f),T(b,wide,-.03f),T(b,wide+2.6,-.8f),T(a,wide+2.6,-.8f),Vector3.up);Quad(Part.Wood,T(a,0,.016f),T(a,5.0,.016f),T(b,5.0,.016f),T(b,0,.016f),Vector3.up);
            }
        }
        private static void PeakThings(Vector3 railLeft,Vector3 railRight)
        {
            float y0=PeakY+Base;double gate=PeakGate;var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];
            // A railing with posts all round, from one rail of the road to the other.
            var fence=new List<Vector3>();foreach(var p in SpatialCityPeak.Thin(SpatialCityPeak.Follow(SpatialCityPeak.Paved,-.35,railLeft.x,railLeft.z,end.Dx,end.Dz,railRight.x,railRight.z),2.5,.2))fence.Add(new Vector3((float)p.X,y0,(float)p.Z));fence.Insert(0,railLeft);fence.Add(railRight);
            float since=12;for(int i=0;i+1<fence.Count;i++)
            {
                var p=fence[i];var q=fence[i+1];var way=q-p;float l=way.magnitude;if(l<.05f)continue;way/=l;bars.Add((p,p+Vector3.up*1.18f,.035f,.035f,Part.Metal,6));foreach(float y in new[]{.25f,.7f,1.15f})bars.Add((p+Vector3.up*y,q+Vector3.up*y,.028f,.028f,Part.Metal,6));
                poles.Add(StaticBoxContact.Turned((p+q)*.5f+Vector3.up*.4f,new Vector3(l*.5f+.04f,.8f,.10f),way));bool terrace=SpatialCityPeak.Terrace(p.x,p.z)<1.5;
                // Locks of those who were here, snapped cleanly to the rail heights (.67f and 1.12f).
                if(terrace||i%5==0)for(int k=0;k<(terrace?14:5);k++){var c=p+way*(l*((k+.5f)/(terrace?14:5)));bits.Add((c+Vector3.up*(k%2==0?.67f:1.12f),new Vector3(.07f,.09f,.07f),k%4==0?Part.Red:k%4==1?Part.LineYellow:k%4==2?Part.Water:Part.Trim));}
                // Lamps a little inside of it (including warm low bollard lighting along the observation terrace).
                since+=l;if(since<(terrace?15:21)||i<3||i>fence.Count-4)continue;since=0;double e=.05,gx=(SpatialCityPeak.Paved(p.x+e,p.z)-SpatialCityPeak.Paved(p.x-e,p.z)),gz=(SpatialCityPeak.Paved(p.x,p.z+e)-SpatialCityPeak.Paved(p.x,p.z-e));var inwards=new Vector3((float)-gx,0,(float)-gz).normalized;Lamp(p+inwards*.75f,inwards,terrace?PathLamp:5.8f,terrace?.5f:2.6f);
            }
            // On the island: four over the road round it, and low ones between the benches.
            for(int i=0;i<4;i++){double a=gate+(i*3+2.5)*Math.PI/7,r=SpatialCityHill.Island-1.1;Lamp(PeakAt(a,r),(PeakAt(a,r)-PeakAt(0,0)).normalized,5.6f,2.6f);a+=Math.PI/7;Lamp(PeakAt(a,18.6),(PeakAt(0,0)-PeakAt(a,18.6)).normalized,PathLamp,.5f);}
            // The strip of the car park: small trees and lamps over both rows.
            float lx=(float)SpatialCityPeak.LotX,lz=(float)SpatialCityPeak.LotZ;for(int i=0;i<7;i++){float z=lz-15+i*5;if(i%2==0)PlantAt(new Vector3(lx,y0,z),dice.Range(4.6f,5.8f));else foreach(int s in new[]{-1,1})Lamp(new Vector3(lx+s*.18f,y0,z),Vector3.right*s,6.6f,3.2f);}
            {var p=SpatialCityTower.TaxiSign(out _);bars.Add((p,p+Vector3.up*2.62f,.045f,.045f,Part.Metal,8));poles.Add(new StaticBoxContact(p-new Vector3(.06f,.6f,.06f),p+new Vector3(.06f,2.4f,.06f)));}
            // Chargers behind the last row.
            for(int i=0;i<4;i++){var c=new Vector3((float)(SpatialCityPeak.LotX-SpatialCityPeak.LotHalfX)-.75f,y0,lz+(i-1.5f)*(float)SpatialCityPeak.Bay);bits.Add((c+Vector3.up*.75f,new Vector3(.34f,1.5f,.5f),Part.LineWhite));bits.Add((c+new Vector3(.175f,1.12f,0),new Vector3(.02f,.34f,.36f),Part.RoofGreen));bits.Add((c+new Vector3(.18f,.95f,0),new Vector3(.03f,.05f,.3f),Part.Lamp));poles.Add(new StaticBoxContact(c-new Vector3(.2f,.5f,.28f),c+new Vector3(.2f,1.5f,.28f)));}
            Barrier_();Pavilion();
            // Trees on the grass about it all.
            int n=0;for(int k=0;k<900&&n<46;k++)
            {
                double a=dice.Next()*2*Math.PI,r=46+dice.Next()*52,x=SpatialCityHill.PeakX+r*Math.Cos(a),z=SpatialCityHill.PeakZ+r*Math.Sin(a),d=SpatialCityPeak.Paved(x,z);if(d<2.6||d>15)continue;
                // The view from the terrace stays open.
                if(Turned(Math.Atan2(z-SpatialCityPeak.TerraceZ,x-SpatialCityPeak.TerraceX),SpatialCityPeak.TerraceTurn)<1.1&&z<SpatialCityPeak.TerraceZ+2)continue;
                bool taken=false;for(int i=Math.Max(0,trees.Count-700);i<trees.Count&&!taken;i++){var f=trees[i].Foot;taken=Math.Abs(f.x-x)<4&&Math.Abs(f.z-z)<4;}if(taken)continue;PlantAt(OnHill(x,z,-.1f),dice.Range(5.5f,9));n++;
            }
            for(int i=1;i<14;i++)
            {
                double a=gate+i*Math.PI/7;bool walk=false;foreach(double w in PeakWalks)walk|=Turned(a,w)<.14;if(walk)continue;var way=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));var cross=new Vector3(-way.z,0,way.x);var m=PeakAt(a,19.4);
                if(i%2==0){PlantAt(m,dice.Range(4.2f,5.6f));continue;}
                for(int q=0;q<4;q++)bars.Add((m+way*(q*.12f-.18f)-cross*.9f+Vector3.up*.45f,m+way*(q*.12f-.18f)+cross*.9f+Vector3.up*.45f,.055f,.055f,Part.Wood,6));foreach(int e in new[]{-1,1})bars.Add((m+cross*(e*.7f),m+cross*(e*.7f)+Vector3.up*.42f,.05f,.05f,Part.Metal,6));poles.Add(StaticBoxContact.Turned(m+Vector3.up*.1f,new Vector3(.95f,.4f,.28f),cross));
            }
        }
        // The way into the car park: a beam with its name, a booth and the arms, which stand open.
        private static void Barrier_()
        {
            float y0=PeakY+Base,x=(float)SpatialCityPeak.NeckX-2,z=(float)SpatialCityPeak.LotZ,h=(float)SpatialCityPeak.NeckHalfZ+.75f;foreach(int s in new[]{-1,1}){var p=new Vector3(x,y0,z+s*h);bars.Add((p,p+Vector3.up*4.9f,.13f,.13f,Part.Metal,10));poles.Add(new StaticBoxContact(p-new Vector3(.16f,.6f,.16f),p+new Vector3(.16f,4.9f,.16f)));}
            bits.Add((new Vector3(x,y0+4.75f,z),new Vector3(.22f,.28f,h*2+.3f),Part.Metal));bits.Add((new Vector3(x,y0+5.36f,z),new Vector3(.22f,1.04f,6.3f),Part.Dark));bits.Add((new Vector3(x+.02f,y0+4.58f,z),new Vector3(.12f,.05f,h*2-.6f),Part.Lamp));
            foreach(int s in new[]{-1,1})
            {
                // Arms: one for those who come, one for those who go.
                var p=new Vector3(x-.62f,y0,z+s*((float)SpatialCityPeak.NeckHalfZ+.45f));bits.Add((p+Vector3.up*.5f,new Vector3(.34f,1.0f,.30f),Part.LineYellow));bits.Add((p+Vector3.up*1.03f,new Vector3(.36f,.06f,.32f),Part.Dark));poles.Add(new StaticBoxContact(p-new Vector3(.17f,.6f,.15f),p+new Vector3(.17f,1,.15f)));
                for(int k=0;k<6;k++){Vector3 A(float t)=>p+new Vector3(0,.9f+t*3.4f,-s*t*.42f);bars.Add((A(k/6f),A((k+1)/6f),.045f,.045f,k%2==0?Part.Red:Part.LineWhite,6));}
            }
            var b=new Vector3(x-.2f,y0,z+h+1.05f);bits.Add((b+Vector3.up*.55f,new Vector3(1.9f,1.1f,1.35f),Part.LineWhite));bits.Add((b+Vector3.up*1.65f,new Vector3(1.82f,1.1f,1.27f),Part.Panel));bits.Add((b+Vector3.up*2.3f,new Vector3(2.3f,.2f,1.75f),Part.Dark));bits.Add((b+Vector3.up*2.19f,new Vector3(2.2f,.03f,1.65f),Part.Lamp));foreach(int i in new[]{-1,1})foreach(int k in new[]{-1,1})bits.Add((b+new Vector3(i*.91f,1.65f,k*.635f),new Vector3(.09f,1.1f,.09f),Part.Metal));poles.Add(new StaticBoxContact(b-new Vector3(.95f,.6f,.68f),b+new Vector3(.95f,2.3f,.68f)));
        }
        // The pavilion with eight sides: red columns under two roofs of dark tiles whose corners rise.
        public const float PavilionTall=3.45f,PavilionWide=6.1f;
        private static void Pavilion()
        {
            var m=new Vector3((float)SpatialCityPeak.TerraceX,PeakY+Base,(float)SpatialCityPeak.TerraceZ);double first=SpatialCityPeak.TerraceTurn+Math.PI/8;Vector3 C(double k,float r,float y){double a=first+k*Math.PI/4;return m+new Vector3((float)Math.Cos(a)*r,y,(float)Math.Sin(a)*r);}
            // On an edge between two corners, "t" from one to the other; corners stand out and up.
            Vector3 E(int k,float t,float r,float y,float lift){var p=C(k,r,y)*(1-t)+C(k+1,r,y)*t;float c=Math.Abs(t-.5f)*2;return p+Vector3.up*(lift*c*c*c);}
            for(int k=0;k<8;k++)
            {
                var foot=C(k,4.1f,0);bars.Add((foot,foot+Vector3.up*.28f,.27f,.24f,Part.Trim,10));bars.Add((foot+Vector3.up*.28f,foot+Vector3.up*3.0f,.155f,.14f,Part.Red,10));poles.Add(new StaticBoxContact(foot-new Vector3(.18f,.6f,.18f),foot+new Vector3(.18f,3,.18f)));
                var n=(C(k+.5,1,0)-m);bars.Add((C(k,4.1f,2.95f),C(k+1,4.1f,2.95f),.12f,.12f,Part.RoofGreen,6));bars.Add((C(k,4.1f,2.66f),C(k+1,4.1f,2.66f),.08f,.08f,Part.Red,6));bars.Add((C(k,4.1f,3.22f),C(k+1,4.1f,3.22f),.10f,.10f,Part.RoofGreen,6));
                for(int i=1;i<6;i++){var p=E(k,i/6f,4.1f,3.08f,0);bits.Add((p,new Vector3(.16f,.16f,.16f),i%2==0?Part.LineYellow:Part.Water));}
                void Roof(float[] r,float[] y,float[] lift,Part part)
                {
                    const int cuts=6;for(int q=0;q+1<r.Length;q++)for(int i=0;i<cuts;i++){float t0=i/(float)cuts,t1=(i+1)/(float)cuts;slopes.Add((E(k,t0,r[q],y[q],lift[q]),E(k,t0,r[q+1],y[q+1],lift[q+1]),E(k,t1,r[q+1],y[q+1],lift[q+1]),E(k,t1,r[q],y[q],lift[q]),n*.4f+Vector3.up,part));}
                    for(int q=0;q+1<r.Length;q++)bars.Add((E(k,0,r[q],y[q]+.05f,lift[q]),E(k,0,r[q+1],y[q+1]+.05f,lift[q+1]),.10f,.10f,Part.Dark,6));
                    // The edge and what one sees from below.
                    for(int i=0;i<cuts;i++){float t0=i/(float)cuts,t1=(i+1)/(float)cuts;Vector3 A(float t,float d)=>E(k,t,r[0],y[0]-d,lift[0]);slopes.Add((A(t0,.14f),A(t0,0),A(t1,0),A(t1,.14f),n,Part.Dark));slopes.Add((A(t0,.14f),E(k,t0,r[0]*.62f,y[0]+.02f,0),E(k,t1,r[0]*.62f,y[0]+.02f,0),A(t1,.14f),Vector3.down,Part.RoofGreen));}
                }
                Roof(new[]{6.1f,5.0f,3.9f,2.7f},new[]{3.45f,3.78f,4.3f,5.1f},new[]{.55f,.25f,.08f,0},Part.RoofTile);
                slopes.Add((C(k,2.35f,5.0f),C(k,2.35f,5.75f),C(k+1,2.35f,5.75f),C(k+1,2.35f,5.0f),n,Part.Red));bars.Add((C(k,2.4f,5.0f),C(k,2.4f,5.8f),.09f,.09f,Part.RoofGreen,6));slopes.Add((C(k,3.8f,3.47f),m+Vector3.up*3.47f,m+Vector3.up*3.47f,C(k+1,3.8f,3.47f),Vector3.down,Part.Wood));
                Roof(new[]{3.7f,2.9f,1.9f,.9f,.18f},new[]{5.78f,6.08f,6.65f,7.5f,8.35f},new[]{.40f,.18f,.05f,0,0},Part.RoofTile);
                // Benches between the columns, open towards the tower and to the view.
                if(k%4==1||k%4==2){var a=C(k,3.72f,.44f);var b=C(k+1,3.72f,.44f);var g=(b-a).normalized*.28f;for(int q=0;q<4;q++)bars.Add((a+g-n*(q*.11f),b-g-n*(q*.11f),.05f,.05f,Part.Wood,6));foreach(float t in new[]{.2f,.8f}){var p=a*(1-t)+b*t-n*.16f;bars.Add((p-Vector3.up*.44f,p,.06f,.06f,Part.Trim,6));}poles.Add(StaticBoxContact.Turned((a+b)*.5f-n*.16f-Vector3.up*.2f,new Vector3((b-a).magnitude*.5f-.2f,.27f,.24f),(b-a).normalized));}
            }
            bars.Add((m+Vector3.up*8.3f,m+Vector3.up*8.75f,.26f,.16f,Part.Trim,10));bars.Add((m+Vector3.up*8.75f,m+Vector3.up*9.3f,.17f,.02f,Part.LineYellow,10));bars.Add((m+Vector3.up*3.0f,m+Vector3.up*3.46f,.02f,.02f,Part.Dark,5));bits.Add((m+Vector3.up*2.9f,new Vector3(.34f,.26f,.34f),Part.Lamp));
        }
        // A low wall of stones with a coping, between two posts of the road.
        private static void StoneWall(Vector3 a,Vector3 b)
        {
            var way=b-a;way.y=0;float l=way.magnitude;if(l<.05f)return;way/=l;var n=new Vector3(-way.z,0,way.x);const float w=.19f;Vector3 P(Vector3 p,float s,float y)=>p+n*s+Vector3.up*y;
            foreach(int s in new[]{-1,1}){slopes.Add((P(a,s*w,-.5f),P(a,s*w,.62f),P(b,s*w,.62f),P(b,s*w,-.5f),n*s,Part.Cobbles));slopes.Add((P(a,s*(w+.05f),.62f),P(a,s*(w+.05f),.74f),P(b,s*(w+.05f),.74f),P(b,s*(w+.05f),.62f),n*s,Part.Trim));}
            slopes.Add((P(a,-w-.05f,.74f),P(a,w+.05f,.74f),P(b,w+.05f,.74f),P(b,-w-.05f,.74f),Vector3.up,Part.Trim));float drop=Math.Abs(b.y-a.y);poles.Add(StaticBoxContact.Turned((a+b)*.5f+Vector3.up*.25f,new Vector3(l*.5f+.05f,.5f+drop*.5f,.2f),way));
        }
        // Arrows along the outside of the bends, for both ways, and how fast one may drive.
        private static void HillSigns()
        {
            double half=SpatialCityHill.Half,last=-99;var p=SpatialCityHill.Points;
            for(int i=14;i<p.Length-24;i++)
            {
                double turn=Math.IEEERemainder(Math.Atan2(p[i+4].Dz,p[i+4].Dx)-Math.Atan2(p[i-4].Dz,p[i-4].Dx),2*Math.PI)/16,s=i*2;if(Math.Abs(turn)<1/62.0||s-last<9)continue;last=s;int outer=turn>0?-1:1;
                SpatialCityHill.At(s,outer*(half+1.9),out double x,out double z,out _,out double tx,out double tz);var foot=OnHill(x,z,Base);var up=new Vector3((float)tx,0,(float)tz);var pole=Pole(foot,.045f,WalkerLimit);pole.Rods.Add((foot,foot+Vector3.up*1.62f,.035f,.035f));
                pole.Boards.Add(new Board(foot+Vector3.up*1.3f-up*.055f,up*-1,Plate.Square,turn>0?7:6,.62f));pole.Boards.Add(new Board(foot+Vector3.up*1.3f+up*.055f,up,Plate.Square,turn>0?6:7,.62f));
            }
            foreach(var (s,side) in new[]{(40.0,-1),(SpatialCityHill.Length*.5,-1),(SpatialCityHill.Length-44,1),(SpatialCityHill.Length*.5+30,1)}){SpatialCityHill.At(s,side*(half+.8),out double x,out double z,out _,out double tx,out double tz);Post(OnHill(x,z,Base),new Vector3((float)tx,0,(float)tz)*side,Plate.Round,0,.62f,2.3f);}
        }
    }
}
