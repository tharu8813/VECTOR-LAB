using System;

namespace VectorLab.Research
{
    // Synthetic, level-road roll-risk estimator. Positive roll = right side up.
    // Synthetic propulsion and optional service-brake request limiter; not a rollover prevention guarantee.
    public static class SpatialRscController
    {
        public const double MinimumSpeed=3,PredictionSeconds=.2,MinimumEngineFactor=.1;
        public const double RollStart=10,RollFull=25,TransferStart=.65,TransferFull=.95;
        public const double MaximumBrakeRequest=500,BrakeRiskStart=.25,MinimumSignedTransfer=.25;
        public readonly struct BrakeResult
        {
            public readonly int WheelMask,UnloadedMask;
            public readonly double Request;
            public BrakeResult(int mask,int unloaded,double request){WheelMask=mask;UnloadedMask=unloaded;Request=request;}
            public bool Active=>WheelMask!=0&&Request>0;
        }
        // At most one loaded front wheel, and only with coherent roll/load evidence.
        // Unloaded means low sampled normal force, not confirmed geometric lift.
        public const double BrakeRiskRelease=.18;
        public static BrakeResult SelectBrake(Result state,int supportedMask,int availableMask,bool hysteresis=false,int heldMask=0)
        {
            if((supportedMask&~15)!=0||(availableMask&~supportedMask)!=0)throw new ArgumentException("Invalid RSC support masks");
            int unloaded=15^supportedMask;
            if(state.Risk<=(hysteresis?BrakeRiskRelease:BrakeRiskStart))return new BrakeResult(0,unloaded,0);
            double sign=Math.Sign(Math.Abs(state.PredictedRollDegrees)>Math.Abs(state.RollDegrees)?state.PredictedRollDegrees:state.RollDegrees);
            double transfer=sign*state.LoadTransfer;
            if(sign==0||transfer<MinimumSignedTransfer)return new BrakeResult(0,unloaded,0);
            int target=sign>0?1:2,opposite=sign>0?10:5;
            if((availableMask&target)==0||(transfer<TransferStart&&(unloaded&opposite)==0)||
                (hysteresis&&heldMask!=target&&state.Risk<=BrakeRiskStart))
                return new BrakeResult(0,unloaded,0);
            double start=hysteresis?BrakeRiskRelease:BrakeRiskStart;
            return new BrakeResult(target,unloaded,MaximumBrakeRequest*Clamp01((state.Risk-start)/(1-start)));
        }
        public readonly struct BrakeRequest
        {
            public readonly int WheelMask;
            public readonly double Esc,Rsc;
            public BrakeRequest(int mask,double esc,double rsc){WheelMask=mask;Esc=esc;Rsc=rsc;}
        }
        // RSC priority on a different wheel; max (not sum) on the same wheel.
        public static BrakeRequest Coordinate(SpatialEscController.Result esc,BrakeResult rsc)
        {
            if(!rsc.Active)return new BrakeRequest(esc.WheelMask,esc.Request,0);
            double retained=esc.WheelMask==rsc.WheelMask?esc.Request:0;
            return new BrakeRequest(rsc.WheelMask,retained,Math.Max(0,rsc.Request-retained));
        }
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
