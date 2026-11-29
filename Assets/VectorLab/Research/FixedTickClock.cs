using System;

namespace VectorLab.Research
{
    // Wall-clock scheduler only. No Unity time/input, solver or rendering
    // dependency. Physics continues to use its fixed 120 Hz float step.
    public sealed class FixedTickClock
    {
        public double TickSeconds { get; }
        public double PendingSeconds { get; private set; }
        // A tiny numerical guard for double accumulation at exact boundaries.
        private double Epsilon=>TickSeconds*1e-10;
        public bool HasTick=>PendingSeconds+Epsilon>=TickSeconds;
        // Fractional remainder for future interpolation. Backlog clamps to
        // current state; never extrapolate an uncomputed physics tick.
        public double Alpha=>Math.Min(1,PendingSeconds/TickSeconds);

        public FixedTickClock(int hz)
        {
            if(hz<=0)throw new ArgumentOutOfRangeException(nameof(hz));
            TickSeconds=1.0/hz;
        }

        // Returns dropped WALL time, not simulation time (research playback
        // may run slower). Leave any unconsumed ticks pending under CPU budget.
        public double Advance(double wallSeconds,double rate,int maxPendingTicks)
        {
            if(double.IsNaN(wallSeconds)||double.IsInfinity(wallSeconds)||wallSeconds<0||
                double.IsNaN(rate)||double.IsInfinity(rate)||rate<=0||rate>1||maxPendingTicks<1)
                throw new ArgumentException("Invalid fixed tick advance");
            double pending=PendingSeconds+wallSeconds*rate;
            if(double.IsInfinity(pending))throw new ArgumentException("Fixed tick backlog overflow");
            double cap=TickSeconds*maxPendingTicks;
            PendingSeconds=Math.Min(pending,cap);
            return Math.Max(0,pending-cap)/rate;
        }

        public void ConsumeTick()
        {
            if(!HasTick)throw new InvalidOperationException("No fixed tick available");
            PendingSeconds=Math.Max(0,PendingSeconds-TickSeconds);
        }

        public void Reset()=>PendingSeconds=0;
    }
}
