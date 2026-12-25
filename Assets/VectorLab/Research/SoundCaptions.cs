using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // Important sounds in words, for players who cannot hear them. Fed from the same blows and
    // slides as the sound itself, also while the sound is off.
    public sealed class SoundCaptions
    {
        public enum Sound { Kerb, Knock, Crash, Glass, Skid, Scrape, Fire }
        // Which wheel for a kerb; front, right, rear, left for a hit; -1 where it does not matter.
        public struct Line{public Sound Sound;public int Where;public double Until;public string Text=>"Caption."+Sound+(Where<0?"":"."+Where);}
        public const double ShownSeconds=2.2,HoldSeconds=.6;
        public const int Most=3;
        // Softer kerbs are part of the road.
        public const double KerbGain=.2;
        private readonly List<Line> lines=new List<Line>();
        private double now;
        public IReadOnlyList<Line> Shown=>lines;
        public void Clear(){lines.Clear();now=0;}
        public void Pass(double dt){now+=Math.Max(0,Math.Min(1,dt));lines.RemoveAll(x=>x.Until<=now);}
        public void Hear(Sound sound,int where=-1,double seconds=ShownSeconds)
        {
            for(int i=0;i<lines.Count;i++)
            {
                var x=lines[i];if(x.Sound!=sound)continue;
                // A second kerb with another wheel is another line; the same one only stays longer.
                if(x.Where!=where&&sound==Sound.Kerb)continue;
                x.Where=where;x.Until=Math.Max(x.Until,now+seconds);lines[i]=x;return;
            }
            // A crash says more than the knocks that go with it.
            if(sound==Sound.Crash)lines.RemoveAll(x=>x.Sound==Sound.Knock||x.Sound==Sound.Kerb);
            else if((sound==Sound.Knock||sound==Sound.Kerb)&&lines.Exists(x=>x.Sound==Sound.Crash))return;
            lines.Add(new Line{Sound=sound,Where=where,Until=now+seconds});while(lines.Count>Most)lines.RemoveAt(0);
        }
        // Quarter around the car a push came from, 0 front, 1 right, 2 rear, 3 left.
        public static int Quarter(double right,double ahead)=>Math.Abs(ahead)>=Math.Abs(right)?ahead>=0?0:2:right>0?1:3;
    }
}
