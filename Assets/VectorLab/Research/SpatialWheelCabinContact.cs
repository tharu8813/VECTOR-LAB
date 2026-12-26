using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Tire solid against the cabin of its own car. A crushed front pulls its
    // wheels back; without this they slid through the sills to under the
    // floor. The cabin is the box between its eight corner nodes, so it moves
    // and deforms with them. Frictionless and inelastic; the reaction goes to
    // the corner nodes. In normal driving the gap is about 12 cm.
    public static class SpatialWheelCabinContact
    {
        // Left/right, then lower/upper, then rear/front.
        private static readonly int[] Corners={0,1,2,3,28,29,30,31};
        // Overlap, as when a collapsing sill moves onto the tire, is pushed
        // out at this speed at most, not in one jump.
        public const float PushSpeed=3;
        // How far the rubber gives way before the rim carries the load.
        public const float TireSquash=.08f;
        public readonly struct Result
        {
            public readonly Vector3 Position,Velocity,Impulse;
            public readonly float Clearance;
            public Result(Vector3 position,Vector3 velocity,Vector3 impulse,float clearance)
            {Position=position;Velocity=velocity;Impulse=impulse;Clearance=clearance;}
        }
        // Gap in metres, negative where the tire presses on the cabin.
        public static float Clearance(NodeBeamSolver solver,Vector3 hub,Vector3 axis,float radius)=>Geometry(solver,hub,axis,radius,out _,out _);
        // touch: where on the cabin, 0 to 1 along right, up and forward.
        private static float Geometry(NodeBeamSolver solver,Vector3 hub,Vector3 axis,float radius,out Vector3 normal,out Vector3 touch)
        {
            normal=touch=Vector3.zero;
            Vector3 center=Vector3.zero,right=Vector3.zero,up=Vector3.zero,forward=Vector3.zero;
            for(int k=0;k<8;k++)
            {
                var p=solver.LocalPosition(Corners[k])*.125f;center+=p;
                right+=(k&1)==0?-p:p;up+=(k&2)==0?-p:p;forward+=(k&4)==0?-p:p;
            }
            // Half extents along the mean edges of the deformed cabin.
            float hx=right.magnitude,hz=forward.magnitude;
            if(hx<.05f||hz<.05f)return float.PositiveInfinity;
            var f=forward/hz;var r=right-f*Vector3.Dot(right,f);float width=r.magnitude;
            if(width<.05f)return float.PositiveInfinity;
            r/=width;var u=Vector3.Cross(f,r);float hy=Math.Abs(Vector3.Dot(up,u));
            var d=hub-center;float x=Vector3.Dot(d,r),y=Vector3.Dot(d,u),z=Vector3.Dot(d,f);
            float nx=Mathf.Clamp(x,-hx,hx),ny=Mathf.Clamp(y,-hy,hy),nz=Mathf.Clamp(z,-hz,hz);
            normal=r*(x-nx)+u*(y-ny)+f*(z-nz);float distance=normal.magnitude;
            if(distance>1e-5f)normal/=distance;
            else
            {
                // Hub inside the cabin: leave sideways or towards the axle,
                // whichever is nearer, never through the floor or roof.
                float side=hx-Math.Abs(x),end=hz-Math.Abs(z);
                if(side<end){distance=-side;normal=x<0?-r:r;nx=x<0?-hx:hx;}
                else{distance=-end;normal=z<0?-f:f;nz=z<0?-hz:hz;}
            }
            touch=new Vector3(.5f+.5f*nx/hx,hy>1e-3f?.5f+.5f*ny/hy:.5f,.5f+.5f*nz/hz);
            return distance-SpatialWheelObstacleContact.Support(normal,axis,radius-TireSquash);
        }
        public static Result Resolve(NodeBeamSolver solver,Vector3 hub,Vector3 velocity,float mass,Vector3 axis,float radius,float dt)
        {
            float clearance=Geometry(solver,hub,axis,radius,out var normal,out _);
            if(clearance>=0)return new Result(hub,velocity,Vector3.zero,clearance);
            // Share the reaction among the eight corners as one stiff piece at the hub:
            // neither push nor turn is created when the cabin is crumpled.
            float total=0;var middle=Vector3.zero;var speed=Vector3.zero;
            for(int k=0;k<8;k++)
            {
                int n=Corners[k];float inv=solver.InverseNodeMass(n);if(inv<=0)return new Result(hub,velocity,Vector3.zero,clearance);
                float m=1/inv;total+=m;middle+=solver.LocalPosition(n)*m;speed+=solver.Velocity(n)*m;
            }
            middle=middle/total;speed=speed/total;
            double xx=0,yy=0,zz=0,xy=0,xz=0,yz=0;var spin=Vector3.zero;
            for(int k=0;k<8;k++)
            {
                int n=Corners[k];float m=1/solver.InverseNodeMass(n);var p=solver.LocalPosition(n)-middle;
                xx+=m*(p.y*p.y+p.z*p.z);yy+=m*(p.x*p.x+p.z*p.z);zz+=m*(p.x*p.x+p.y*p.y);
                xy-=m*p.x*p.y;xz-=m*p.x*p.z;yz-=m*p.y*p.z;spin+=Vector3.Cross(p,solver.Velocity(n))*m;
            }
            double c00=yy*zz-yz*yz,c01=xz*yz-xy*zz,c02=xy*yz-xz*yy,det=xx*c00+xy*c01+xz*c02,size=(xx+yy+zz)/3;
            var impulse=Vector3.zero;
            if(det>1e-5*size*size*size)
            {
                var row0=new Vector3((float)(c00/det),(float)(c01/det),(float)(c02/det));
                var row1=new Vector3((float)(c01/det),(float)((xx*zz-xz*xz)/det),(float)((xy*xz-xx*yz)/det));
                var row2=new Vector3((float)(c02/det),(float)((xy*xz-xx*yz)/det),(float)((xx*yy-xy*xy)/det));
                Vector3 Turned(Vector3 v)=>new Vector3(Vector3.Dot(row0,v),Vector3.Dot(row1,v),Vector3.Dot(row2,v));
                var omega=Turned(spin);var arm=hub-middle;
                var surface=speed+Vector3.Cross(omega,arm);
                var cross=Vector3.Cross(arm,normal);
                float inverse=1/mass+1/total+Vector3.Dot(cross,Turned(cross));
                float approach=Vector3.Dot(velocity-surface,normal);
                if(approach<0)
                {
                    impulse=normal*(-approach/inverse);velocity+=impulse/mass;
                    var go=-impulse/total;var dOmega=Turned(Vector3.Cross(arm,-impulse));
                    for(int k=0;k<8;k++)
                    {
                        int n=Corners[k];
                        solver.ApplyImpulse(n,(go+Vector3.Cross(dOmega,solver.LocalPosition(n)-middle))/solver.InverseNodeMass(n));
                    }
                }
            }
            return new Result(hub+normal*Math.Min(-clearance,PushSpeed*dt),velocity,impulse,clearance);
        }
    }
}
