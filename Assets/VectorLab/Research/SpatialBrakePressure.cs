using System;

namespace VectorLab.Research
{
    // Normalized effective caliper pressure (equivalent torque before rotor
    // fade/wear). A first-order response, not a fluid-volume/pump simulation.
    public static class SpatialBrakePressure
    {
        public const double ApplySeconds=.06,ReleaseSeconds=.035,VaporApplyMultiplier=4;
        public readonly struct State
        {
            public readonly double Fraction;
            public State(double fraction)
            {
                if(!(fraction>=0&&fraction<=1))throw new ArgumentException("Invalid caliper pressure");
                Fraction=fraction;
            }
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double Mean,Target;
            public Result(State stored,double mean,double target){Stored=stored;Mean=mean;Target=target;}
        }
        public static Result Step(State previous,double target,double ceiling,double vapor,double dt,double releaseSeconds=ReleaseSeconds)
        {
            if(!(ceiling>=0&&ceiling<=1)||!(target>=0&&target<=ceiling)||!(vapor>=0&&vapor<=1)||!(dt>0&&dt<=1)||!(releaseSeconds>=.001&&releaseSeconds<=1))
                throw new ArgumentException("Invalid pressure response point");
            // A severed/empty circuit cannot retain stored caliper pressure.
            double start=Math.Min(previous.Fraction,ceiling);
            double tau=target>start?ApplySeconds*(1+(VaporApplyMultiplier-1)*vapor):releaseSeconds;
            double x=dt/tau;
            double decay=Math.Exp(-x);
            // Exact mean over the mechanical slice, using a series at tiny x.
            double weight=x<1e-5?1-x*.5+x*x/6:(1-decay)/x;
            double next=target+(start-target)*decay;
            double mean=target+(start-target)*weight;
            return new Result(new State(Math.Max(0,Math.Min(ceiling,next))),Math.Max(0,Math.Min(ceiling,mean)),target);
        }
    }
}
