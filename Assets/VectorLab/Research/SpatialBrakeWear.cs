using System;

namespace VectorLab.Research
{
    // Synthetic irreversible brake condition, distinct from reversible fade.
    // No extra mechanical work is consumed by these diagnostic state updates.
    public static class SpatialBrakeWear
    {
        public const double WearEnergy=30000000,HeatDamageStartC=650,HeatDamageEndC=1000,
            MaximumHeatDamageRate=.025,ImpactThreshold=500,FullDamageImpulse=2500;
        public readonly struct State
        {
            public readonly double Wear,HeatDamage,ImpactDamage;
            public State(double wear,double heatDamage,double impactDamage)
            {
                if(!(wear>=0&&wear<=1)||!(heatDamage>=0&&heatDamage<=1)||!(impactDamage>=0&&impactDamage<=1))
                    throw new ArgumentException("Invalid brake wear state");
                Wear=wear;HeatDamage=heatDamage;ImpactDamage=impactDamage;
            }
            public double Factor=>(1-.7*Wear)*(1-.6*HeatDamage)*(1-ImpactDamage);
        }
        public static double CollisionIncrement(double impulse)
        {
            if(!(impulse>=0)||double.IsInfinity(impulse))throw new ArgumentException("Invalid brake impact");
            return Math.Max(0,Math.Min(1,(impulse-ImpactThreshold)/(FullDamageImpulse-ImpactThreshold)));
        }
        public static State Step(State previous,double loss,double temperature,double impact,double dt)
        {
            if(!(loss>=0)||double.IsInfinity(loss)||!(temperature>=SpatialBrakeThermal.AmbientC)||double.IsInfinity(temperature)||
                !(impact>=0&&impact<=1)||!(dt>0&&dt<=1))throw new ArgumentException("Invalid brake wear operating point");
            double severity=Math.Max(0,Math.Min(1,(temperature-HeatDamageStartC)/(HeatDamageEndC-HeatDamageStartC)));
            return new State(Math.Min(1,previous.Wear+loss/WearEnergy*(1+2*severity)),
                Math.Min(1,previous.HeatDamage+MaximumHeatDamageRate*severity*dt),
                Math.Min(1,previous.ImpactDamage+impact));
        }
    }
}
