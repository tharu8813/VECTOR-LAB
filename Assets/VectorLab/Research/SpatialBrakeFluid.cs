using System;

namespace VectorLab.Research
{
    // Effective fixed-capacity fluid node per diagonal circuit, with a
    // synthetic latent-heat plateau. Leakage affects conduction and brake
    // capacity, not node mass. Not a pressure-dependent fluid phase solver.
    public static class SpatialBrakeFluid
    {
        public const double HeatCapacity=1000,BoilingC=180,LatentEnergy=60000,
            BoilEnergy=(BoilingC-SpatialBrakeThermal.AmbientC)*HeatCapacity,
            Conductance=18,MinimumFactor=.1;
        public readonly struct State
        {
            public readonly double Heat;
            public State(double heat)
            {
                if(!(heat>=0)||double.IsInfinity(heat))throw new ArgumentException("Invalid brake fluid enthalpy");
                Heat=heat;
            }
            public double TemperatureC=>Heat<BoilEnergy?SpatialBrakeThermal.AmbientC+Heat/HeatCapacity:
                Heat<=BoilEnergy+LatentEnergy?BoilingC:BoilingC+(Heat-BoilEnergy-LatentEnergy)/HeatCapacity;
            public double VaporFraction=>Math.Max(0,Math.Min(1,(Heat-BoilEnergy)/LatentEnergy));
            public double Factor=>1-(1-MinimumFactor)*VaporFraction;
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly SpatialBrakeThermal.State First,Second;
            public readonly double FirstTransfer,SecondTransfer,Cooled,Residual;
            public Result(State stored,SpatialBrakeThermal.State first,SpatialBrakeThermal.State second,double q1,double q2,double cooled,double residual)
            {Stored=stored;First=first;Second=second;FirstTransfer=q1;SecondTransfer=q2;Cooled=cooled;Residual=residual;}
        }
        // Simultaneous two-rotor conduction avoids order-dependent heating of
        // diagonal circuits. dt <= 1 and conductance well below the combined
        // sensible-heat stability limit; the latent plateau only reduces slope.
        public static Result Step(State previous,SpatialBrakeThermal.State first,SpatialBrakeThermal.State second,double fill,double speed,double dt)
        {
            if(!(fill>=0&&fill<=1)||!(speed>=0&&speed<=300)||!(dt>0&&dt<=1))
                throw new ArgumentException("Invalid fluid thermal point");
            double scale=Conductance*fill*dt;
            double q1=scale*(first.TemperatureC-previous.TemperatureC);
            double q2=scale*(second.TemperatureC-previous.TemperatureC);
            q1=Math.Min(first.Heat,q1);q2=Math.Min(second.Heat,q2);
            double outgoing=-Math.Min(0,q1)-Math.Min(0,q2);
            if(outgoing>previous.Heat)
            {
                double limit=previous.Heat/outgoing;
                if(q1<0)q1*=limit;if(q2<0)q2*=limit;
            }
            double hot=previous.Heat+q1+q2;
            if(!(hot>=0)||double.IsInfinity(hot))throw new ArgumentException("Fluid heat overflow");
            var mixed=new State(hot);
            double cooled=Math.Min(hot,(8+Math.Min(speed,40))*(mixed.TemperatureC-SpatialBrakeThermal.AmbientC)*dt);
            var stored=new State(hot-cooled);
            var a=new SpatialBrakeThermal.State(first.Heat-q1);var b=new SpatialBrakeThermal.State(second.Heat-q2);
            return new Result(stored,a,b,q1,q2,cooled,
                (a.Heat-first.Heat)+(b.Heat-second.Heat)+(stored.Heat-previous.Heat)+cooled);
        }
    }
}
