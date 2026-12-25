using System;

namespace VectorLab.Research
{
    // Predictive drive-torque ceiling for the current synthetic slip curve.
    // No engine dynamics, brake-based torque vectoring or hydraulic model.
    public static class SpatialTcsController
    {
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static double TargetSlip(double surface,double driftAllowance=0)
        {
            if(!Finite(surface)||surface<0||surface>2||!(driftAllowance>=0&&driftAllowance<=1))throw new ArgumentException("Invalid TCS surface");
            return Math.Max(.03,Math.Min(.18,RefinedTireFriction.LongitudinalMu*surface/RefinedTireFriction.LongitudinalGain))+.12*Math.Min(1,surface)*driftAllowance;
        }
        public const double LaunchFadeStart=1,LaunchFadeEnd=3;
        // The explicit drive/contact split needs sufficient relative velocity
        // to transfer a friction-limited impulse without crossing zero slip.
        // Compensate this numerical requirement at launch, fade it out as
        // the ordinary normalized-slip reference becomes well conditioned.
        public static double RimCeiling(double alignedSpeed,double radius,double inertia,
            double load,double surface,double dt,bool compensateLaunch=true,double driftAllowance=0,bool wholeFriction=false)
        {
            double target=TargetSlip(surface,driftAllowance);
            double aligned=Math.Max(0,alignedSpeed);
            double ceiling=Math.Max(aligned+target*RefinedTireFriction.SpeedFloor,aligned/(1-target));
            if(!compensateLaunch)return ceiling;
            double fade=Math.Max(0,Math.Min(1,(LaunchFadeEnd-aligned)/(LaunchFadeEnd-LaunchFadeStart)));
            double frictionImpulse=RefinedTireFriction.LongitudinalMu*surface*load*dt;
            double rollingInverse=1.0/RefinedUnsprungSuspension.WheelMass+radius*radius/inertia;
            ceiling+=fade*frictionImpulse*rollingInverse;
            // Between walking pace and about 8 m/s the slip reference alone is still smaller than what
            // one step needs to pass on the friction of the road: the engine is cut without any wheelspin.
            return wholeFriction?Math.Max(ceiling,aligned+frictionImpulse*rollingInverse):ceiling;
        }
        public static double Limit(double speed,double omega,double radius,double inertia,double requested,
            double load,double surface,double dt,bool compensateLaunch=true,double driftAllowance=0,bool wholeFriction=false)
        {
            if(!Finite(speed)||!Finite(omega)||!Finite(radius)||radius<=0||!Finite(inertia)||inertia<=0||
                !Finite(requested)||Math.Abs(requested)>RefinedWheelRotation.MaximumTorque||
                !Finite(load)||load<0||load>RefinedUnsprungSuspension.MaxTireForce||
                !Finite(surface)||surface<0||surface>2||!Finite(dt)||dt<=0||dt>1.0/480+1e-9||!(driftAllowance>=0&&driftAllowance<=1))
                throw new ArgumentException("Invalid TCS operating point");
            if(requested==0||load==0||surface==0)return 0;
            double direction=Math.Sign(requested),u=direction*speed;
            // Opposite travel uses the strict legacy limit; the normal
            // powertrain also prevents drive against existing motion.
            // A road car that sinks back a little on a slope still has to pull away.
            double rimLimit=RimCeiling(u,radius,inertia,load,surface,dt,compensateLaunch&&(u>=0||wholeFriction&&u>-LaunchFadeStart),requested>0&&speed>0?driftAllowance:0,wholeFriction);
            double room=(rimLimit/radius-direction*omega)*inertia/dt;
            return direction*Math.Min(Math.Abs(requested),Math.Max(0,room));
        }
    }
}
