using System;

namespace VectorLab.Research
{
    // Conservative electronic brake force distribution: trim individual
    // service brake targets to estimated remaining longitudinal tire capacity.
    // No redistribution of unused requests, no added wheel force or energy.
    public static class SpatialEbdController
    {
        public const double Reserve=.9;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static double Limit(double request,double speed,double load,double surface,double radius,double lateralForce)
        {
            if(!(request>=0&&request<=RefinedWheelRotation.MaximumTorque)||!Finite(speed)||
                !(load>=0&&load<=RefinedUnsprungSuspension.MaxTireForce)||!(surface>=0&&surface<=2)||
                !(radius>=.05&&radius<=1.5)||!Finite(lateralForce))
                throw new ArgumentException("Invalid EBD operating point");
            if(request==0||Math.Abs(speed)<=SpatialAbsController.MinimumSpeed)return request;
            double side=RefinedTireFriction.LateralMu*load*surface;
            double forward=RefinedTireFriction.LongitudinalMu*load*surface;
            double utilization=side>0?Math.Min(1,Math.Abs(lateralForce)/side):1;
            double cap=Reserve*radius*forward*Math.Sqrt(Math.Max(0,1-utilization*utilization));
            double limited=Math.Min(request,cap);
            double blend=Math.Min(1,(Math.Abs(speed)-SpatialAbsController.MinimumSpeed)/
                (SpatialAbsController.FullControlSpeed-SpatialAbsController.MinimumSpeed));
            return request+(limited-request)*blend;
        }
    }
}
