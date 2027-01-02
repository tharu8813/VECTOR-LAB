using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The view over the shoulder of the player on foot. Turned freely, it stays;
    // left alone while walking, it comes round behind them.
    public sealed class FootCamera
    {
        public const float Lowest=-38,Highest=68,Usual=11,Distance=3.5f,Eyes=1.52f,Shoulder=.32f;
        // Out of the own eyes: how far one can look up and down, and how wide.
        public const float Up=-76,Down=80,Wide=62;
        public bool First { get; private set; }
        private Vector3 sway;
        private bool inside;
        // Seconds the view stays where it was turned.
        public float Hold=1.6f;
        // Degrees: 0 looks along +z, 90 along +x. Pitch is how far the camera stands above.
        public float Yaw,Pitch=Usual;
        public float Zoom { get; private set; }=1;
        private float rest,free=1,height;
        private bool placed;
        // The floor went up by that many metres under the player: the view goes along at once.
        public void Carry(float up)=>height+=up;
        // Looks through a telescope from there.
        public Vector3? Scope;
        public Vector3 Eye { get; private set; }
        public Vector3 Look { get; private set; }
        public float Fov { get; private set; }=52;
        public Vector3 Forward=>new Vector3((float)Math.Sin(Yaw*Math.PI/180),0,(float)Math.Cos(Yaw*Math.PI/180));
        public Vector3 Right=>new Vector3((float)Math.Cos(Yaw*Math.PI/180),0,-(float)Math.Sin(Yaw*Math.PI/180));
        public void Behind(double heading){Yaw=(float)(90-heading*180/Math.PI);Pitch=Usual;rest=0;placed=false;}
        public void Turn(float yaw,float pitch)
        {
            if(yaw==0&&pitch==0||float.IsNaN(yaw+pitch)||float.IsInfinity(yaw+pitch))return;if(Scope.HasValue){yaw*=.3f;pitch*=.3f;}
            Yaw=(float)Math.IEEERemainder(Yaw+yaw,360);Pitch=Math.Max(First?Up:Lowest,Math.Min(First?Down:Highest,Pitch+pitch));rest=0;
        }
        // The view key goes through three distances and then into the head.
        public void Next(){if(First&&!Scope.HasValue)Leave(1);else if(Zoom<.8f&&!Scope.HasValue)Enter();else Zoom=Zoom<.8f?1:Zoom<1.3f?1.7f:.65f;}
        // Nearer than the nearest is the head as well.
        public void Magnify(float steps)
        {
            if(!Scope.HasValue){if(First){if(steps<0)Leave(.65f);return;}if(steps>0&&Zoom<=.601f){Enter();return;}}
            Zoom=Math.Max(.6f,Math.Min(2,Zoom*(float)Math.Pow(.9,steps)));
        }
        private void Enter(){First=true;inside=false;}
        // Out of the head, or into it, whatever it was before.
        public void Put(bool first){if(Scope.HasValue||first==First)return;if(first)Enter();else Leave(1);}
        private void Leave(float zoom){First=false;Zoom=zoom;Pitch=Math.Max(Lowest,Math.Min(Highest,Pitch));rest=0;placed=false;}
        private static float RunBlend(double speed,float midpoint)
        {
            float t=Mathf.Clamp01(((float)speed-midpoint)*.5f+.5f);
            return t*t*(3-2*t);
        }
        public void Step(float dt,Vector3 at,double heading,double speed,Func<Vector3,Vector3,float> sight,Func<double,double,double> ground,Vector3? eyes=null)
        {
            if(Scope.HasValue){double lean=Pitch*Math.PI/180;Eye=Scope.Value;Look=Eye+Forward*(float)Math.Cos(lean)+Vector3.down*(float)Math.Sin(lean);Fov=14*Zoom;inside=false;placed=false;return;}
            if(First&&eyes.HasValue)
            {
                // With the head, but only half as restless as it.
                var off=eyes.Value-at;sway=inside?sway+(off-sway)*(1-(float)Math.Exp(-13*dt)):off;double lean=Pitch*Math.PI/180;Eye=at+sway;
                if(sight!=null){var origin=new Vector3(at.x,at.y+Eyes,at.z);float clear=sight(origin,Eye);if(clear<1)Eye=origin+(Eye-origin)*Math.Max(.06f,clear);}
                float least=(float)ground(Eye.x,Eye.z)+.12f;if(Eye.y<least)Eye=new Vector3(Eye.x,least,Eye.z);
                Look=Eye+Forward*(float)Math.Cos(lean)+Vector3.down*(float)Math.Sin(lean);float open_=Wide+5*RunBlend(speed,3);Fov=inside?Fov+(open_-Fov)*(1-(float)Math.Exp(-4*dt)):open_;inside=true;placed=false;return;
            }
            inside=false;rest+=dt;
            if(rest>Hold&&speed>.6)
            {
                // Not when walking towards the camera, or it would swing round and round.
                double off=Math.IEEERemainder(90-heading*180/Math.PI-Yaw,360);
                if(Math.Abs(off)<150){float k=1-(float)Math.Exp(-(1.1+.6*RunBlend(speed,2))*dt*Math.Cos(off*Math.PI/360));Yaw=(float)Math.IEEERemainder(Yaw+off*k,360);Pitch+=(Usual-Pitch)*k*.5f;}
            }
            // Kerbs and bumps do not shake the view.
            if(!placed){height=at.y;free=1;}else if(Math.Abs(at.y-height)>4)height=at.y;if(placed)height+=(at.y-height)*(1-(float)Math.Exp(-9*dt));
            float wide=52+4*RunBlend(speed,2);Fov=placed?Fov+(wide-Fov)*(1-(float)Math.Exp(-3*dt)):wide;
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
