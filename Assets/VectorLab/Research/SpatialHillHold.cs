using System;

namespace VectorLab.Research
{
    // Synthetic service-brake hold, not a mechanical parking pawl/cable.
    // Holds captured driver demand; never writes velocity or contact forces.
    public sealed class SpatialHillHold
    {
        public const double MinimumSlope=.035,ArmSpeed=.25,CancelSpeed=.6,MinimumPedal=.25,HoldSeconds=1.5,ReleaseSeconds=.35,ParkingTorque=900;
        public enum Phase { Off, Armed, Holding, Releasing }
        public Phase State { get; private set; }
        public double Remaining { get; private set; }
        public double Demand { get; private set; }
        private double captured;
        public void Reset(){State=Phase.Off;Remaining=Demand=captured=0;}
        public double Step(double dt,double speed,double slope,double brake,double drive,bool usable,bool parking)
        {
            if(!(dt>0&&dt<=1.0/60)||double.IsNaN(speed)||double.IsInfinity(speed)||
                !(slope>=-1&&slope<=1)||!(brake>=0&&brake<=1)||!(drive>=0&&drive<=1))
                throw new ArgumentException("Invalid hill hold input");
            if(!usable||parking||Math.Abs(slope)<MinimumSlope||Math.Abs(speed)>CancelSpeed)
            {Reset();return 0;}
            if(brake>0)
            {
                if(brake>=MinimumPedal&&Math.Abs(speed)<=ArmSpeed)
                {State=Phase.Armed;captured=brake;Remaining=HoldSeconds;Demand=0;}
                else Reset();
                return 0;
            }
            if(State==Phase.Armed)State=Phase.Holding;
            if(State==Phase.Holding)
            {
                if(drive>0) {State=Phase.Releasing;Remaining=Math.Min(Remaining,ReleaseSeconds);}
                else
                {
                    Remaining=Math.Max(0,Remaining-dt);
                    if(Remaining<=0){Reset();return 0;}
                    Demand=captured;return Demand;
                }
            }
            if(State==Phase.Releasing)
            {
                Remaining=Math.Max(0,Remaining-dt);
                if(Remaining<=0){Reset();return 0;}
                Demand=captured*Remaining/ReleaseSeconds;return Demand;
            }
            return 0;
        }
    }
}
