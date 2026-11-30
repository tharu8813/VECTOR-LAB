using System;
using System.Globalization;

namespace VectorLab.Research
{
    // Disabled is the legacy uncalibrated path. Capture order is physical:
    // released/full for pedals, left/center/right for steering.
    public readonly struct SpatialAxisCalibration
    {
        public readonly bool Enabled;
        public readonly float Start,Center,End;
        public SpatialAxisCalibration(float start,float center,float end)
        {Enabled=true;Start=start;Center=center;End=end;}
        private static bool Raw(float value)=>value>=-1&&value<=1;
        public bool Valid(bool steering)
        {
            if(!Enabled)return true;
            if(!Raw(Start)||!Raw(Center)||!Raw(End))return false;
            if(!steering)return Center==Start&&Math.Abs(End-Start)>=.15f;
            return Math.Abs(Center-Start)>=.1f&&Math.Abs(End-Center)>=.1f&&
                (Center-Start)*(End-Center)>0;
        }
        public float Normalize(float raw,bool steering)
        {
            if(!Enabled||!Valid(steering)||!Raw(raw))return 0;
            if(!steering)return Math.Max(0,Math.Min(1,(raw-Start)/(End-Start)));
            float direction=Math.Sign(End-Start);
            float delta=(raw-Center)*direction;
            float range=delta<0?Math.Abs(Center-Start):Math.Abs(End-Center);
            return Math.Max(-1,Math.Min(1,delta/range));
        }
        public string Encode()=>Enabled?FormattableString.Invariant($"{Start:R},{Center:R},{End:R}"):"-";
        public static bool TryDecode(string encoded,bool steering,out SpatialAxisCalibration value)
        {
            value=default;
            if(encoded=="-")return true;
            var parts=encoded.Split(',');
            if(parts.Length!=3)return false;
            var numbers=new float[3];
            for(int i=0;i<3;i++)
                if(!float.TryParse(parts[i],NumberStyles.Float,CultureInfo.InvariantCulture,out numbers[i]))return false;
            var candidate=new SpatialAxisCalibration(numbers[0],numbers[1],numbers[2]);
            if(!candidate.Valid(steering))return false;
            value=candidate;return true;
        }
    }
}
