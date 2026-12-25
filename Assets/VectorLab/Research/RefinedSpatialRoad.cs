using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Smooth analytic height field. Local tangent-plane approximation for a
    // spherical tire, with an optional bounded local surface projection.
    // Not a triangle mesh, global closest-point search or body collision.
    public sealed class RefinedSpatialRoad
    {
        public enum Profile { Flat, Grade, Bank, Ripple, Curb, Terrain }
        public Profile Shape { get; }
        public float Amplitude { get; }
        public float Wavelength { get; }
        public float Grip { get; }
        // Grip is sampled at the selected contact point, independent of the
        // analytic height field. Existing uniform roads remain unchanged.
        public enum GripLayout { Uniform, SplitX, StepZ, SplitThenSwap }
        public GripLayout SurfaceLayout { get; }
        public float AlternateGrip { get; }
        public float GripSplitX { get; }
        public float GripTransitionZ { get; }
        public float GripBlendWidth { get; }
        public float GripAt(Vector3 point)
        {
            if(!Finite(point.x)||!Finite(point.z))throw new ArgumentException("Invalid grip query");
            if(Terrain!=null)return Terrain.Grip(point.x,point.z);
            if(SurfaceLayout==GripLayout.Uniform)return Grip;
            float Blend(float coordinate,float boundary)
            {
                if(GripBlendWidth==0)return coordinate<boundary?0:1;
                return Mathf.Clamp((coordinate-boundary)/GripBlendWidth+.5f,0,1);
            }
            float fraction=SurfaceLayout==GripLayout.StepZ?Blend(point.z,GripTransitionZ):Blend(point.x,GripSplitX);
            if(SurfaceLayout==GripLayout.SplitThenSwap)
            {
                float swap=Blend(point.z,GripTransitionZ);
                fraction=fraction*(1-swap)+(1-fraction)*swap;
            }
            return Mathf.Clamp(Grip+(AlternateGrip-Grip)*fraction,Math.Min(Grip,AlternateGrip),Math.Max(Grip,AlternateGrip));
        }
        public bool UseClosestPointContact { get; }
        public float CurbStart { get; }
        public bool UseCurbCcd { get; }
        public bool UseBodyTerrainContact { get; }
        public float BodyTerrainFriction { get; }
        public bool AuditBodyTerrainEnergy { get; }
        public readonly struct Sample
        {
            public readonly Vector3 Point,Normal;
            public readonly float Grip;
            public Sample(Vector3 point,Vector3 normal,float grip)
            {Point=point;Normal=normal;Grip=grip;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        public RefinedSpatialRoad(Profile shape=Profile.Flat,float amplitude=0,float wavelength=8,float grip=1,bool useClosestPointContact=false,float curbStart=3,bool useCurbCcd=false,bool useBodyTerrainContact=false,float bodyTerrainFriction=0,bool auditBodyTerrainEnergy=false,GripLayout gripLayout=GripLayout.Uniform,float alternateGrip=1,float gripSplitX=0,float gripTransitionZ=0,float gripBlendWidth=0)
        {
            if((int)shape<0||(int)shape>4||!Finite(amplitude)||Math.Abs(amplitude)>.5f||
                !Finite(curbStart)||Math.Abs(curbStart)>1000||
                (shape==Profile.Curb&&(amplitude<.02f||amplitude>.3f))||
                (useCurbCcd&&shape!=Profile.Curb)||
                !Finite(bodyTerrainFriction)||bodyTerrainFriction<0||bodyTerrainFriction>1||
                (!useBodyTerrainContact&&(bodyTerrainFriction!=0||auditBodyTerrainEnergy))||
                !Finite(wavelength)||wavelength<4||wavelength>100||!Finite(grip)||grip<0||grip>2||
                (int)gripLayout<0||(int)gripLayout>3||!Finite(alternateGrip)||alternateGrip<0||alternateGrip>2||
                !Finite(gripSplitX)||Math.Abs(gripSplitX)>1000||!Finite(gripTransitionZ)||Math.Abs(gripTransitionZ)>1000||
                !Finite(gripBlendWidth)||gripBlendWidth<0||gripBlendWidth>10)
                throw new ArgumentException("Invalid spatial road");
            Shape=shape;Amplitude=amplitude;Wavelength=wavelength;Grip=grip;
            SurfaceLayout=gripLayout;AlternateGrip=alternateGrip;GripSplitX=gripSplitX;GripTransitionZ=gripTransitionZ;GripBlendWidth=gripBlendWidth;
            UseClosestPointContact=useClosestPointContact;CurbStart=curbStart;UseCurbCcd=useCurbCcd;UseBodyTerrainContact=useBodyTerrainContact;BodyTerrainFriction=bodyTerrainFriction;AuditBodyTerrainEnergy=auditBodyTerrainEnergy;
        }
        public SpatialTerrain Terrain { get; }
        public RefinedSpatialRoad(SpatialTerrain terrain,float bodyFriction=.4f):
            this(Profile.Flat,useBodyTerrainContact:true,bodyTerrainFriction:bodyFriction)
        {
            Terrain=terrain??throw new ArgumentNullException(nameof(terrain));Shape=Profile.Terrain;
        }
        // Query relative to a moved origin. Only terrain supports that.
        public Sample ContactAt(Vector3 local,Vector3 origin)
        {
            if(Shape==Profile.Terrain)return TerrainContact(local,origin);
            if(origin!=Vector3.zero)throw new InvalidOperationException("This road cannot follow a moved origin");
            return ContactAt(local);
        }
        private Sample TerrainAt(double x,double level,double z,Vector3 origin)
        {
            double wx=x+origin.x,wz=z+origin.z,y=Terrain.Height(wx,level+origin.y,wz,out double dx,out double dz)-origin.y;
            var normal=dx==0&&dz==0?Vector3.up:new Vector3((float)-dx,1,(float)-dz).normalized;
            return new Sample(new Vector3((float)x,(float)y,(float)z),normal,Terrain.Grip(wx,wz));
        }
        // Start below the point and walk halfway to the foot of each tangent
        // plane. A fixed number of steps without an accept test keeps the
        // result continuous: rounding must not switch between two answers.
        private Sample TerrainContact(Vector3 position,Vector3 origin)
        {
            if(!Finite(position.x)||!Finite(position.y)||!Finite(position.z))throw new ArgumentException("Invalid road query");
            var sample=TerrainAt(position.x,position.y,position.z,origin);
            float height=position.y-sample.Point.y;
            // Only tires and body parts near the surface need it; fade it out.
            // Hills are gentle: full steps settle at once. Ramp corners need
            // the shorter ones.
            bool hills=Terrain.Hills;
            float weight=(hills?1:.5f)*Mathf.Clamp(2-Math.Abs(height),0,1);
            if(sample.Normal.y==1||weight==0)return sample;
            float x=position.x,z=position.z;
            for(int i=0;i<(hills?2:6);i++)
            {
                var foot=position-sample.Normal*Vector3.Dot(position-sample.Point,sample.Normal);
                x+=(foot.x-x)*weight;z+=(foot.z-z)*weight;
                sample=TerrainAt(x,position.y,z,origin);
            }
            return sample;
        }
        public Sample ContactAt(Vector3 position)
        {
            if(Shape==Profile.Terrain)return TerrainContact(position,Vector3.zero);
            if(Shape==Profile.Curb)
            {
                var floor=At(position);
                return position.z<CurbStart?floor:CurbBoundary(position);
            }
            if(!UseClosestPointContact)return At(position);
            TryClosestPoint(position,out var sample);
            return sample;
        }

        // Exact projection for planes. For a ripple, solve the stationary
        // squared-distance equation near the vertical sample with safeguarded
        // Newton steps. Return false with the legacy sample on failure.
        public bool TryClosestPoint(Vector3 position,out Sample sample)
        {
            sample=At(position);
            if(Shape==Profile.Curb||Shape==Profile.Terrain){sample=ContactAt(position);return false;}
            if(Shape==Profile.Flat||Amplitude==0)return true;
            if(Shape==Profile.Grade||Shape==Profile.Bank)
            {
                float distance=Vector3.Dot(position-sample.Point,sample.Normal);
                var projected=position-sample.Normal*distance;
                sample=At(projected);
                return true;
            }
            // This is a near-tire local query. Far below/above the surface
            // and very large coordinates intentionally retain legacy behavior.
            if(Math.Abs(position.y-sample.Point.y)>1f||
                Math.Abs(position.x)>1000||Math.Abs(position.z)>1000)return false;
            double px=position.x,py=position.y,pz=position.z,x=px,z=pz;
            double k=(double)(2*Mathf.PI/Wavelength);
            void Derivatives(double u,double v,out double y,out double dx,out double dz,
                out double dxx,out double dxz,out double dzz)
            {
                double sx=Math.Sin(k*u),cx=Math.Cos(k*u),sz=Math.Sin(k*v),cz=Math.Cos(k*v);
                y=Amplitude*sz*cx;
                dx=-Amplitude*k*sz*sx;dz=Amplitude*k*cz*cx;
                dxx=dzz=-k*k*y;dxz=-Amplitude*k*k*cz*sx;
            }
            double Cost(double u,double v)
            {
                Derivatives(u,v,out double y,out _,out _,out _,out _,out _);
                return (u-px)*(u-px)+(v-pz)*(v-pz)+(y-py)*(y-py);
            }
            for(int iteration=0;iteration<20;iteration++)
            {
                Derivatives(x,z,out double height,out double dx,out double dz,
                    out double dxx,out double dxz,out double dzz);
                double dy=height-py,gx=x-px+dy*dx,gz=z-pz+dy*dz;
                double a=1+dx*dx+dy*dxx,b=dx*dz+dy*dxz,c=1+dz*dz+dy*dzz;
                double det=a*c-b*b;
                if(gx*gx+gz*gz<=1e-12)
                {
                    // Reject stationary saddle/maxima and float conversion
                    // errors. The output remains a point on the actual field.
                    if(a<=0||det<=0)return false;
                    var candidate=At(new Vector3((float)x,0,(float)z));
                    var delta=position-candidate.Point;
                    if(Vector3.Cross(delta,candidate.Normal).sqrMagnitude>1e-8f||
                        delta.sqrMagnitude>(position-sample.Point).sqrMagnitude+1e-7f)return false;
                    sample=candidate;return true;
                }
                double stepX=gx,stepZ=gz;
                if(a>0&&det>1e-10)
                {stepX=(c*gx-b*gz)/det;stepZ=(a*gz-b*gx)/det;}
                double old=Cost(x,z),scale=1;
                bool accepted=false;
                for(int line=0;line<12;line++,scale*=.5)
                {
                    double nx=x-scale*stepX,nz=z-scale*stepZ;
                    // A near-field point cannot be closer if its horizontal
                    // displacement exceeds the original vertical distance.
                    if((nx-px)*(nx-px)+(nz-pz)*(nz-pz)<=old&&Cost(nx,nz)<old)
                    {x=nx;z=nz;accepted=true;break;}
                }
                if(!accepted)return false;
            }
            return false;
        }

        // Infinite straight step across X, raised solid at z >= CurbStart.
        // Primary support is the lower floor on approach; the extra contact
        // represents the raised solid's side or convex upper edge.
        public bool TryAdditionalCurbContact(Vector3 position,out Sample sample)
        {
            sample=default;
            if(Shape!=Profile.Curb)return false;
            At(position); // validate finite input even when outside the step
            if(position.z>=CurbStart)return false;
            sample=CurbBoundary(position);
            return true;
        }
        public bool TrySweepCurb(Vector3 start,Vector3 displacement,float radius,out SpatialCurbSweep.Hit hit)
        {
            hit=default;
            if(!UseCurbCcd||!SpatialCurbSweep.TryHit(start,displacement,radius,CurbStart,Amplitude,out hit))return false;
            // The top is ordinary ground. Stopping the tire exactly at its
            // surface leaves no penetration, hence no load and no grip, so let
            // the compliant contact carry it unless this step would sink deep.
            if(hit.Normal.y==1&&start.y+displacement.y-Amplitude>radius*.5f){hit=default;return false;}
            return true;
        }
        private Sample CurbBoundary(Vector3 position)
        {
            float z=position.z-CurbStart,y=position.y-Amplitude;
            if(z<0&&y>0)
            {
                var edge=new Vector3(position.x,Amplitude,CurbStart);
                var delta=position-edge;
                return new Sample(edge,delta.normalized,0);
            }
            // In the solid choose the nearest exit face. Below the upper
            // edge on approach use the vertical face, not an infinite top.
            if(z<0||(y<0&&z < -y))
                return new Sample(new Vector3(position.x,position.y,CurbStart),Vector3.back,0);
            return new Sample(new Vector3(position.x,Amplitude,position.z),Vector3.up,GripAt(position));
        }

        public Sample At(Vector3 position)
        {
            if(!Finite(position.x)||!Finite(position.y)||!Finite(position.z))throw new ArgumentException("Invalid road query");
            if(Shape==Profile.Terrain)return TerrainAt(position.x,position.y,position.z,Vector3.zero);
            float height=0,dx=0,dz=0;
            switch(Shape)
            {
                case Profile.Grade:height=Amplitude*position.z;dz=Amplitude;break;
                case Profile.Bank:height=Amplitude*position.x;dx=Amplitude;break;
                case Profile.Curb:height=position.z>=CurbStart?Amplitude:0;break;
                case Profile.Ripple:
                    float k=2*Mathf.PI/Wavelength;
                    height=Amplitude*Mathf.Sin(k*position.z)*Mathf.Cos(k*position.x);
                    dx=-Amplitude*k*Mathf.Sin(k*position.z)*Mathf.Sin(k*position.x);
                    dz=Amplitude*k*Mathf.Cos(k*position.z)*Mathf.Cos(k*position.x);
                    break;
            }
            if(!Finite(height)||!Finite(dx)||!Finite(dz))throw new InvalidOperationException("Invalid road surface");
            return new Sample(new Vector3(position.x,height,position.z),new Vector3(-dx,1,-dz).normalized,GripAt(position));
        }
    }
}
