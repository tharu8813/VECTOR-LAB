using System;

namespace VectorLab.Research
{
    // Synthetic pressure-dependent effective sphere/rolling arm and
    // compliant normal force. Not a deformable tire mesh or gas model.
    public static class SpatialTirePressureMechanics
    {
        public const double FlatRadiusFactor=.85,FlatStiffnessFactor=.55,FlatExtraRollingCoefficient=.06;
        public static float Radius(SpatialTirePressure.State state)=>
            RefinedUnsprungSuspension.Radius*(float)(1-(1-FlatRadiusFactor)*state.PressureLoss);
        public static float Rate(SpatialTirePressure.State state)=>
            RefinedUnsprungSuspension.TireRate*(float)(1-(1-FlatStiffnessFactor)*state.PressureLoss);
        public static float Damping(SpatialTirePressure.State state)=>
            RefinedUnsprungSuspension.TireDamping*(float)Math.Sqrt(1-(1-FlatStiffnessFactor)*state.PressureLoss);
        // Integral of the capped spring-only normal force. Damping is
        // deliberately excluded. This is a diagnostic contact potential.
        public static double ElasticEnergy(SpatialTirePressure.State state,double distance)
        {
            if(double.IsNaN(distance)||double.IsInfinity(distance))throw new ArgumentException("Invalid tire contact distance");
            double x=Math.Max(0,Radius(state)-distance),k=Rate(state);
            double cap=RefinedUnsprungSuspension.MaxTireForce,limit=cap/k;
            return x<=limit?.5*k*x*x: .5*k*limit*limit+cap*(x-limit);
        }
        public readonly struct Resistance
        {
            public readonly double Spin,AngularImpulse,Loss;
            public Resistance(double spin,double impulse,double loss){Spin=spin;AngularImpulse=impulse;Loss=loss;}
        }
        // Extra hysteresis torque due to deflation, not service braking.
        // No external linear force is added; subsequent tread coupling
        // transfers the resulting spin deficit to hub translation.
        public static Resistance Apply(SpatialTirePressure.State state,double spin,double load,double surface,double dt,double inertia)
        {
            if(double.IsNaN(spin)||double.IsInfinity(spin)||Math.Abs(spin)>2000||
                !(load>=0&&load<=RefinedUnsprungSuspension.MaxTireForce)||!(surface>=0&&surface<=2)||
                !(dt>0&&dt<=1.0/120)||!(inertia>0)||double.IsInfinity(inertia))
                throw new ArgumentException("Invalid rolling resistance operating point");
            double coefficient=Math.Min(FlatExtraRollingCoefficient*state.PressureLoss,RefinedTireFriction.LongitudinalMu*surface);
            double limit=coefficient*load*Radius(state)*dt;
            double j=-Math.Sign(spin)*Math.Min(limit,Math.Abs(spin)*inertia);
            double next=spin+j/inertia;
            if(j==0)return new Resistance(spin,0,0);
            if(Math.Sign(next)!=Math.Sign(spin))next=0;
            double loss=.5*inertia*(spin*spin-next*next);
            return new Resistance(next,j,Math.Max(0,loss));
        }
    }
}
