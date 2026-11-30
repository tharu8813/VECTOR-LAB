using System;

namespace VectorLab.Research
{
    // Per-wheel synthetic ABS valve control; pressure is still bounded by
    // the circuit and vapor ceiling. The instantaneous impulse cap remains.
    public static class SpatialAbsValve
    {
        public const double Hysteresis=.015,DumpSeconds=.012;
        public enum Mode { Inactive,Apply,Hold,Dump }
        public readonly struct Result
        {
            public readonly Mode Valve;
            public readonly SpatialBrakePressure.Result Pressure;
            public Result(Mode valve,SpatialBrakePressure.Result pressure){Valve=valve;Pressure=pressure;}
        }
        public static Result Step(Mode previous,SpatialBrakePressure.State pressure,double demand,double ceiling,
            double vapor,double speed,double omega,double radius,double surface,bool contact,double dt)
        {
            if((uint)previous>3||double.IsNaN(speed)||double.IsInfinity(speed)||double.IsNaN(omega)||double.IsInfinity(omega)||
                !(radius>0)||double.IsInfinity(radius)||!(surface>=0&&surface<=2)||!(demand>=0&&demand<=ceiling))
                throw new ArgumentException("Invalid ABS valve point");
            Mode mode=Mode.Inactive;double target=demand;
            if(contact&&surface>0&&demand>0&&Math.Abs(speed)>=SpatialAbsController.FullControlSpeed)
            {
                double slip=1-Math.Sign(speed)*omega*radius/Math.Abs(speed);
                double desired=SpatialAbsController.TargetSlip(surface);
                if(slip>desired+Hysteresis||(previous==Mode.Dump&&slip>desired))
                {mode=Mode.Dump;target=0;}
                else if(slip>=desired-Hysteresis&&(previous==Mode.Dump||previous==Mode.Hold))
                {mode=Mode.Hold;target=Math.Min(demand,pressure.Fraction);}
                else mode=Mode.Apply;
            }
            return new Result(mode,SpatialBrakePressure.Step(pressure,target,ceiling,vapor,dt,
                mode==Mode.Dump?DumpSeconds:SpatialBrakePressure.ReleaseSeconds));
        }
    }
}
