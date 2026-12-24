using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The view over the shoulder of the player on foot. Turned freely, it stays;
    // left alone while walking, it comes round behind them.
    public sealed class FootCamera
    {
        public const float Lowest=-38,Highest=68,Usual=11,Distance=3.5f,Eyes=1.52f,Shoulder=.32f;
        // Seconds the view stays where it was turned.
        public float Hold=1.6f;
        // Degrees: 0 looks along +z, 90 along +x. Pitch is how far the camera stands above.
        public float Yaw,Pitch=Usual;
        public float Zoom { get; private set; }=1;
        private float rest,free=1,height;
        private bool placed;
        public Vector3 Eye { get; private set; }
        public Vector3 Look { get; private set; }
        public float Fov { get; private set; }=52;
        public Vector3 Forward=>new Vector3((float)Math.Sin(Yaw*Math.PI/180),0,(float)Math.Cos(Yaw*Math.PI/180));
        public Vector3 Right=>new Vector3((float)Math.Cos(Yaw*Math.PI/180),0,-(float)Math.Sin(Yaw*Math.PI/180));
        public void Behind(double heading){Yaw=(float)(90-heading*180/Math.PI);Pitch=Usual;rest=0;placed=false;}
        public void Turn(float yaw,float pitch)
        {
            if(yaw==0&&pitch==0||float.IsNaN(yaw+pitch)||float.IsInfinity(yaw+pitch))return;
            Yaw=(float)Math.IEEERemainder(Yaw+yaw,360);Pitch=Math.Max(Lowest,Math.Min(Highest,Pitch+pitch));rest=0;
        }
        // The view key goes through three distances.
        public void Next()=>Zoom=Zoom<.8f?1:Zoom<1.3f?1.7f:.65f;
        public void Magnify(float steps)=>Zoom=Math.Max(.6f,Math.Min(2,Zoom*(float)Math.Pow(.9,steps)));
        public void Step(float dt,Vector3 at,double heading,double speed,Func<Vector3,Vector3,float> sight,Func<double,double,double> ground)
        {
            rest+=dt;
            if(rest>Hold&&speed>.6)
            {
                // Not when walking towards the camera, or it would swing round and round.
                double off=Math.IEEERemainder(90-heading*180/Math.PI-Yaw,360);
                if(Math.Abs(off)<150){float k=1-(float)Math.Exp(-(speed>2?1.7:1.1)*dt*Math.Cos(off*Math.PI/360));Yaw=(float)Math.IEEERemainder(Yaw+off*k,360);Pitch+=(Usual-Pitch)*k*.5f;}
            }
            // Kerbs and bumps do not shake the view.
            if(!placed){height=at.y;free=1;}else height+=(at.y-height)*(1-(float)Math.Exp(-9*dt));
            float wide=speed>2?56:52;Fov=placed?Fov+(wide-Fov)*(1-(float)Math.Exp(-3*dt)):wide;
            var head=new Vector3(at.x,height+Eyes,at.z);double up=Pitch*Math.PI/180;var way=Forward*(float)Math.Cos(up)+Vector3.down*(float)Math.Sin(up);
            float far=Distance*Zoom*(Pitch<0?1+Pitch/90:1);var goal=head+Right*Shoulder-way*far;
            float open=sight==null?1:sight(head,goal);
            // At once in front of a wall, gently away from it.
            free=open<free||!placed?open:Math.Min(open,free+dt*1.4f);placed=true;
            var eye=head+(goal-head)*Math.Max(.06f,free);
            float low=(float)ground(eye.x,eye.z)+.22f;if(eye.y<low)eye.y=low;
            Eye=eye;Look=eye+way;
        }
    }
}
