using System;

namespace VectorLab.Research
{
    // Research driver: power-over drift entry followed by closed-loop slip hold.
    // Produces ordinary driver inputs only. It applies no force, changes no
    // assist policy, and is not an override of player input.
    // The parking brake is deliberately unused: it removes forward speed, and
    // the drift assist allowance fades to zero as speed drops to 6 m/s.
    public sealed class SpatialPowerDrift
    {
        public enum Phase { Entry, Hold, Recover, Finished, Invalid }
        public const double EntryMinimumSpeed=8.5,EntryMaximumSpeed=14,HoldMinimumSpeed=5,EntryMaximumSeconds=3;
        public const double HoldStartDegrees=4,HoldLostDegrees=-2,DangerDegrees=35;
        public const double TargetSlipDegrees=16;
        // Front axle slip command relative to its own travel direction.
        public const double FrontSlipBase=3.6,FrontSlipGain=.32,FrontSlipRateGain=.183,FrontSlipLimit=12;
        public const double ThrottleBase=.73,ThrottleGain=.009,ThrottleRateGain=.0042,ThrottleMinimum=.05;
        public const double FrontAxleArm=1.3,YawTime=.029,SlipRateTime=.037;
        public const double RecoverySeconds=4,StableSlipDegrees=4,StableYaw=.35;
        private readonly int direction;
        private double elapsed,yawFilter,slipRate,previousSlip;
        private bool started;
        public Phase State { get; private set; }
        public double PhaseSeconds=>elapsed;
        // Positive when the tail runs wide of the requested turn.
        public double OutwardSlipDegrees { get; private set; }
        // turn: +1 right, -1 left.
        public SpatialPowerDrift(int turn)
        {
            if(turn!=1&&turn!=-1)throw new ArgumentException("Drift direction must be +1 or -1");
            direction=turn;
        }
        public void Reset()
        {State=Phase.Entry;elapsed=yawFilter=slipRate=previousSlip=OutwardSlipDegrees=0;started=false;}
        private void Enter(Phase phase){State=phase;elapsed=0;}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double low,double high)=>Math.Max(low,Math.Min(high,x));
        // Turn-relative travel direction of the front axle from the body axis.
        private double FrontTravelDegrees(double forward,double lateral)=>
            Math.Atan2(direction*lateral+FrontAxleArm*yawFilter,forward)*180/Math.PI;
        private static double Normalize(double degrees,double forward)=>
            Clamp(degrees/RefinedDrivingHandling.SteeringLimit((float)forward),-1,1);
        // Measurements come from the previous committed tick. hold=false ends
        // the drift through the same recovery path as a lost envelope.
        public RefinedSpatialDrivingSession.Input Step(double dt,double forward,double lateral,double yaw,bool healthy,bool hold=true)
        {
            if(!(dt>0&&dt<=.05))throw new ArgumentException("Invalid power drift timestep");
            if(State==Phase.Invalid||!healthy||!Finite(forward)||!Finite(lateral)||!Finite(yaw)||
                Math.Abs(forward)>300||Math.Abs(lateral)>300||Math.Abs(yaw)>20)
            {
                if(State!=Phase.Invalid)Enter(Phase.Invalid);
                return new RefinedSpatialDrivingSession.Input(brake:true);
            }
            double slip=-direction*Math.Atan2(lateral,forward)*180/Math.PI;
            if(!started)
            {
                started=true;previousSlip=slip;yawFilter=direction*yaw;
                if(forward<EntryMinimumSpeed||forward>EntryMaximumSpeed)Enter(Phase.Finished);
            }
            elapsed+=dt;
            yawFilter+=(direction*yaw-yawFilter)*(1-Math.Exp(-dt/YawTime));
            slipRate+=((slip-previousSlip)/dt-slipRate)*(1-Math.Exp(-dt/SlipRateTime));
            previousSlip=OutwardSlipDegrees=slip;
            if(State==Phase.Entry||State==Phase.Hold)
            {
                if(!hold||forward<HoldMinimumSpeed||Math.Abs(slip)>=DangerDegrees||
                    (State==Phase.Entry&&elapsed>EntryMaximumSeconds))Enter(Phase.Recover);
                else if(State==Phase.Entry&&slip>=HoldStartDegrees)Enter(Phase.Hold);
                else if(State==Phase.Hold&&slip<HoldLostDegrees)Enter(Phase.Entry);
            }
            if(State==Phase.Entry)return new RefinedSpatialDrivingSession.Input(1f,0f,0f,direction);
            if(State==Phase.Hold)
            {
                double error=TargetSlipDegrees-slip;
                double angle=FrontTravelDegrees(forward,lateral)+Clamp(FrontSlipBase+FrontSlipGain*error-FrontSlipRateGain*slipRate,-FrontSlipLimit,FrontSlipLimit);
                double steer=Normalize(angle,forward);
                double throttle=Clamp(ThrottleBase+ThrottleGain*error-ThrottleRateGain*slipRate,ThrottleMinimum,1);
                return new RefinedSpatialDrivingSession.Input((float)throttle,0f,0f,(float)(direction*steer));
            }
            if(State==Phase.Recover)
            {
                bool stable=Math.Abs(slip)<=StableSlipDegrees&&Math.Abs(yaw)<=StableYaw;
                if(stable||elapsed>=RecoverySeconds)Enter(Phase.Finished);
                else if(forward<=RefinedDrivingHandling.RecoveryMinimumSpeed)return default;
                else
                {
                    // Keep the front axle rolling along its own path, minus the
                    // slip-rate damping, so it stops feeding the rotation.
                    double angle=FrontTravelDegrees(forward,lateral)-Clamp(FrontSlipRateGain*slipRate,-FrontSlipLimit,FrontSlipLimit);
                    return new RefinedSpatialDrivingSession.Input(0f,0f,0f,(float)(direction*Normalize(angle,forward)));
                }
            }
            return default;
        }
    }
}
