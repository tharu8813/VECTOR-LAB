using System;

namespace VectorLab.Research
{
    public enum Weather { Clear, Rain, Changing }

    // Clouds, rain and the water it leaves on the ground. One front moves in and
    // out: first the sky closes, then drops fall, and backwards. The film on the
    // road follows the rain within a minute, puddles fill and dry far more slowly. The
    // gutters fill at once with what runs off the road, and drain after it.
    public sealed class SpatialWeather
    {
        // Seconds from a clear sky to full rain, for the water to come and to go.
        public const double FrontSeconds=50,FilmFill=22,FilmDry=150,PuddleFill=80,PuddleDry=420,GutterFill=30,GutterDry=260;
        // Rain weaker than this is none.
        public const float Drizzle=.02f;
        private double front,film,puddles,gutters,wait,goal;
        private uint dice;
        public Weather Mode { get; private set; }
        public SpatialWeather(int seed=1){dice=unchecked((uint)seed*2654435769u+1);}

        // Clouded sky and falling rain, 0 to 1.
        public float Cover=>(float)SpatialSkyClock.Smooth(front/.62);
        public float Rain=>(float)SpatialSkyClock.Smooth((front-.42)/.58);
        public bool Raining=>Rain>Drizzle;
        public float Film=>(float)film;
        public float Puddles=>(float)puddles;
        public float Gutters=>(float)gutters;
        // What the tyres feel. Puddles alone are only here and there.
        public float Wetness=>(float)Math.Max(film,.3*puddles);

        // The whole weather at once, as it is in the middle of it.
        public void Settle(Weather mode)
        {
            Mode=mode;goal=front=film=puddles=gutters=mode==Weather.Rain?1:0;wait=First(mode);
        }
        // For pictures and checks.
        public void Set(double front,double film,double puddles){this.front=Unit(front);this.film=Unit(film);this.puddles=gutters=Unit(puddles);}
        // The front that rains this hard.
        public static double FrontFor(double rain)
        {
            if(rain<=0)return 0;double lo=.42,hi=1;
            for(int i=0;i<40;i++){double m=(lo+hi)/2;if(SpatialSkyClock.Smooth((m-.42)/.58)<rain)lo=m;else hi=m;}
            return hi;
        }
        // Changes from here on, gradually.
        public void Turn(Weather mode){if(mode==Mode)return;Mode=mode;wait=First(mode);}
        // Not long until something happens.
        private double First(Weather mode)=>mode==Weather.Changing?Range(45,120):0;
        public void Step(double dt)
        {
            if(!(dt>0))return;
            while(dt>.25){Step(.25);dt-=.25;}
            if(Mode!=Weather.Changing)goal=Mode==Weather.Rain?1:0;
            else if((wait-=dt)<=0)
            {
                // A passing cloud, a shower or a downpour, then a dry spell.
                if(goal>0){goal=0;wait=Range(150,330);}
                else{double kind=Next();goal=kind<.2?.40:kind<.55?Range(.68,.82):1;wait=Range(100,240);}
            }
            front=Toward(front,goal,dt/FrontSeconds,dt/FrontSeconds);
            // Light rain wets the road too, but leaves few puddles.
            double rain=Rain;
            film=Toward(film,Math.Min(1,rain*2.2),dt*rain*1.4/FilmFill,dt/FilmDry);
            puddles=Toward(puddles,Unit((rain-.12)/.55),dt*rain/PuddleFill,dt/PuddleDry);
            gutters=Toward(gutters,Unit(rain*1.6+.5*(film-.4)),dt*film/GutterFill,dt/GutterDry);
        }
        private static double Toward(double x,double goal,double up,double down)=>x<goal?Math.Min(goal,x+up):Math.Max(goal,x-down);
        private static double Unit(double x)=>Math.Max(0,Math.Min(1,x));
        private double Next(){dice=unchecked(dice*1664525u+1013904223u);return (dice>>8)/16777216.0;}
        private double Range(double a,double b)=>a+(b-a)*Next();
    }
}
