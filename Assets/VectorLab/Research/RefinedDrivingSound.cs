using System;

namespace VectorLab.Research
{
    // Single sounds, computed once from a fixed seed; the running sounds are in DrivingSynth.
    public static class RefinedDrivingSound
    {
        public const int SampleRate=48000;
        public enum Kind { Knock, Crash, Crush, Shift, GlassCrack, GlassBreak, RelayOn, RelayOff, Lever, Ratchet, Wiper, Starter, Kerb }
        // Below this gain a hit is only a knock.
        public const float CrashGain=.34f;
        private static double Unit(double x)=>double.IsNaN(x)||double.IsInfinity(x)?0:Math.Max(0,Math.Min(1,x));
        public static float TireGain(double energyPerTick,double dt,double speed)
        {
            if(dt<=0||double.IsNaN(dt)||double.IsInfinity(dt))return 0;
            return (float)(.32*Math.Sqrt(Unit(energyPerTick/dt/18000))*Unit(Math.Abs(speed)/2));
        }
        public static float ImpactGain(double impulse)=>impulse<45?0:(float)(.8*Math.Sqrt(Unit(impulse/2400)));
        public static double Seconds(Kind kind)=>kind==Kind.Knock?.4:kind==Kind.Crash?1.3:kind==Kind.Crush?1.5:kind==Kind.Shift?.16:kind==Kind.GlassCrack?.35:kind==Kind.GlassBreak?1.4:
            kind==Kind.RelayOn||kind==Kind.RelayOff?.06:kind==Kind.Lever?.14:kind==Kind.Ratchet?.42:kind==Kind.Wiper?.55:kind==Kind.Kerb?.32:CarControls.CrankSeconds+.05;
        public static float[] Generate(Kind kind)
        {
            if(!Enum.IsDefined(typeof(Kind),kind))throw new ArgumentOutOfRangeException(nameof(kind));
            var mix=new double[(int)(SampleRate*Seconds(kind))];uint seed=0x83de12c9u+(uint)kind*7919u;
            double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/16777215.0;}
            double Between(double a,double b)=>a+(b-a)*Next();
            // One struck thing: a fading tone, with noise around it when rough.
            void Strike(double at,double hertz,double fade,double gain,double rough=0,double fall=0)
            {
                int first=(int)(at*SampleRate);double phase=Next()*6.28,low=0;
                for(int i=first;i<mix.Length;i++)
                {
                    double t=(i-first)/(double)SampleRate,envelope=Math.Exp(-fade*t)*Math.Min(1,t*1500);if(t>.004&&envelope<1e-4)break;
                    phase+=2*Math.PI*hertz*(1+fall*Math.Exp(-22*t))/SampleRate;
                    if(rough>0)low+=(Next()*2-1-low)*Math.Min(1,hertz*5/SampleRate);
                    mix[i]+=gain*envelope*((1-rough)*Math.Sin(phase)+rough*2.2*low*Math.Cos(phase*.5));
                }
            }
            void Wreck(int folds,double length,double deep,double ring)
            {
                Strike(0,deep,7.5,1.15,0,1.1);Strike(0,deep*2.3,14,.6,.3,.5);Strike(0,1500,55,.75,1);
                // Sheet metal folding: many short, dull cracks, fewer and fewer.
                for(int i=0;i<folds;i++)
                {
                    double at=length*Math.Pow(Next(),1.9),f=170*Math.Pow(16,Next());
                    Strike(at,f,Between(18,75),Between(.12,.5)*(1-.7*at/length),Between(.45,.95),.15);
                }
                foreach(double f in new[]{237.0,391,522,873,1290,1731,2480,3310})Strike(Between(0,.03),f*Between(.96,1.04),Between(5,13),ring*Between(.5,1)*Math.Sqrt(400/f));
                // Loose bits coming down.
                for(int i=0;i<12;i++)Strike(Between(.28,1.05),Between(900,5200),Between(28,80),Between(.02,.09),.25);
            }
            switch(kind)
            {
                case Kind.Knock:
                    Strike(0,92,17,1,0,.6);Strike(0,310,38,.5,.7);Strike(.002,1250,70,.3,.9);Strike(.02,640,32,.16,.4);break;
                case Kind.Crash:Wreck(46,.42,52,.15);break;
                case Kind.Crush:Wreck(80,.75,41,.11);break;
                case Kind.Shift:Strike(0,140,48,1,.2,.3);Strike(.004,620,90,.35,.6);Strike(.045,210,70,.4,.4);break;
                case Kind.GlassCrack:Strike(0,2900,130,1,.8);for(int i=0;i<9;i++)Strike(Between(0,.09),Between(2600,8200),Between(60,160),Between(.15,.5),.3);break;
                case Kind.GlassBreak:
                    Strike(0,1900,60,1,.95);Strike(0,5200,38,.8,.95);
                    for(int i=0;i<130;i++){double at=.95*Math.Pow(Next(),1.8);Strike(at,Between(2300,9800),Between(26,95),Between(.05,.34)*(1-.75*at),.06);}
                    break;
            }
            if(kind==Kind.RelayOn){Strike(0,3100,420,1,.35);Strike(.001,1250,260,.6,.3);}
            else if(kind==Kind.RelayOff){Strike(0,2300,420,1,.35);Strike(.001,930,260,.7,.3);}
            else if(kind==Kind.Lever){Strike(0,210,75,1,.4);Strike(.02,900,120,.5,.5);Strike(.055,170,70,.7,.4);}
            else if(kind==Kind.Ratchet)for(int i=0;i<9;i++){Strike(.035*i,1500+60*i,170,.7,.5);Strike(.035*i,420+18*i,120,.6,.5);}
            else if(kind==Kind.Wiper)
            {
                // Rubber wiping water, and the soft knock where it turns.
                double low=0,lower=0;
                for(int i=0;i<mix.Length;i++){double t=i/(double)mix.Length,x=Next()*2-1;low+=(x-low)*.16;lower+=(low-lower)*.02;mix[i]=(low-lower)*Math.Pow(Math.Sin(Math.PI*t),1.4)*1.6;}
                Strike(.47,115,60,.35,.3);
            }
            else if(kind==Kind.Starter)
            {
                double phase=0;
                for(int i=0;i<mix.Length;i++){double t=i/(double)SampleRate,beat=.5+.5*Math.Cos(2*Math.PI*t/.115);phase+=2*Math.PI*(430-90*beat)/SampleRate;
                    mix[i]=Math.Min(1,t*40)*(.30*Math.Sin(phase)+.16*Math.Sin(2*phase+.4)+.10*Math.Sin(5*phase))*(.6+.4*(1-beat));}
                for(double at=0;at<CarControls.CrankSeconds;at+=.115)Strike(at,95,30,.8,.6);
            }
            else if(kind==Kind.Kerb)
            {
                // A tyre slapping an edge: the wheel on its spring, the air inside the tyre, the rubber. No metal.
                Strike(0,62,19,1,.05,.5);Strike(.001,128,34,.5,.35,.2);Strike(0,212,46,.34,.45);Strike(0,560,95,.42,1);Strike(.055,84,30,.22,.3);
            }
            double peak=0;foreach(double v in mix)peak=Math.Max(peak,Math.Abs(v));
            var pcm=new float[mix.Length];
            for(int i=0;i<pcm.Length;i++)
            {
                // A little saturation glues the hit together; the end fades out.
                double v=Math.Tanh(1.9*mix[i]/peak)/Math.Tanh(1.9);
                pcm[i]=(float)(.95*v*Math.Min(1,(pcm.Length-1-i)/960.0));
            }
            return pcm;
        }
    }
}
