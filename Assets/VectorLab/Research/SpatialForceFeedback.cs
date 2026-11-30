using System;

namespace VectorLab.Research
{
    // Diagnostic steering-wheel torque estimate, not a hardware driver or a
    // reaction applied back to the simulated chassis. Positive = steer right.
    public sealed class SpatialForceFeedback
    {
        public const double MechanicalTrail=.025,PneumaticTrail=.045,SteeringRatio=15,
            MaximumTorque=3,MaxSlew=20,FilterSeconds=.04;
        private double filtered,previousLoadDifference;
        private bool initialized;
        public readonly struct Sample
        {
            public readonly double Aligning,Damping,Road,Target,Filtered;
            public Sample(double aligning,double damping,double road,double target,double filtered)
            {Aligning=aligning;Damping=damping;Road=road;Target=target;Filtered=filtered;}
            public double Preview(bool enabled,double gain)=>enabled&&Finite(gain)&&gain>=0&&gain<=1&&Finite(Filtered)?
                Clamp(Filtered,-MaximumTorque,MaximumTorque)*gain:0;
        }
        private static bool Finite(double v)=>!double.IsNaN(v)&&!double.IsInfinity(v);
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        // Approximate trail reduction at large slip, not a measured tire curve.
        public static double AligningImpulse(double lateralImpulse,double longitudinalSpeed,double lateralSpeed)
        {
            if(!Finite(lateralImpulse)||!Finite(longitudinalSpeed)||!Finite(lateralSpeed))return 0;
            double slip=Math.Atan2(Math.Abs(lateralSpeed),Math.Max(1,Math.Abs(longitudinalSpeed)));
            double trail=MechanicalTrail+PneumaticTrail/(1+Math.Pow(slip/.15,2));
            return -lateralImpulse*trail/SteeringRatio;
        }
        public void Reset(){filtered=previousLoadDifference=0;initialized=false;}
        // Inputs use committed front contact data and actual road-wheel angle rate.
        public Sample Step(double dt,double speed,double steeringRate,double aligningImpulse,
            double frontLeftLoad,double frontRightLoad,double frontLeftCurbImpulse,double frontRightCurbImpulse)
        {
            if(!Finite(dt)||dt<=0||dt>.1||!Finite(speed)||!Finite(steeringRate)||!Finite(aligningImpulse)||
                !Finite(frontLeftLoad)||!Finite(frontRightLoad)||frontLeftLoad<0||frontRightLoad<0||
                !Finite(frontLeftCurbImpulse)||!Finite(frontRightCurbImpulse)||frontLeftCurbImpulse<0||frontRightCurbImpulse<0)
            {Reset();return default;}
            double load=frontLeftLoad+frontRightLoad;
            if(!Finite(load)||load<1){Reset();return default;}
            double fade=Clamp(Math.Abs(speed)/2,0,1),contact=Clamp(load/2000,0,1);
            double aligning=Clamp(aligningImpulse/dt,-MaximumTorque,MaximumTorque)*fade;
            // Approximate steering column damping; no artificial centering spring.
            double damping=Clamp(-steeringRate*(Math.PI/180)*SteeringRatio*.04,-.75,.75)*contact;
            double difference=frontRightLoad-frontLeftLoad;
            double bump=initialized?(difference-previousLoadDifference)*.00015:0;
            previousLoadDifference=difference;initialized=true;
            // Side-specific curb kick and changing load imbalance, capped separately.
            double road=Clamp(bump+(frontRightCurbImpulse-frontLeftCurbImpulse)*.035,-.7,.7)*fade;
            double target=Clamp(aligning+damping+road,-MaximumTorque,MaximumTorque);
            double next=filtered+(target-filtered)*(1-Math.Exp(-dt/FilterSeconds));
            filtered+=Clamp(next-filtered,-MaxSlew*dt,MaxSlew*dt);
            return new Sample(aligning,damping,road,target,filtered);
        }
    }
}
