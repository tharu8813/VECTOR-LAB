using System;
using System.Globalization;

namespace VectorLab.Research
{
    // Explicit legacy axis/button profile, independent of Unity and PlayerPrefs.
    public sealed class SpatialGamepadProfile
    {
        public const int AxisCount=16,ButtonCount=20;
        public enum PedalMode { Positive, Negative, SignedPositive, SignedNegative }
        public int SteerAxis=0,ThrottleAxis=9,BrakeAxis=8,ClutchAxis=4;
        public int ReverseButton=1,StarterButton=3,UpButton=5,DownButton=4;
        public bool InvertSteer;
        public PedalMode ThrottleMode,BrakeMode,ClutchMode;
        public float PedalDeadzone=.05f,SteerDeadzone=.12f,SteerExponent=1f;
        public SpatialGamepadProfile Copy()=>(SpatialGamepadProfile)MemberwiseClone();
        private static bool Between(float x,float min,float max)=>x>=min&&x<=max;
        private static bool Distinct(int a,int b,int c,int d,int limit)=>
            a>=0&&a<limit&&b>=0&&b<limit&&c>=0&&c<limit&&d>=0&&d<limit&&
            a!=b&&a!=c&&a!=d&&b!=c&&b!=d&&c!=d;
        public bool Valid=>Distinct(SteerAxis,ThrottleAxis,BrakeAxis,ClutchAxis,AxisCount)&&
            Distinct(ReverseButton,StarterButton,UpButton,DownButton,ButtonCount)&&
            (int)ThrottleMode>=0&&(int)ThrottleMode<=3&&(int)BrakeMode>=0&&(int)BrakeMode<=3&&(int)ClutchMode>=0&&(int)ClutchMode<=3&&
            Between(PedalDeadzone,0,.4f)&&Between(SteerDeadzone,0,.4f)&&Between(SteerExponent,.5f,3f);
        public static bool ValidRaw(float raw)=>Between(raw,-1,1);
        public float Pedal(float raw,PedalMode mode)
        {
            if(!ValidRaw(raw))return 0;
            switch(mode)
            {
                case PedalMode.Negative:raw=-raw;break;
                case PedalMode.SignedPositive:raw=(raw+1)*.5f;break;
                case PedalMode.SignedNegative:raw=(1-raw)*.5f;break;
            }
            return SpatialAnalogInput.Pedal(raw,PedalDeadzone);
        }
        public float Steer(float raw)
        {
            if(!ValidRaw(raw))return 0;
            float value=SpatialAnalogInput.Steer(InvertSteer?-raw:raw,SteerDeadzone);
            return Math.Sign(value)*(float)Math.Pow(Math.Abs(value),SteerExponent);
        }
        public string Encode()=>FormattableString.Invariant($"1|{SteerAxis}|{ThrottleAxis}|{BrakeAxis}|{ClutchAxis}|{ReverseButton}|{StarterButton}|{UpButton}|{DownButton}|{(InvertSteer?1:0)}|{(int)ThrottleMode}|{(int)BrakeMode}|{(int)ClutchMode}|{PedalDeadzone:R}|{SteerDeadzone:R}|{SteerExponent:R}");
        public static bool TryDecode(string encoded,out SpatialGamepadProfile profile)
        {
            profile=new SpatialGamepadProfile();
            if(string.IsNullOrEmpty(encoded))return false;
            var fields=encoded.Split('|');
            if(fields.Length!=16||fields[0]!="1")return false;
            var numbers=new int[12];
            for(int i=0;i<numbers.Length;i++)
                if(!int.TryParse(fields[i+1],NumberStyles.Integer,CultureInfo.InvariantCulture,out numbers[i]))return false;
            if(numbers[8]!=0&&numbers[8]!=1)return false;
            var candidate=new SpatialGamepadProfile
            {
                SteerAxis=numbers[0],ThrottleAxis=numbers[1],BrakeAxis=numbers[2],ClutchAxis=numbers[3],
                ReverseButton=numbers[4],StarterButton=numbers[5],UpButton=numbers[6],DownButton=numbers[7],
                InvertSteer=numbers[8]==1,ThrottleMode=(PedalMode)numbers[9],BrakeMode=(PedalMode)numbers[10],ClutchMode=(PedalMode)numbers[11]
            };
            if(!float.TryParse(fields[13],NumberStyles.Float,CultureInfo.InvariantCulture,out candidate.PedalDeadzone)||
                !float.TryParse(fields[14],NumberStyles.Float,CultureInfo.InvariantCulture,out candidate.SteerDeadzone)||
                !float.TryParse(fields[15],NumberStyles.Float,CultureInfo.InvariantCulture,out candidate.SteerExponent)||!candidate.Valid)return false;
            profile=candidate;return true;
        }
    }
}
