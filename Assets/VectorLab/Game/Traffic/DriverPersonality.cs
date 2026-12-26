namespace VectorLab.Game.Traffic
{
    public sealed class DriverPersonality
    {
        public double SpeedFactor=1;          // wanted speed / speed limit
        public double TimeGap=1.3;            // s, IDM headway
        public double StandstillGap=2.2;      // m, bumper to bumper
        public double Acceleration=1.7;       // m/s2
        public double Braking=2;              // m/s2, comfortable
        public double LateralAcceleration=2.3;// m/s2 accepted in curves
        public double Reaction=.3;            // s, for ordinary following
        public double Politeness=.3;          // MOBIL weight of other drivers
        public double CrossingMargin=1.8;     // s kept free when crossing a stream

        // haste 0 is a careful driver, 1 is a hurried one.
        public static DriverPersonality Random(TrafficRandom random)
        {
            double haste=random.Next();
            double Mix(double careful,double hurried)=>careful+(hurried-careful)*TrafficMath.Clamp(haste+random.Range(-.15,.15),0,1);
            return new DriverPersonality
            {
                SpeedFactor=Mix(.82,1.12),TimeGap=Mix(1.8,1),StandstillGap=Mix(2.8,1.8),Acceleration=Mix(1.3,2.3),
                Braking=Mix(1.7,2.5),LateralAcceleration=Mix(1.7,2.9),Reaction=random.Range(.2,.5),
                Politeness=Mix(.5,.1),CrossingMargin=Mix(2.6,1.3)
            };
        }
        // An alert driver reacts to danger faster than to ordinary traffic.
        public double EmergencyReaction=>.1+.2*Reaction;
    }
}
