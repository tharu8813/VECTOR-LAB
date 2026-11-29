using System;

namespace VectorLab.Research
{
    // Predictive drive-torque ceiling for the current synthetic slip curve.
    // No engine dynamics, brake-based torque vectoring or hydraulic model.
    public static class SpatialTcsController
    {
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static double TargetSlip(double surface)
        {
            if(!Finite(surface)||surface<0||surface>2)throw new ArgumentException("Invalid TCS surface");
            return Math.Max(.03,Math.Min(.18,RefinedTireFriction.LongitudinalMu*surface/RefinedTireFriction.LongitudinalGain));
        }
        public static double Limit(double speed,double omega,double radius,double inertia,double requested,
            double load,double surface,double dt)
        {
            if(!Finite(speed)||!Finite(omega)||!Finite(radius)||radius<=0||!Finite(inertia)||inertia<=0||
                !Finite(requested)||Math.Abs(requested)>RefinedWheelRotation.MaximumTorque||
                !Finite(load)||load<0||load>RefinedUnsprungSuspension.MaxTireForce||
                !Finite(surface)||surface<0||surface>2||!Finite(dt)||dt<=0||dt>1.0/480+1e-9)
                throw new ArgumentException("Invalid TCS operating point");
            if(requested==0||load==0||surface==0)return 0;
            double direction=Math.Sign(requested),u=direction*speed;
            double target=TargetSlip(surface);
            // The tire uses max(speed floor, |u|, |rim|) as slip denominator.
            // A nonzero launch allowance prevents deadlock at rest.
            // If traveling opposite the requested direction, allow torque
            // only up to a small launch rim speed (normal powertrain interlocks).
            double aligned=Math.Max(0,u);
            double rimLimit=Math.Max(aligned+target*RefinedTireFriction.SpeedFloor,aligned/(1-target));
            double room=(rimLimit/radius-direction*omega)*inertia/dt;
            return direction*Math.Min(Math.Abs(requested),Math.Max(0,room));
        }
    }
}
