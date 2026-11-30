using System;

namespace VectorLab.Research
{
    // Synthetic cable-actuated rear caliper sharing the service rotor/pad.
    // Cable damage is independent of hydraulic pressure and fluid vapor.
    public static class SpatialMechanicalParkingBrake
    {
        public const double NominalTorque=900,ImpactThreshold=500,FullImpactImpulse=2500;
        public readonly struct State
        {
            public readonly double CableDamage;
            public State(double damage)
            {
                if(!(damage>=0&&damage<=1))throw new ArgumentException("Invalid parking cable damage");
                CableDamage=damage;
            }
            public State Impact(double impulse)
            {
                if(!(impulse>=0)||double.IsInfinity(impulse))throw new ArgumentException("Invalid parking impact");
                return new State(Math.Min(1,CableDamage+Math.Max(0,Math.Min(1,(impulse-ImpactThreshold)/(FullImpactImpulse-ImpactThreshold)))));
            }
            public double Torque(double sharedCapacity,bool attached)
            {
                if(!(sharedCapacity>=0&&sharedCapacity<=1))throw new ArgumentException("Invalid parking capacity");
                return attached?NominalTorque*(1-CableDamage)*sharedCapacity:0;
            }
        }
        public static double AdditionalTorque(double service,double parking)
        {
            if(!(service>=0&&service<=RefinedWheelRotation.MaximumTorque)||!(parking>=0&&parking<=NominalTorque))
                throw new ArgumentException("Invalid combined brake request");
            return Math.Min(parking,RefinedWheelRotation.MaximumTorque-service);
        }
        public readonly struct Result
        {
            public readonly double Spin,Impulse,Loss;
            public Result(double spin,double impulse,double loss){Spin=spin;Impulse=impulse;Loss=loss;}
        }
        public static Result Apply(double spin,double inertia,double budget)
        {
            if(double.IsNaN(spin)||double.IsInfinity(spin)||!(inertia>0)||double.IsInfinity(inertia)||
                !(budget>=0)||double.IsInfinity(budget))throw new ArgumentException("Invalid parking impulse");
            double impulse=-Math.Sign(spin)*Math.Min(budget,Math.Abs(spin)*inertia);
            double next=spin+impulse/inertia;
            return new Result(next,impulse,Math.Max(0,.5*inertia*(spin*spin-next*next)));
        }
    }
}
