using System;

namespace VectorLab.Research
{
    // Lumped rotor/pad assembly, synthetic parameters. The committed service
    // brake work is the only heat source; tread slip and rolling resistance
    // remain in their own ledgers. Optional fluid transfer is recorded separately.
    public static class SpatialBrakeThermal
    {
        public const double AmbientC=20,HeatCapacity=4500,FadeStartC=350,FadeEndC=750,MinimumFactor=.4;
        public readonly struct State
        {
            public readonly double Heat;
            public State(double heat)
            {
                if(!(heat>=0)||double.IsInfinity(heat))throw new ArgumentException("Invalid brake heat");
                Heat=heat;
            }
            public double TemperatureC=>AmbientC+Heat/HeatCapacity;
            public double Factor=>1-(1-MinimumFactor)*Math.Max(0,Math.Min(1,(TemperatureC-FadeStartC)/(FadeEndC-FadeStartC)));
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double Input,Cooled,Residual,AppliedFactor,FluidTransfer;
            public Result(State stored,double input,double cooled,double residual,double applied,double fluidTransfer=0)
            {Stored=stored;Input=input;Cooled=cooled;Residual=residual;AppliedFactor=applied;FluidTransfer=fluidTransfer;}
            public Result WithFluidTransfer(State stored,double transfer)=>
                new Result(stored,Input,Cooled,Residual+(stored.Heat-Stored.Heat)+transfer,AppliedFactor,FluidTransfer+transfer);
        }
        public static Result Step(State previous,double brakeLoss,double speed,double dt)
        {
            if(!(brakeLoss>=0)||double.IsInfinity(brakeLoss)||!(speed>=0&&speed<=300)||!(dt>0&&dt<=1))
                throw new ArgumentException("Invalid brake thermal operating point");
            double hot=previous.Heat+brakeLoss;
            if(double.IsInfinity(hot))throw new ArgumentException("Brake heat overflow");
            double stored=hot*Math.Exp(-(20+4*Math.Min(speed,40))*dt/HeatCapacity);
            double cooled=hot-stored;
            return new Result(new State(stored),brakeLoss,cooled,(stored-previous.Heat)+cooled-brakeLoss,previous.Factor);
        }
    }
}
