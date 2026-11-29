using System;

namespace VectorLab.Research
{
    // Idealized instantaneous per-wheel brake impulse limiter.
    // Targets the onset of saturation in the current synthetic slip curve,
    // not an OEM hydraulic controller or calibrated tire/road ABS model.
    public static class SpatialAbsController
    {
        public const double MinimumSpeed=2,FullControlSpeed=3;
        public const double MinimumTargetSlip=.03,MaximumTargetSlip=.18;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        public static double TargetSlip(double surface)
        {
            if(!Finite(surface)||surface<0||surface>2)throw new ArgumentException("Invalid ABS surface");
            return Clamp(RefinedTireFriction.LongitudinalMu*surface/RefinedTireFriction.LongitudinalGain,
                MinimumTargetSlip,MaximumTargetSlip);
        }
        // Inputs are after contact, before braking. Requested is an unsigned
        // angular impulse already limited to the wheel's rotational momentum.
        public static double Limit(double speed,double omega,double radius,double inertia,double requested,double surface)
        {
            if(!Finite(speed)||!Finite(omega)||!Finite(radius)||radius<=0||!Finite(inertia)||inertia<=0||
                !Finite(requested)||requested<0||!Finite(surface)||surface<0||surface>2)
                throw new ArgumentException("Invalid ABS operating point");
            double demand=Math.Min(requested,Math.Abs(omega)*inertia);
            double magnitude=Math.Abs(speed);
            if(demand==0||surface==0||magnitude<=MinimumSpeed)return demand;
            double alignedOmega=Math.Sign(speed)*omega;
            double minimumOmega=(1-TargetSlip(surface))*magnitude/radius;
            // If already below the target, release the brake entirely.
            // Contact friction (not the controller) restores wheel speed.
            double allowed=Math.Max(0,(alignedOmega-minimumOmega)*inertia);
            double full=Math.Min(demand,allowed);
            // Smooth blend into conventional braking near walking speed.
            double blend=Clamp((magnitude-MinimumSpeed)/(FullControlSpeed-MinimumSpeed),0,1);
            return demand+(full-demand)*blend;
        }
    }
}
