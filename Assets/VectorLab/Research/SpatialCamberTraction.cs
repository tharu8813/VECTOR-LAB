using System;

namespace VectorLab.Research
{
    // Passive, synthetic camber/slip coupling. Not a calibrated tire model:
    // no independent upright inertia, carcass deformation or rolling work
    // source. A lateral impulse may use available longitudinal slip loss,
    // but cannot add total contact energy.
    public static class SpatialCamberTraction
    {
        public const double LeanGain=.6,RollingSpeedScale=2;
        public readonly struct Impulses
        {
            public readonly double Longitudinal,Lateral;
            public Impulses(double longitudinal,double lateral)
            {Longitudinal=longitudinal;Lateral=lateral;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        public static Impulses Evaluate(double forward,double lateral,double slip,RefinedTireFriction.Sample baseline,
            double load,double surface,double lean,double dt,double inverseMass,double rollingInverse,double lateralStiffness=1)
        {
            if(!Finite(forward)||!Finite(lateral)||!Finite(slip)||!Finite(load)||!Finite(surface)||!Finite(lean)||
                !Finite(dt)||!Finite(inverseMass)||!Finite(rollingInverse)||load<0||
                load>RefinedUnsprungSuspension.MaxTireForce||surface<0||surface>2||
                Math.Abs(lean)>1.00001||dt<=0||dt>1.0/120||inverseMass<=0||rollingInverse<inverseMass)
                throw new ArgumentException("Invalid camber operating point");
            if(load==0||surface==0)return default;
            double jx=baseline.LongitudinalForce*dt,jy=baseline.LateralForce*dt;
            if(lean==0||forward==0)
                return new Impulses(Math.Sign(jx)*Math.Min(Math.Abs(jx),Math.Abs(slip)/rollingInverse),
                    Math.Sign(jy)*Math.Min(Math.Abs(jy),Math.Abs(lateral)/inverseMass));
            // Rebuild the combined demand before clipping to a single ellipse.
            double x=RefinedTireFriction.LongitudinalGain*baseline.LongitudinalSlip/RefinedTireFriction.LongitudinalMu;
            double y=(-RefinedTireFriction.LateralGain*lateralStiffness*baseline.LateralSlip+
                LeanGain*Clamp(lean,-1,1)*Math.Min(1,Math.Abs(forward)/RollingSpeedScale))/RefinedTireFriction.LateralMu;
            double norm=Math.Sqrt(x*x+y*y);
            double scale=norm>surface?surface/norm:1;
            jx=x*scale*load*RefinedTireFriction.LongitudinalMu*dt;
            jy=y*scale*load*RefinedTireFriction.LateralMu*dt;
            jx=Math.Sign(jx)*Math.Min(Math.Abs(jx),Math.Abs(slip)/rollingInverse);
            // Solve lateral*v + .5*inverseMass*lateralImpulse^2 <=
            // longitudinal slip dissipation. Clamp toward zero, so the
            // friction ellipse cannot grow and total loss stays nonnegative.
            double budget=Math.Max(0,jx*slip-.5*rollingInverse*jx*jx);
            double root=Math.Sqrt(lateral*lateral+2*inverseMass*budget);
            double lo=(-lateral-root)/inverseMass,hi=(-lateral+root)/inverseMass;
            jy=Clamp(jy,lo,hi);
            // When lateral force is dissipative, do not reverse the slip.
            if(jy*lateral<0)jy=Math.Sign(jy)*Math.Min(Math.Abs(jy),Math.Abs(lateral)/inverseMass);
            return new Impulses(jx,jy);
        }
    }
}
