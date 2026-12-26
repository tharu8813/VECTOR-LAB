using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What one sees of the road up the hill: asphalt with kerbs and lines, rails along it, lamps and trees, and at the top the place
    // with its railing, benches and the tower.
    public static partial class SpatialCityScenery
    {
        // Within so many metres of the kerb of that road or of the place.
        private static bool NearHill(double x,double z,double room)=>SpatialCityHill.Around(x,z)&&SpatialCityHill.Edge(x,z,out _,out _)<room;
        // A square of the slope in small pieces, sunk a little where the road covers it.
        private static void FineHill(Func<Part,float,float,MapBuilder> on,float x0,float z0,float size,Func<float,float,bool> fine)
        {
            const int n=9;float step=size/n;var at=new Vector3[n+1,n+1];var up=new Vector3[n+1,n+1];
            // Towards a coarse neighbour the edge is as straight as there.
            bool west=!fine(x0-size*.5f,z0+size*.5f),east=!fine(x0+size*1.5f,z0+size*.5f),south=!fine(x0+size*.5f,z0-size*.5f),north=!fine(x0+size*.5f,z0+size*1.5f);
            float Y(float x,float z)
            {
                float y=Hill(x,z);double d=SpatialCityHill.Edge(x,z,out _,out _);if(d<SpatialCityHill.Verge+3)y-=(float)Math.Min(1,(SpatialCityHill.Verge+3-d)/2.5)*.7f;return y;
            }
            for(int j=0;j<=n;j++)for(int i=0;i<=n;i++)
            {
                float x=x0+i*step,z=z0+j*step,y;
                if(i==0&&west||i==n&&east){float a=Hill(x,z0),b=Hill(x,z0+size);y=a+(b-a)*j/n;}else if(j==0&&south||j==n&&north){float a=Hill(x0,z),b=Hill(x0+size,z);y=a+(b-a)*i/n;}else y=Y(x,z);
                at[i,j]=new Vector3(x,y,z);up[i,j]=new Vector3((Hill(x-2,z)-Hill(x+2,z))/4,1,(Hill(x,z-2)-Hill(x,z+2))/4).normalized;
            }
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                float x=x0+(i+.5f)*step,z=z0+(j+.5f)*step;if(SpatialCityHill.Edge(x,z,out _,out _)<-step||(x-SpatialCityHill.PeakX)*(x-SpatialCityHill.PeakX)+(z-SpatialCityHill.PeakZ)*(z-SpatialCityHill.PeakZ)<SpatialCityHill.Island*SpatialCityHill.Island)continue;
                on(SpatialCityHill.Edge(x,z,out _,out _)<13?Part.Grass:Part.Forest,x,z).Smooth(at[i,j],at[i,j+1],at[i+1,j+1],at[i+1,j],up[i,j],up[i,j+1],up[i+1,j+1],up[i+1,j]);
            }
        }
        // A place on the ground of the hill, so high over the asphalt.
        private static Vector3 OnHill(double x,double z,float over)=>new Vector3((float)x,(float)SpatialCityHill.Rise(x,z)+over,(float)z);
        private static Vector3 OnRoad(double s,double left,float over){SpatialCityHill.At(s,left,out double x,out double z,out double y,out _,out _);return new Vector3((float)x,(float)y+over,(float)z);}
        private const double Mouth=20.5;
        private static double RoadEnd=>SpatialCityHill.Length-8;
        private static void HillGround(Func<Part,float,float,MapBuilder> on)
        {
            if(!SpatialCityHill.Here)return;const double half=SpatialCityHill.Half,verge=SpatialCityHill.Verge;double from=Mouth,to=RoadEnd;
            void Quad(Part part,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 way){var m=(a+c)*.5f;on(part,m.x,m.z).Quad(a,b,c,d,way);}
            for(double s=from;s<to-1e-6;)
            {
                double e=Math.Min(to,s+4);
                void Band(Part part,double l0,double l1,float y0,float y1,Vector3 way){Quad(part,OnRoad(s,l0,y0),OnRoad(s,l1,y1),OnRoad(e,l1,y1),OnRoad(e,l0,y0),way);}
                Band(Part.Road,-half,0,.004f,.004f,Vector3.up);Band(Part.Road,0,half,.004f,.004f,Vector3.up);
                foreach(int q in new[]{-1,1}){Band(Part.LineYellow,q*.10-.05,q*.10+.05,.012f,.012f,Vector3.up);Band(Part.LineWhite,q*(half-.42)-.06,q*(half-.42)+.06,.012f,.012f,Vector3.up);}
                s=e;
            }
            // Kerbs, a strip of paving and the edge of the slope: along both sides of the road and round the place.
            void Along(List<(double X,double Z)> line)
            {
                for(int k=0;k+1<line.Count;k++)
                {
                    (double X,double Z,double Nx,double Nz) N((double X,double Z) p){SpatialCityHill.Edge(p.X,p.Z,out double gx,out double gz);if(p.Z<SpatialCityHill.GateZ+30){SpatialCity.Curb(p.X,p.Z,out gx,out gz);gx=-gx;gz=-gz;}return (p.X,p.Z,gx,gz);}
                    var p0=N(line[k]);var p1=N(line[k+1]);Vector3 P((double X,double Z,double Nx,double Nz) p,double i,float over)=>OnHill(p.X+p.Nx*i,p.Z+p.Nz*i,over);var back=new Vector3((float)-(p0.Nx+p1.Nx),0,(float)-(p0.Nz+p1.Nz));
                    Quad(Part.Curb,P(p0,0,-.02f),P(p0,0,Base+.004f),P(p1,0,Base+.004f),P(p1,0,-.02f),back);Quad(Part.Curb,P(p0,0,Base+.004f),P(p0,.16,Base+.004f),P(p1,.16,Base+.004f),P(p1,0,Base+.004f),Vector3.up);
                    Quad(Part.Pavement,P(p0,.16,Base),P(p0,verge,Base),P(p1,verge,Base),P(p1,.16,Base),Vector3.up);Quad(Part.Grass,P(p0,verge,Base),P(p0,verge+2.4,Base-.75f),P(p1,verge+2.4,Base-.75f),P(p1,verge,Base),Vector3.up);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                var line=new List<(double,double)>();
                // The corner at the ring, then the road.
                const double r=SpatialCityHill.Mouth;double gz=SpatialCityHill.GateZ+SpatialCity.Half(SpatialCity.Road.Ring);for(int i=0;i<=6;i++){double q=Math.PI*.5*i/6;line.Add((SpatialCityHill.GateX-side*(half+r-r*Math.Sin(q)),gz+r-r*Math.Cos(q)));}
                for(double s=21;s<=SpatialCityHill.Length;s+=3){SpatialCityHill.At(s,side*half,out double x,out double z,out _,out _,out _);if(Math.Abs(SpatialCityHill.Edge(x,z,out _,out _))>.05)break;line.Add((x,z));}
                Along(line);
            }
            // The outer kerb of the place and the corners to the road: found by going out from the middle.
            double end=Math.Atan2(-SpatialCityHill.Points[SpatialCityHill.Points.Length-1].Dz,-SpatialCityHill.Points[SpatialCityHill.Points.Length-1].Dx);
            Vector3 Out(double a,double r,float y)=>new Vector3((float)(SpatialCityHill.PeakX+r*Math.Cos(a)),(float)SpatialCityHill.Top+y,(float)(SpatialCityHill.PeakZ+r*Math.Sin(a)));
            var rim=new List<(double,double)>();const double open=.42;
            double Kerb(double a)=>Rim(a,0,9);
            int steps=132;for(int i=0;i<=steps;i++){double a=end+open*.42+(2*Math.PI-open*.84)*i/steps;double d=Kerb(a);if(d>SpatialCityHill.Round+8)continue;var p=Out(a,d,0);rim.Add((p.x,p.z));}Along(rim);
            for(int i=0;i<96;i++)
            {
                double a=i*Math.PI/48,b=a+Math.PI/48;const double isle=SpatialCityHill.Island;
                Quad(Part.Road,Out(a,isle,.006f),Out(b,isle,.006f),Out(b,34,.006f),Out(a,34,.006f),Vector3.up);double ka=Math.Min(SpatialCityHill.Round+8,Kerb(a)),kb=Math.Min(SpatialCityHill.Round+8,Kerb(b));Quad(Part.Road,Out(a,34,.006f),Out(b,34,.006f),Out(b,kb,.006f),Out(a,ka,.006f),Vector3.up);
                Quad(Part.Curb,Out(a,isle,0),Out(a,isle,Base+.004f),Out(b,isle,Base+.004f),Out(b,isle,0),Out(a,isle+1,0)-Out(a,isle,0));Quad(Part.Curb,Out(a,isle,Base+.004f),Out(a,isle-.16,Base+.004f),Out(b,isle-.16,Base+.004f),Out(b,isle,Base+.004f),Vector3.up);
                Quad(Part.Cobbles,Out(a,isle-.16,Base),Out(a,12,Base),Out(b,12,Base),Out(b,isle-.16,Base),Vector3.up);if(i%2==0)Quad(Part.LineWhite,Out(a,27,.014f),Out(b,27,.014f),Out(b,27.12,.014f),Out(a,27.12,.014f),Vector3.up);
                Quad(Part.LineWhite,Out(a,33.6,.014f),Out(b,33.6,.014f),Out(b,33.74,.014f),Out(a,33.74,.014f),Vector3.up);
            }
            // Places for cars at the outer edge.
            foreach(double a in HillBays()){double w=1.28/38;for(int e=0;e<2;e++){double k=a+(e*2-1)*w;var side=new Vector3((float)-Math.Sin(k),0,(float)Math.Cos(k))*.06f;Quad(Part.LineWhite,Out(k,38.4,.014f)-side,Out(k,38.4,.014f)+side,Out(k,43.6,.014f)+side,Out(k,43.6,.014f)-side,Vector3.up);}}
        }
        // From the middle of the place outwards until the kerb lies so far behind.
        private static double Rim(double a,double behind,double most)
        {double lo=SpatialCityHill.Round-2,hi=SpatialCityHill.Round+most;for(int k=0;k<22;k++){double m=(lo+hi)*.5;if(SpatialCityHill.Edge(SpatialCityHill.PeakX+m*Math.Cos(a),SpatialCityHill.PeakZ+m*Math.Sin(a),out _,out _)<behind)lo=m;else hi=m;}return lo;}
        private static List<double> HillBays()
        {
            var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];double gate=Math.Atan2(-end.Dz,-end.Dx);var list=new List<double>();for(int g=0;g<4;g++)for(int i=0;i<9;i++)list.Add(gate+Math.PI*(.36+g*.36)+i*2.56/38);return list;
        }
        // What stands along the road and at the top.
        // Those who stand in the hall of the tower and on its deck.
        private static void TowerPeople()
        {
            if(!SpatialCityHill.Here)return;int look=0;foreach(bool deck in new[]{false,true})foreach(var p in SpatialCityTower.Room(deck,true).Spots)
            {var at=SpatialCityTower.At(p.X-SpatialCityTower.Wide,p.Z-SpatialCityTower.Wide,deck?SpatialCityTower.High:SpatialCityTower.Low);var way=SpatialCityTower.Turn(p.Way);guests.Add(new Guest(at,Math.Atan2(way.z,way.x),((++look*7919)>>3)%997,p.Kind,p.Staff));}
        }
        private static void HillRoad()
        {
            if(!SpatialCityHill.Here)return;const double half=SpatialCityHill.Half,verge=SpatialCityHill.Verge;
            void Rail(Vector3 a,Vector3 b)
            {
                bars.Add((a+Vector3.up*.62f,b+Vector3.up*.62f,.085f,.085f,Part.Trim,6));bars.Add((a+Vector3.up*.38f,b+Vector3.up*.38f,.06f,.06f,Part.Trim,6));bars.Add((a-Vector3.up*.2f,a+Vector3.up*.7f,.06f,.06f,Part.Metal,6));
                var way=b-a;float l=way.magnitude;way/=l;var m=(a+b)*.5f;float drop=Math.Abs(b.y-a.y);poles.Add(StaticBoxContact.Turned(m+Vector3.up*.35f,new Vector3(l*.5f+.05f,.5f+drop*.5f,.12f),new Vector3(way.x,0,way.z).normalized));
            }
            var last_=new Vector3[2];foreach(int side in new[]{-1,1})
            {
                // From the wall along the ring to the railing of the place.
                double s=22;Vector3 last=default;bool has=false;const double r=SpatialCityHill.Mouth;double gz=SpatialCityHill.GateZ+SpatialCity.Half(SpatialCity.Road.Ring);
                for(int i=-2;i<=5;i++){double q=Math.PI*.5*Math.Max(0,i)/5;var p=OnHill(SpatialCityHill.GateX-side*(half+r-(r-Barrier)*Math.Sin(q)-Math.Min(0,i)*1.2),gz+r-(r-Barrier)*Math.Cos(q),Base);if(has)Rail(last,p);last=p;has=true;}
                for(;;s+=3)
                {
                    SpatialCityHill.At(s,side*(half+verge-.35),out double x,out double z,out _,out _,out _);double dx=x-SpatialCityHill.PeakX,dz=z-SpatialCityHill.PeakZ;if(s>SpatialCityHill.Length||dx*dx+dz*dz<(SpatialCityHill.Round+20)*(SpatialCityHill.Round+20)&&SpatialCityHill.Edge(x,z,out _,out _)<verge-.45)break;
                    var p=OnHill(x,z,Base);if(has)Rail(last,p);last=p;has=true;
                }
                last_[(side+1)/2]=last;
                // Lamps, on both sides in turn.
                for(double k=side>0?26:44;k<SpatialCityHill.Length-34;k+=36){SpatialCityHill.At(k,side*(half+.75),out double x,out double z,out _,out double tx,out double tz);Lamp(OnHill(x,z,Base),new Vector3((float)(tz*side),0,(float)(-tx*side)),6.4f,1.8f);}
            }
            int n=0;for(int k=0;k<2600&&n<520;k++)
            {
                double s=30+dice.Next()*(SpatialCityHill.Length-30),left=(dice.Next()<.5f?-1:1)*(half+verge+2.4+24*dice.Next()*dice.Next());SpatialCityHill.At(s,left,out double x,out double z,out _,out _,out _);if(NearHill(x,z,verge+2.2)||SpatialCity.RingAt(x,z,out _,out _,out _)<20)continue;
                bool taken=false;for(int i=Math.Max(0,trees.Count-600);i<trees.Count&&!taken;i++){var f=trees[i].Foot;taken=Math.Abs(f.x-x)<3.2f&&Math.Abs(f.z-z)<3.2f;}if(taken)continue;PlantAt(OnHill(x,z,0),dice.Range(6,11));n++;
            }
            // ---- the top ----
            var top=new Vector3((float)SpatialCityHill.PeakX,(float)SpatialCityHill.Top+Base,(float)SpatialCityHill.PeakZ);var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];double gate=Math.Atan2(-end.Dz,-end.Dx);
            Vector3 At(double a,double r,float y=0)=>top+new Vector3((float)(r*Math.Cos(a)),y,(float)(r*Math.Sin(a)));
            // A railing with posts all round, open for the road.
            double around=SpatialCityHill.Round+verge-.35;var fence=new List<Vector3>();for(int i=0;i<=180;i++){double a=gate+i*Math.PI/90,r=Rim(a,verge-.35,15);if(r>SpatialCityHill.Round+13)continue;var p=At(a,r);if(fence.Count==0||(p-fence[fence.Count-1]).magnitude>2.6f)fence.Add(p);}
            // Its ends meet the rails of the road.
            {var p=last_[0];var q=last_[1];if((p-fence[0]).sqrMagnitude<(q-fence[0]).sqrMagnitude){fence.Insert(0,p);fence.Add(q);}else{fence.Insert(0,q);fence.Add(p);}}
            for(int i=0;i+1<fence.Count;i++)
            {
                var p=fence[i];var q=fence[i+1];bars.Add((p,p+Vector3.up*1.18f,.035f,.035f,Part.Metal,6));foreach(float y in new[]{.25f,.7f,1.15f})bars.Add((p+Vector3.up*y,q+Vector3.up*y,.028f,.028f,Part.Metal,6));
                var way=q-p;float l=way.magnitude;if(l<.05f)continue;poles.Add(StaticBoxContact.Turned((p+q)*.5f+Vector3.up*.4f,new Vector3(l*.5f+.04f,.8f,.10f),way/l));
                // Locks of those who were here, in all colours.
                if(i%3==0)for(int k=0;k<7;k++){var c=p+way*((k+.5f)/7)+Vector3.up*(k%2==0?.66f:1.1f);bits.Add((c,new Vector3(.07f,.09f,.07f),k%4==0?Part.Red:k%4==1?Part.LineYellow:k%4==2?Part.Water:Part.Trim));}
            }
            for(int i=0;i<10;i++){double a=gate+.35+i*(2*Math.PI-.7)/9;Lamp(At(a,around-.75),(top-At(a,around-.75)).normalized,5.6f,2.8f);}
            // On the island too: four over the road round it, and low ones between the benches.
            for(int i=0;i<4;i++){double a=gate+(i*3+2.5)*Math.PI/7,r=SpatialCityHill.Island-1.1;Lamp(At(a,r),(At(a,r)-top).normalized,5.6f,2.6f);a+=Math.PI/7;Lamp(At(a,18.6),(top-At(a,18.6)).normalized,PathLamp,.5f);}
            // The tower: a round hall of glass at its foot, the shaft, two decks with windows all round, and the mast.
            void Drum(float y0,float y1,float r0,float r1,Part part,int sides=36)=>bars.Add((top+Vector3.up*y0,top+Vector3.up*y1,r0,r1,part,sides));
            // What the lift goes through has no lid across the shaft, only a ring.
            void Lid(float y,float r0,float r1,Part part){for(int i=0;i<36;i++){double a=gate+i*Math.PI/18,b=a+Math.PI/18;slopes.Add((At(a,r0,y),At(a,r1,y),At(b,r1,y),At(b,r0,y),Vector3.up,part));}}
            void Open(float y0,float y1,float r0,float r1,Part part,float inner){Drum(y0,y1,r0,r1,part,-36);if(inner<r1)Lid(y1,inner,r1,part);}
            Open(-1,.5f,13,13,Part.Trim,2.6f);Open(4.42f,4.56f,11.46f,11.46f,Part.Lamp,99);Open(4.6f,5.4f,13.6f,13.6f,Part.Trim,9.3f);Open(5.4f,8.6f,9.4f,9.4f,Part.Panel,99);Open(8.6f,9.3f,10.6f,10.6f,Part.Trim,4.2f);
            // The glass of the hall leaves room for the door.
            for(int i=0;i<36;i++){double a=gate+(i-.5)*Math.PI/18,b=a+Math.PI/18;float y=i==0?SpatialCityTower.EntryHigh+.5f:.5f;slopes.Add((At(a,11.4,y),At(a,11.4,4.6f),At(b,11.4,4.6f),At(b,11.4,y),(At((a+b)/2,1)-top),Part.Panel));}
            for(int i=0;i<24;i++){double a=gate+(i+.5)*Math.PI/12;bars.Add((At(a,11.55,.5f),At(a,11.55,4.6f),.11f,.11f,Part.Trim,6));bars.Add((At(a,13.2,4.55f),At(a,13.2,4.62f),.09f,.09f,Part.Lamp,8));}
            Drum(5,82.2f,4.4f,3.32f,Part.Wall,-36);foreach(int i in new[]{0,1,2,3,4,5}){double a=gate+(i+.5)*Math.PI/3;bars.Add((At(a,4.45,9),At(a,3.37,82.2f),.16f,.13f,Part.Lamp,6));}
            Drum(76,82,3.4f,10.4f,Part.Trim,-36);Lid(82,10.3f,11,Part.Trim);Drum(82,86.2f,11,11.4f,Part.Glass,-36);
            // The lift looks out at the back of the shaft.
            {var back=new Vector3(-(float)Math.Cos(gate),0,-(float)Math.Sin(gate));var side=new Vector3(-back.z,0,back.x);float R(float y)=>4.4f-(y-5)*.01399f+.03f;for(float y=SpatialCityTower.GlassLow;y<SpatialCityTower.GlassHigh-1;y+=4.08f){float e=Math.Min(SpatialCityTower.GlassHigh,y+4.08f);Vector3 Q(float s,float h)=>top+back*R(h)+side*s+Vector3.up*h;slopes.Add((Q(-1.3f,y),Q(-1.3f,e),Q(1.3f,e),Q(1.3f,y),back,Part.Glass));bars.Add((Q(-1.3f,y),Q(1.3f,y),.06f,.06f,Part.Trim,6));foreach(int s in new[]{-1,1})bars.Add((Q(s*1.32f,y),Q(s*1.32f,e),.08f,.08f,Part.Trim,6));}}
           Drum(86.2f,87.2f,12.2f,12.2f,Part.Trim);Drum(87.2f,91,11,10.4f,Part.Glass);Drum(91,92,11.3f,11.3f,Part.Trim);Drum(92,96,9.8f,5,Part.Trim);
            Drum(86.9f,87.25f,12.3f,12.3f,Part.Lamp);Drum(81.6f,81.95f,11.1f,11.1f,Part.Lamp,-36);Lid(81.95f,10.2f,11.1f,Part.Lamp);
            Drum(96,108,2.8f,2.4f,Part.Wall,16);for(int k=0;k<6;k++)Drum(108+k*8,116+k*8,1.4f-k*.19f,1.2f-k*.19f,k%2==0?Part.Red:Part.LineWhite,12);foreach(float y in new[]{120f,140f,156.6f})bits.Add((top+Vector3.up*y,Vector3.one*.9f,Part.Red));
            // Solid as walls round the hall; people walk through the one before the door.
            for(int i=0;i<16;i++){double a=gate+i*Math.PI/8;var way=new Vector3((float)-Math.Sin(a),0,(float)Math.Cos(a));poles.Add(StaticBoxContact.Turned(At(a,12.4,2),new Vector3(2.7f,3,.45f),way));}
            // The way in, with steps, a roof and doors, and benches among small trees round it.
            {var way=new Vector3((float)Math.Cos(gate),0,(float)Math.Sin(gate));var side=new Vector3(-way.z,0,way.x);foreach(int q in new[]{-1,1}){bars.Add((top+way*15.4f+side*(q*3),top+way*15.4f+side*(q*3)+Vector3.up*3.6f,.14f,.14f,Part.Trim,10));bars.Add((top+way*11.42f+side*(q*1.02f)+Vector3.up*.5f,top+way*11.42f+side*(q*1.02f)+Vector3.up*3.1f,.07f,.07f,Part.Metal,8));}
            // Steps.
            for(int k=0;k<3;k++){float r0=12.9f,r1=StepAt(k),y=.5f-k*.17f;slopes.Add((top+way*r0-side*2.3f+Vector3.up*y,top+way*r1-side*2.3f+Vector3.up*y,top+way*r1+side*2.3f+Vector3.up*y,top+way*r0+side*2.3f+Vector3.up*y,Vector3.up,Part.Trim));slopes.Add((top+way*r1-side*2.3f+Vector3.up*(y-.18f),top+way*r1-side*2.3f+Vector3.up*y,top+way*r1+side*2.3f+Vector3.up*y,top+way*r1+side*2.3f+Vector3.up*(y-.18f),way,Part.Trim));foreach(int q in new[]{-1,1})slopes.Add((top+way*r0+side*(q*2.3f)+Vector3.up*(y-.18f),top+way*r0+side*(q*2.3f)+Vector3.up*y,top+way*r1+side*(q*2.3f)+Vector3.up*y,top+way*r1+side*(q*2.3f)+Vector3.up*(y-.18f),side*q,Part.Trim));}float StepAt(int k)=>13.42f+k*.45f;
            // Its roof, a slab with a lamp under the edge.
            Vector3 C(float r,float s,float y)=>top+way*r+side*s+Vector3.up*y;void Slab(float r0,float r1,float s0,float s1,float y0,float y1,Part part)
            {
                slopes.Add((C(r0,s0,y1),C(r1,s0,y1),C(r1,s1,y1),C(r0,s1,y1),Vector3.up,part));slopes.Add((C(r0,s0,y0),C(r1,s0,y0),C(r1,s1,y0),C(r0,s1,y0),Vector3.down,part));slopes.Add((C(r1,s0,y0),C(r1,s0,y1),C(r1,s1,y1),C(r1,s1,y0),way,part));
                slopes.Add((C(r0,s0,y0),C(r0,s0,y1),C(r1,s0,y1),C(r1,s0,y0),side*-1,part));slopes.Add((C(r0,s1,y0),C(r0,s1,y1),C(r1,s1,y1),C(r1,s1,y0),side,part));
            }
            Slab(11.5f,16.2f,-3.5f,3.5f,3.6f,3.92f,Part.Trim);Slab(15.7f,16.0f,-3.2f,3.2f,3.56f,3.6f,Part.Lamp);}
            for(int i=1;i<14;i++)
            {
                double a=gate+i*Math.PI/7;var way=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));var cross=new Vector3(-way.z,0,way.x);var m=At(a,19.4);
                if(i%2==0){PlantAt(m-Vector3.up*Base+Vector3.up*Base,dice.Range(4.2f,5.6f));continue;}
                for(int q=0;q<4;q++)bars.Add((m+way*(q*.12f-.18f)-cross*.9f+Vector3.up*.45f,m+way*(q*.12f-.18f)+cross*.9f+Vector3.up*.45f,.055f,.055f,Part.Wood,6));foreach(int e in new[]{-1,1})bars.Add((m+cross*(e*.7f),m+cross*(e*.7f)+Vector3.up*.42f,.05f,.05f,Part.Metal,6));poles.Add(StaticBoxContact.Turned(m+Vector3.up*.1f,new Vector3(.95f,.4f,.28f),cross));
            }
        }
    }
}
