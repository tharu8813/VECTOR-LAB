using System;

namespace VectorLab.Research
{
    // Forward-only synthetic yaw controller. Positive yaw turns toward
    // vehicle right (+X in the nominal Unity frame). Braking a right wheel
    // generates positive yaw, braking a left wheel generates negative yaw.
    public static class SpatialEscController
    {
        public const double MinimumSpeed=3,Deadband=.08,Gain=350,MaximumRequest=400;
        // Synthetic torque intervention: 8 to 25 degrees, with a low-speed fade.
        public const double SlipStart=8*Math.PI/180,SlipFull=25*Math.PI/180,MinimumEngineFactor=.25;
        public readonly struct Result
        {
            public readonly double DesiredYaw,ActualYaw,Request;
            public readonly int WheelMask;
            public readonly double SideslipRadians;
            private readonly double torqueReduction;
            public Result(double desired,double actual,double request,int mask,double sideslip=0,double reduction=0)
            {DesiredYaw=desired;ActualYaw=actual;Request=request;WheelMask=mask;SideslipRadians=sideslip;torqueReduction=reduction;}
            public bool Active=>WheelMask!=0&&Request>0;
            // Default result (disabled, damage, reset) is an identity factor.
            public double EngineFactor=>1-torqueReduction;
            public bool TorqueIntervention=>torqueReduction>0;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        // Research-only relaxation, fades out at excessive slip or yaw.
        // No relaxation on invalid measurements or at crawling/reverse speed.
        public static double DriftAllowance(double speed,double lateralSpeed,double yaw)
        {
            if(!Finite(speed)||!Finite(lateralSpeed)||!Finite(yaw)||speed<=6||speed>300||Math.Abs(lateralSpeed)>300)return 0;
            double slip=Math.Abs(Math.Atan2(lateralSpeed,speed))*180/Math.PI;
            double speedFade=Math.Max(0,Math.Min(1,(speed-6)/4));
            double slipFade=Math.Max(0,Math.Min(1,(40-slip)/15));
            double yawFade=Math.Max(0,Math.Min(1,(1.5-Math.Abs(yaw))/.7));
            return speedFade*slipFade*yawFade;
        }
        public static Result Evaluate(double speed,double steerDegrees,double wheelbase,double actualYaw,double grip,int availableMask,double lateralSpeed=0,double lateralGravity=0,double normalGravity=9.81,double driftAllowance=0)
        {
            if(!Finite(speed)||!Finite(lateralSpeed)||!Finite(steerDegrees)||Math.Abs(steerDegrees)>RefinedDrivingPowertrain.MaxSteeringDegrees||
                !(wheelbase>=.5&&wheelbase<=6)||!Finite(actualYaw)||!(grip>=0&&grip<=2)||
                (availableMask&~15)!=0||!Finite(lateralGravity)||Math.Abs(lateralGravity)>9.81||
                !Finite(normalGravity)||normalGravity<=0||normalGravity>9.81||!(driftAllowance>=0&&driftAllowance<=1))throw new ArgumentException("Invalid ESC operating point");
            if(speed<MinimumSpeed||grip==0)return new Result(0,actualYaw,0,0);
            double sideslip=Math.Atan2(lateralSpeed,speed);
            double start=SlipStart+driftAllowance*12*Math.PI/180;
            double full=SlipFull+driftAllowance*10*Math.PI/180;
            double severity=Math.Max(0,Math.Min(1,(Math.Abs(sideslip)-start)/(full-start)));
            double speedFade=Math.Max(0,Math.Min(1,(speed-MinimumSpeed)/MinimumSpeed));
            double reduction=availableMask==0?0:(1-MinimumEngineFactor)*severity*speedFade;
            // Lateral tire acceleration is bounded around the downhill
            // gravity component. Never demand a turn opposite the steering
            // solely because gravity exceeds the available grip.
            double bound=normalGravity*grip/speed;
            double positive=Math.Max(0,bound+lateralGravity/speed);
            double negative=Math.Max(0,bound-lateralGravity/speed);
            double desired=Math.Max(-negative,Math.Min(positive,speed*Math.Tan(steerDegrees*Math.PI/180)/wheelbase));
            double error=desired-actualYaw;
            double request=Math.Min(MaximumRequest,Gain*Math.Max(0,Math.Abs(error)-(Deadband+.12*driftAllowance)));
            if(request==0)return new Result(desired,actualYaw,0,0,sideslip,reduction);
            // Inner rear to help turn-in; outer front to oppose excess yaw.
            // Never substitute a wheel on the opposite side.
            bool right=error>0;
            bool turnIn=desired*error>0;
            int preferred=turnIn?(right?3:2):(right?1:0);
            int alternative=preferred^2;
            int mask=(availableMask&(1<<preferred))!=0?1<<preferred:
                (availableMask&(1<<alternative))!=0?1<<alternative:0;
            return new Result(desired,actualYaw,mask==0?0:request,mask,sideslip,reduction);
        }
    }
}
