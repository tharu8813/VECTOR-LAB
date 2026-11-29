using System;

namespace VectorLab.Research
{
    // Shared, deterministic workload for timed and instrumented player runs.
    public static class SpatialBenchmarkPlan
    {
        public const int WarmupTicks=120;
        public const int TotalTicks=960;
        public readonly struct Phase
        {
            public readonly string Name;
            public readonly int Ticks;
            public readonly RefinedSpatialDrivingSession.Input Input;
            public Phase(string name,int ticks,RefinedSpatialDrivingSession.Input input)
            {Name=name;Ticks=ticks;Input=input;}
        }
        public static Phase[] CreatePhases()=>new[]{
            new Phase("launch",360,new RefinedSpatialDrivingSession.Input(gas:true)),
            new Phase("steer",240,new RefinedSpatialDrivingSession.Input(gas:true,steer:.6f)),
            new Phase("brake",240,new RefinedSpatialDrivingSession.Input(brake:true)),
            new Phase("reverse",120,new RefinedSpatialDrivingSession.Input(reverse:true))
        };

        // Nearest-rank percentile. Clone so that the original tick order survives.
        public static double Percentile(double[] samples,double p)
        {
            if(samples==null||samples.Length==0||double.IsNaN(p)||p<=0||p>1)
                throw new ArgumentException("Invalid benchmark percentile");
            var sorted=(double[])samples.Clone();
            foreach(double sample in sorted)
                if(double.IsNaN(sample)||double.IsInfinity(sample)||sample<0)
                    throw new ArgumentException("Invalid benchmark duration");
            Array.Sort(sorted);
            return sorted[(int)Math.Ceiling(sorted.Length*p)-1];
        }
    }
}
