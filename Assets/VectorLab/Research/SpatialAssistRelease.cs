using System;

namespace VectorLab.Research
{
    // Fast attack, delayed and rate-limited release. Does not hold an
    // invalid sensor or a previous propulsion command across a bypass.
    public struct SpatialAssistRelease
    {
        public const double HoldSeconds=.06,RecoveryPerSecond=2;
        private double reduction,hold;
        public double Factor=>1-reduction;
        public double HoldRemaining=>hold;
        public void Reset(){reduction=hold=0;}
        public double Step(double target,bool valid,double dt)
        {
            if(double.IsNaN(target)||double.IsInfinity(target)||target<0||target>1||
                double.IsNaN(dt)||double.IsInfinity(dt)||dt<=0||dt>1.0/120+1e-8)
                throw new ArgumentException("Invalid assist release input");
            if(!valid){Reset();return 1;}
            double desired=1-target;
            if(desired>reduction){reduction=desired;hold=HoldSeconds;}
            else if(desired==reduction)
            {
                // Full settled release does not accumulate a future hold.
                hold=desired>0?HoldSeconds:0;
            }
            else
            {
                double active=Math.Max(0,dt-hold);
                hold=Math.Max(0,hold-dt);
                reduction=Math.Max(desired,reduction-RecoveryPerSecond*active);
            }
            return Factor;
        }
    }
}
