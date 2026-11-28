using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Linear drift of a sphere and three independently moving vertices.
    // Conservative advancement in the sphere's translating frame.
    // Candidate is a proximity event, not a certified exact impact root.
    public static class SweptNodeFace
    {
        public enum Status { Miss, Candidate, Uncertain }
        public readonly struct Result
        {
            public readonly Status State;
            public readonly double Time, Distance;
            public readonly Vector3 Normal, Weights;
            public readonly int Samples;
            internal Result(Status state,double time,double distance,Vector3 normal,Vector3 weights,int samples)
            {State=state;Time=time;Distance=distance;Normal=normal;Weights=weights;Samples=samples;}
        }

        private readonly struct D
        {
            public readonly double X,Y,Z;
            public D(double x,double y,double z){X=x;Y=y;Z=z;}
            public D(Vector3 v):this(v.x,v.y,v.z){}
            public static D operator +(D a,D b)=>new D(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
            public static D operator -(D a,D b)=>new D(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
            public static D operator *(D a,double k)=>new D(a.X*k,a.Y*k,a.Z*k);
            public double Dot(D b)=>X*b.X+Y*b.Y+Z*b.Z;
            public D Cross(D b)=>new D(Y*b.Z-Z*b.Y,Z*b.X-X*b.Z,X*b.Y-Y*b.X);
            public double Length=>Math.Sqrt(Dot(this));
            public Vector3 Float=>new Vector3((float)X,(float)Y,(float)Z);
        }

        // Drift arguments are full interval displacements, not velocities.
        // Time is a fraction in [0,1]. Tolerance is a distance in meters.
        // A budget-exhausted/degenerate query MUST NOT be treated as Miss.
        public static Result Query(Vector3 p,Vector3 a,Vector3 b,Vector3 c,
            Vector3 dp,Vector3 da,Vector3 db,Vector3 dc,float radius,
            double tolerance=1e-6,int maxSamples=256)
        {
            if(!Finite(p)||!Finite(a)||!Finite(b)||!Finite(c)||!Finite(dp)||!Finite(da)||
                !Finite(db)||!Finite(dc)||!Finite(radius)||radius<=0||
                double.IsNaN(tolerance)||double.IsInfinity(tolerance)||tolerance<=0||
                tolerance>=radius*.1||maxSamples<1||maxSamples>4096)
                throw new ArgumentException("Invalid swept triangle query.");
            D origin=new D(p),drift=new D(dp);
            D x=new D(a)-origin,y=new D(b)-origin,z=new D(c)-origin;
            D dx=new D(da)-drift,dy=new D(db)-drift,dz=new D(dc)-drift;
            // Every point of the moving triangle has a convex combination
            // of vertex drifts; max vertex speed bounds distance change.
            double speed=Math.Max(dx.Length,Math.Max(dy.Length,dz.Length));
            double t=0,distance=0;
            Vector3 normal=Vector3.zero,weights=Vector3.zero;
            for(int sample=1;sample<=maxSamples;sample++)
            {
                if(!Closest(x+dx*t,y+dy*t,z+dz*t,out D point,out D w))
                    return new Result(Status.Uncertain,t,double.NaN,Vector3.zero,Vector3.zero,sample);
                distance=point.Length;
                normal=distance>1e-12?(point*(-1/distance)).Float:Vector3.zero;
                weights=w.Float;
                double gap=distance-radius;
                if(gap<=tolerance)
                    return new Result(normal.sqrMagnitude>0?Status.Candidate:Status.Uncertain,t,distance,normal,weights,sample);
                if(speed==0||gap>speed*(1-t)+tolerance||t==1)
                    return new Result(Status.Miss,t,distance,normal,weights,sample);
                double next=Math.Min(1,t+.8*gap/speed);
                if(next<=t)
                    return new Result(Status.Uncertain,t,distance,normal,weights,sample);
                if(sample==maxSamples)
                    return new Result(Status.Uncertain,t,distance,normal,weights,sample);
                t=next;
            }
            throw new InvalidOperationException("Unreachable sweep state.");
        }

        // Double-precision closest point to origin. Reject nearly collapsed
        // triangle samples instead of inventing a contact normal.
        private static bool Closest(D a,D b,D c,out D point,out D weights)
        {
            point=default;weights=default;
            D ab=b-a,ac=c-a;
            double aa=ab.Dot(ab),bb=ac.Dot(ac),abac=ab.Dot(ac);
            D cross=ab.Cross(ac);
            double det=cross.Dot(cross);
            if(det<1e-24||det<1e-12*aa*bb)return false;
            double u=(-a.Dot(ab)*bb+a.Dot(ac)*abac)/det;
            double v=(-a.Dot(ac)*aa+a.Dot(ab)*abac)/det;
            double w=1-u-v;
            if(u>=0&&v>=0&&w>=0)
            {weights=new D(w,u,v);point=a+ab*u+ac*v;return true;}
            double best=double.PositiveInfinity;
            Segment(a,b,new D(1,0,0),new D(0,1,0),ref best,ref point,ref weights);
            Segment(b,c,new D(0,1,0),new D(0,0,1),ref best,ref point,ref weights);
            Segment(c,a,new D(0,0,1),new D(1,0,0),ref best,ref point,ref weights);
            return true;
        }
        private static void Segment(D a,D b,D wa,D wb,ref double best,ref D point,ref D weights)
        {
            D ab=b-a;
            double t=Math.Max(0,Math.Min(1,-a.Dot(ab)/ab.Dot(ab)));
            D q=a+ab*t;double square=q.Dot(q);
            if(square>=best)return;
            best=square;point=q;weights=wa*(1-t)+wb*t;
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
    }
}
