using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Road driving well above the test pad's 18 m/s limit.
    public static class SpatialHighSpeedChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("High speed: "+message);}
        private static double Heading(RefinedSpatialDrivingSession s)=>Math.Atan2(s.Heading.x,s.Heading.z)*180/Math.PI;
        private static double Turn(double from,double to)=>((to-from+540)%360+360)%360-180;
        private static RefinedSpatialDrivingSession Create(bool advanced)
        {
            var s=advanced?SpatialBenchmarkPlan.CreateAdvancedSession():
                new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,
                    experimentalAbs:true,experimentalTcs:true);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;return s;
        }
        private static void Reach(RefinedSpatialDrivingSession s,float speed)
        {
            int t=0;
            while(s.ForwardSpeed<speed){Require(t++<120*60,"Reach "+speed+" m/s");s.Step(new RefinedSpatialDrivingSession.Input(gas:true));}
        }
        private static void Hold(RefinedSpatialDrivingSession s,float speed,float steer,int ticks)
        {for(int i=0;i<ticks;i++)s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<speed,steer:steer));}
        private static double YawRate(RefinedSpatialDrivingSession s,float speed,float steer)
        {double a=Heading(s);Hold(s,speed,steer,30);return Turn(a,Heading(s))*4;}
        private static string Steering(bool advanced,float speed)
        {
            var s=Create(advanced);Reach(s,speed);
            double start=Heading(s);
            Hold(s,speed,1.5f/RefinedDrivingHandling.RoadSteeringLimit(speed),36);Hold(s,speed,0,180);
            double tap=Math.Abs(YawRate(s,speed,0)),turned=Math.Abs(Turn(start,Heading(s)));
            Require(tap<.6&&turned<4,"A steering tap settles at "+speed+": "+tap+" deg/s, "+turned+" deg");
            // Full keyboard input, then release: the car must follow and recover.
            Hold(s,speed,1,240);double full=Math.Abs(YawRate(s,speed,1));
            Require(full>5&&full<30&&s.ForwardSpeed>speed-2,"Full steering stays in grip at "+speed+": "+full+" deg/s");
            Hold(s,speed,0,240);double after=Math.Abs(YawRate(s,speed,0));
            Require(after<1,"Recovers after full steering at "+speed+": "+after+" deg/s");
            // Lane-change style reversal, the harder case for the rear axle.
            Hold(s,speed,1,120);Hold(s,speed,-1,120);Hold(s,speed,0,240);
            double reversal=Math.Abs(YawRate(s,speed,0));
            Require(reversal<1.2,"Recovers after a steering reversal at "+speed+": "+reversal+" deg/s");
            Require(s.Rig.BrokenGuideCount==0&&s.Rig.DetachedWheelCount==0,"Car intact");
            return string.Format(CultureInfo.InvariantCulture,"{0} {1:F0} m/s tap {2:F2} full {3:F1} after {4:F2} reversal {5:F2} deg/s",advanced?"advanced":"default",speed,tap,full,after,reversal);
        }
        private static string Braking(bool advanced,float speed)
        {
            var s=Create(advanced);Reach(s,speed);
            var from=s.Center;double heading=Heading(s),residual=0;int t=0;
            while(s.ForwardSpeed>.5f)
            {
                Require(t++<120*20,"Stops from "+speed);
                var before=s.Rig.Momentum();
                var x=s.Step(new RefinedSpatialDrivingSession.Input(brake:true));
                residual=Math.Max(residual,(s.Rig.Momentum()-before-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-
                    x.BodyContactImpulse-s.LastAirImpulse).magnitude);
            }
            float distance=(s.Center-from).magnitude;double turned=Math.Abs(Turn(heading,Heading(s)));
            Require(turned<2,"Straight stop from "+speed+": "+turned+" deg");
            Require(distance<speed*speed/(2*9.81f*.6f),"Stopping distance from "+speed+": "+distance);
            Require(residual<.2,"Momentum balance including air drag "+residual);
            return string.Format(CultureInfo.InvariantCulture,"{0} stop from {1:F0} m/s in {2:F0} m",advanced?"advanced":"default",speed,distance);
        }
        // Coasting loses more speed with drag, by the amount the formula gives.
        private static string Drag()
        {
            var a=Create(false);Reach(a,30);float v=a.ForwardSpeed;
            a.Step(default);
            double expected=RefinedSpatialDrivingSession.AirDragCoefficient*v*v/120;
            Require(a.LastAirImpulse.z<0&&Math.Abs(-a.LastAirImpulse.z/expected-1)<.03,"Drag impulse "+a.LastAirImpulse.z+" / "+expected);
            a.Reset();Require(a.LastAirImpulse==Vector3.zero&&a.RoadHandling&&a.Powertrain.ForwardSpeedLimit==70,"Reset keeps the road setup");
            var pad=new RefinedSpatialDrivingSession();
            Require(!pad.RoadHandling&&pad.Rig.FrontLateralStiffness==1&&
                pad.Powertrain.ForwardSpeedLimit==RefinedDrivingPowertrain.PadSpeedLimit,"Pad defaults unchanged");
            for(float speed=0;speed<70;speed+=.5f)
                Require(RefinedDrivingHandling.RoadSteeringLimit(speed)<=RefinedDrivingHandling.SteeringLimit(speed)&&
                    RefinedDrivingHandling.RoadSteeringLimit(speed)>1.5f&&
                    RefinedDrivingHandling.RoadSteeringLimit(speed+.5f)<=RefinedDrivingHandling.RoadSteeringLimit(speed),"Steering limit at "+speed);
            return string.Format(CultureInfo.InvariantCulture,"drag {0:F0} N at 30 m/s",expected*120);
        }
        public static void Run()
        {
            var o=new string[9];
            Parallel.Invoke(()=>o[0]=Steering(false,20),()=>o[1]=Steering(false,30),()=>o[2]=Steering(false,40),
                ()=>o[3]=Steering(true,30),()=>o[4]=Steering(true,40),
                ()=>o[5]=Braking(false,50),()=>o[6]=Braking(true,40),()=>o[7]=Drag(),()=>o[8]=Steering(false,50));
            Debug.Log("VECTOR LAB SPATIAL HIGH SPEED PASS | "+string.Join(" | ",o));
        }
    }
}
