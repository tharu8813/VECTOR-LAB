using System;

namespace VectorLab.Research
{
    // Single-slot render-frame to physics-tick handoff. Latest explicit
    // request wins if multiple key presses arrive before the next tick.
    public sealed class SpatialGearRequest
    {
        private int? pending;
        public void Request(int gear)
        {
            if(gear< -1||gear>6)throw new ArgumentOutOfRangeException(nameof(gear));
            pending=gear;
        }
        public int? Consume()
        {
            int? value=pending;pending=null;return value;
        }
        public void Clear()=>pending=null;
    }
}
