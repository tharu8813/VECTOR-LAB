using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Instantaneous tangent-plane yaw approximation. This is a controller
    // reference only; gravity and tire forces remain in the mechanical solver.
    public static class SpatialEscRoadFrame
    {
        public readonly struct Result
        {
            public readonly SpatialRscRoadFrame.Quality State;
            public readonly double Wheelbase,Speed,LateralSpeed,Yaw,LateralGravity,NormalGravity;
            public Result(SpatialRscRoadFrame.Quality state,double length=0,double speed=0,double lateral=0,
                double yaw=0,double lateralGravity=0,double normalGravity=0)
            {State=state;Wheelbase=length;Speed=speed;LateralSpeed=lateral;Yaw=yaw;LateralGravity=lateralGravity;NormalGravity=normalGravity;}
            public bool Valid=>State==SpatialRscRoadFrame.Quality.Ready;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public static Result Estimate(Vector3 axis,Vector3 frontVelocity,Vector3 rearVelocity,Vector3 normal)
        {
            if(!Finite(axis)||!Finite(frontVelocity)||!Finite(rearVelocity)||!Finite(normal)||
                Math.Abs(normal.sqrMagnitude-1)>1e-4||normal.y<SpatialRscRoadFrame.MinimumUp)
                return new Result(SpatialRscRoadFrame.Quality.DegenerateFrame);
            bool flat=normal.x==0&&normal.z==0&&normal.y==1;
            // Exact old arithmetic for the flat-road reference path.
            if(flat)axis.y=0;else axis-=normal*Vector3.Dot(axis,normal);
            double length=axis.magnitude;
            if(!(length>=.5&&length<=6))return new Result(SpatialRscRoadFrame.Quality.DegenerateFrame);
            var forward=axis.normalized;var right=Vector3.Cross(normal,forward);
            var center=(frontVelocity+rearVelocity)*.5f;
            double speed=Vector3.Dot(center,forward),lateral=Vector3.Dot(center,right);
            double yaw=Vector3.Dot(frontVelocity-rearVelocity,right)/length;
            double gravity=flat?0:-9.81*right.y,normalGravity=flat?9.81:9.81*normal.y;
            if(!Finite(speed)||!Finite(lateral)||!Finite(yaw)||!Finite(gravity))
                return new Result(SpatialRscRoadFrame.Quality.DegenerateFrame);
            return new Result(SpatialRscRoadFrame.Quality.Ready,length,speed,lateral,yaw,gravity,normalGravity);
        }
    }
}
