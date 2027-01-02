using System;

namespace VectorLab.Research
{
    // Single sounds of the underground: melodies, doors and air. What rolls and hums is TrainSynth.
    public static class TrainSounds
    {
        // Comes: the melody before a train; Opens and Shuts: the signals of the doors; Open and Shut: the doors themselves; Air: the brakes let go;
        // ScreenOpen and ScreenShut: the glass doors along the platform; Gate and Refused: a card at the gates; Jolt: the couplings draw tight;
        // Launch: traction powers up as it leaves; Stop: the brakes bite, the car settles and its air dumps as it arrives.
        public enum Noise { Comes, Bell, Warns, Open, Shut, Air, ScreenOpen, ScreenShut, Gate, Refused, Jolt, Launch, Stop }
        public const int Rate=44100;
        public static float[] Create(Noise what)
        {
            float seconds=what==Noise.Comes?5.2f:what==Noise.Bell?2.2f:what==Noise.Warns?2.1f:what==Noise.Air?1.9f:what==Noise.ScreenOpen?2.3f:what==Noise.ScreenShut?2.9f:what==Noise.Gate?.75f:what==Noise.Refused?1.1f:what==Noise.Jolt?1.0f:what==Noise.Launch?2.7f:what==Noise.Stop?2.5f:1.75f;var data=new float[(int)(Rate*seconds)];uint state=71u+(uint)what*977;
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
            // The plain beep of a small buzzer, and an electric motor that runs up, pulls and runs down.
            void Beep(double at,double pitch,double last,double loud){int from=(int)(at*Rate),n=(int)(last*Rate);for(int i=0;i<n&&from+i<data.Length;i++){double t=i/(double)Rate,edge=Math.Min(1,Math.Min(t,last-t)/.004);data[from+i]+=(float)(loud*edge*(Math.Sin(2*Math.PI*pitch*t)+.30*Math.Sin(6*Math.PI*pitch*t)+.10*Math.Sin(10*Math.PI*pitch*t)));}}
            void Motor(double at,double last,double pitch,double loud){int from=(int)(at*Rate),n=(int)(last*Rate);double turn=0;for(int i=0;i<n&&from+i<data.Length;i++){double t=i/(double)n,run=Math.Pow(Math.Sin(Math.PI*Math.Min(1,Math.Max(0,t))),.45);turn+=pitch*(.35+.65*run)/Rate;data[from+i]+=(float)(loud*run*(Math.Sin(2*Math.PI*turn)+.5*Math.Sin(4*Math.PI*turn)+.25*Math.Sin(2*Math.PI*turn*3.02)+.35*R()*(.6+.4*Math.Sin(2*Math.PI*turn*.25))));}}
            switch(what)
            {
                case Noise.ScreenOpen:Beep(.02,1975,.10,.16);Beep(.17,2637,.16,.16);Thud(.30,190,.16,.30);Motor(.32,1.15,310,.075);Hiss(.34,1.1,.10,t=>1900,.5,t=>Math.Sin(Math.PI*t));Thud(1.46,96,.30,.05);Thud(1.51,120,.18,.05);break;
                case Noise.ScreenShut:for(int i=0;i<5;i++)Beep(.02+i*.24,2349,.12,.17);Motor(.95,1.25,285,.080);Hiss(.98,1.2,.10,t=>1700,.5,t=>Math.Sin(Math.PI*t));Thud(2.20,90,.40,.06);Thud(2.26,132,.26,.12);break;
                case Noise.Gate:Beep(.01,2093,.11,.30);Thud(.16,240,.10,.22);Motor(.16,.26,420,.05);Thud(.42,170,.14,.08);break;
                case Noise.Refused:for(int i=0;i<3;i++)Beep(.01+i*.22,880,.15,.30);break;
                case Noise.Jolt:Thud(.01,52,.72,.06);Thud(.09,68,.42,.14);Thud(.21,60,.26,.12);Hiss(.02,.55,.14,t=>620,.7,t=>Math.Exp(-t*4.5)*(1-t));break;
                case Noise.Launch:
                {
                    // Couplings take up the slack, the brake cylinder breathes out, and the VVVF inverter spools its traction motors up from rest.
                    Thud(.02,72,.34,.07);Thud(.11,108,.18,.15);
                    Hiss(.04,.78,.52,t=>4300-1700*t,.86,t=>Math.Min(1,t*42)*Math.Exp(-t*4.8)*(1-t));
                    Hiss(.08,.60,.24,t=>1180-430*t,1.05,t=>Math.Exp(-t*5.1)*(1-t));
                    Motor(.16,2.05,255,.14);
                    int from=(int)(.16*Rate),n=(int)(1.95*Rate);double phase=0,phaseTwo=0,mesh=0;
                    for(int i=0;i<n&&from+i<data.Length;i++)
                    {
                        double t=i/(double)n,env=Math.Min(1,t*14)*Math.Pow(Math.Max(0,1-t),1.15);
                        double f=118+470*Math.Pow(t,.62);phase+=f/Rate;phaseTwo+=f*2.01/Rate;mesh+=(f*3.15)/Rate;
                        double v=Math.Sin(2*Math.PI*phase)+.40*Math.Sin(4*Math.PI*phase)+.18*Math.Sin(2*Math.PI*phaseTwo)+.22*Math.Sin(2*Math.PI*mesh)+.14*Math.Sin(6*Math.PI*phase);
                        data[from+i]+=(float)(v*env*.20);
                    }
                    Hiss(.22,1.9,.22,t=>150+420*t,1.15,t=>Math.Min(1,t*4)*Math.Pow(1-t,1.15));
                    break;
                }
                case Noise.Stop:
                {
                    // The last brake rub lets go: heavy bogies settle on their springs, then the brake pipe dumps its air.
                    Thud(.01,56,.50,.05);Thud(.075,82,.32,.10);Thud(.17,128,.18,.22);
                    Hiss(.03,1.05,.68,t=>5100-2500*t,.84,t=>Math.Min(1,t*55)*Math.Exp(-t*4.1)*(1-t));
                    Hiss(.05,.78,.34,t=>1240-520*t,1.08,t=>Math.Exp(-t*4.7)*(1-t));
                    int from=(int)(.0*Rate),n=(int)(.62*Rate);double phase=0;
                    for(int i=0;i<n&&from+i<data.Length;i++)
                    {
                        double t=i/(double)n,env=Math.Exp(-t*5.2)*Math.Min(1,t*20),f=540-210*t;phase+=f/Rate;
                        data[from+i]+=(float)((Math.Sin(2*Math.PI*phase)+.35*Math.Sin(4*Math.PI*phase))*.10*env);
                    }
                    Hiss(.12,.42,.16,t=>2350,.55,t=>Math.Exp(-t*8)*(1-t));
                    break;
                }
                case Noise.Comes:
                {
                    // Warm Korean metro arrival melody: bright electric chime with harmonic fifth/third accompaniment.
                    double[] tune={0,4,7,12,11,9,7,9,7,4,2,7};double[] beat={0,.75,1.5,2.25,3.25,4.0,4.75,5.75,6.5,7.25,8.0,8.85};
                    for(int i=0;i<tune.Length;i++)
                    {
                        double f=587.33*Math.Pow(2,tune[i]/12),at=.05+beat[i]*.36;bool end=i==tune.Length-1;
                        Note(at,f,end?1.75:.72,.46,.0035);Note(at,f*2,end?.9:.35,.10,.003);
                        if(i==0||i==3||i==6||i==11)Note(at,f*.5,end?1.6:.95,.22,.006);
                    }
                    break;
                }
                case Noise.Bell:
                    // Crisp three-tone station arrival chime (E5 - G#5 - B5) with gentle harmonic tail.
                    Note(.02,659.25,.65,.44,.0025);Note(.24,830.61,.70,.44,.0025);Note(.48,987.77,1.25,.50,.0025);Note(.48,493.88,1.10,.18,.004);
                    break;
                case Noise.Warns:
                    // Rhythmic two-tone Korean metro door-closing chime (three pairs before doors shut).
                    for(int i=0;i<3;i++){double at=.03+i*.58;Note(at,1396.9,.22,.44,.0018);Note(at+.19,1046.5,.28,.40,.0018);Beep(at,1396.9,.09,.10);Beep(at+.19,1046.5,.11,.09);}
                    break;
                case Noise.Air:
                    // The brake valve releases with a crisp pneumatic hiss before departure or after stopping.
                    Thud(0,112,.26,.12);Hiss(0,1.8,.95,t=>5400-2900*t,.85,t=>Math.Min(1,t*85)*Math.Exp(-t*3.3)*(1-t));Hiss(.02,1.5,.62,t=>1450-750*t,1.05,t=>Math.Exp(-t*4.2)*(1-t));break;
                case Noise.Open:case Noise.Shut:
                {
                    bool shut=what==Noise.Shut;double end=shut?1.16:1.02;
                    // Air into the cylinder, rollers on their rail, and at the end both leaves against their stops, never quite together.
                    Thud(.01,210,.16,.35);Hiss(.02,.42,.60,t=>3900-1500*t,.8,t=>Math.Min(1,t*40)*Math.Exp(-t*4.2)*(1-t));Hiss(.06,end-.04,.42,t=>520+500*Math.Sin(Math.PI*t),.9,t=>Math.Pow(Math.Sin(Math.PI*Math.Min(1,t)),.7));Hiss(.10,end-.10,.13,t=>2600,.35,t=>(.55+.45*Math.Sin(t*170))*Math.Sin(Math.PI*t));
                    Thud(end,shut?88:104,shut?.62:.44,.06);Thud(end+.045,shut?96:118,shut?.46:.30,.05);if(shut){Thud(end+.17,230,.20,.55);Hiss(end+.18,.34,.42,t=>4300-1700*t,.8,t=>Math.Exp(-t*5)*(1-t));}break;
                }
            }
            if(what==Noise.Comes||what==Noise.Bell||what==Noise.Warns)Echo(data,Rate,what==Noise.Comes?.34f:.14f);else if(what>=Noise.ScreenOpen&&what!=Noise.Jolt)Echo(data,Rate,.20f);float peak=0;foreach(float v in data)peak=Math.Max(peak,Math.Abs(v));float gain=peak>.92f?.92f/peak:1;int tail=Rate/12;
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
