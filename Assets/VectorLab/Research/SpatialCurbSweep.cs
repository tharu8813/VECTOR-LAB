using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Swept sphere against the raised solid z>=edgeZ, y<=topY.
    // Its Minkowski boundary is a vertical face, a horizontal face
    // and one convex quarter circle. The lower floor is handled separately.
    public static class SpatialCurbSweep
    {
        public readonly struct Hit
        {
            public readonly float Fraction;
            public readonly Vector3 Normal;
            public Hit(float fraction,Vector3 normal){Fraction=fraction;Normal=normal;}
        }
        public readonly struct Response
        {
            public readonly Vector3 Position,Velocity;
            public readonly double KineticLoss;
            public Response(Vector3 position,Vector3 velocity,double loss)
            {Position=position;Velocity=velocity;KineticLoss=loss;}
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public static bool TryHit(Vector3 start,Vector3 displacement,float radius,float edgeZ,float topY,out Hit hit)
        {
            if(!Finite(start)||!Finite(displacement)||!Finite(radius)||radius<=0||
                !Finite(edgeZ)||!Finite(topY))throw new ArgumentException("Invalid curb sweep");
            hit=default;
            double z=(double)start.z-edgeZ,y=(double)start.y-topY;
            double dz=displacement.z,dy=displacement.y,r=radius;
            double outsideZ=Math.Min(0,z),outsideY=Math.Max(0,y);
            // Already penetrating: preserve the compliant discrete contact.
            // Treat near-boundary roundoff as touching rather than a gap.
            if(outsideZ*outsideZ+outsideY*outsideY<(r-1e-6)*(r-1e-6))return false;
            if(dz==0&&dy==0)return false;
            double best=double.PositiveInfinity;Vector3 normal=Vector3.zero;
            void Candidate(double t,double nz,double ny)
            {
                if(t< -1e-7||t>1||t>=best||dz*nz+dy*ny>=-1e-12)return;
                best=Math.Max(0,t);normal=new Vector3(0,(float)ny,(float)nz).normalized;
            }
            if(dz>0)
            {
                double t=(-r-z)/dz;
                if(y+dy*t<=1e-8)Candidate(t,-1,0);
            }
            if(dy<0)
            {
                double t=(r-y)/dy;
                if(z+dz*t>=-1e-8)Candidate(t,0,1);
            }
            double a=dz*dz+dy*dy,b=z*dz+y*dy,c=z*z+y*y-r*r;
            double disc=b*b-a*c;
            if(disc>=0&&a>0)
            {
                double t=(-b-Math.Sqrt(disc))/a;
                double hz=z+dz*t,hy=y+dy*t;
                if(hz<=1e-8&&hy>=-1e-8)Candidate(t,hz/r,hy/r);
            }
            if(double.IsPositiveInfinity(best))return false;
            hit=new Hit((float)best,normal);return true;
        }
        // Inelastic, frictionless impact at time of impact, followed by
        // tangential travel for the remainder. A convex solid lies entirely
        // behind its support plane, so no second sweep is needed for this shape.
        public static Response Resolve(Vector3 start,Vector3 velocity,float dt,float mass,Hit hit)
        {
            if(!Finite(start)||!Finite(velocity)||!Finite(dt)||dt<=0||!Finite(mass)||mass<=0||
                !Finite(hit.Fraction)||hit.Fraction<0||hit.Fraction>1||
                !Finite(hit.Normal)||Math.Abs(hit.Normal.sqrMagnitude-1)>1e-5)
                throw new ArgumentException("Invalid curb impact");
            float inward=Mathf.Min(0,Vector3.Dot(velocity,hit.Normal));
            var next=velocity-hit.Normal*inward;
            var position=start+velocity*(dt*hit.Fraction)+next*(dt*(1-hit.Fraction));
            double loss=.5*mass*((double)velocity.sqrMagnitude-next.sqrMagnitude);
            if(loss< -1e-3*Math.Max(1,mass))throw new InvalidOperationException("Curb impact added energy");
            return new Response(position,next,Math.Max(0,loss));
        }
    }
}
