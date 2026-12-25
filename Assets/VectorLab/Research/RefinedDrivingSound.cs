using System;

namespace VectorLab.Research
{
    // Single sounds, computed once from a fixed seed; the running sounds are in DrivingSynth.
    public static class RefinedDrivingSound
    {
        public const int SampleRate=48000;
        public enum Kind { Knock, Crash, Crush, Shift, GlassCrack, GlassBreak, RelayOn, RelayOff, Lever, Ratchet, Wiper, Starter, Kerb,
            Reverse, SensorRear, SensorFront, Chime, Buckle, Notice, Alert, Collision, Welcome, Goodbye, Lock, Unlock }
        // Played by a small loudspeaker of the car: clean tones, no wreckage.
        public static bool Spoken(Kind kind)=>kind>=Kind.Reverse&&kind!=Kind.Buckle;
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
            kind==Kind.RelayOn||kind==Kind.RelayOff?.06:kind==Kind.Lever?.14:kind==Kind.Ratchet?.42:kind==Kind.Wiper?.62:kind==Kind.Kerb?.32:kind==Kind.Starter?CarControls.CrankSeconds+.05:
            kind==Kind.Reverse?.75:kind==Kind.SensorRear||kind==Kind.SensorFront?.085:kind==Kind.Chime?.85:kind==Kind.Buckle?.12:kind==Kind.Notice?.6:kind==Kind.Alert?.95:kind==Kind.Collision?.8:
            kind==Kind.Welcome?1.5:kind==Kind.Goodbye?1.2:kind==Kind.Lock?.16:.3;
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
                // Inside a car one hears the motor hum and the arm come to rest; the rubber on the wet glass is only a soft, dull rub.
                double a=0,b=0,c=0,hum=0;
                for(int i=0;i<mix.Length;i++)
                {
                    double t=i/(double)mix.Length,x=Next()*2-1,way=Math.Sin(Math.PI*Math.Min(1,t/.86));if(t>.86)way=0;
                    // Twice low-passed near 300 Hz: no hiss, nothing like bristles.
                    a+=(x-a)*.04;b+=(a-b)*.04;c+=(b-c)*.006;hum+=2*Math.PI*(58+34*way)/SampleRate;
                    mix[i]=(b-c)*1.5*way*way+way*(.10*Math.Sin(hum)+.05*Math.Sin(2*hum+.6)+.022*Math.Sin(5*hum));
                }
                Strike(.52,74,46,.30,.12);Strike(.524,168,70,.10,.3);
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
            // One bell-like or electronic tone: hertz, start, length, how fast it fades, its overtones.
            void Tone(double at,double hertz,double length,double gain,double fade,double second=0,double third=0)
            {
                int first=(int)(at*SampleRate),count=Math.Min(mix.Length-first,(int)(length*SampleRate));
                for(int i=0;i<count;i++)
                {
                    double t=i/(double)SampleRate,phase=2*Math.PI*hertz*t,edge=Math.Min(1,Math.Min(t/.004,(count-1-i)/(double)SampleRate/.008));
                    mix[first+i]+=gain*edge*Math.Exp(-fade*t)*(Math.Sin(phase)+second*Math.Exp(-fade*t)*Math.Sin(2*phase)+third*Math.Exp(-2*fade*t)*Math.Sin(3.01*phase));
                }
            }
            switch(kind)
            {
                // Down a fourth and soft: the gearbox is in reverse.
                case Kind.Reverse:Tone(0,1175,.5,1,7,.18,.08);Tone(.17,880,.57,.95,6,.18,.08);break;
                case Kind.SensorRear:Tone(0,1000,.08,1,0,.22,.1);break;
                case Kind.SensorFront:Tone(0,1580,.08,1,0,.18,.06);break;
                case Kind.Chime:Tone(0,784,.85,1,5.2,.3,.16);break;
                case Kind.Buckle:Strike(0,1750,190,1,.5);Strike(.012,620,120,.8,.5);Strike(.03,2600,260,.4,.5);break;
                case Kind.Notice:Tone(0,1047,.6,1,6,.22,.1);Tone(0,1319,.6,.45,7,.1);break;
                case Kind.Alert:for(int i=0;i<3;i++){Tone(.3*i,1319,.24,1,3,.3,.2);Tone(.3*i,1047,.24,.5,3,.2);}break;
                case Kind.Collision:for(int i=0;i<6;i++)Tone(.13*i,2093,.085,1,0,.35,.3);break;
                case Kind.Welcome:Tone(0,523,1.2,.7,3.4,.2,.08);Tone(.16,659,1.2,.75,3.2,.2,.08);Tone(.32,988,1.15,.9,3,.16,.06);break;
                case Kind.Goodbye:Tone(0,988,.9,.9,3.8,.16,.06);Tone(.18,659,1.0,.8,3.6,.2,.08);break;
                case Kind.Lock:Tone(0,2350,.07,1,0,.2);Strike(.05,240,70,.5,.5);break;
                case Kind.Unlock:Tone(0,2350,.06,1,0,.2);Tone(.13,2350,.06,1,0,.2);Strike(.02,240,70,.5,.5);break;
            }
            double peak=0;foreach(double v in mix)peak=Math.Max(peak,Math.Abs(v));
            var pcm=new float[mix.Length];
            for(int i=0;i<pcm.Length;i++)
            {
                // A little saturation glues the hit together; the end fades out.
                double v=Spoken(kind)?mix[i]/peak:Math.Tanh(1.9*mix[i]/peak)/Math.Tanh(1.9);
                pcm[i]=(float)(.95*v*Math.Min(1,(pcm.Length-1-i)/(Spoken(kind)?240.0:960)));
            }
            return pcm;
        }
    }
}
