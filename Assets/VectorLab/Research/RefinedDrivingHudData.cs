using System;

namespace VectorLab.Research
{
    // Presentation-only values. Broken-beam fraction is not a vehicle health score.
    public readonly struct RefinedDrivingHudData
    {
        public readonly int SpeedKmh, Rpm, Broken, TotalBeams, Detached;
        public readonly string Gear;
        public readonly double RpmFraction, BrokenFraction, SteeringFraction, SimulationRate;
        public RefinedDrivingHudData(double speedMetresPerSecond,double rpm,int gear,int broken,int total,
            int detached,double steeringDegrees,double simulationRate)
        {
            SpeedKmh=(int)Math.Round(Clamp(Math.Abs(speedMetresPerSecond)*3.6,0,999));
            Rpm=(int)Math.Round(Clamp(rpm,0,99999));
            RpmFraction=Clamp(rpm/RefinedDrivingPowertrain.RedlineRpm,0,1);
            Gear=gear==-1?"R":gear>=1&&gear<=6?gear.ToString():"-";
            TotalBeams=Math.Max(0,total);Broken=Math.Max(0,Math.Min(TotalBeams,broken));
            Detached=Math.Max(0,detached);
            BrokenFraction=TotalBeams==0?0:(double)Broken/TotalBeams;
            SteeringFraction=Clamp(steeringDegrees/26,-1,1);
            SimulationRate=Clamp(simulationRate,0,10);
        }
        private static double Clamp(double x,double min,double max)
            =>double.IsNaN(x)||double.IsInfinity(x)?0:Math.Max(min,Math.Min(max,x));
    }
}
