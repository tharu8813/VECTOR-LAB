using System;

namespace VectorLab.Research
{
    // Steps, a car door and a fall, computed once from a fixed seed.
    public static class FootSound
    {
        public const int Rate=48000,Steps=4;
        public enum Kind { Hard, Soft, Door, Fall, Click, Bell, Paid, Tin, Hiss, Wrench }
        public static float[] Create(Kind kind,int variant)
        {
            double length=kind==Kind.Door?.38:kind==Kind.Fall?.5:kind==Kind.Click?.09:kind==Kind.Bell?1.6:kind==Kind.Paid?.42:kind==Kind.Tin?.45:kind==Kind.Hiss?.5:kind==Kind.Wrench?.62:.2;var data=new float[(int)(Rate*length)];uint seed=0x51f3a7u+(uint)kind*7919u+(uint)variant*104729u;
            double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            void Thud(double at,double hertz,double fade,double gain)
            {
                double phase=0;for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;phase+=2*Math.PI*hertz*(1+.8*Math.Exp(-60*t))/Rate;data[i]+=(float)(gain*Math.Sin(phase)*Math.Exp(-fade*t)*Math.Min(1,t*900));}
            }
            // Noise between two pitches that swells and fades.
            void Rub(double at,double low,double high,double rise,double fade,double gain)
            {
                double a=0,b=0,ka=1-Math.Exp(-2*Math.PI*high/Rate),kb=1-Math.Exp(-2*Math.PI*low/Rate);
                for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;a+=(Next()-a)*ka;b+=(a-b)*kb;data[i]+=(float)(gain*(a-b)*Math.Min(1,t/rise)*Math.Exp(-fade*t));}
            }
            // A tone that rings on.
            void Ring(double at,double hertz,double fade,double gain)
            {for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;data[i]+=(float)(gain*Math.Sin(2*Math.PI*hertz*t)*Math.Exp(-fade*t)*Math.Min(1,t*2500));}}
            double v=1+.09*Next();
            switch(kind)
            {
                // Heel, then the sole rolling down.
                case Kind.Hard:Thud(0,118*v,52,.30);Rub(0,500,3400*v,.001,95,.75);Rub(.045+.008*Next(),900,5200,.012,55,.20);break;
                case Kind.Soft:Thud(0,82*v,48,.26);Rub(0,300,1500*v,.012,34,.55);Rub(.03,1800,6500,.03,32,.22);break;
                case Kind.Door:Thud(0,74,20,.52);Thud(.004,163,34,.24);Rub(0,250,2600,.001,45,.62);Rub(.055,1400,5200,.001,120,.5);break;
                // A lever that snaps over.
                case Kind.Click:Thud(0,420*v,130,.35);Rub(0,1800,7500,.0004,170,.8);Thud(.022,290*v,120,.3);Rub(.022,1500,6000,.0004,190,.6);break;
                // Small brass bell over a door, struck a few times as it swings.
                case Kind.Bell:foreach(var (at,g) in new[]{(0.0,.5),(.13,.34),(.29,.22),(.47,.12)}){Ring(at,2210*v,4.6,.30*g);Ring(at,5320*v,7,.22*g);Ring(at,8890*v,11,.12*g);Rub(at,4000,14000,.0004,160,.35*g);}break;
                // The reader of cards.
                case Kind.Paid:for(int i=0;i<(int)(.30*Rate);i++){double t=i/(double)Rate;if(t>.11&&t<.17)continue;double h=t<.14?1975:2637,e=t<.14?t:t-.17;data[i]+=(float)(.34*Math.Tanh(1.6*Math.Sin(2*Math.PI*h*t))*Math.Min(1,e*600)*Math.Min(1,Math.Max(0,(t<.14?.11:.30)-t)*300));}break;
                // A tin that falls and rolls.
                case Kind.Tin:Thud(0,132,30,.42);foreach(var (at,g) in new[]{(0.0,1.0),(.075,.5),(.13,.3),(.165,.18)}){Ring(at,1480*v,46,.20*g);Ring(at,3370*v,58,.17*g);Rub(at,900,7000,.0006,70,.7*g);}break;
                case Kind.Hiss:Rub(0,1500,9000,.0005,240,1.1);Rub(.012,3500,15000,.004,13,.55);Ring(.0,2900*v,90,.2);break;
                // An air wrench: blows at even distances under a rush of air.
                case Kind.Wrench:Rub(0,1200,9000,.03,2.2,.30);for(int k=0;k<17;k++){double at=.02+k*.031;Thud(at,190*v,95,.22);Rub(at,1500,8000,.0004,210,.62);Ring(at,2650*v,120,.10);}break;
                default:Thud(0,64,15,.7);Rub(0,150,1100,.004,16,.9);Thud(.16,88,24,.35);Rub(.16,300,2600,.01,14,.45);break;
            }
            for(int i=0;i<200;i++)data[data.Length-1-i]*=i/200f;
            return data;
        }
        // The horn of another car, one second that joins end to end.
        public static float[] Horn()
        {
            var data=new float[Rate];for(int i=0;i<data.Length;i++)
            {
                double t=i/(double)Rate,s=0;for(int k=1;k<=7;k++)s+=(Math.Sin(2*Math.PI*415*k*t)+.92*Math.Sin(2*Math.PI*518*k*t+.7*k))*(k==1?.55:k==2?.62:k==3?.5:.42/(k-2));
                data[i]=(float)(.52*Math.Tanh(1.25*s));
            }
            return data;
        }
        // The motor of a petrol pump with the rush in the hose; two seconds that join end to end.
        public static float[] Pump()
        {
            var data=new float[Rate*2];uint seed=77;double a=0,b=0;double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            var rush=new double[data.Length+4800];for(int i=0;i<rush.Length;i++){a+=(Next()-a)*.16;b+=(a-b)*.03;rush[i]=a-b;}
            for(int i=0;i<data.Length;i++)
            {
                double t=i/(double)Rate,mix=i<4800?i/4800.0:1,noise=rush[i]*Math.Sqrt(mix)+(i<4800?rush[data.Length+i]*Math.Sqrt(1-mix):0);
                data[i]=(float)(.10*Math.Sin(2*Math.PI*59.5*t)+.13*Math.Sin(2*Math.PI*119*t+.6)+.05*Math.Sin(2*Math.PI*238*t)*(1+.4*Math.Sin(2*Math.PI*5*t))+.03*Math.Sin(2*Math.PI*357*t)+.42*noise);
            }
            return data;
        }
    }
}
