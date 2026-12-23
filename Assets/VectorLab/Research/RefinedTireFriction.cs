using System;

namespace VectorLab.Research
{
    // Stateless combined-slip tire experiment, in the wheel's local ground
    // frame. Positive longitudinal is forward; positive lateral is right.
    // Wheel angular speed is positive when the tread rolls forward.
    // No wheel integration, steering transform, or chassis force application.
    public static class RefinedTireFriction
    {
        public const double LongitudinalGain=10, LateralGain=8;
        public const double LongitudinalMu=.95, LateralMu=.90;
        public const double SpeedFloor=.5;
        public readonly struct Sample
        {
            public readonly double LongitudinalSlip,LateralSlip,SlipAngle;
            public readonly double LongitudinalForce,LateralForce,ReactionTorque;
            public readonly double ContactPower,Utilization;
            public Sample(double sx,double sy,double angle,double fx,double fy,double torque,double power,double utilization)
            {LongitudinalSlip=sx;LateralSlip=sy;SlipAngle=angle;LongitudinalForce=fx;LateralForce=fy;
                ReactionTorque=torque;ContactPower=power;Utilization=utilization;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        // SI units; angular speed in rad/s, slip angle in radians.
        // surface=0 is frictionless; 1 is the nominal synthetic dry surface.
        public static Sample Evaluate(double forwardSpeed,double lateralSpeed,double angularSpeed,
            double normalLoad,double radius=RefinedUnsprungSuspension.Radius,double surface=1,double lateralStiffness=1)
        {
            if(!Finite(forwardSpeed)||!Finite(lateralSpeed)||!Finite(angularSpeed)||!Finite(normalLoad)||
                !Finite(radius)||!Finite(surface)||Math.Abs(forwardSpeed)>300||Math.Abs(lateralSpeed)>300||
                Math.Abs(angularSpeed)>2000||normalLoad<0||normalLoad>RefinedUnsprungSuspension.MaxTireForce||
                radius<.05||radius>1.5||surface<0||surface>2||!(lateralStiffness>=.5&&lateralStiffness<=1.5))
                throw new ArgumentException("Invalid tire operating point");
            double rim=radius*angularSpeed;
            // Shared nonzero speed reference avoids low-speed singularities
            // and keeps the signed force opposing contact slip in reverse.
            double scale=Math.Max(SpeedFloor,Math.Max(Math.Abs(forwardSpeed),Math.Abs(rim)));
            double sx=(rim-forwardSpeed)/scale,sy=lateralSpeed/scale;
            double angle=Math.Atan2(lateralSpeed,scale);
            if(normalLoad==0||surface==0)return new Sample(sx,sy,angle,0,0,0,0,0);
            double fx=normalLoad*LongitudinalGain*sx,fy=-normalLoad*LateralGain*lateralStiffness*sy;
            double capX=normalLoad*LongitudinalMu*surface,capY=normalLoad*LateralMu*surface;
            // One elliptical budget for both directions, not independent
            // axis clamps. Normalize before multiplying by load to avoid
            // dividing by underflowed caps at near-zero normal load.
            // Use robust normalization even for tiny positive surface values.
            double baseX=LongitudinalGain*sx/LongitudinalMu;
            double baseY=LateralGain*lateralStiffness*sy/LateralMu;
            double demand=Math.Sqrt(baseX*baseX+baseY*baseY);
            double utilization=0;
            if(demand>surface)
            {
                fx=capX*(baseX/demand);fy=-capY*(baseY/demand);utilization=1;
            }
            else utilization=demand/surface;
            double torque=-fx*radius;
            // Translational + wheel rotational contact power must be
            // dissipative on stationary ground, including driven slip.
            double power=fx*(forwardSpeed-rim)+fy*lateralSpeed;
            return new Sample(sx,sy,angle,fx,fy,torque,power,utilization);
        }
    }
}
