using System;

namespace VectorLab.Research
{
    // Forward-only synthetic yaw controller. Positive yaw turns toward
    // vehicle right (+X in the nominal Unity frame). Braking a right wheel
    // generates positive yaw, braking a left wheel generates negative yaw.
    public static class SpatialEscController
    {
        public const double MinimumSpeed=3,Deadband=.08,Gain=350,MaximumRequest=400;
        public readonly struct Result
        {
            public readonly double DesiredYaw,ActualYaw,Request;
            public readonly int WheelMask;
            public Result(double desired,double actual,double request,int mask)
            {DesiredYaw=desired;ActualYaw=actual;Request=request;WheelMask=mask;}
            public bool Active=>WheelMask!=0&&Request>0;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static Result Evaluate(double speed,double steerDegrees,double wheelbase,double actualYaw,double grip,int availableMask)
        {
            if(!Finite(speed)||!Finite(steerDegrees)||Math.Abs(steerDegrees)>35||
                !(wheelbase>=.5&&wheelbase<=6)||!Finite(actualYaw)||!(grip>=0&&grip<=2)||
                (availableMask&~15)!=0)throw new ArgumentException("Invalid ESC operating point");
            if(speed<MinimumSpeed||grip==0)return new Result(0,actualYaw,0,0);
            double bound=9.81*grip/speed;
            double desired=Math.Max(-bound,Math.Min(bound,speed*Math.Tan(steerDegrees*Math.PI/180)/wheelbase));
            double error=desired-actualYaw;
            double request=Math.Min(MaximumRequest,Gain*Math.Max(0,Math.Abs(error)-Deadband));
            if(request==0)return new Result(desired,actualYaw,0,0);
            // Inner rear to help turn-in; outer front to oppose excess yaw.
            // Never substitute a wheel on the opposite side.
            bool right=error>0;
            bool turnIn=desired*error>0;
            int preferred=turnIn?(right?3:2):(right?1:0);
            int alternative=preferred^2;
            int mask=(availableMask&(1<<preferred))!=0?1<<preferred:
                (availableMask&(1<<alternative))!=0?1<<alternative:0;
            return new Result(desired,actualYaw,mask==0?0:request,mask);
        }
    }
}
