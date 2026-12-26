using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The underground: its three stops on a ring, the times of the train and the measures the station and the train share.
    public static class MetroLine
    {
        // How far the edge of the platform lies before the back wall, how deep the track, how far the tunnel goes on.
        public const float Edge=3.4f,Track=1.1f,Tunnel=16;
        // Four cars; two of them stand between the walls. Doors of the train and of the platform lie at the same places.
        public const float Car=11.7f,Pitch=3.9f,DoorHalf=.65f,Half=1.5f;
        public const int Cars=4,Doors=6;
        // A door from the middle of the platform.
        public static float Door(int k)=>(k-(Doors-1)*.5f)*Pitch;
        // Seconds from when it stands: the doors open, shut, and it goes. Its coming is heard so long before.
        public const double Comes=7,Stands=20,Opens=.9,Shuts=Stands-2.2;
        private static readonly string[] korean={"벡터중앙","새솔공원","한빛시장"},english={"Vector Central","Saesol Park","Hanbit Market"};
        public static string Name(int stop,bool ko)=>ko?korean[stop%3]+"역":english[stop%3];
        // Which stop on the line a house is.
        public static int Stop(SpatialCityVenues.Site s)=>Math.Max(0,MetroTrack.Current?.Stop(s)??0);
        // All of these take the time since the train came to stand.
        public static float Open(double t){float a=Math.Min((float)(t-Opens),(float)(Shuts+1-t))/.95f;a=Math.Max(0,Math.Min(1,a));return a*a*(3-2*a);}
        public static bool Boards(double t)=>Open(t)>.98f;
        // What the lamps over the platform say: 0 wait, 1 it comes, 2 it is here, 3 the doors shut.
        public static int Says(double t,double round)=>t>round-14?1:t<Shuts-2.4?2:t<Stands+3?3:0;
        // Seconds until one can get on.
        public static double Wait(double t,double round)=>Boards(t)?0:(Opens+1-t+round)%round;
        // Seats of a car, from its middle: along it, across it, and whether they are for those who need them most.
        public const float SeatDeep=.52f,Inside=Half-.07f;
        public static readonly (float X,float Z,bool Kept)[] Seats=Chairs();
        private static (float,float,bool)[] Chairs()
        {
            var list=new System.Collections.Generic.List<(float,float,bool)>();foreach(int side in new[]{-1,1})for(int k=0;k<4;k++){Bench(k,out float a,out float b);int n=(int)((b-a)/.46f+.01f);for(int i=0;i<n;i++)list.Add((a+(b-a)*(i+.5f)/n,side*(Half-.32f),k==0||k==3));}return list.ToArray();
        }
        // The four benches of a side lie between the doors and at the ends.
        public static void Bench(int k,out float from,out float to){from=k==0?-Car*.5f+.40f:DoorAt(k-1)+DoorHalf+.14f;to=k==3?Car*.5f-.40f:DoorAt(k)-DoorHalf-.14f;}
        public static float DoorAt(int k)=>(k-1)*Pitch;

        public enum Noise { Comes, Leaves, Chime, Doors, Rolls }
        public const int Rate=24000;
        public static float[] Sound(Noise what)
        {
            float seconds=what==Noise.Rolls?4:what==Noise.Chime?1.5f:what==Noise.Doors?.9f:(float)Comes+.4f;var data=new float[(int)(Rate*seconds)];uint state=71u+(uint)what;double low=0,mid=0,hum=0,wail=0;
            float R(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/8388608f-1;}
            for(int i=0;i<data.Length;i++)
            {
                double t=i/(double)Rate,v;float r=R();
                if(what==Noise.Chime){v=0;double[] f={784,659.3,523.3};for(int k=0;k<3;k++){double q=t-k*.32;if(q>0)v+=Math.Sin(2*Math.PI*f[k]*q)*Math.Exp(-4.2*q)*Math.Min(1,q*300)*.30;}}
                else if(what==Noise.Doors){low+=(r-low)*.22;v=low*Math.Exp(-7*t)*.55;double q=t-.62;if(q>0)v+=(low*.9+Math.Sin(2*Math.PI*74*q)*.5)*Math.Exp(-26*q);}
                else if(what==Noise.Rolls)
                {
                    // Inside a car at full speed: a loop whose end meets its beginning.
                    low+=(r-low)*.045;mid+=(r-mid)*.16;double joint=t*2.5%1,second=(t*2.5+.82)%1;v=low*1.3+(mid-low)*.16+low*2.4*(Math.Exp(-joint*18)+.7*Math.Exp(-second*18))+Math.Sin(2*Math.PI*132*t)*.030+Math.Sin(2*Math.PI*396*t)*.012;
                }
                else
                {
                    // Speed 1 at the far end of the tunnel, 0 where it stands: rolling, joints of the rails and the motors.
                    double s=what==Noise.Comes?Math.Max(0,1-t/Comes):Math.Min(1,t/Comes),near=what==Noise.Comes?Math.Min(1,.12+t/3.2):Math.Max(0,1-Math.Pow(t/(Comes+.4),3));
                    low+=(r-low)*(.02+.05*s);mid+=(r-mid)*(.10+.22*s);hum+=2*Math.PI*(60+430*s)/Rate;wail+=2*Math.PI*(1900-500*s)/Rate;double joint=(t*(1.2+7*s))%1;
                    v=near*(low*(1.5*s+.10)+(mid-low)*.34*s+Math.Sin(hum)*.05*Math.Min(1,s*5)+low*2.2*Math.Exp(-joint*16)*Math.Min(1,s*4));
                    if(what==Noise.Comes)v+=Math.Sin(wail)*.035*Math.Exp(-Math.Pow((t-Comes+1.3)/.7,2));
                }
                double ends=what==Noise.Rolls?1:Math.Min(1,Math.Min(t*30,(seconds-t)*18));data[i]=(float)Math.Max(-1,Math.Min(1,v*ends));
            }
            if(what==Noise.Rolls){int n=Rate/4;var loop=new float[data.Length-n];for(int i=0;i<loop.Length;i++){float k=i<n?i/(float)n:1;loop[i]=data[i]*k+(i<n?data[loop.Length+i]*(1-k):0);}return loop;}
            return data;
        }
    }
}
