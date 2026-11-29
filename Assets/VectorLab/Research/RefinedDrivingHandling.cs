using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Input shaping and camera presentation only. Never modifies solver state.
    public static class RefinedDrivingHandling
    {
        public const float MaximumSteering=26f;
        public static float SteeringLimit(float speed)
        {
            float t=Mathf.Clamp01((Mathf.Abs(speed)-4f)/14f);
            return MaximumSteering+(11f-MaximumSteering)*t*t*(3-2*t);
        }
        public static float SteeringStep(float current,float input,float speed,float dt)
        {
            float target=Mathf.Clamp(input,-1,1)*SteeringLimit(speed);
            float rate=Mathf.Abs(input)<.001f?150f:100f;
            float delta=target-current;
            return current+Mathf.Clamp(delta,-rate*dt,rate*dt);
        }
        public enum CameraMode { Chase, Near, Overhead }
        public readonly struct CameraPose
        {
            public readonly Vector3 Position,Look;
            public readonly float Fov;
            public CameraPose(Vector3 position,Vector3 look,float fov){Position=position;Look=look;Fov=fov;}
        }
        public static CameraPose CameraTarget(Vector3 center,Vector3 heading,float speed,CameraMode mode)
        {
            heading.y=0;
            heading=heading.sqrMagnitude>1e-6f?heading.normalized:Vector3.forward;
            float t=Mathf.Clamp01(Mathf.Abs(speed)/18f);
            float distance=7+2*t,height=3.4f+.6f*t,look=1.5f+1.5f*t,fov=48+10*t;
            if(mode==CameraMode.Near){distance=4.5f+t;height=2.2f;look=1.8f+1.5f*t;fov=55+8*t;}
            else if(mode==CameraMode.Overhead){distance=4;height=11;look=1;fov=55;}
            Vector3 anchor=center+Vector3.up*.6f;
            return new CameraPose(anchor-heading*distance+Vector3.up*height,anchor+heading*look,fov);
        }
        public static float Blend(float rate,float dt)=>1-Mathf.Exp(-Mathf.Max(0,rate)*Mathf.Max(0,dt));
    }
}
