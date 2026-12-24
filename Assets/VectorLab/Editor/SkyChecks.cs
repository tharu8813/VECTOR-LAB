using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab
{
    // The clock, the weather and what they do, without a picture.
    public static class SkyChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Sky: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static bool Near(double a,double b,double by=1e-4)=>Math.Abs(a-b)<=by;
        private static Vector3 Way(double down,double yaw)
        {double a=down*Math.PI/180,y=yaw*Math.PI/180;return new Vector3((float)(Math.Sin(y)*Math.Cos(a)),(float)-Math.Sin(a),(float)(Math.Cos(y)*Math.Cos(a)));}
        public static void Clock()
        {
            // The looks from before there was a clock.
            SpatialSkyClock.Look day=SpatialSkyClock.At(SpatialSkyClock.DayHour),evening=SpatialSkyClock.At(SpatialSkyClock.EveningHour),night=SpatialSkyClock.At(SpatialSkyClock.NightHour);
            Require((SpatialSkyClock.SunWay(day)-Way(45,325)).magnitude<1e-4&&Near(day.SunLux,100000,.1)&&day.MoonLux==0&&Near(day.Exposure,13.5)&&Near(day.Covered,10)&&day.SunShare==1&&day.Bright==1&&day.Dark==0&&day.Lamps==0&&
                Near(day.CloudTurn,40,1e-3),"Day as before");
            Require((SpatialSkyClock.SunWay(evening)-Way(7,325)).magnitude<1e-4&&Near(evening.SunLux,60000,.1)&&evening.MoonLux==0&&Near(evening.Exposure,11.5)&&Near(evening.Covered,8.6)&&evening.SunShare==1&&Near(evening.Bright,0)&&Near(evening.Dark,0)&&evening.Lamps==1&&
                Near(evening.CloudTurn,140,1e-3),"Evening as before");
            Require(night.SunLux==0&&Near(night.MoonLux,7)&&Near(night.MoonAngle,38)&&Near(night.Exposure,1.4)&&Near(night.Covered,.45)&&night.Dark==1&&night.Lamps==1&&Near(night.CloudTurn,250,1e-3),"Night as before");
            for(int i=0;i<3;i++)Require(SpatialSkyClock.Named(SpatialSkyClock.HourOf(i))==i,"Name of the hour "+i);
            // Every second of a day, midnight included: nothing jumps.
            var was=SpatialSkyClock.At(-1/3600.0);double turn=0,open=0,lux=0,other=0,clouds=0,highest=-90,at=0;
            for(int s=0;s<=86400;s++)
            {
                var now=SpatialSkyClock.At(s/3600.0);
                turn=Math.Max(turn,(SpatialSkyClock.SunWay(now)-SpatialSkyClock.SunWay(was)).magnitude*180/Math.PI);double e=Math.Max(Math.Abs(now.Exposure-was.Exposure),Math.Abs(now.Covered-was.Covered));Require(now.Covered<now.Exposure,"Closed clouds are darker");if(e>open){open=e;at=s/3600.0;}
                lux=Math.Max(lux,Math.Abs(now.SunLux-was.SunLux)/60000);
                foreach(double x in new double[]{(now.MoonLux-was.MoonLux)/7,now.SunShare-was.SunShare,now.Bright-was.Bright,now.Dark-was.Dark,now.Lamps-was.Lamps})other=Math.Max(other,Math.Abs(x));
                clouds=Math.Max(clouds,Math.Abs(Math.IEEERemainder(now.CloudTurn-was.CloudTurn,360)));
                if(now.MoonLux>0)Require(now.MoonAngle>5&&now.MoonAngle<175&&now.SunHeight<-SpatialSkyClock.MoonUp,"A shining moon is up, the sun down "+now.SunHeight);
                Require(now.SunLux>0||now.MoonLux>0,"Always a light in the sky");Require(now.CloudTurn>=0&&now.CloudTurn<=360,"Clouds");
                highest=Math.Max(highest,now.SunHeight);was=now;
            }
            string all=F($"largest change in a second: sun {turn:F4} deg, exposure {open:F4} at {at:F2} h, sunlight {lux:F4}, others {other:F4}, clouds {clouds:F3} deg; highest sun {highest:F0} deg");
            Require(turn<.02&&open<.007&&lux<.003&&other<.003&&clouds<.03&&highest>50&&highest<80,all);
            // The clock itself, and how finely the sky is drawn.
            Require(SpatialSkyClock.Pass(23.9,3600,TimeFlow.Real)<1&&SpatialSkyClock.Pass(12,1e6,TimeFlow.Still)==12&&Near(SpatialSkyClock.Pass(0,1800,TimeFlow.HalfHour),0,1e-9)&&Near(SpatialSkyClock.Pass(6,1800,TimeFlow.OneHour),18,1e-9),"Passing of time");
            double hour=0,shown=0,step=0;int drawn=0;var last=SpatialSkyClock.At(0);
            for(int i=0;i<1800*60;i++)
            {
                hour=SpatialSkyClock.Pass(hour,1/60.0,TimeFlow.HalfHour);if(!SpatialSkyClock.Moved(shown,hour))continue;
                var next=SpatialSkyClock.At(hour);step=Math.Max(step,Math.Max(Math.Abs(next.Exposure-last.Exposure),Math.Abs(next.Covered-last.Covered)));shown=hour;last=next;drawn++;
            }
            Require(step<.02&&drawn/1800.0<8,F($"Steps of the sky: {step:F4} EV, {drawn/1800.0:F1} a second"));
            double low=99,high=0;for(int i=0;i<60;i++){double h=SpatialSkyClock.DriverLamps(i);low=Math.Min(low,h);high=Math.Max(high,h);}
            Require(low>SpatialSkyClock.EveningSun&&high<=15&&high-low>5,"Drivers switch on one after another, all before the evening look");
            Debug.Log("VECTOR LAB SKY CLOCK PASS | "+all+F($" | fastest clock draws the sky {drawn/1800.0:F1} times a second"));
        }
        public static void Front()
        {
            var w=new SpatialWeather();w.Settle(Weather.Rain);Require(w.Cover==1&&w.Rain==1&&w.Film==1&&w.Puddles==1&&w.Wetness==1,"Rain as before");
            w.Settle(Weather.Clear);for(int i=0;i<999;i++)w.Step(1);Require(w.Cover==0&&w.Rain==0&&w.Wetness==0,"Clear stays clear");
            // In and out, watched every sixtieth of a second.
            double jump=0,clouded=0,first=0,soaked=0,filled=0,ended=0,dry=0,gone=0;float a=0,b=0,c=0,d=0;w.Turn(Weather.Rain);
            void Run(double seconds,Action<double> each)
            {
                for(int i=1;i<=seconds*60;i++)
                {
                    w.Step(1/60.0);jump=Math.Max(jump,Math.Max(Math.Max(Math.Abs(w.Cover-a),Math.Abs(w.Rain-b)),Math.Max(Math.Abs(w.Film-c),Math.Abs(w.Puddles-d))));
                    a=w.Cover;b=w.Rain;c=w.Film;d=w.Puddles;each(i/60.0);
                }
            }
            Run(300,t=>{if(clouded==0&&w.Cover>.5f)clouded=t;if(first==0&&w.Raining)first=t;if(soaked==0&&w.Film>=.99f)soaked=t;if(filled==0&&w.Puddles>=.99f)filled=t;});
            w.Turn(Weather.Clear);Run(700,t=>{if(ended==0&&!w.Raining)ended=t;if(dry==0&&w.Film<=.01f)dry=t;if(gone==0&&w.Puddles<=.01f)gone=t;});
            string all=F($"clouds {clouded:F0} s, first drops {first:F0} s, road wet {soaked:F0} s, puddles full {filled:F0} s; rain over {ended:F0} s, road dry {dry:F0} s, puddles gone {gone:F0} s, largest change in a frame {jump:F4}");
            Require(clouded<first&&first<soaked&&soaked<filled&&ended<40&&dry>ended+60&&gone>dry+120&&gone<600&&jump<.003,all);
            // Hours of changing weather: showers of different strength, dry spells and roads that dry.
            int showers=0,driest=0;double rained=0,most=0,least=9,peak=0;bool raining=false;var many=new SpatialWeather(4);many.Settle(Weather.Changing);
            for(int s=0;s<8*3600;s++)
            {
                many.Step(1);if(many.Raining)rained++;if(many.Raining&&!raining)showers++;if(many.Wetness<.01f)driest++;peak=Math.Max(peak,many.Rain);
                if(!many.Raining&&raining){most=Math.Max(most,peak);least=Math.Min(least,peak);peak=0;}raining=many.Raining;
            }
            string hours=F($"8 h: {showers} showers, {rained/288:F0}% rain, {driest/288.0:F0}% dry road, strength {least:F2} to {most:F2}");
            Require(showers>25&&rained/28800>.12&&rained/28800<.55&&driest/28800.0>.1&&least<.6&&most==1,hours);
            // The same weather whatever the frame rate.
            SpatialWeather fast=new SpatialWeather(9),slow=new SpatialWeather(9);fast.Settle(Weather.Changing);slow.Settle(Weather.Changing);double apart=0;
            for(int i=0;i<1800;i++){for(int k=0;k<240;k++)fast.Step(1/240.0);for(int k=0;k<20;k++)slow.Step(1/20.0);apart=Math.Max(apart,Math.Abs(fast.Film-slow.Film)+Math.Abs(fast.Cover-slow.Cover));}
            Require(apart<.03,"Frame rate changes the weather by "+apart);
            foreach(double r in new[]{0,.1,.5,1.0}){many.Set(SpatialWeather.FrontFor(r),0,0);Require(Near(many.Rain,r,1e-4),"Front for rain "+r);}
            Debug.Log("VECTOR LAB SKY WEATHER PASS | "+all+" | "+hours);
        }
        public static void Grip()
        {
            var t=SpatialTerrain.CreateCity();Require(!t.Wet&&t.Grip(0,0)==t.DryGrip(0,0),"Dry");float was=t.Grip(0,0),largest=0,last=was;
            for(int i=1;i<=1000;i++){t.Wetness=i/1000f;float g=t.Grip(0,0);Require(g<=last,"More water, less grip");largest=Math.Max(largest,last-g);last=g;}
            Require(Near(last,was*SpatialTerrain.WetShare,1e-6)&&largest<.001f*was,"Down to the old wet road, step by step");
            t.Wetness=-1;Require(t.Wetness==0&&t.Grip(0,0)==was,"Never below dry");t.Wetness=9;Require(t.Wetness==1,"Never above soaked");t.Wet=false;Require(t.Wetness==0,"Off");
            // The stopping distance lies between dry and soaked.
            var stops=new double[4];System.Threading.Tasks.Parallel.For(0,4,i=>stops[i]=WeatherChecks.Stop(i/3f));
            string all=F($"from 20 m/s: {stops[0]:F1}, {stops[1]:F1}, {stops[2]:F1}, {stops[3]:F1} m at 0, 1/3, 2/3 and full water");
            for(int i=1;i<4;i++)Require(stops[i]>stops[i-1],all);
            // Tyres on a wet road are heard after the rain, less than in it.
            double after=Loud(0,1),both=Loud(1,1),dry=Loud(0,0);Require(after>dry*1.05&&after<both,F($"Wet road without rain: {dry:F4}, {after:F4}, {both:F4}"));
            Debug.Log("VECTOR LAB SKY GRIP PASS | "+all);
            double Loud(double rain,double wet)
            {
                var synth=new DrivingSynth(48000);var data=new float[9600];double sum=0;
                for(int i=0;i<20;i++){synth.Set(new DrivingSynth.State{Active=true,Speed=20,Contact=1,Rain=rain,Wet=wet});synth.Fill(data,2);if(i>=10)foreach(float x in data)sum+=x*x;}
                return Math.Sqrt(sum/96000);
            }
        }
        // Files written before there was a clock.
        public static void Settings()
        {
            foreach(string time in new[]{"Day","Evening","Night"})foreach(string weather in new[]{"Clear","Rain"})
            {
                Require(GameSettings.Decode("{\"version\":1,\"lastMap\":\"City\",\"lastTime\":\""+time+"\",\"lastWeather\":\""+weather+"\"}",out var old)==GameSettings.Source.Current&&
                    old.Flow==TimeFlow.Still&&old.LastTime==time&&old.LastWeather==weather&&Enum.TryParse(old.LastWeather,out Weather _),"Older file "+time+" "+weather);
                old.Flow=TimeFlow.TwoHours;old.LastWeather="Changing";Require(GameSettings.Decode(old.Encode(),out var read)==GameSettings.Source.Current&&read.Flow==TimeFlow.TwoHours&&read.LastWeather=="Changing"&&read.LastTime==time,"Written and read");
            }
            Require(GameSettings.Decode("{\"version\":1,\"timeFlow\":\"Backwards\"}",out var odd)==GameSettings.Source.Repaired&&odd.Flow==TimeFlow.Still,"Unknown speed stands still");
            foreach(string name in Enum.GetNames(typeof(TimeFlow)))Require(MenuText.Has("Flow."+name),"Text of "+name);foreach(string name in Enum.GetNames(typeof(Weather)))Require(MenuText.Has("Weather."+name),"Text of "+name);
            Debug.Log("VECTOR LAB SKY SETTINGS PASS | older files keep their time and weather, the clock stands still");
        }
    }
}
