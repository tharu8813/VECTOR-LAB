using System;
using UnityEngine;

namespace VectorLab.Research
{
    // How fast the day goes by. The names are kept in the settings file.
    public enum TimeFlow { Still, Real, TwoHours, OneHour, HalfHour }

    // The light of every hour of a day as smooth curves of the clock. Three hours
    // carry the looks the game had before there was a clock; there the curves give
    // exactly those values. Independent of Unity's lights, so it can be checked alone.
    public static class SpatialSkyClock
    {
        // The sun sinks 15 degrees an hour and sets at six. Its height at these hours is that of the fixed looks.
        public const double DaySun=45,EveningSun=7,Azimuth=325;
        public const double DayHour=18-DaySun/15,EveningHour=18-EveningSun/15,NightHour=22;
        private const double DarkSun=-12;

        public readonly struct Look
        {
            // Angle travelled by the light, degrees: 0 at the setting horizon, 90 at noon, 180 at sunrise.
            public readonly double SunAngle,SunSide,MoonAngle;
            // Real height of the sun above the horizon, degrees.
            public readonly double SunHeight;
            public readonly float SunLux,MoonLux,Exposure;
            // The same under closed clouds.
            public readonly float Covered;
            // Share of the light on the ground; the sky keeps its own while the sun crosses the horizon.
            public readonly float SunShare;
            // 1 in the day look, 0 in the evening look; 1 in the night look, 0 in the evening look.
            public readonly float Bright,Dark;
            // Street lamps, signs and lit windows, 0 to 1.
            public readonly float Lamps;
            public readonly float CloudTurn;
            internal Look(double angle,double side,double moon,double height,float bright,float dark,float cloudTurn)
            {
                SunAngle=angle;SunSide=side;MoonAngle=moon;SunHeight=height;Bright=bright;Dark=dark;CloudTurn=cloudTurn;
                SunLux=(float)((60000+40000*bright)*Smooth((height+16)/4));MoonLux=(float)(7*Smooth((-MoonUp-height)/3));
                Exposure=(float)Curve(ExposureHeight,ExposureLevel,height);Covered=(float)Curve(ExposureHeight,CoveredLevel,height);
                SunShare=(float)Smooth((height+.6)/2.6);
                Lamps=(float)Smooth((LampsOff-height)/(LampsOff-LampsFull));
            }
            // Value between the three looks.
            public float Mix(float day,float evening,float night)=>evening+(day-evening)*Bright+(night-evening)*Dark;
            public Vector3 Mix(Vector3 day,Vector3 evening,Vector3 night)=>evening+(day-evening)*Bright+(night-evening)*Dark;
        }
        // The moon takes over, still without light, when the sun has gone this far down.
        public const double MoonUp=4;
        public const double LampsOff=14,LampsFull=8;
        // Below this height of the sun drivers switch their lamps on, each at a time of their own.
        public const double DriversFirst=15,DriversLast=7.6,PlayerLamps=10;
        public static double DriverLamps(int number)=>DriversLast+(DriversFirst-DriversLast)*((number*0.6180339887498949)%1);
        // Exposure over the height of the sun. The camera opens as the dusk deepens.
        private static readonly double[] ExposureHeight={-90,DarkSun,-9,-6,-3,0,3,EveningSun,15,DaySun,70,90};
        private static readonly double[] ExposureLevel={1.4,1.4,1.45,2.3,5.0,8.2,10.2,11.5,12.4,13.5,13.8,13.8};
        // Clouds shut out the last light of the dusk, so there it is night sooner. No beam of the
        // low sun comes through them; what is left is the light of the sky alone.
        private static readonly double[] CoveredLevel={.45,.45,.48,.6,.95,2.1,4.0,5.4,8.0,10,10.3,10.3};
        // The clouds go round once a day; the outer points make both ends of the day fit.
        private static readonly double[] CloudHour={EveningHour-24,NightHour-24,DayHour,EveningHour,NightHour,DayHour+24,EveningHour+24};
        private static readonly double[] CloudAngle={-220,-110,40,140,250,400,500};

