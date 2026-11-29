using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Relative-motion sphere/sphere time of impact, linear drift on [0,1].
    public static class SweptSpherePair
    {
        public readonly struct Hit
        {
            public readonly double Time;
            public readonly Vector3 Normal;
            public Hit(double time,Vector3 normal) { Time=time; Normal=normal; }
        }

        public static bool TryHit(Vector3 a,Vector3 b,Vector3 relativeDrift,
            float ra,float rb,out Hit hit)
        {
            hit=default;
            if(!Finite(a)||!Finite(b)||!Finite(relativeDrift)||!Finite(ra)||!Finite(rb)||ra<=0||rb<=0)
                throw new ArgumentException("Invalid swept sphere pair.");
            double x=(double)b.x-a.x,y=(double)b.y-a.y,z=(double)b.z-a.z;
            double dx=relativeDrift.x,dy=relativeDrift.y,dz=relativeDrift.z;
            double radius=(double)ra+rb;
            double aa=dx*dx+dy*dy+dz*dz,bb=x*dx+y*dy+z*dz;
            double cc=x*x+y*y+z*z-radius*radius;
            if(aa==0||bb>=0) return false;
            double t=0;
            if(cc>0)
            {
                // Stable smaller root; exact tangent has no incoming normal impulse.
                double discriminant=bb*bb-aa*cc;
                if(discriminant<=0) return false;
                t=cc/(-bb+Math.Sqrt(discriminant));
                if(t>1||t<0) return false;
            }
            x+=dx*t; y+=dy*t; z+=dz*t;
            double length=Math.Sqrt(x*x+y*y+z*z);
            if(length<1e-12) throw new InvalidOperationException("Coincident swept nodes; reset required.");
            var normal=new Vector3((float)(x/length),(float)(y/length),(float)(z/length));
            if(Vector3.Dot(relativeDrift,normal)>=0) return false;
            hit=new Hit(t,normal);
            return true;
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
    }
}
