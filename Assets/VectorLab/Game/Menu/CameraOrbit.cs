using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    // The stick turns the view softly: up to its speed in about a tenth of a second and as softly to a stop.
    public sealed class LookEase
    {
        // Nine tenths of the way after a tenth of a second, without going past.
        private const double Quick=39;
        private double x,y,dx,dy;
        public float X=>(float)x;
        public float Y=>(float)y;
        public void Reset(){x=y=dx=dy=0;}
        public void Step(float toX,float toY,float dt)
        {
            if(!(dt>0)||float.IsNaN(toX+toY)||float.IsInfinity(toX+toY))return;double left=Math.Exp(-Quick*dt);
            void One(ref double at,ref double go,double to){double a=at-to,j=go+Quick*a;at=to+(a+j*dt)*left;go=(go-Quick*j*dt)*left;if(Math.Abs(at-to)<1e-4&&Math.Abs(go)<1e-2){at=to;go=0;}}
            One(ref x,ref dx,toX);One(ref y,ref dy,toY);
        }
    }
    // The player's own turn of the driving camera, on top of the camera that
    // follows the car. Comes back behind the car by itself while driving.
    public sealed class CameraOrbit
    {
        public const float HoldSeconds=2,MovingSpeed=2,MinZoom=.6f,MaxZoom=1.8f;
        private const float Lowest=3,Highest=84,Return=2.5f,HomeReturn=14;
        private float rest;
        private bool home;
        // Degrees to the side and up from the camera's usual place.
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Zoom { get; private set; }=1;
        public bool Idle=>Yaw==0&&Pitch==0&&Zoom==1;
        public void Turn(float yaw,float pitch)
        {
            if(yaw==0&&pitch==0||float.IsNaN(yaw+pitch)||float.IsInfinity(yaw+pitch))return;
            Yaw=(Yaw+yaw)%360;if(Yaw>180)Yaw-=360;else if(Yaw<-180)Yaw+=360;
            Pitch=Math.Max(-Highest,Math.Min(Highest,Pitch+pitch));rest=0;home=false;
        }
        public void Magnify(float steps){if(float.IsNaN(steps)||float.IsInfinity(steps))return;Zoom=Math.Max(MinZoom,Math.Min(MaxZoom,Zoom*(float)Math.Pow(.9,steps)));if(Math.Abs(Zoom-1)<.04f)Zoom=1;}
        public void Center(){Yaw=Pitch=rest=0;home=false;}
        // Back behind the car by the hand of the player: quickly, but not in one jump.
        public void Home()=>home=!(Yaw==0&&Pitch==0);
        public void Step(float dt,float speed)
        {
            rest+=dt;
            if(!home&&(rest<HoldSeconds||Math.Abs(speed)<MovingSpeed))return;
            float left=(float)Math.Exp(-(home?HomeReturn:Return*Math.Min(1,(rest-HoldSeconds)/.5f))*dt);Yaw*=left;Pitch*=left;
            if(Math.Abs(Yaw)+Math.Abs(Pitch)<.25f){Yaw=Pitch=0;home=false;}
        }
        // The camera and what it looks at go round the car as one piece, so the car stays where it is in the picture however far the view is turned.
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
            // What it looks at, along the arm and up: turned by the same angles, and nearer or farther by the same measure.
            var aim=pose.Look-pivot;double ax=flat>1e-6?arm.x/flat:0,az=flat>1e-6?arm.z/flat:-1,along=aim.x*ax+aim.z*az,across=aim.x*az-aim.z*ax,rise=up-usual;
            double way=(along*Math.Cos(rise)-aim.y*Math.Sin(rise))*Zoom,high=(along*Math.Sin(rise)+aim.y*Math.Cos(rise))*Zoom,off=across*Zoom,sine=Math.Sin(side),cosine=Math.Cos(side);
            return new RefinedDrivingHandling.CameraPose(position,pivot+new Vector3((float)(sine*way+cosine*off),(float)high,(float)(cosine*way-sine*off)),pose.Fov);
        }
    }
}
