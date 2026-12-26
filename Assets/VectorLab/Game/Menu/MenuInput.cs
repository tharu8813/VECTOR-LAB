using System;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    // One direction of the menu from a stick, a d-pad or held keys: once at
    // the start, then repeated while it is held.
    public sealed class MenuRepeat
    {
        public const float Threshold=.6f,Release=.4f,Delay=.4f,Interval=.1f;
        private int held;
        private float wait;
        // A pedal resting at one end or a stick still held must not move the menu.
        private bool armed;
        public void Reset(){held=0;wait=0;armed=false;}
        public int Step(float value,float dt)
        {
            if(float.IsNaN(value))value=0;
            float size=Math.Abs(value);
            if(size<Release){armed=true;held=0;return 0;}
            int direction=Math.Sign(value);
            if(!armed||(size<Threshold&&direction!=held))return 0;
            if(direction!=held){held=direction;wait=Delay;return direction;}
            wait-=dt;
            if(wait>0)return 0;
            wait=Interval;return direction;
        }
    }
    // Finds the axis the player moves while the menu waits for one.
    public static class PadAxisCapture
    {
        public readonly struct Result
        {
            public readonly int Axis;
            public readonly SpatialGamepadProfile.PedalMode Mode;
            public Result(int axis,SpatialGamepadProfile.PedalMode mode){Axis=axis;Mode=mode;}
            public bool Found=>Axis>=0;
        }
        public static readonly Result None=new Result(-1,SpatialGamepadProfile.PedalMode.Positive);
        public static Result Detect(float[] rest,float[] now)
        {
            int best=-1;float most=.6f;
            for(int i=0;i<Math.Min(rest.Length,now.Length);i++)
            {
                float moved=Math.Abs(now[i]-rest[i]);
                if(moved>most){most=moved;best=i;}
            }
            if(best<0)return None;
            if(rest[best]<-.7f)return new Result(best,SpatialGamepadProfile.PedalMode.SignedPositive);
            if(rest[best]>.7f)return new Result(best,SpatialGamepadProfile.PedalMode.SignedNegative);
            return new Result(best,now[best]>rest[best]?SpatialGamepadProfile.PedalMode.Positive:SpatialGamepadProfile.PedalMode.Negative);
        }
    }
    // Sensitivity acts on the player's input only, never on the car. At 1 the
    // input passes unchanged. The end of the stick is always full steering.
    public sealed class SteeringInput
    {
        private float keyed;
        public void Reset(){keyed=0;}
        public float Step(float input,bool keyboard,float sensitivity,float dt)
        {
            if(sensitivity==1)return input;
            if(!keyboard)
            {
                keyed=0;
                return Math.Sign(input)*(float)Math.Pow(Math.Abs(input),1/sensitivity);
            }
            // A key has no middle, so a lower value turns it in more slowly.
            float full=Math.Max(0,1-sensitivity);
            if(full==0||input==0||Math.Sign(input)!=Math.Sign(keyed)&&keyed!=0)keyed=0;
            if(full==0)return input;
            float step=dt/full;
            keyed=Math.Max(-1,Math.Min(1,keyed+Math.Sign(input)*step));
            return Math.Abs(keyed)>Math.Abs(input)?input:keyed;
        }
    }
    public static class DisplayChoice
    {
        public const int DefaultWidth=1280,DefaultHeight=720;
        // Size to ask Unity for. Full screen without a chosen size is the desktop's.
        public static void Resolve(GameSettings settings,int desktopWidth,int desktopHeight,out int width,out int height)
        {
            width=settings.Width;height=settings.Height;
            if(width>0&&height>0)return;
            bool desktop=settings.Fullscreen&&desktopWidth>0&&desktopHeight>0;
            width=desktop?desktopWidth:DefaultWidth;height=desktop?desktopHeight:DefaultHeight;
        }
    }
}
