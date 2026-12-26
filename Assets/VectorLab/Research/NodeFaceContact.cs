using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Explicit two-sided discrete sphere/triangle contacts, including edges and vertices.
    // Continuous crossing detection is not covered.
    public static class NodeFaceContact
    {
        public readonly struct Spec
        {
            public readonly int Node,A,B,C,Patch;
            public readonly float Restitution,BounceThreshold;
            public Spec(int node,int a,int b,int c,float restitution=0,float bounceThreshold=.2f,int patch=-1)
            {Node=node;A=a;B=b;C=c;Restitution=restitution;BounceThreshold=bounceThreshold;Patch=patch;}
            internal void Validate(int count)
            {
                if(Patch< -1||Node<0||Node>=count||A<0||A>=count||B<0||B>=count||C<0||C>=count||
                    Node==A||Node==B||Node==C||A==B||B==C||C==A||
                    !Finite(Restitution)||Restitution<0||Restitution>1||!Finite(BounceThreshold)||BounceThreshold<0)
                    throw new ArgumentException("Invalid explicit face contact.");
            }
        }
        public readonly struct Geometry
        {
            public readonly Vector3 Normal,Weights;
            public readonly float Distance;
            public Geometry(Vector3 normal,Vector3 weights,float distance)
            {Normal=normal;Weights=weights;Distance=distance;}
        }
        // Orthogonal projection in the triangle plane; barycentric weights
        // define the contact point and distribute impulse to moving vertices.
        // A triangle crushed flat has no plane. With allowCollapsed it counts as
        // its edges instead of stopping the simulation.
        public static bool TryGeometry(Vector3 p,Vector3 a,Vector3 b,Vector3 c,out Geometry geometry,bool allowCollapsed=false)
        {
            geometry=default;
            Vector3 ab=b-a,ac=c-a,ap=p-a;
            Vector3 cross=Vector3.Cross(ab,ac);
            double aa=Dot(ab,ab),bb=Dot(ac,ac),abac=Dot(ab,ac);
            double determinant=Dot(cross,cross);
            if(double.IsNaN(determinant)||double.IsInfinity(determinant)||
                determinant<1e-16||determinant<1e-10*aa*bb)
            {
                if(allowCollapsed&&determinant<=double.MaxValue)return false;
                throw new InvalidOperationException("Degenerate triangle contact face; reset required.");
            }
            Vector3 normal=cross/(float)Math.Sqrt(determinant);
            double u=(Dot(ap,ab)*bb-Dot(ap,ac)*abac)/determinant;
            double v=(Dot(ap,ac)*aa-Dot(ap,ab)*abac)/determinant;
            double w=1-u-v;
            if(double.IsNaN(u)||double.IsInfinity(u)||double.IsNaN(v)||double.IsInfinity(v))
                throw new InvalidOperationException("Nonfinite triangle contact projection.");
            if(u<0||v<0||w<0)return false;
            float distance=Vector3.Dot(ap,normal);
            if(!Finite(distance))throw new InvalidOperationException("Nonfinite triangle contact distance.");
            geometry=new Geometry(normal,new Vector3((float)w,(float)u,(float)v),distance);
            return true;
        }
        public enum Feature { Interior, Edge, Vertex }
        public readonly struct Closest
        {
            public readonly Vector3 Point,Normal,Weights;
            public readonly float Distance;
            public readonly Feature Kind;
            public Closest(Vector3 point,Vector3 normal,Vector3 weights,float distance,Feature kind)
            {Point=point;Normal=normal;Weights=weights;Distance=distance;Kind=kind;}
        }
        // Keep TryGeometry as an interior projection query. For actual
        // contact, use the closest point over the entire closed triangle.
        public static Closest ClosestGeometry(Vector3 p,Vector3 a,Vector3 b,Vector3 c,bool allowCollapsed=false)
        {
            Vector3 weights,point;
            if(TryGeometry(p,a,b,c,out var g,allowCollapsed))
            {
                weights=g.Weights;
                point=a*weights.x+b*weights.y+c*weights.z;
            }
            else
            {
                double best=double.PositiveInfinity;
                weights=Vector3.zero;point=Vector3.zero;
                Segment(p,a,b,Vector3.right,Vector3.up,ref best,ref point,ref weights);
                Segment(p,b,c,Vector3.up,Vector3.forward,ref best,ref point,ref weights);
                Segment(p,c,a,Vector3.forward,Vector3.right,ref best,ref point,ref weights);
            }
            Vector3 separation=p-point;
            double distance=Math.Sqrt(Dot(separation,separation));
            if(double.IsNaN(distance)||double.IsInfinity(distance)||distance>float.MaxValue)
                throw new InvalidOperationException("Nonfinite closest triangle distance.");
            int zeros=(weights.x==0?1:0)+(weights.y==0?1:0)+(weights.z==0?1:0);
            var kind=zeros>=2?Feature.Vertex:zeros==1?Feature.Edge:Feature.Interior;
            return new Closest(point,distance>1e-7?separation/(float)distance:Vector3.zero,
                weights,(float)distance,kind);
        }
        // A closed triangle is contained by its vertex AABB. Reject only
        // when separated on one axis by more than radius + roundoff margin.
        // Unusually large/nonfinite coordinates fall back to exact geometry.
        // Preserve the original degenerate-face rejection even for far faces.
        internal static bool RejectDiscreteBounds(Vector3 p,Vector3 a,Vector3 b,Vector3 c,float radius,bool allowCollapsed=false)
        {
            if(!Bounded(p)||!Bounded(a)||!Bounded(b)||!Bounded(c)||!Finite(radius)||radius>1000)return false;
            double pad=(double)radius+.002;
            if(!Separated(p.x,a.x,b.x,c.x,pad)&&!Separated(p.y,a.y,b.y,c.y,pad)&&!Separated(p.z,a.z,b.z,c.z,pad))return false;
            ValidateSeparatedTriangle(a,b,c,allowCollapsed);
            return true;
        }

        // The same bounds test alone, for contacts that go on with collapsed faces.
        internal static bool Apart(Vector3 p,Vector3 a,Vector3 b,Vector3 c,float radius)
        {
            double pad=(double)radius+.002;
            return (Separated(p.x,a.x,b.x,c.x,pad)||Separated(p.y,a.y,b.y,c.y,pad)||Separated(p.z,a.z,b.z,c.z,pad))&&
                Bounded(p)&&Bounded(a)&&Bounded(b)&&Bounded(c);
        }

        // Farther from the triangle's plane than the sphere reaches. False when unsure.
        internal static bool OffPlane(Vector3 p,Vector3 a,Vector3 b,Vector3 c,float radius)
        {
            double abx=(double)b.x-a.x,aby=(double)b.y-a.y,abz=(double)b.z-a.z,acx=(double)c.x-a.x,acy=(double)c.y-a.y,acz=(double)c.z-a.z;
            double x=aby*acz-abz*acy,y=abz*acx-abx*acz,z=abx*acy-aby*acx,area=x*x+y*y+z*z;
            double h=((double)p.x-a.x)*x+((double)p.y-a.y)*y+((double)p.z-a.z)*z,reach=(double)radius+.002;
            return area>1e-10&&h*h>reach*reach*area&&Bounded(p)&&Bounded(a)&&Bounded(b)&&Bounded(c);
        }

        // Call only after finite bounded geometry and separation have
        // been established by a conservative triangle/union bound.
        internal static void ValidateSeparatedTriangle(Vector3 a,Vector3 b,Vector3 c,bool allowCollapsed=false)
        {
            Vector3 ab=b-a,ac=c-a,cross=Vector3.Cross(ab,ac);
            double aa=Dot(ab,ab),bb=Dot(ac,ac),determinant=Dot(cross,cross);
            if(double.IsNaN(determinant)||double.IsInfinity(determinant)||
                determinant<1e-16||determinant<1e-10*aa*bb)
            {
                if(allowCollapsed&&determinant<=double.MaxValue)return;
                throw new InvalidOperationException("Degenerate triangle contact face; reset required.");
            }
        }
        // Cache only query-independent data. Keep ordered vertices so
        // the determinant uses the same floating-point operation order.
        internal struct DiscreteBounds
        {
            private Vector3 min,max;
            private bool bounded,validated;
            internal DiscreteBounds(Vector3 a,Vector3 b,Vector3 c)
            {
                bounded=Bounded(a)&&Bounded(b)&&Bounded(c);validated=false;
                min=new Vector3(Math.Min(a.x,Math.Min(b.x,c.x)),Math.Min(a.y,Math.Min(b.y,c.y)),Math.Min(a.z,Math.Min(b.z,c.z)));
                max=new Vector3(Math.Max(a.x,Math.Max(b.x,c.x)),Math.Max(a.y,Math.Max(b.y,c.y)),Math.Max(a.z,Math.Max(b.z,c.z)));
            }
            internal bool Reject(Vector3 p,Vector3 a,Vector3 b,Vector3 c,float radius,bool allowCollapsed=false)
            {
                if(!bounded||!Bounded(p)||!Finite(radius)||radius>1000)return false;
                double pad=(double)radius+.002;
                if(!Outside(p.x,min.x,max.x,pad)&&!Outside(p.y,min.y,max.y,pad)&&!Outside(p.z,min.z,max.z,pad))return false;
                if(!validated)
                {
                    ValidateSeparatedTriangle(a,b,c,allowCollapsed);
                    validated=true;
                }
                return true;
            }
            private static bool Outside(float p,float lo,float hi,double pad)=>
                (double)p-hi>pad||lo-(double)p>pad;
        }

        // Same conservative separation predicate for a union of triangles.
        // Caller must validate every member triangle before skipping the patch.
        internal static bool RejectPatchBounds(Vector3 p,Vector3 min,Vector3 max,float radius)
        {
            if(!Bounded(p)||!Bounded(min)||!Bounded(max)||!Finite(radius)||radius>1000)return false;
            double pad=(double)radius+.002;
            return (double)p.x-max.x>pad||min.x-(double)p.x>pad||
                (double)p.y-max.y>pad||min.y-(double)p.y>pad||
                (double)p.z-max.z>pad||min.z-(double)p.z>pad;
        }

        // Coordinates are floats, so the closest point is off by up to about
        // 1.1 mm at 4 km, still inside the 2 mm margin of the bounds above.
        internal const float CoordinateLimit=4096;
        private static bool Bounded(Vector3 v)=>Math.Abs(v.x)<=CoordinateLimit&&Math.Abs(v.y)<=CoordinateLimit&&Math.Abs(v.z)<=CoordinateLimit;
        private static bool Separated(float p,float a,float b,float c,double pad)=>
            (double)p-Math.Max(a,Math.Max(b,c))>pad||Math.Min(a,Math.Min(b,c))-(double)p>pad;

        private static void Segment(Vector3 p,Vector3 a,Vector3 b,Vector3 wa,Vector3 wb,
            ref double best,ref Vector3 point,ref Vector3 weights)
        {
            Vector3 ab=b-a;
            double length=Dot(ab,ab);
            double t=length>0?Math.Max(0,Math.Min(1,Dot(p-a,ab)/length)):0;
            Vector3 q=a+ab*(float)t;
            double distance=Dot(p-q,p-q);
            if(distance>=best)return;
            best=distance;point=q;weights=wa*(float)(1-t)+wb*(float)t;
        }

        private static double Dot(Vector3 a,Vector3 b)=>(double)a.x*b.x+(double)a.y*b.y+(double)a.z*b.z;
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
    }
}
