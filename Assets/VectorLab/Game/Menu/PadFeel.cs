using System;

namespace VectorLab.Game.Menu
{
    // How a thumb and a finger become steering and pedals. Acts on the player's
    // gamepad only: a wheel, the keyboard and the car itself stay as they are.
    public static class PadFeel
    {
        // Share of the curve that is flat in the middle, standing and on a fast road.
        public const float Parking=.30f,Fast=.62f,FastSpeed=28;
        // Fine around the middle, ever quicker outwards; the end of the stick is always full steering.
        public static float Steer(float input,float speed)
        {
            if(float.IsNaN(input))return 0;
            input=Math.Max(-1,Math.Min(1,input));
            float t=Math.Min(1,Math.Abs(speed)/FastSpeed),flat=Parking+(Fast-Parking)*t*(2-t);
            return input*(1-flat)+input*input*input*flat;
        }
        // The first half of a trigger is for creeping, following and easing off.
        public static float Gas(float input)=>Bend(input,.45f);
        public static float Brake(float input)=>Bend(input,.35f);
        private static float Bend(float input,float share)
        {
            if(float.IsNaN(input))return 0;
            input=Math.Max(0,Math.Min(1,input));return input*(1-share)+input*input*share;
        }
    }
    // The parking brake on one button: a switch while the car stands, and for as
    // long as it is held a handbrake while the car moves.
    public sealed class HandBrake
    {
        public const float Standing=1;
        // The button holds the brake now; it lets go together with it.
        public bool Pulled { get; private set; }
        public void Reset(){Pulled=false;}
        public bool Step(bool on,bool pressed,bool held,float speed)
        {
            if(Pulled)
            {
                if(held)return true;
                Pulled=false;return false;
            }
            if(!pressed)return on;
            if(on)return false;
            Pulled=Math.Abs(speed)>Standing;return true;
        }
    }
    // A menu round the right stick, open for as long as a shoulder button is held.
    // Letting go does what is aimed at; so does the confirm button, and stays open.
    public sealed class PadWheel
    {
        // A resting or slipping thumb chooses nothing, and one near a border does not flicker.
        public const float Aimed=.55f,Border=7;
        public bool Open { get; private set; }
        public int Pick { get; private set; }=-1;
        // Something new came under the stick in this step.
        public bool Moved { get; private set; }
        private bool spent,shut;
        // Where the stick already was on opening, from looking around: that is no choice yet.
        private int still=-1;
        public void Reset(){Open=false;Pick=still=-1;Moved=false;spent=false;shut=false;}
        // Stick: right and down are positive. The first slot is at the top, the others follow clockwise.
        public static int Slot(float x,float y,int count,int before=-1)
        {
            if(count<=0||float.IsNaN(x)||float.IsNaN(y)||x*x+y*y<Aimed*Aimed)return before<count?before:-1;
            double angle=Math.Atan2(x,-y)*180/Math.PI,wide=360.0/count;
            if(before>=0&&before<count)
            {
                double off=Math.Abs(Math.IEEERemainder(angle-before*wide,360));
                if(off<=wide*.5+Border)return before;
            }
            return (int)Math.Floor((angle+360+wide*.5)/wide)%count;
        }
        // Returns the slot to run in this step, or -1.
        public int Step(bool held,bool confirm,bool cancel,float x,float y,int count)
        {
            Moved=false;
            if(!held)
            {
                int run=Open&&!spent&&Pick<count?Pick:-1;
                Open=false;Pick=-1;spent=false;shut=false;return run;
            }
            // Closed by hand: only a new press opens it again.
            if(shut)return -1;
            if(!Open){Open=true;Pick=-1;spent=false;still=Slot(x,y,count);}
            if(cancel){Open=false;Pick=-1;shut=true;return -1;}
            int now=Slot(x,y,count,Pick);
            if(still>=0){if(Slot(x,y,count,still)==still&&x*x+y*y>=Aimed*Aimed)now=-1;else still=-1;}
            if(now!=Pick){Pick=now;Moved=now>=0;spent=false;}
            if(!confirm||Pick<0)return -1;
            spent=true;return Pick;
        }
    }
}
