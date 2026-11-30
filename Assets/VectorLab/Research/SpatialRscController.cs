using System;

namespace VectorLab.Research
{
    // Synthetic, level-road roll-risk estimator. Positive roll = right side up.
    // Propulsion request limiter only; not a rollover prevention guarantee.
    public static class SpatialRscController
    {
        public const double MinimumSpeed=3,PredictionSeconds=.2,MinimumEngineFactor=.1;
        public const double RollStart=10,RollFull=25,TransferStart=.65,TransferFull=.95;
        public readonly struct Result
        {
            public readonly double RollDegrees,RollRateDegrees,LoadTransfer,PredictedRollDegrees,Risk;
            public Result(double roll,double rate,double transfer,double predicted,double risk)
            {RollDegrees=roll;RollRateDegrees=rate;LoadTransfer=transfer;PredictedRollDegrees=predicted;Risk=risk;}
            public double EngineFactor=>1-(1-MinimumEngineFactor)*Risk;
            public bool Active=>Risk>0;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp01(double x)=>Math.Max(0,Math.Min(1,x));
        public static Result Evaluate(double speed,double roll,double rate,double leftLoad,double rightLoad,double weight)
        {
            if(!Finite(speed)||!Finite(roll)||Math.Abs(roll)>180||!Finite(rate)||
                !Finite(leftLoad)||!Finite(rightLoad)||leftLoad<0||rightLoad<0||
                !Finite(weight)||weight<=0)throw new ArgumentException("Invalid RSC operating point");
            double total=leftLoad+rightLoad;
            if(!Finite(total)||speed<MinimumSpeed||total<.2*weight)return default;
            double transfer=(leftLoad-rightLoad)/total;
            double predicted=roll+Math.Max(-180,Math.Min(180,rate))*PredictionSeconds;
            double angle=Math.Max(Math.Abs(roll),Math.Abs(predicted));
            double rollRisk=Clamp01((angle-RollStart)/(RollFull-RollStart));
            // A lateral load spike alone (e.g. a bump) is insufficient.
            double sign=Math.Sign(Math.Abs(predicted)>Math.Abs(roll)?predicted:roll);
            double loadRisk=angle>=5?Clamp01((sign*transfer-TransferStart)/(TransferFull-TransferStart)):0;
            double risk=Math.Max(rollRisk,loadRisk)*Clamp01((speed-MinimumSpeed)/MinimumSpeed);
            return new Result(roll,rate,transfer,predicted,risk);
        }
    }
}
