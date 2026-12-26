using System;

namespace VectorLab.Research
{
    // A road car set up to slide: what its tyres hold and what the hands on the wheel do. It adds no force.
    public static class RoadDrift
    {
        public const double Wheelspin=.42,FrontGrip=1.10,RearGrip=.90,LeastWheelspin=.05,CaughtGrip=1.45,CaughtFront=.90;
        // Where the slide will be in a moment decides, not where it is: a car that swings fast is caught early.
        private const double Soon=.32;
        // 0 lets it go, 1 holds it back: the gas is taken off the driven wheels and they grip again. Without gas or stick it comes back sooner.
        public static double Hold(double slide,double rate,double asked)
        {
            double from=6+17*asked,sure=Math.Sign(slide)*(slide+rate*Soon),t=Math.Max(0,Math.Min(1,(sure-from)/18));return t*t*(3-2*t);
        }
        // The front axle before the middle of the car, metres.
        private const double Arm=1.4;
        public const double Reach=13,MostLock=35;
        // While the car slides its front wheels point where it is going, as they do by themselves when the wheel is let go,
        // and the player turns them away from there: into the bend for more angle, against it for less.
        // The wider the tail hangs, the less more angle there is to ask for, so full lock does not end in a spin.
        public static float Steer(float now,float input,double forward,double side,double yaw,double hold,float dt,float roadLimit)
        {
            input=Math.Max(-1,Math.Min(1,input));double target=input*roadLimit;
            double slide=forward>1?Math.Atan2(side,forward)*180/Math.PI:0,share=Math.Max(0,Math.Min(1,(forward-3)/4))*Math.Max(0,Math.Min(1,(Math.Abs(slide)-2)/6));
            if(share>0)
            {
                double going=Math.Atan2(side+Arm*yaw,forward)*180/Math.PI,reach=Reach;
                if(input*slide<0)reach*=1-1.2*hold;
                target+=(going+input*reach-target)*share;
            }
            target=Math.Max(-MostLock,Math.Min(MostLock,target));
            // Quick hands.
            double most=(share>0?170:70)*dt;return now+(float)Math.Max(-most,Math.Min(most,target-now));
        }
    }
}
