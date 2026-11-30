using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Local road-relative roll approximation. No force, anti-roll moment,
    // road reconstruction or vehicle safety certification.
    public static class SpatialRscRoadFrame
    {
        public const double MinimumUp=.906307787,MinimumNormalAgreement=.990268069,MaximumBankRate=120;
        public enum Quality { NoSample, InsufficientSupport, ExcessSlope, InconsistentNormals, DegenerateFrame, Warming, RapidChange, Ready }
        public readonly struct Result
        {
            public readonly Quality State;
            public readonly double WorldRoll,RelativeRoll,Bank,BankRate,RelativeRate;
            public Result(Quality state,double world=0,double relative=0,double bank=0,double bankRate=0,double rate=0)
            {State=state;WorldRoll=world;RelativeRoll=relative;Bank=bank;BankRate=bankRate;RelativeRate=rate;}
            public bool Valid=>State==Quality.Ready;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public static double Wrap(double degrees)
        {
            if(!Finite(degrees))throw new ArgumentException("Invalid roll angle");
            degrees%=360;
            return degrees>180?degrees-360:degrees< -180?degrees+360:degrees;
        }
        public static Quality TryNormal(int mask,Vector3 a,Vector3 b,Vector3 c,Vector3 d,out Vector3 normal)
        {
            normal=Vector3.zero;
            if((mask&~15)!=0)throw new ArgumentException("Invalid support mask");
            // At least two independent wheel samples. Equal weighting avoids
            // moving the reference simply because load transfers sideways.
            int count=0;Vector3 sum=Vector3.zero;
            Vector3 At(int i)=>i==0?a:i==1?b:i==2?c:d;
            for(int i=0;i<4;i++)
            {
                if((mask&(1<<i))==0)continue;
                var n=At(i);
                if(!Finite(n)||Math.Abs(n.sqrMagnitude-1)>1e-4||n.y<MinimumUp)return Quality.ExcessSlope;
                for(int j=0;j<i;j++)
                    if((mask&(1<<j))!=0&&Vector3.Dot(n,At(j))<MinimumNormalAgreement)return Quality.InconsistentNormals;
                sum+=n;count++;
            }
            if(count<2)return Quality.InsufficientSupport;
            normal=sum.normalized;
            return Quality.Ready;
        }
        public static Result Estimate(RefinedSpatialSuspension.BodyAttitude attitude,Vector3 normal,double bodyRate,
            bool historyValid,double previousBank,double dt)
        {
            if(!Finite(normal)||!Finite(bodyRate)||!Finite(previousBank)||!Finite(dt)||dt<=0||dt>.01)
                return new Result(Quality.DegenerateFrame);
            double world=attitude.RollDegrees;
            if(!Finite(world)||!Finite(attitude.Right)||!Finite(attitude.Up))return new Result(Quality.DegenerateFrame);
            double right=Vector3.Dot(normal,attitude.Right),up=Vector3.Dot(normal,attitude.Up);
            if(right*right+up*up<.25)return new Result(Quality.DegenerateFrame);
            bool flat=normal.x==0&&normal.z==0&&normal.y==1;
            // Preserve exactly the pre-existing flat estimator's float roll.
            double relative=flat?world:Math.Atan2(right,up)*180/Math.PI;
            double bank=Wrap(world-relative);
            if(!historyValid&&!flat)return new Result(Quality.Warming,world,relative,bank);
            double bankRate=historyValid?Wrap(bank-previousBank)/dt:0;
            if(Math.Abs(bankRate)>MaximumBankRate)return new Result(Quality.RapidChange,world,relative,bank,bankRate);
            return new Result(Quality.Ready,world,relative,bank,bankRate,bodyRate-bankRate);
        }
    }
}
