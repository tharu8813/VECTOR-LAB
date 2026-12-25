using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Tire solid (radius R, half width HalfWidth) against an immovable obstacle
    // box. The hub is a point mass, so the tire is reduced to its support
    // distance along the box normal: R head-on, HalfWidth broadside. This is
    // exact against a flat face; near a box edge it uses the closest-point
    // normal. Frictionless and inelastic, tested at slice endpoints only: no
    // sweep, no tire torque, no steer angle, no tire or rim damage.
    public static class SpatialWheelObstacleContact
    {
        // Same half width as the visual tire.
        public const float HalfWidth=.12f;
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public static float Support(Vector3 normal,Vector3 axis,float radius)
        {
            float along=Mathf.Clamp(Vector3.Dot(normal,axis),-1,1);
            return radius*(float)Math.Sqrt(Math.Max(0,1-(double)along*along))+HalfWidth*Math.Abs(along);
        }
        private static float Geometry(StaticBoxContact box,Vector3 p,Vector3 axis,float radius,out Vector3 normal)
        {
            if(box==null||!Finite(p)||!Finite(axis)||Math.Abs(axis.sqrMagnitude-1)>1e-3f||!Finite(radius)||radius<=0)
                throw new ArgumentException("Invalid wheel obstacle geometry");
            if(box.Own!=null){float own=Geometry(box.Own,box.Place(p),box.Into(axis),radius,out normal);normal=box.Back(normal);return own;}
            var nearest=new Vector3(Mathf.Clamp(p.x,box.Min.x,box.Max.x),
                Mathf.Clamp(p.y,box.Min.y,box.Max.y),Mathf.Clamp(p.z,box.Min.z,box.Max.z));
            var delta=p-nearest;float distance=delta.magnitude;
            if(distance>1e-6f)normal=delta/distance;
            else
            {
                // Hub center inside the box: leave through the nearest face.
                // Deterministic ties, same order as StaticBoxContact.
                distance=p.x-box.Min.x;normal=Vector3.left;
                if(box.Max.x-p.x<distance){distance=box.Max.x-p.x;normal=Vector3.right;}
                if(p.y-box.Min.y<distance){distance=p.y-box.Min.y;normal=Vector3.down;}
                if(box.Max.y-p.y<distance){distance=box.Max.y-p.y;normal=Vector3.up;}
                if(p.z-box.Min.z<distance){distance=p.z-box.Min.z;normal=Vector3.back;}
                if(box.Max.z-p.z<distance){distance=box.Max.z-p.z;normal=Vector3.forward;}
                distance=-distance;
            }
            return distance-Support(normal,axis,radius);
        }
        public static float Clearance(StaticBoxContact box,Vector3 position,Vector3 axis,float radius)=>
            Geometry(box,position,axis,radius,out _);
        public static StaticPlaneContact.Result Resolve(StaticBoxContact box,Vector3 position,Vector3 velocity,
            float mass,Vector3 axis,float radius,Vector3? middle=null)
        {
            if(!Finite(velocity)||!Finite(mass)||mass<=0)throw new ArgumentException("Invalid wheel obstacle state");
            float clearance=Geometry(box,position,axis,radius,out var normal);
            if(middle.HasValue&&StaticBoxContact.Traps(position,normal,middle.Value))return new StaticPlaneContact.Result(position,velocity,Vector3.zero,0,0);
            return StaticPlaneContact.ResolveNormal(position,velocity,mass,clearance,normal,0,0,0,0,false);
        }
    }
}
