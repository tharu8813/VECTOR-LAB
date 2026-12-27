using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The ring of the underground through the town: a track from stop to stop with bends and dips, and the times at which
    // its trains run on it. Everything follows from the time alone, so whoever looks sees the same train in the same place.
    public sealed class MetroTrack
    {
        public readonly struct Pose
        {
            public readonly Vector3 At,Way;public Pose(Vector3 at,Vector3 way){At=at;Way=way;}
            // To the side away from the platform, and up.
            public Vector3 Side=>new Vector3(-Way.z,0,Way.x).normalized;
            public Vector3 Up=>Vector3.Cross(Side,Way);
            public Vector3 Point(Vector3 local)=>At+Way*local.x+Up*local.y+Side*local.z;
        }
        // The straight piece on either side of the middle of a platform, of which the station itself takes the first part, and how
        // tight the bends may be.
        public const float Hall=MetroLine.Tunnel+13.85f,Straight=Hall+9,Tight=53;
        public const double Pull=1.15,Fast=19;
        private const float Grain=1;
        private static MetroTrack current;private static SpatialCityVenues.Site[] of;
        // Null when a town has no three stops.
        public static MetroTrack Current{get{var all=SpatialCityVenues.All;if(of!=all){current=Make(all);of=all;}return current;}}

        public readonly SpatialCityVenues.Site[] Stops;
        // Where the middle of each platform lies along the track, and the length of the whole ring.
        public readonly double[] Mark;public readonly double Length;
        // Seconds for each way to the next stop; when the first train stands at each stop; the ring; the number of trains and the time between two.
        public readonly double[] Run,Due;public readonly double Loop,Round;public readonly int Trains;
        private readonly List<Vector3> points=new List<Vector3>();
        private readonly double grain;

        private static Vector3 Middle(SpatialCityVenues.Site s)=>s.At(s.PlatformWide*.5f,s.HallDeep-MetroLine.Edge*.5f,s.LevelY(1));
        private static MetroTrack Make(SpatialCityVenues.Site[] all)
        {
            var stops=new List<SpatialCityVenues.Site>();foreach(var s in all)if(s.Sort==SpatialCityVenues.Sort.Metro)stops.Add(s);if(stops.Count!=3)return null;
            // The way round that is shorter.
            var one=new MetroTrack(stops.ToArray());var other=new MetroTrack(new[]{stops[0],stops[2],stops[1]});return one.Length<=other.Length?one:other;
        }
        private MetroTrack(SpatialCityVenues.Site[] stops)
        {
            Stops=stops;int n=stops.Length;var marks=new double[n];var raw=new List<Vector3>();double far=0;void Add(Vector3 p){if(raw.Count>0){double d=(p-raw[raw.Count-1]).magnitude;if(d<1e-4)return;far+=d;}raw.Add(p);}
            for(int i=0;i<n;i++)
            {
                var a=stops[i];var b=stops[(i+1)%n];var m=Middle(a);var w=a.Right;var e=Middle(b);var v=b.Right;Add(m-w*Straight);double at=far;Add(m);marks[i]=far;Add(m+w*Straight);
                var bend=Bend(m+w*Straight,w,e-v*Straight,v);double l=0;for(int k=1;k<bend.Count;k++)l+=(bend[k]-bend[k-1]).magnitude;
                // Down below the cellars and up again, each stretch at a depth of its own so that they pass over one another.
                float deep=(float)Math.Min(6.5+i*6.2,l*.0195);double run=0;for(int k=0;k<bend.Count;k++){if(k>0)run+=(bend[k]-bend[k-1]).magnitude;double s=Math.Min(1,Math.Min(run,l-run)/(l*.42));s=s*s*(3-2*s);Add(new Vector3(bend[k].x,(float)(m.y+(e.y-m.y)*(run/l)-deep*s),bend[k].z));}
            }
            Add(raw[0]);Length=far;Mark=marks;
            // Even steps along it.
            int count=(int)Math.Ceiling(Length/Grain);grain=Length/count;double walked=0;int piece=0;for(int i=0;i<count;i++){double want=i*grain;while(piece<raw.Count-2&&walked+(raw[piece+1]-raw[piece]).magnitude<want){walked+=(raw[piece+1]-raw[piece]).magnitude;piece++;}float t=(float)((want-walked)/Math.Max(1e-6,(raw[piece+1]-raw[piece]).magnitude));points.Add(raw[piece]+(raw[piece+1]-raw[piece])*t);}
            Run=new double[n];Due=new double[n];double time=0;for(int i=0;i<n;i++){Due[i]=time;double l=(Mark[(i+1)%n]-Mark[i]+Length)%Length;Run[i]=l>Fast*Fast/Pull?l/Fast+Fast/Pull:2*Math.Sqrt(l/Pull);time+=MetroLine.Stands+Run[i];}
            Loop=time;Trains=Math.Max(1,(int)Math.Round(Loop/48));Round=Loop/Trains;
        }
        // Arcs with a straight line between them, from one place and way to another; the shortest of the four.
        private static List<Vector3> Bend(Vector3 a,Vector3 va,Vector3 b,Vector3 vb)
        {
            List<Vector3> best=null;double least=double.MaxValue;const double r=Tight;
            foreach(int s0 in new[]{1,-1})foreach(int s1 in new[]{1,-1})
            {
                // 1 turns to the left. The middles of both circles.
                double ax=a.x-va.z*r*s0,az=a.z+va.x*r*s0,bx=b.x-vb.z*r*s1,bz=b.z+vb.x*r*s1,dx=bx-ax,dz=bz-az,d=Math.Sqrt(dx*dx+dz*dz);if(s0!=s1&&d<2*r)continue;
                double way=Math.Atan2(dz,dx);if(s0!=s1)way+=s0*Math.Asin(2*r/d);
                double Turn(double from,double to,int s){double t=(to-from)*s%(2*Math.PI);if(t<-1e-9)t+=2*Math.PI;if(t>2*Math.PI-1e-6)t=0;return t;}
                double h0=Math.Atan2(va.z,va.x),h1=Math.Atan2(vb.z,vb.x),t0=Turn(h0,way,s0),t1=Turn(way,h1,s1),line=s0==s1?d:Math.Sqrt(Math.Max(0,d*d-4*r*r)),l=(t0+t1)*r+line;if(l>=least)continue;least=l;best=new List<Vector3>();
                void Arc(double cx,double cz,double from,double turn,int s){int n=Math.Max(1,(int)Math.Ceiling(turn*r/1.5));for(int i=0;i<=n;i++){double h=from+s*turn*i/n;best.Add(new Vector3((float)(cx+Math.Sin(h)*r*s),0,(float)(cz-Math.Cos(h)*r*s)));}}
                Arc(ax,az,h0,t0,s0);var p=best[best.Count-1];double e=way;int m=Math.Max(1,(int)(line/1.5));for(int i=1;i<m;i++)best.Add(p+new Vector3((float)Math.Cos(e),0,(float)Math.Sin(e))*(float)(line*i/m));Arc(bx,bz,way,t1,s1);
            }
            return best;
        }
        public Vector3 At(double s)
        {
            double k=s/grain,n=points.Count;k%=n;if(k<0)k+=n;int i=(int)k%points.Count;float t=(float)(k-Math.Floor(k));return points[i]+(points[(i+1)%points.Count]-points[i])*t;
        }
        // A car rests on two pairs of wheels.
        public Pose Car(double train,int car)
        {double s=train+(car-(MetroLine.Cars-1)*.5)*MetroLine.Car;const double w=MetroLine.Bogie;var a=At(s-w);var b=At(s+w);return new Pose((a+b)*.5f,(b-a).normalized);}

        // One over the radius of the bend there.
        public double Bend(double s){var a=At(s+4)-At(s-4);var b=At(s+12)-At(s+4);double t=Math.IEEERemainder(Math.Atan2(b.z,b.x)-Math.Atan2(a.z,a.x),2*Math.PI);return Math.Abs(t)/8;}

        // ---- Times ----

        // How far a train has come on its way between two stops, and how fast it is.
        private double Way(int leg,double t,out double speed)
        {
            double l=(Mark[(leg+1)%Stops.Length]-Mark[leg]+Length)%Length,all=Run[leg],up=Math.Min(all*.5,Fast/Pull);if(t<=0){speed=0;return 0;}if(t>=all){speed=0;return l;}
            if(t<up){speed=Pull*t;return .5*Pull*t*t;}if(t>all-up){double q=all-t;speed=Pull*q;return l-.5*Pull*q*q;}speed=Pull*up;return .5*Pull*up*up+speed*(t-up);
        }
        // Where the middle of a train is; the stop where it stands or that it left; and the time since it came to stand there.
        public double Train(int number,double time,out int stop,out double since,out double speed)
        {
            double t=(time+number*Round)%Loop;if(t<0)t+=Loop;stop=0;for(int i=0;i<Stops.Length;i++)if(t>=Due[i])stop=i;since=t-Due[stop];double s=(Mark[stop]+Way(stop,since-MetroLine.Stands,out speed))%Length;return s;
        }
        // The time since the last train came to stand at a stop; the next one comes after Round.
        public double Since(int stop,double time){double t=(time-Due[stop])%Round;return t<0?t+Round:t;}
        // The train that stands there or was the last to do so.
        public int Last(int stop,double time){for(int i=0;i<Trains;i++){double t=(time+i*Round-Due[stop])%Loop;if(t<0)t+=Loop;if(t<Round-1e-6)return i;}return 0;}
        public int Stop(SpatialCityVenues.Site s)=>Array.IndexOf(Stops,s);
    }
}
