using System;

namespace VectorLab.Research
{
    // Steps, a car door and a fall, computed once from a fixed seed.
    public static class FootSound
    {
        public const int Rate=48000,Steps=4;
        public enum Kind { Hard, Soft, Door, Fall, Click }
        public static float[] Create(Kind kind,int variant)
        {
            double length=kind==Kind.Door?.38:kind==Kind.Fall?.5:kind==Kind.Click?.09:.2;var data=new float[(int)(Rate*length)];uint seed=0x51f3a7u+(uint)kind*7919u+(uint)variant*104729u;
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
            double v=1+.09*Next();
            switch(kind)
            {
                // Heel, then the sole rolling down.
                case Kind.Hard:Thud(0,118*v,52,.30);Rub(0,500,3400*v,.001,95,.75);Rub(.045+.008*Next(),900,5200,.012,55,.20);break;
                case Kind.Soft:Thud(0,82*v,48,.26);Rub(0,300,1500*v,.012,34,.55);Rub(.03,1800,6500,.03,32,.22);break;
                case Kind.Door:Thud(0,74,20,.52);Thud(.004,163,34,.24);Rub(0,250,2600,.001,45,.62);Rub(.055,1400,5200,.001,120,.5);break;
                // A lever that snaps over.
                case Kind.Click:Thud(0,420*v,130,.35);Rub(0,1800,7500,.0004,170,.8);Thud(.022,290*v,120,.3);Rub(.022,1500,6000,.0004,190,.6);break;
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
