using System;

namespace VectorLab.Research
{
    // Deterministic procedural mono PCM; no external assets or audio thread state.
    public static class RefinedDrivingSound
    {
        public const int SampleRate=24000;
        public const double ReferenceRpm=2400;
        public enum Kind { Engine, Tire, Impact, Shift }
        private static double Unit(double x)=>double.IsNaN(x)||double.IsInfinity(x)?0:Math.Max(0,Math.Min(1,x));
        public static float EnginePitch(double rpm)=>(float)Math.Max(.25,Math.Min(3,
            double.IsNaN(rpm)||double.IsInfinity(rpm)?1:rpm/ReferenceRpm));
        public static float EngineGain(double torque,bool shifting)=>(float)(.13+.22*Unit(Math.Abs(torque)/750))*(shifting?.65f:1);
        public static float TireGain(double energyPerTick,double dt,double speed)
        {
            if(dt<=0||double.IsNaN(dt)||double.IsInfinity(dt))return 0;
            return (float)(.32*Math.Sqrt(Unit(energyPerTick/dt/18000))*Unit(Math.Abs(speed)/2));
        }
        public static float ImpactGain(double impulse)=>impulse<45?0:(float)(.8*Math.Sqrt(Unit(impulse/2400)));
        public static float[] Generate(Kind kind)
        {
            int length=kind==Kind.Engine||kind==Kind.Tire?SampleRate:
                kind==Kind.Impact?SampleRate*3/5:SampleRate/5;
            var pcm=new float[length];
            uint seed=0x83de12c9;
            double Noise()
            {
                unchecked{seed=1664525u*seed+1013904223u;}
                return (seed>>8)/8388607.5-1;
            }
            double filtered=0;
            for(int i=0;i<length;i++)
            {
                double t=(double)i/SampleRate,phase=2*Math.PI*80*t;
                double noise=Noise();filtered=.86*filtered+.14*noise;
                double sample;
                switch(kind)
                {
                    case Kind.Engine:
                        // Four-cylinder four-stroke, 80 firing events/s at 2400 RPM.
                        sample=.46*Math.Sin(phase)+.22*Math.Sin(phase*2+.3)+
                            .13*Math.Sin(phase*3+.9)+.07*Math.Sin(phase*4)+.04*Math.Sin(phase*.5);
                        break;
                    case Kind.Tire:
                        // Fade to zero at the loop seam; modulation repeats at 1 Hz.
                        sample=(.62*(noise-filtered)+.25*Math.Sin(2*Math.PI*770*t))*
                            Math.Min(1,Math.Min(i,length-1-i)/120.0)*(.85+.15*Math.Sin(2*Math.PI*7*t));
                        break;
                    case Kind.Impact:
                        sample=(.55*filtered+.32*Math.Sin(2*Math.PI*64*t)+.17*Math.Sin(2*Math.PI*173*t))*
                            Math.Exp(-9*t)*Math.Min(1,i/48.0)*Math.Min(1,(length-1-i)/120.0);
                        break;
                    case Kind.Shift:
                        sample=(.5*(noise-filtered)+.25*Math.Sin(2*Math.PI*220*t))*
                            Math.Exp(-24*t)*Math.Min(1,i/48.0)*Math.Min(1,(length-1-i)/120.0);
                        break;
                    default:throw new ArgumentOutOfRangeException(nameof(kind));
                }
                pcm[i]=(float)Math.Max(-1,Math.Min(1,sample));
            }
            return pcm;
        }
    }
}
