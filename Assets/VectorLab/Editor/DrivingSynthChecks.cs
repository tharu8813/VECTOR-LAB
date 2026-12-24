using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The running sounds follow the car: pitch, load, ground, slides, speed.
    public static class DrivingSynthChecks
    {
        private const int Rate=48000;
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Driving synth: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static DrivingSynth.State Car(double rpm,double load,double speed,int cylinders=6)=>
            new DrivingSynth.State{Active=true,Rpm=rpm,Load=load,Speed=speed,Contact=1,Cylinders=cylinders};
        // One second after the sound has settled, in blocks like a sound card asks for.
        private static float[] Play(DrivingSynth.State state,int channels=2,double settle=1)
        {
            var synth=new DrivingSynth(Rate);synth.Set(state);var block=new float[512*channels];
            for(int i=0;i<settle*Rate/512;i++)synth.Fill(block,channels);
            var kept=new float[Rate];
            for(int at=0;at<Rate;at+=512)
            {
                synth.Fill(block,channels);
                for(int i=0;i<512&&at+i<Rate;i++)
                {
                    for(int c=0;c<channels;c++)Require(!float.IsNaN(block[i*channels+c])&&Math.Abs(block[i*channels+c])<=1,"Bounded sample");
                    kept[at+i]=block[i*channels];
                }
            }
            return kept;
        }
        private static double Loudness(float[] pcm){double e=0;foreach(float v in pcm)e+=v*v;return Math.Sqrt(e/pcm.Length);}
        // Strength of one tone, by correlation.
        private static double Tone(float[] pcm,double hertz)
        {
            double s=0,c=0;for(int i=0;i<pcm.Length;i++){double a=2*Math.PI*hertz*i/Rate;s+=pcm[i]*Math.Sin(a);c+=pcm[i]*Math.Cos(a);}
            return 2*Math.Sqrt(s*s+c*c)/pcm.Length;
        }
        private static double Band(float[] pcm,double from,double to){double e=0;for(double f=from;f<=to;f+=7){double t=Tone(pcm,f);e+=t*t;}return Math.Sqrt(e);}
        public static void Run()
        {
            string demo=Environment.GetEnvironmentVariable("VECTOR_LAB_SOUND_DEMO");if(!string.IsNullOrEmpty(demo))File.WriteAllBytes(demo,Demo());
            foreach(int cylinders in new[]{4,6})foreach(double rpm in new[]{850.0,2400,6000})
            {
                var pcm=Play(Car(rpm,.8,0,cylinders));double fire=rpm*cylinders/120,own=Tone(pcm,fire);
                foreach(double beside in new[]{.93,1.07})Require(own>6*Tone(pcm,fire*beside),"Firing note "+cylinders+" at "+rpm);
            }
            double idle=Loudness(Play(Car(850,0,0))),coast=Loudness(Play(Car(4000,0,0))),pull=Loudness(Play(Car(4000,1,0))),high=Loudness(Play(Car(6400,1,0)));
            Require(idle>.02&&idle<.2&&coast>idle*.8&&pull>1.4*coast&&high>pull*.9&&high<.6,F($"Engine loudness {idle:F3} {coast:F3} {pull:F3} {high:F3}"));
            // A real engine is no organ: between its notes there is always some roughness, up to several kilohertz.
            var rough=Play(Car(3000,1,0));double notes=Tone(rough,150)+Tone(rough,300)+Tone(rough,450),between=Band(rough,1010,1060)+Band(rough,3010,3060);
            Require(between>.012*notes&&between<.5*notes,F($"Rough, but with a note: {between/notes:F3}"));
            var seat=Car(3000,1,20);var outside=Play(seat);seat.Inside=1;var cabin=Play(seat);
            Require(Loudness(cabin)<Loudness(outside)&&Band(cabin,2000,2400)/Loudness(cabin)<.5*Band(outside,2000,2400)/Loudness(outside),"The cabin keeps the high part out");
            // Tyres and wind on their own, with the engine off.
            var rolling=Car(0,0,20);var slow=Car(0,0,5);double r20=Loudness(Play(rolling)),r5=Loudness(Play(slow)),r55=Loudness(Play(Car(0,0,55)));
            Require(r20>2*r5&&r55>1.5*r20&&r55<.5,F($"Rolling {r5:F4} {r20:F4} {r55:F4}"));
            rolling.Contact=0;Require(Loudness(Play(rolling))<.6*r20,"Quieter in the air");
            rolling.Contact=1;rolling.Surface=1;var dirt=Play(rolling);rolling.Surface=2;var grass=Play(rolling);rolling.Surface=0;
            Require(Loudness(dirt)>1.5*r20&&Band(dirt,2000,4500)>3*Band(Play(rolling),2000,4500)&&Loudness(grass)>1.1*r20,"Dirt and grass sound different");
            rolling.Slide=1;var skid=Play(rolling);Require(Band(skid,650,1000)>5*Band(Play(Car(0,0,20)),650,1000),"Tyres squeal on asphalt");
            rolling.Surface=1;Require(Band(Play(rolling),650,1000)<.6*Band(skid,650,1000),"No squeal on dirt");
            var scrape=Car(0,0,5);scrape.Scrape=1;Require(Loudness(Play(scrape))>3*r5,"Metal scrapes");
            // Broken input stays quiet and bounded; the same input sounds the same.
            Play(new DrivingSynth.State{Active=true,Rpm=double.NaN,Load=double.PositiveInfinity,Speed=double.NaN,Slide=-3,Contact=9,Scrape=double.NaN,Surface=7,Cylinders=99});
            var one=Play(Car(3000,.5,15));var two=Play(Car(3000,.5,15));for(int i=0;i<one.Length;i++)Require(one[i]==two[i],"Deterministic");
            Require(Loudness(Play(Car(3000,.5,15),1))>.02&&Loudness(Play(Car(3000,.5,15),6))>.02,"Any speaker layout");
            var off=new DrivingSynth(Rate);off.Set(Car(3000,1,20));var last=new float[1024];for(int i=0;i<60;i++)off.Fill(last,2);
            off.Set(default);for(int i=0;i<60;i++)off.Fill(last,2);foreach(float v in last)Require(v==0,"Silent after stopping");
            // Real time cost of the busiest scene.
            var busy=Car(5000,1,30);busy.Slide=1;busy.Surface=1;busy.Scrape=1;var watch=System.Diagnostics.Stopwatch.StartNew();Play(busy,2,2);double cost=watch.Elapsed.TotalSeconds/3;
            Require(cost<.25,"Far faster than real time");
            Debug.Log("VECTOR LAB DRIVING SYNTH PASS | "+F($"idle {idle:F3}, coasting {coast:F3}, full load {pull:F3} to {high:F3} | rolling 5/20/55 m/s {r5:F3}/{r20:F3}/{r55:F3}, dirt {Loudness(dirt):F3}, grass {Loudness(grass):F3}, skid {Loudness(skid):F3} | {100*cost:F1} % of one core"));
        }
        // Half a minute of a made-up drive, to listen to.
        private static byte[] Demo()
        {
            const double seconds=31;var synth=new DrivingSynth(Rate);var mix=new float[(int)(seconds*Rate)*2];var block=new float[480*2];
            double speed=0;int gear=1;double[] ratio={0,118,68,46,34,27};double shift=0;
            for(int at=0;at*960<mix.Length;at++)
            {
                double t=at*.01,load=t<2?0:t<13?1:t<15?0:t<17?0:t<24?.45:t<28?.9:0;
                if(t>=17&&t<17.02){speed=9;gear=2;}
                if(load>.9&&shift<=0&&850+speed*ratio[gear]>6000&&gear<5){gear++;shift=.18;}
                shift-=.01;double brake=t>=15&&t<17?9:0;speed=Math.Max(0,speed+(shift>0?0:load*7.5/gear-.4-brake)*.01);
                if(t>=28.4)speed=0;
                synth.Set(new DrivingSynth.State{Active=true,Rpm=Math.Max(850,speed*ratio[gear]),Load=shift>0?.05:load,Speed=speed,Contact=1,Cylinders=6,
                    Slide=t>=15.1&&t<17?.85:t>=25&&t<26.5?.6:0,Surface=t>=17&&t<21?1:t>=21&&t<24?2:0,Scrape=t>=28.4&&t<29.2?.6:0});
                synth.Fill(block,2);Array.Copy(block,0,mix,at*960,Math.Min(960,mix.Length-at*960));
            }
            void Hit(double t,RefinedDrivingSound.Kind kind,float gain)
            {var pcm=RefinedDrivingSound.Generate(kind);int first=(int)(t*Rate)*2;for(int i=0;i<pcm.Length&&first+2*i+1<mix.Length;i++){mix[first+2*i]+=gain*pcm[i];mix[first+2*i+1]+=gain*pcm[i];}}
            Hit(28.4,RefinedDrivingSound.Kind.Crash,.95f);Hit(28.46,RefinedDrivingSound.Kind.GlassBreak,.6f);Hit(30.0,RefinedDrivingSound.Kind.Knock,.5f);
            return WaveFile.Encode(mix,mix.Length,2,Rate);
        }
    }
}
