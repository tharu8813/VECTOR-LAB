using System;

namespace VectorLab.Research
{
    // Synthetic monotonic durability dose. Not a material fatigue or
    // service-life calibration. Damage reduces future torque generation
    // and friction capacity, not stored mechanical or thermal energy.
    public static class SpatialPowertrainWear
    {
        public const double EngineDamageStartC=125,EngineDamageFullC=180,EngineFullDoseSeconds=180;
        public const double ClutchDamageStartC=250,ClutchDamageFullC=450,ClutchFullDoseSeconds=120;
        public const double ClutchSlipEnergyBudget=15000000;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp01(double x)=>Math.Max(0,Math.Min(1,x));
        public readonly struct State
        {
            public readonly double EngineDamage,ClutchDamage;
            public State(double engineDamage,double clutchDamage)
            {
                if(!Finite(engineDamage)||engineDamage<0||engineDamage>1||
                    !Finite(clutchDamage)||clutchDamage<0||clutchDamage>1)
                    throw new ArgumentException("Invalid powertrain wear");
                EngineDamage=engineDamage;ClutchDamage=clutchDamage;
            }
            public double EngineFactor=>1-EngineDamage;
            public double ClutchFactor=>1-ClutchDamage;
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double EngineIncrement,ClutchIncrement,ClutchThermalDose,ClutchSlipDose;
            public Result(State stored,double engine,double clutch,double thermal,double slip)
            {Stored=stored;EngineIncrement=engine;ClutchIncrement=clutch;ClutchThermalDose=thermal;ClutchSlipDose=slip;}
        }
        private static double Severity(double temperature,double start,double full)=>
            Clamp01((temperature-start)/(full-start));
        public static Result Step(State previous,SpatialPowertrainThermal.Heat before,
            SpatialPowertrainThermal.Heat after,double clutchLoss,double dt)
        {
            if(!Finite(clutchLoss)||clutchLoss<0||!Finite(dt)||dt<=0||dt>1)
                throw new ArgumentException("Invalid wear operating point");
            // Trapezoidal exposure of committed thermal endpoints.
            double engine=.5*(Severity(before.EngineC,EngineDamageStartC,EngineDamageFullC)+
                Severity(after.EngineC,EngineDamageStartC,EngineDamageFullC))*dt/EngineFullDoseSeconds;
            double clutchSeverity=.5*(Severity(before.ClutchC,ClutchDamageStartC,ClutchDamageFullC)+
                Severity(after.ClutchC,ClutchDamageStartC,ClutchDamageFullC));
            double thermal=clutchSeverity*dt/ClutchFullDoseSeconds;
            double slip=clutchLoss/ClutchSlipEnergyBudget*(1+3*clutchSeverity);
            var next=new State(Clamp01(previous.EngineDamage+engine),Clamp01(previous.ClutchDamage+thermal+slip));
            return new Result(next,next.EngineDamage-previous.EngineDamage,next.ClutchDamage-previous.ClutchDamage,thermal,slip);
        }
    }
}