        public static double Smooth(double x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
        public static double Wrap(double hour){hour%=24;return hour<0?hour+24:hour;}
        public static Look At(double hour)
        {
            hour=Wrap(hour);double angle=(18-hour)*15;
            // Before the afternoon the sun stands off to one side, so noon is not overhead.
            double side=hour<4?.62*Smooth(hour/4):.62*Smooth((14.5-hour)/6);
            double height=Math.Asin(Math.Sin(angle*Math.PI/180)/Math.Sqrt(1+side*side))*180/Math.PI;
            // Slower than a real moon, so there is one all night.
            double moon=38+8*((hour<12?hour+24:hour)-NightHour);
            return new Look(angle,side,moon,height,(float)Smooth((height-EveningSun)/(DaySun-EveningSun)),
                (float)Smooth((EveningSun-height)/(EveningSun-DarkSun)),(float)((Curve(CloudHour,CloudAngle,hour)+360)%360));
        }
        // Direction in which the sunlight travels.
        public static Vector3 SunWay(in Look look)
        {
            double a=look.SunAngle*Math.PI/180,y=Azimuth*Math.PI/180,l=1/Math.Sqrt(1+look.SunSide*look.SunSide);
            double x=Math.Sin(y)*Math.Cos(a)-look.SunSide*Math.Cos(y),z=Math.Cos(y)*Math.Cos(a)+look.SunSide*Math.Sin(y);
            return new Vector3((float)(x*l),(float)(-Math.Sin(a)*l),(float)(z*l));
        }

        // ---- The clock ----

        // Game seconds for one second at the wheel.
        public static double Rate(TimeFlow flow)=>flow==TimeFlow.Real?1:flow==TimeFlow.TwoHours?12:flow==TimeFlow.OneHour?24:flow==TimeFlow.HalfHour?48:0;
        public static double Pass(double hour,double seconds,TimeFlow flow)=>Wrap(hour+Math.Max(0,seconds)*Rate(flow)/3600);
        // 0 day, 1 evening, 2 night, as the named times.
        public static int Named(double hour)
        {
            hour=Wrap(hour);double height=At(hour).SunHeight;
            return hour<12?height<0?2:0:height>=12?0:height>=-6?1:2;
        }
        public static double HourOf(int named)=>named==0?DayHour:named==1?EveningHour:NightHour;
        // Whether the light has moved far enough for the sky to be drawn anew.
        public static bool Moved(double from,double to)
        {
            double gap=Math.Abs(from-to);if(gap>12)gap=24-gap;if(gap<=0)return false;
            // A twentieth of a degree, or a hundredth of an exposure step in the dusk.
            return gap*15>=.05||Math.Abs(At(from).Exposure-At(to).Exposure)>=.01||Math.Abs(At(from).Covered-At(to).Covered)>=.01;
        }

        // Curve through the points without overshoot (Fritsch and Carlson), flat outside.
        public static double Curve(double[] at,double[] value,double x)
        {
            int n=at.Length;if(x<=at[0])return value[0];if(x>=at[n-1])return value[n-1];
            int i=0;while(x>at[i+1])i++;
            double h=at[i+1]-at[i],t=(x-at[i])/h,a=Slope(at,value,i),b=Slope(at,value,i+1),u=1-t;
            return value[i]*(1+2*t)*u*u+value[i+1]*t*t*(3-2*t)+h*(a*t*u*u-b*t*t*u);
        }
        private static double Slope(double[] at,double[] value,int i)
        {
            if(i==0||i==at.Length-1)return 0;
            double h=at[i]-at[i-1],k=at[i+1]-at[i],a=(value[i]-value[i-1])/h,b=(value[i+1]-value[i])/k;
            return a*b<=0?0:3*(h+k)/((2*k+h)/a+(k+2*h)/b);
        }
    }
}
