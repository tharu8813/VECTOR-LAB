using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    // The player's own turn of the driving camera, on top of the camera that
    // follows the car. Comes back behind the car by itself while driving.
    public sealed class CameraOrbit
    {
        public const float HoldSeconds=2,MovingSpeed=2,MinZoom=.6f,MaxZoom=1.8f;
        private const float Lowest=3,Highest=84,Return=2.5f;
        private float rest;
        // Degrees to the side and up from the camera's usual place.
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Zoom { get; private set; }=1;
        public bool Idle=>Yaw==0&&Pitch==0&&Zoom==1;
        public void Turn(float yaw,float pitch)
        {
            if(yaw==0&&pitch==0||float.IsNaN(yaw+pitch)||float.IsInfinity(yaw+pitch))return;
            Yaw=(Yaw+yaw)%360;if(Yaw>180)Yaw-=360;else if(Yaw<-180)Yaw+=360;
            Pitch=Math.Max(-Highest,Math.Min(Highest,Pitch+pitch));rest=0;
        }
        public void Magnify(float steps){Zoom=Math.Max(MinZoom,Math.Min(MaxZoom,Zoom*(float)Math.Pow(.9,steps)));if(Math.Abs(Zoom-1)<.04f)Zoom=1;}
        public void Center(){Yaw=Pitch=rest=0;}
        public void Step(float dt,float speed)
        {
            rest+=dt;
            if(rest<HoldSeconds||Math.Abs(speed)<MovingSpeed)return;
            float left=(float)Math.Exp(-Return*dt);Yaw*=left;Pitch*=left;
            if(Math.Abs(Yaw)+Math.Abs(Pitch)<.25f)Yaw=Pitch=0;
        }
        public RefinedDrivingHandling.CameraPose Apply(RefinedDrivingHandling.CameraPose pose,Vector3 center)
        {
            if(Idle)return pose;
            const double rad=Math.PI/180;
            var pivot=center+Vector3.up*.6f;var arm=pose.Position-pivot;
            double flat=Math.Sqrt(arm.x*arm.x+arm.z*arm.z),length=Math.Sqrt(flat*flat+arm.y*arm.y)*Zoom;
            double usual=Math.Atan2(arm.y,flat),up=Math.Max(Math.Min(usual,Lowest*rad),Math.Min(Math.Max(usual,Highest*rad),usual+Pitch*rad)),side=Math.Atan2(arm.x,arm.z)+Yaw*rad;
            // Pushing against the end of the range must not have to be undone first.
            Pitch=(float)((up-usual)/rad);
            var position=pivot+new Vector3((float)(Math.Sin(side)*Math.Cos(up)*length),(float)(Math.Sin(up)*length),(float)(Math.Cos(side)*Math.Cos(up)*length));
            // The usual camera looks ahead of the car, a turned one at the car.
            float turned=Math.Min(1,(Math.Abs(Yaw)+Math.Abs(Pitch))/45);turned=turned*turned*(3-2*turned);
            return new RefinedDrivingHandling.CameraPose(position,pose.Look+(pivot-pose.Look)*turned,pose.Fov);
        }
    }
}
