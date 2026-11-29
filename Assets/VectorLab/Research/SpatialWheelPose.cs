using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Geometric, unsteered upright frame. This does NOT add camber thrust,
    // upright angular inertia or tire contact geometry to the point-mass rig.
    public readonly struct SpatialWheelPose
    {
        public readonly Vector3 Forward,Up,Right;
        private SpatialWheelPose(Vector3 forward,Vector3 up,Vector3 right)
        {Forward=forward;Up=up;Right=right;}
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private static bool Usable(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z)&&
            Finite(v.sqrMagnitude)&&v.sqrMagnitude>1e-8f;
        private static SpatialWheelPose Upright(Vector3 rail)
        {
            rail.y=0;
            var f=Usable(rail)?rail.normalized:Vector3.forward;
            return new SpatialWheelPose(f,Vector3.up,Vector3.Cross(Vector3.up,f).normalized);
        }
        public static SpatialWheelPose FromGeometry(Vector3 rail,Vector3 strut)
        {
            if(!Usable(rail)||!Usable(strut))return Upright(rail);
            var f=rail.normalized;
            // Keep longitudinal rail orientation; remove its component from
            // the strut before deriving the lateral wheel axle.
            var u=strut-f*Vector3.Dot(strut,f);
            if(!Usable(u))return Upright(rail);
            var right=Vector3.Cross(u.normalized,f);
            if(!Usable(right))return Upright(rail);
            right=right.normalized;
            return new SpatialWheelPose(f,Vector3.Cross(f,right).normalized,right);
        }
        public static SpatialWheelPose Blend(SpatialWheelPose a,SpatialWheelPose b,float alpha)
        {
            if(!Finite(alpha))throw new ArgumentException("Invalid wheel pose alpha");
            if(alpha<=0)return a;if(alpha>=1)return b;
            var forward=a.Forward+(b.Forward-a.Forward)*alpha;
            var up=a.Up+(b.Up-a.Up)*alpha;
            // Opposite or collapsed frames have no unique linear blend.
            if(!Usable(forward)||!Usable(up)||!Usable(Vector3.Cross(up,forward)))return b;
            return FromGeometry(forward,up);
        }
        // Positive = wheel top outward, negative = top inward. Unsteered
        // geometric axle tilt relative to world horizontal, not tire slip.
        public float CamberDegrees(bool rightWheel)=>
            Mathf.Atan2((rightWheel?-1:1)*Right.y,Mathf.Sqrt(Right.x*Right.x+Right.z*Right.z))*Mathf.Rad2Deg;
    }
}
