using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Segment vs rounded AABB (Minkowski sum of a box and a sphere).
    // Expanded slab is only a broadphase; true squared distance to the box
    // is convex along the segment. Bisect its derivative, then first root.
    public static class SweptBoxContact
    {
        public readonly struct Hit
        {
            public readonly double Time;
            public readonly Vector3 Normal;
            public Hit(double time,Vector3 normal) { Time=time; Normal=normal; }
        }

        public static bool TryHit(StaticBoxContact box,Vector3 start,Vector3 delta,float radius,out Hit hit)
        {
            hit=default;
            if (box==null || !Finite(start) || !Finite(delta) || !Finite(radius) || radius<=0)
                throw new ArgumentException("Invalid swept box state.");
            if (delta==Vector3.zero) return false;
            if(box.Own!=null)
            {
                if(!TryHit(box.Own,box.Place(start),box.Into(delta),radius,out var own))return false;
                hit=new Hit(own.Time,box.Back(own.Normal));return true;
            }
            double lo=0,hi=1;
            for(int axis=0;axis<3;axis++)
            {
                double p=start[axis],v=delta[axis],min=(double)box.Min[axis]-radius,max=(double)box.Max[axis]+radius;
                if(v==0)
                {
                    if(p<min || p>max) return false;
                }
                else
                {
                    double a=(min-p)/v,b=(max-p)/v;
                    lo=Math.Max(lo,Math.Min(a,b)); hi=Math.Min(hi,Math.Max(a,b));
                    if(lo>hi) return false;
                }
            }
            double rr=(double)radius*radius;
            double startDistance=Distance(box,start,delta,0,out double startSlope,out Vector3 startNormal);
            if(startDistance<=rr)
            {
                // Endpoint recovery handles pre-existing deep overlap. A
                // touching/overlapping sphere travelling outward can leave.
                if(startDistance==0)
                {
                    // Obtain the deterministic nearest-face direction via
                    // position-only discrete resolution.
                    var recovery=box.Resolve(start,Vector3.zero,1,radius);
                    startNormal=(recovery.Position-start).normalized;
                }
                if(Vector3.Dot(delta,startNormal)>=0 || startNormal==Vector3.zero) return false;
                hit=new Hit(0,startNormal); return true;
            }
            double left=lo,right=hi;
            // Convex distance minimum; derivative is monotone.
            for(int i=0;i<48;i++)
            {
                double mid=(left+right)*.5;
                Distance(box,start,delta,mid,out double slope,out _);
                if(slope<0) left=mid; else right=mid;
            }
            double minimum=right;
            if(Distance(box,start,delta,minimum,out _,out _)>rr) return false;
            left=lo; right=minimum;
            if(Distance(box,start,delta,left,out _,out _)<=rr) right=left;
            else for(int i=0;i<48;i++)
            {
                double mid=(left+right)*.5;
                if(Distance(box,start,delta,mid,out _,out _)<=rr) right=mid; else left=mid;
            }
            Distance(box,start,delta,right,out _,out Vector3 normal);
            if(normal==Vector3.zero || Vector3.Dot(delta,normal)>=0) return false;
            hit=new Hit(right,normal); return true;
        }

        private static double Distance(StaticBoxContact box,Vector3 start,Vector3 delta,double t,
            out double slope,out Vector3 normal)
        {
            double sum=0; slope=0;
            double x=0,y=0,z=0;
            for(int i=0;i<3;i++)
            {
                double p=(double)start[i]+delta[i]*t;
                double q=p-Math.Max(box.Min[i],Math.Min(box.Max[i],p));
                sum+=q*q; slope+=q*delta[i];
                if(i==0)x=q; else if(i==1)y=q; else z=q;
            }
            double length=Math.Sqrt(sum);
            normal=length>0?new Vector3((float)(x/length),(float)(y/length),(float)(z/length)):Vector3.zero;
            return sum;
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
    }
}
