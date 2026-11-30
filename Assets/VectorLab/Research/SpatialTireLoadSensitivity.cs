using System;

namespace VectorLab.Research
{
    // Synthetic tire load sensitivity, not a fit to measured tire data.
    // Reduce coefficient as vertical load increases while keeping absolute
    // force capacity monotonic. Shared by tire, camber, ABS and TCS paths.
    public static class SpatialTireLoadSensitivity
    {
        public const double ReferenceLoad=3000,MinimumLoad=750,Exponent=.15;
        public const double MinFactor=.75,MaxFactor=1.2;
        public static double Factor(double load)
        {
            if(!(load>=0&&load<=RefinedUnsprungSuspension.MaxTireForce))
                throw new ArgumentException("Invalid vertical tire load");
            return Math.Max(MinFactor,Math.Min(MaxFactor,
                Math.Pow(Math.Max(load,MinimumLoad)/ReferenceLoad,-Exponent)));
        }
        public static double Surface(double load,double grip)
        {
            if(!(grip>=0&&grip<=2))throw new ArgumentException("Invalid tire grip");
            return Math.Min(2,grip*Factor(load));
        }
    }
}
