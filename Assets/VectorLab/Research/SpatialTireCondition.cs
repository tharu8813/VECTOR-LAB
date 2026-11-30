using System;

namespace VectorLab.Research
{
    // Synthetic lumped tread thermal/wear model, not measured rubber data.
    // Only committed tire slip loss is apportioned to heat; brake/engine
    // losses and normal-contact energy are not counted again.
    public static class SpatialTireCondition
    {
        public const double AmbientC=20,HeatCapacity=12000,TireHeatFraction=.7,WearEnergy=20000000;
        private static bool Nonnegative(double x)=>x>=0&&!double.IsInfinity(x);
        public readonly struct State
        {
            public readonly double Heat,Wear;
            public State(double heat,double wear)
            {
                if(!Nonnegative(heat)||!(wear>=0&&wear<=1))throw new ArgumentException("Invalid tire condition");
                Heat=heat;Wear=wear;
            }
            public double TemperatureC=>AmbientC+Heat/HeatCapacity;
            public double GripFactor
            {
                get
                {
                    double t=TemperatureC;
                    double thermal=t<70?.85+.15*(t-AmbientC)/50:
                        t<=95?1:Math.Max(.6,1-.4*(t-95)/65);
                    return thermal*(1-.45*Wear);
                }
            }
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double TireHeat,RoadHeat,Cooled,ContactLoss,Residual;
            public Result(State stored,double tire,double road,double cooled,double loss,double residual)
            {Stored=stored;TireHeat=tire;RoadHeat=road;Cooled=cooled;ContactLoss=loss;Residual=residual;}
        }
        public static Result Step(State previous,double loss,double speed,double dt)
        {
            if(!Nonnegative(loss)||!(speed>=0&&speed<=300)||!(dt>0&&dt<=1))
                throw new ArgumentException("Invalid tire thermal operating point");
            double input=loss*TireHeatFraction,road=loss-input,hot=previous.Heat+input;
            if(!Nonnegative(hot))throw new ArgumentException("Tire heat overflow");
            double stored=hot*Math.Exp(-(18+3*Math.Min(speed,40))*dt/HeatCapacity);
            double cooled=hot-stored;
            // Capped cumulative abrasion; cooling does not heal wear.
            double severity=1+2*Math.Max(0,Math.Min(1,((AmbientC+hot/HeatCapacity)-95)/65));
            double wear=Math.Min(1,previous.Wear+loss/WearEnergy*severity);
            return new Result(new State(stored,wear),input,road,cooled,loss,
                (stored-previous.Heat)+cooled+road-loss);
        }
    }
}
