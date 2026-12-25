using System;

namespace VectorLab.Research
{
    // Two hands on a steering wheel that turns further than they do. They go round with the rim they
    // hold; at the end of their reach they let go one after the other and take it again further back.
    // Degrees to the right, each from its own place at a quarter to three.
    public sealed class WheelHands
    {
        // How far a hand goes round, where it takes the wheel again, and how fast the wheel may run before it slips through.
        public const double Far=86,Again=58,Loose=720;
        private struct Hand { public double At,From,To,Way,Lasts;public bool Flies; }
        private Hand left,right;
        private double wheel,rate,still;
        private bool known;
        public double Left=>left.At;
        public double Right=>right.At;
        // 0 on the rim, 1 furthest from it.
        public double LeftOff=>Off(left);
        public double RightOff=>Off(right);
        private static double Off(Hand h)=>h.Flies?Math.Sin(Math.PI*h.Way):0;
        private static double Ease(double t)=>t*t*(3-2*t);
        public void Step(double dt,double now,bool rightAway=false)
        {
            if(!known){wheel=now;known=true;}if(dt<=0)return;
            double by=now-wheel;wheel=now;rate+=(by/dt-rate)*(1-Math.Exp(-dt/.05));double fast=Math.Abs(rate);
            still=fast<40?still+dt:0;
            Move(ref left,by,dt,fast);Move(ref right,by,dt,fast);
            // Busy with the lever: back at its own place before it returns.
            if(rightAway){right.Flies=false;right.At-=Math.Sign(right.At)*Math.Min(Math.Abs(right.At),300*dt);}
            if(left.Flies||right.Flies||rightAway)return;
            if(fast<Loose&&fast>25)
            {
                int way=Math.Sign(rate);double first=Math.Max(24,56-.05*fast);
                // The hand that pulls down goes first, the one that pushes over the top later.
                double pulls=(way>0?right.At:left.At)*way,pushes=(way>0?left.At:right.At)*way,lasts=Math.Max(.15,Math.Min(.32,70/fast));
                if(pulls>first&&pulls>=pushes-30){if(way>0)Go(ref right,-way*Again,lasts);else Go(ref left,-way*Again,lasts);}
                else if(pushes>first+22){if(way>0)Go(ref left,-way*Again,lasts);else Go(ref right,-way*Again,lasts);}
            }
            else if(still>.45&&Math.Max(Math.Abs(left.At),Math.Abs(right.At))>34)
            {
                if(Math.Abs(left.At)>Math.Abs(right.At))Go(ref left,0,.38);else Go(ref right,0,.38);still=.3;
            }
        }
        private static void Go(ref Hand h,double to,double lasts){h.Flies=true;h.Way=0;h.From=h.At;h.To=to;h.Lasts=lasts;}
        private static void Move(ref Hand h,double by,double dt,double fast)
        {
            if(h.Flies)
            {
                h.Way+=dt/h.Lasts;if(h.Way>=1){h.Flies=false;h.At=h.To;}else h.At=h.From+(h.To-h.From)*Ease(h.Way);return;
            }
            // A wheel that runs back by itself slips through the hands, which go to their places.
            if(fast>Loose)h.At-=h.At*(1-Math.Exp(-dt/.09));else h.At+=by;
            h.At=Math.Max(-Far,Math.Min(Far,h.At));
        }
    }
}
