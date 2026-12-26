using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Input shaping and camera presentation only. Never modifies solver state.
    public static class RefinedDrivingHandling
    {
        public const float MaximumSteering=26f,DefaultSteeringRate=100f,NeutralSteeringRate=150f,MaximumResearchSteeringRate=200f;
        public static float SteeringLimit(float speed,float full=MaximumSteering)
        {
            float t=Mathf.Clamp01((Mathf.Abs(speed)-4f)/14f);
            return full+(11f-full)*t*t*(3-2*t);
        }
        // A keyboard always asks for full lock. On the road full input means
        // a .8 g request on plain tyres: the turn geometry for the 3.3 m wheelbase plus the
        // understeer of RoadFrontStiffness. The pad limit still applies.
        public const double RoadFrontStiffness=.65,RoadLateralG=.8;
        // Road cars have the wider tyres and the lighter brakes at the back, so that
        // the front gives way first and the car runs wide instead of spinning.
        public const double RoadFrontGrip=.92,RoadRearGrip=1.15,RoadFrontBrake=1.7,RoadRearBrake=.8;
        public static float RoadSteeringLimit(float speed,double tireGrip=1,float full=MaximumSteering)
        {
            double v=Math.Max(1,Math.Abs(speed));
            // Nobody throws a car about at 180 km/h.
            double calm=1-.2*Math.Max(0,Math.Min(1,(v-35)/15));
            return Math.Min(SteeringLimit(speed,full),(float)(RoadLateralG*calm*tireGrip*(3.3*9.81/(v*v)+
                (1/RoadFrontStiffness-1)/RefinedTireFriction.LateralGain)*180/Math.PI));
        }
        // Explicit bounded research override of non-neutral slew only.
        public static float SteeringStep(float current,float input,float speed,float dt,float nonNeutralRate)
        {
            if(!(nonNeutralRate>=DefaultSteeringRate&&nonNeutralRate<=MaximumResearchSteeringRate))
                throw new ArgumentException("Invalid research steering rate");
            float target=Mathf.Clamp(input,-1,1)*SteeringLimit(speed);
            float rate=Mathf.Abs(input)<.001f?NeutralSteeringRate:nonNeutralRate;
            float delta=target-current;
            return current+Mathf.Clamp(delta,-rate*dt,rate*dt);
        }
        public static float SteeringStep(float current,float input,float speed,float dt,bool road=false,double tireGrip=1,float full=MaximumSteering)
        {
            float target=Mathf.Clamp(input,-1,1)*(road?RoadSteeringLimit(speed,tireGrip,full):SteeringLimit(speed));
            // On the road the wheel turns about as fast as hands can turn it.
            // Back to the middle it helps by itself, however much of the way is asked for.
            bool back=Mathf.Abs(input)<.001f||road&&(target*current<0||Mathf.Abs(target)<Mathf.Abs(current));
            float rate=back?(road?70f:NeutralSteeringRate):road?45f:DefaultSteeringRate;
            float delta=target-current;
            return current+Mathf.Clamp(delta,-rate*dt,rate*dt);
        }
        // Experimental recovery driver, not an automatic steering override.
        // Positive lateral velocity points right; steer toward the direction
        // of travel and oppose measured positive yaw. The existing steering
        // actuator remains responsible for angle and slew-rate limits.
        public const double RecoveryMinimumSpeed=3,RecoveryFullSpeed=6,RecoveryMaximumCommand=.75;
        public const double RecoverySlipGain=1.6,RecoveryYawGain=.35,RecoveryDeadband=.025;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static float RecoverySteer(double forward,double lateral,double yawRadiansPerSecond,double rearGrip,bool valid=true)
        {
            // Neutral request for unavailable measurements, reverse/crawl,
            // or out-of-envelope inputs. No persistent state or injected force.
            if(!valid||!Finite(forward)||!Finite(lateral)||!Finite(yawRadiansPerSecond)||
                forward<=RecoveryMinimumSpeed||forward>300||Math.Abs(lateral)>300||
                Math.Abs(yawRadiansPerSecond)>20||!(rearGrip>=0&&rearGrip<=1))return 0;
            double slip=Math.Atan2(lateral,forward);
            double error=RecoverySlipGain*slip-RecoveryYawGain*yawRadiansPerSecond;
            double magnitude=Math.Max(0,Math.Abs(error)-RecoveryDeadband);
            double command=Math.Sign(error)*Math.Min(RecoveryMaximumCommand,magnitude);
            double fade=Math.Min(1,(forward-RecoveryMinimumSpeed)/(RecoveryFullSpeed-RecoveryMinimumSpeed));
            fade=fade*fade*(3-2*fade);
            // Reduced authority during sliding; recover authority smoothly
            // with rear capacity, not a discontinuous steering mode change.
            return (float)(command*fade*(.5+.5*rearGrip));
        }
        // The driver's seat hangs on the drawn car; until there is one it is the chase view.
        public enum CameraMode { Chase, Near, Overhead, Driver }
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
            // Most of it in town, the last of it only on a fast road, so that speed goes on being felt.
            float t=Mathf.Clamp01(Mathf.Abs(speed)/42f);t*=2-t;
            // Close behind and hardly higher than the roof: the car stands large in the lower half, the road ahead over it.
            // Always as far away; only the view gets a little wider with speed.
            float distance=5.3f,height=.74f,look=2.6f,fov=52+5.8f*t;
            if(mode==CameraMode.Near){distance=4.3f;height=.95f;look=2.8f;fov=57+5.4f*t;}
            else if(mode==CameraMode.Overhead){distance=4;height=11;look=1;fov=55;}
            Vector3 anchor=center+Vector3.up*.6f;
            return new CameraPose(anchor-heading*distance+Vector3.up*height,anchor+heading*look,fov);
        }
        // Visual-only clearance guard for the analytic surface. Sample the
        // camera-to-look segment after smoothing; also explicitly check a curb
        // crossing. Does not inspect collision obstacles or the car body.
        public const float CameraGroundClearance=.5f,LookGroundClearance=.25f;
        public const int CameraSamples=64;
        public static CameraPose ConstrainCamera(CameraPose pose,RefinedSpatialRoad road)
        {
            if(road==null)return pose;
            var look=pose.Look;var camera=pose.Position;
            look.y=Mathf.Max(look.y,road.At(look).Point.y+LookGroundClearance);
            camera.y=Mathf.Max(camera.y,road.At(camera).Point.y+CameraGroundClearance);
            float raise=0;
            void Check(float t,float minimumHeight)
            {
                if(t<=0||t>1)return;
                var p=look+(camera-look)*t;
                float required=Mathf.Max(minimumHeight,road.At(p).Point.y)+LookGroundClearance;
                raise=Mathf.Max(raise,(required-p.y)/t);
            }
            for(int i=1;i<=CameraSamples;i++)Check(i/(float)CameraSamples,float.NegativeInfinity);
            if(road.Shape==RefinedSpatialRoad.Profile.Curb&&camera.z!=look.z)
            {
                float crossing=(road.CurbStart-look.z)/(camera.z-look.z);
                Check(crossing,road.Amplitude);
                // At a boundary look point the raised height is already used.
            }
            camera.y+=raise;
            return new CameraPose(camera,look,pose.Fov);
        }
        public static float Blend(float rate,float dt)=>1-Mathf.Exp(-Mathf.Max(0,rate)*Mathf.Max(0,dt));
    }
}
