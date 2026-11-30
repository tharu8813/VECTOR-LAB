using System;

namespace VectorLab.Research
{
    // Synthetic puncture risk from committed inelastic curb CCD impacts.
    // Pressure is normalized gauge pressure, not a thermodynamic gas model.
    // A default state is an undamaged, fully inflated tire.
    public static class SpatialTirePressure
    {
        public const double NominalKPa=230,ImpactThreshold=200,FullDamageImpulse=1200;
        public const double MaximumLeakRate=.8,FlatGrip=.45;
        public readonly struct State
        {
            public readonly double Damage,PressureLoss;
            public State(double damage,double pressureLoss)
            {
                if(!(damage>=0&&damage<=1)||!(pressureLoss>=0&&pressureLoss<=1))
                    throw new ArgumentException("Invalid tire pressure state");
                Damage=damage;PressureLoss=pressureLoss;
            }
            public double PressureRatio=>1-PressureLoss;
            public double GaugeKPa=>NominalKPa*PressureRatio;
            public double GripFactor=>FlatGrip+(1-FlatGrip)*PressureRatio;
            public bool Flat=>PressureRatio<=.05;
        }
        // One event at a time: routine small impulses never accumulate
        // as a puncture merely because the simulation runs for a long time.
        public static double ImpactDamage(double impulse)
        {
            if(!(impulse>=0)||double.IsInfinity(impulse))
                throw new ArgumentException("Invalid tire impact impulse");
            return Math.Max(0,Math.Min(1,(impulse-ImpactThreshold)/(FullDamageImpulse-ImpactThreshold)));
        }
        public static State Step(State previous,double damageIncrement,double dt)
        {
            if(!(damageIncrement>=0&&damageIncrement<=1)||!(dt>0&&dt<=1))
                throw new ArgumentException("Invalid tire pressure step");
            double damage=Math.Min(1,previous.Damage+damageIncrement);
            double pressure=previous.PressureRatio*Math.Exp(-MaximumLeakRate*damage*damage*dt);
            return new State(damage,Math.Max(previous.PressureLoss,Math.Min(1,1-pressure)));
        }
    }
}
