using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The petrol station: where it lies, its ways in and out over a lowered kerb, and its pumps.
    public static class SpatialCityStation
    {
        // West of the street on the line 10, between the lines 2 and 4.
        public const int Column=9,Row=2;
        public static readonly double EdgeX=SpatialCity.RoadX[10]-SpatialCity.Half(SpatialCity.KindX(10));
        public const double MiddleZ=-39,HalfWay=3.4,Lip=.02;
        // Drivers come from the north, on their right.
        public static readonly double[] Ways={MiddleZ+12,MiddleZ-12};
        public static readonly Vector3[] Pumps={new Vector3(274,0,(float)MiddleZ+4.5f),new Vector3(274,0,(float)MiddleZ-4.5f),new Vector3(267.4f,0,(float)MiddleZ+4.5f),new Vector3(267.4f,0,(float)MiddleZ-4.5f)};
        // How much of the lowered kerb there is at a place, 0 to 1, over the whole pavement.
        public static double Way(double x,double z)
        {
            if(x<EdgeX-SpatialCity.PavementWidth||x>EdgeX+.6)return 0;double most=0;
            foreach(double at in Ways)most=Math.Max(most,Math.Min(1,Math.Max(0,HalfWay+.9-Math.Abs(z-at))/.9));return most;
        }
        // Height of the pavement there, given what it would be.
        public static double Lowered(double x,double z,double height)
        {
            double k=Way(x,z);if(k<=0)return height;
            double up=Math.Max(0,Math.Min(1,(EdgeX-x)/SpatialCity.PavementWidth)),low=height/SpatialCity.CurbHeight*Lip+(SpatialCity.CurbHeight-Lip)*up;return height+(low-height)*k;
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
        // Nothing may stand in the way of cars.
        public static bool Clear(double x,double z)
        {if(x<EdgeX-SpatialCity.PavementWidth-1||x>EdgeX+1)return false;foreach(double at in Ways)if(Math.Abs(z-at)<HalfWay+1.6)return true;return false;}
    }

    public static partial class SpatialCityScenery
    {
        private static void Station()
        {
            float mz=(float)SpatialCityStation.MiddleZ,x1=(float)(SpatialCityStation.EdgeX-SpatialCity.PavementWidth);const float x0=252;
            sheets.Add((x0,x1,mz-17.5f,mz+17.5f,Base+.008f,Part.Road));
            // Concrete under the roof.
            sheets.Add((261,280,mz-10.5f,mz+10.5f,Base+.014f,Part.Pavement));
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
            foreach(var p in SpatialCityStation.Pumps)Dispenser(p);
            // Shop with a glass front.
            Slab(253,258.6f,0,3.5f,mz-7,mz+7,Part.Trim,true);Slab(258.6f,258.68f,.12f,2.75f,mz-6.4f,mz+6.4f,Part.Glass,false);
            for(float z=mz-6.4f;z<mz+6.5f;z+=1.6f)Slab(258.6f,258.74f,0,2.8f,z-.035f,z+.035f,Part.Metal,false);
            Slab(258.6f,259.7f,2.85f,3.3f,mz-6.9f,mz+6.9f,Part.Red,false);for(float z=mz-5.5f;z<mz+6;z+=2.75f)bits.Add((new Vector3(259.2f,Base+2.83f,z),new Vector3(.4f,.03f,1.1f),Part.Lamp));
            Prices(x1-4.4f,mz+16.2f);
        }
        private static void Dispenser(Vector3 p)
        {
            float x=p.x,z=p.z;Slab(x-.27f,x+.27f,.16f,1.05f,z-.55f,z+.55f,Part.Trim,true);Slab(x-.24f,x+.24f,1.05f,1.95f,z-.55f,z+.55f,Part.Trim,false);Slab(x-.29f,x+.29f,1.95f,2.2f,z-.6f,z+.6f,Part.Red,false);
            foreach(float s in new[]{-1f,1f})
            {
                float f=x+s*.25f;bits.Add((new Vector3(f,Base+1.62f,z-.12f),new Vector3(.02f,.36f,.62f),Part.Dark));
                Digits("30000",new Vector3(f+s*.012f,Base+1.71f,z-.12f),new Vector3(0,0,s),.085f);Digits("17.76",new Vector3(f+s*.012f,Base+1.55f,z-.12f),new Vector3(0,0,s),.085f);
                // Card reader and the two holders with their hoses.
                bits.Add((new Vector3(f,Base+1.25f,z-.2f),new Vector3(.03f,.16f,.22f),Part.Dark));
                foreach(float w in new[]{.32f,.47f})
                {
                    float h=x+s*.30f;bits.Add((new Vector3(h,Base+1.15f,z+w),new Vector3(.09f,.26f,.09f),Part.Dark));
                    bars.Add((new Vector3(h+s*.05f,Base+1.20f,z+w),new Vector3(h+s*.02f,Base+.98f,z+w),.014f,.014f,Part.Metal,8));
                    var last=new Vector3(h+s*.04f,Base+1.28f,z+w);
                    for(int k=1;k<=10;k++){float t=k/10f;var next=new Vector3(h+s*(.04f+.10f*(float)Math.Sin(Math.PI*t)),Base+1.28f-.92f*(float)Math.Sin(Math.PI*Math.Min(1,t*1.05f))+.72f*t*t,z+w+.05f*t);bars.Add((last,next,.013f,.013f,Part.Dark,6));last=next;}
                }
            }
        }
        // Lit figures of seven strokes. Way points to the right as they are read.
        private static void Digits(string text,Vector3 middle,Vector3 way,float tall)
        {
            float wide=tall*.55f,step=tall*.82f,at=0;foreach(char c in text)at+=c=='.'||c==','?step*.4f:step;at=-at*.5f;float t=tall*.13f;
            foreach(char c in text)
            {
                if(c=='.'||c==','){Stroke(at+step*.2f,-tall*.5f,t,t);at+=step*.4f;continue;}
                int on=new[]{0x3F,0x06,0x5B,0x4F,0x66,0x6D,0x7D,0x07,0x7F,0x6F}[c-'0'];float m=at+step*.5f,h=wide*.5f,q=tall*.25f;at+=step;
                if((on&1)!=0)Stroke(m,q*2,wide,t);if((on&2)!=0)Stroke(m+h,q,t,q*2);if((on&4)!=0)Stroke(m+h,-q,t,q*2);if((on&8)!=0)Stroke(m,-q*2,wide,t);if((on&16)!=0)Stroke(m-h,-q,t,q*2);if((on&32)!=0)Stroke(m-h,q,t,q*2);if((on&64)!=0)Stroke(m,0,wide,t);
            }
            void Stroke(float x,float y,float w,float h){var c=middle+way*x+Vector3.up*y;bits.Add((c,new Vector3(Math.Abs(way.x)*w+.006f,h,Math.Abs(way.z)*w+.006f),Part.Lamp));}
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
