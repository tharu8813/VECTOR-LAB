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
        private static bool NearHill(double x,double z,double room)=>OuterLand.NearRoad(x,z,room)||SpatialCityHill.Around(x,z)&&SpatialCityPeak.Paved(x,z)+SpatialCityHill.Verge<room;
        // A square of the slope in small pieces, sunk a little where the road covers it.
        private static void FineHill(Func<Part,float,float,MapBuilder> on,float x0,float z0,float size,Func<float,float,bool> fine)
        {
            const int n=9;float step=size/n;var at=new Vector3[n+1,n+1];var up=new Vector3[n+1,n+1];
            // Towards a coarse neighbour the edge is as straight as there.
            bool west=!fine(x0-size*.5f,z0+size*.5f),east=!fine(x0+size*1.5f,z0+size*.5f),south=!fine(x0+size*.5f,z0-size*.5f),north=!fine(x0+size*.5f,z0+size*1.5f);
            float Y(float x,float z)
            {
                float y=Hill(x,z);double d=SpatialCityPeak.Paved(x,z);if(d<3)y-=(float)Math.Min(1,(3-d)/2.5)*.7f;return y;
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
                on(HillCover(x,z),x,z).Smooth(at[i,j],at[i,j+1],at[i+1,j+1],at[i+1,j],up[i,j],up[i,j+1],up[i+1,j+1],up[i+1,j]);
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
                    Quad(Part.Pavement,P(p0,.16,Base),P(p0,verge,Base),P(p1,verge,Base),P(p1,.16,Base),Vector3.up);// In an inner corner the edge of the slope is short, or it would cross itself.
                    double Wide((double X,double Z,double Nx,double Nz) p)=>p.Z>SpatialCityHill.GateZ+30&&SpatialCityHill.Edge(p.X+p.Nx*(verge+2.4),p.Z+p.Nz*(verge+2.4),out _,out _)<verge+2.2?.5:2.4;double w0=Wide(p0),w1=Wide(p1);
                    Quad(Part.Grass,P(p0,verge,Base),P(p0,verge+w0,Base-.75f),P(p1,verge+w1,Base-.75f),P(p1,verge,Base),Vector3.up);
                }
            }
            var sides=new List<(double X,double Z)>[2];foreach(int side in new[]{-1,1})
            {
                var line=new List<(double,double)>();
                // The corner at the ring, then the road.
                const double r=SpatialCityHill.Mouth;double gz=SpatialCityHill.GateZ+SpatialCity.Half(SpatialCity.Road.Ring);for(int i=0;i<=6;i++){double q=Math.PI*.5*i/6;line.Add((SpatialCityHill.GateX-side*(half+r-r*Math.Sin(q)),gz+r-r*Math.Cos(q)));}
                for(double s=21;s<=SpatialCityHill.Length;s+=3){SpatialCityHill.At(s,side*half,out double x,out double z,out _,out _,out _);if(Math.Abs(SpatialCityHill.Edge(x,z,out _,out _))>.05)break;line.Add((x,z));}
                Along(line);sides[(side+1)/2]=line;
            }
            PeakGround(on,sides[1],sides[0],Along);
        }
        // From the middle of the place outwards until the kerb lies so far behind.
        private static double Rim(double a,double behind,double most)
        {double lo=SpatialCityHill.Round-1,hi=SpatialCityHill.Round+most;for(int k=0;k<22;k++){double m=(lo+hi)*.5;if(SpatialCityHill.Edge(SpatialCityHill.PeakX+m*Math.Cos(a),SpatialCityHill.PeakZ+m*Math.Sin(a),out _,out _)<behind)lo=m;else hi=m;}return lo;}
        // What stands along the road and at the top.
        // Those who stand in the hall of the tower and on its deck.
        private static void TowerPeople()
        {
            if(!SpatialCityHill.Here)return;int look=0;foreach(bool deck in new[]{false,true})foreach(var p in SpatialCityTower.Room(deck,true).Spots)
            {if(!p.Staff)continue;var at=SpatialCityTower.At(p.X-SpatialCityTower.Wide,p.Z-SpatialCityTower.Wide,deck?SpatialCityTower.High:SpatialCityTower.Low);var way=SpatialCityTower.Turn(p.Way);guests.Add(new Guest(at,Math.Atan2(way.z,way.x),((++look*7919)>>3)%997,p.Kind,p.Staff));}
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
                    var p=OnHill(x,z,Base);// Towards the hill a wall of stones, towards the valley a rail.
                    SpatialCityHill.At(s-1.5,side*22,out double hx,out double hz,out _,out _,out _);SpatialCityHill.At(s-1.5,-side*22,out double vx,out double vz,out _,out _,out _);
                    if(has){if(s>60&&SpatialCityHill.Rise(hx,hz)>SpatialCityHill.Rise(vx,vz)+1.5)StoneWall(last,p);else Rail(last,p);}last=p;has=true;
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
            PeakThings(last_[1],last_[0]);HillSigns();TowerOutside();
        }
    }
}
