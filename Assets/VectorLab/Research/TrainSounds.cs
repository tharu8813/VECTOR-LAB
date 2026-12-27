using System;

namespace VectorLab.Research
{
    // Single sounds of the underground: melodies, doors and air. What rolls and hums is TrainSynth.
    public static class TrainSounds
    {
        // Comes: the melody before a train; Opens and Shuts: the signals of the doors; Open and Shut: the doors themselves; Air: the brakes let go.
        public enum Noise { Comes, Bell, Warns, Open, Shut, Air }
        public const int Rate=44100;
        public static float[] Create(Noise what)
        {
            float seconds=what==Noise.Comes?5.2f:what==Noise.Bell?2.2f:what==Noise.Warns?2.1f:what==Noise.Air?1.9f:1.75f;var data=new float[(int)(Rate*seconds)];uint state=71u+(uint)what*977;
            float R(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/8388608f-1;}
            // A note with its overtones: how fast each dies away, and how hard it is struck.
            void Note(double at,double pitch,double last,double loud,double soft)
            {
                int from=(int)(at*Rate);for(int i=Math.Max(0,from);i<data.Length;i++)
                {double t=(i-from)/(double)Rate;if(t>last*3)break;double v=0;foreach(var (n,a,d) in new[]{(1.0,1.0,1.0),(2.0,.42,1.7),(3.01,.20,2.6),(4.02,.09,3.8),(5.43,.05,6.0)})v+=a*Math.Sin(2*Math.PI*pitch*n*t)*Math.Exp(-t*d*3.2/last);data[i]+=(float)(v*loud*(1-Math.Exp(-t/soft))*.5);}
            }
            // Noise through a filter that may glide, laid on with a shape over time.
            void Hiss(double at,double last,double loud,Func<double,double> pitch,double sharp,Func<double,double> shape)
            {
                double low=0,band=0;int from=(int)(at*Rate),n=(int)(last*Rate);for(int i=0;i<n&&from+i<data.Length;i++){double t=i/(double)n,f=2*Math.Sin(Math.PI*Math.Min(.22,pitch(t)/Rate));for(int k=0;k<2;k++){low+=f*.5*band;double high=R()-low-sharp*band;band+=f*.5*high;}data[from+i]+=(float)(band*loud*shape(t));}
            }
            // Something heavy that comes to a stop.
            void Thud(double at,double pitch,double loud,double ring)
            {
                double low=0;int from=(int)(at*Rate);for(int i=from;i<data.Length;i++){double t=(i-from)/(double)Rate;if(t>.5)break;low+=(R()-low)*.16;data[i]+=(float)(loud*(Math.Sin(2*Math.PI*pitch*t*(1-t*.6))*Math.Exp(-t*26)+low*1.5*Math.Exp(-t*55)+ring*(Math.Sin(2*Math.PI*1310*t)+.6*Math.Sin(2*Math.PI*2270*t))*Math.Exp(-t*48)));}
            }
            switch(what)
            {
                case Noise.Comes:
                {
                    // A tune of its own on the five notes of the old Korean scale.
                    double[] tune={0,2,4,7,9,7,12,9,7,4,2,7};double[] beat={0,1,2,3,4.5,5,6,7.5,8,9,10,11};for(int i=0;i<tune.Length;i++){double f=523.25*Math.Pow(2,tune[i]/12),at=.05+beat[i]*.29;Note(at,f,i==tune.Length-1?1.5:.62,.42,.004);if(i%3==0)Note(at,f*.5,.9,.20,.006);}break;
                }
                case Noise.Bell:for(int i=0;i<2;i++){Note(.02+i*.72,987.8,.55,.42,.002);Note(.34+i*.72,784,.75,.42,.002);}break;
                case Noise.Warns:for(int i=0;i<6;i++)Note(.02+i*.29,i%2==0?1318.5:1046.5,.22,.42,.0015);break;
                case Noise.Air:
                    // The valve opens with a snap, and what was in the brakes blows off.
                    Thud(0,120,.20,.10);Hiss(0,1.8,.95,t=>5200-2600*t,.9,t=>Math.Min(1,t*90)*Math.Exp(-t*3.6)*(1-t));Hiss(.02,1.5,.55,t=>1500-700*t,1.1,t=>Math.Exp(-t*4.6)*(1-t));break;
                case Noise.Open:case Noise.Shut:
                {
                    bool shut=what==Noise.Shut;double end=shut?1.16:1.02;
                    // Air into the cylinder, rollers on their rail, and at the end both leaves against their stops, never quite together.
                    Thud(.01,210,.16,.35);Hiss(.02,.42,.60,t=>3900-1500*t,.8,t=>Math.Min(1,t*40)*Math.Exp(-t*4.2)*(1-t));Hiss(.06,end-.04,.42,t=>520+500*Math.Sin(Math.PI*t),.9,t=>Math.Pow(Math.Sin(Math.PI*Math.Min(1,t)),.7));Hiss(.10,end-.10,.13,t=>2600,.35,t=>(.55+.45*Math.Sin(t*170))*Math.Sin(Math.PI*t));
                    Thud(end,shut?88:104,shut?.62:.44,.06);Thud(end+.045,shut?96:118,shut?.46:.30,.05);if(shut){Thud(end+.17,230,.20,.55);Hiss(end+.18,.34,.42,t=>4300-1700*t,.8,t=>Math.Exp(-t*5)*(1-t));}break;
                }
            }
            if(what==Noise.Comes||what==Noise.Bell||what==Noise.Warns)Echo(data,Rate,what==Noise.Comes?.34f:.14f);float peak=0;foreach(float v in data)peak=Math.Max(peak,Math.Abs(v));float gain=peak>.92f?.92f/peak:1;int tail=Rate/12;
            for(int i=0;i<data.Length;i++)data[i]*=gain*Math.Min(1,(data.Length-1-i)/(float)tail);return data;
        }
        // The hall of a station throws every sound back many times.
        public static void Echo(float[] data,int rate,float share)
        {
            double[] late={.0297,.0371,.0411,.0437,.0533};var sum=new float[data.Length];foreach(double s in late){int n=(int)(s*rate);var line=new float[n];double soft=0;double keep=Math.Pow(.001,s/1.5);for(int i=0;i<data.Length;i++){float o=line[i%n];soft+=(o-soft)*.42;line[i%n]=(float)(data[i]+soft*keep);sum[i]+=o;}}
            foreach(double s in new[]{.0051,.0017}){int n=(int)(s*rate);var line=new float[n];for(int i=0;i<sum.Length;i++){float o=line[i%n],v=sum[i]+o*.6f;line[i%n]=v;sum[i]=o-v*.6f;}}
            for(int i=0;i<data.Length;i++)data[i]=data[i]*(1-share*.4f)+sum[i]*share*.42f;
        }
    }
}
