using System;

namespace VectorLab.Game.Menu
{
    // What the menus, the title and the loading screen sound like, computed once. Short
    // and soft: glass and air for the menus, a slow chord for the ways between scenes.
    public static class MenuSound
    {
        public const int Rate=48000;
        public const double LoopSeconds=6;
        // The first ones stand in the order of MenuCue.
        public enum Kind { Move, Change, Select, Open, Back, Tab, Refuse, Start, Title, Arrive, Loading }
        public static Kind Of(MenuCue cue)=>(Kind)(int)cue;
        private static double Length(Kind kind)=>kind==Kind.Move?.07:kind==Kind.Change?.10:kind==Kind.Select?.30:kind==Kind.Open?.34:kind==Kind.Back?.26:kind==Kind.Tab?.18:kind==Kind.Refuse?.24:kind==Kind.Start?1.5:kind==Kind.Title?3.2:kind==Kind.Arrive?2.4:LoopSeconds;
        public static float[] Create(Kind kind)
        {
            if(kind==Kind.Loading)return Loop();
            var data=new float[(int)(Rate*Length(kind))];uint seed=0x2b7e15u+(uint)kind*7919u;
            double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            // Struck glass: the tone, and a little of its octave that is gone sooner.
            void Ring(double at,double hertz,double fade,double gain,double rise=.002)
            {
                for(int i=(int)(at*Rate);i<data.Length;i++)
                {double t=i/(double)Rate-at,up=Math.Min(1,t/rise);data[i]+=(float)(gain*up*up*(3-2*up)*(Math.Sin(2*Math.PI*hertz*t)*Math.Exp(-fade*t)+.22*Math.Sin(4*Math.PI*hertz*t)*Math.Exp(-2.2*fade*t)));}
            }
            // Air between two pitches that swells and goes.
            void Air(double at,double low,double high,double rise,double fade,double gain)
            {
                double a=0,b=0,ka=1-Math.Exp(-2*Math.PI*high/Rate),kb=1-Math.Exp(-2*Math.PI*low/Rate);
                for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;a+=(Next()-a)*ka;b+=(a-b)*kb;data[i]+=(float)(gain*(a-b)*Math.Min(1,t/rise)*Math.Exp(-fade*Math.Max(0,t-rise)));}
            }
            // A low note that falls a little as it begins.
            void Deep(double at,double hertz,double fade,double gain)
            {double phase=0;for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;phase+=2*Math.PI*hertz*(1+.6*Math.Exp(-40*t))/Rate;data[i]+=(float)(gain*Math.Sin(phase)*Math.Exp(-fade*t)*Math.Min(1,t*400));}}
            switch(kind)
            {
                case Kind.Move:Ring(0,1174.7,95,.17);Air(0,2500,9000,.001,260,.10);break;
                case Kind.Change:Ring(0,880,62,.18);Ring(.018,1318.5,70,.10);break;
                case Kind.Select:Ring(0,587.3,20,.20);Ring(.055,880,16,.22);break;
                case Kind.Open:Air(0,500,4200,.07,24,.22);Ring(0,440,18,.14);Ring(.045,587.3,16,.14);Ring(.09,880,15,.13);break;
                case Kind.Back:Air(0,300,2400,.03,30,.14);Ring(0,659.3,24,.17);Ring(.05,440,19,.18);break;
                case Kind.Tab:Air(0,900,6500,.035,46,.26);Ring(.03,987.8,44,.13);break;
                case Kind.Refuse:Ring(0,196,20,.24,.004);Ring(0,207.7,20,.20,.004);Ring(.09,185,22,.20,.004);break;
                // The way is free: a deep note, and a chord that opens over it.
                case Kind.Start:Deep(0,73.4,4.5,.36);Air(0,250,3600,.28,5.5,.24);Ring(0,293.7,4,.13);Ring(.07,440,3.6,.13);Ring(.14,587.3,3.4,.12);Ring(.21,880,3.6,.10);break;
                // Swells out of nothing.
                case Kind.Title:Deep(.05,73.4,1.5,.26);foreach(var (hertz,gain) in new[]{(146.8,.12),(220.0,.11),(293.7,.09),(329.6,.06)})Ring(0,hertz,1.1,gain*2,1.1);Ring(1.1,880,2.4,.05,.02);Air(0,200,1800,1.2,1.8,.14);break;
                case Kind.Arrive:Ring(0,293.7,2.4,.12,.012);Ring(.09,440,2.2,.12,.012);Ring(.18,659.3,2.1,.10,.012);Ring(.27,880,2.3,.07,.012);break;
            }
            for(int i=0,n=Math.Min(data.Length/3,2400);i<n;i++)data[data.Length-1-i]*=i/(float)n;
            return data;
        }
        // Six seconds that join end to end: every part of it goes round a whole number of times.
        private static float[] Loop()
        {
            int n=(int)(Rate*LoopSeconds);var data=new float[n];
            double Whole(double hertz)=>Math.Round(hertz*LoopSeconds)/LoopSeconds;
            var tones=new[]{(Whole(73.4),.10,1,0.0),(Whole(110),.075,2,1.1),(Whole(146.8),.06,1,2.3),(Whole(220),.040,3,.6),(Whole(293.7),.024,2,4.0)};
            // Four quiet drops, each ringing on into the next round.
            var drops=new[]{(.4,880.0),(1.9,1174.7),(3.4,987.8),(4.9,1318.5)};
            for(int i=0;i<n;i++)
            {
                double t=i/(double)Rate,s=0;
                foreach(var (hertz,gain,turns,phase) in tones)s+=gain*(.62+.38*Math.Sin(2*Math.PI*turns*t/LoopSeconds+phase))*Math.Sin(2*Math.PI*hertz*t);
                foreach(var (at,hertz) in drops){double d=t-at;if(d<0)d+=LoopSeconds;s+=.030*Math.Min(1,d*120)*Math.Exp(-3.4*d)*Math.Sin(2*Math.PI*hertz*d);}
                data[i]=(float)s;
            }
            return data;
        }
    }
}
