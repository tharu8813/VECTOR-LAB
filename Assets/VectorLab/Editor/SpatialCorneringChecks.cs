using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Hold speed and steering in a corner like a keyboard driver does. The
    // rear-drive car spins without assists; the player default (ABS and TCS)
    // must keep it pointing along its path without a real cost elsewhere.
    internal static class SpatialCorneringChecks
    {
        private static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        private static RefinedSpatialDrivingSession Create(RefinedAxleDifferential.Mode mode,bool assists)=>
            new RefinedSpatialDrivingSession(mode,breakable:true,experimentalAbs:assists,experimentalTcs:assists);
        private static float Accelerate(RefinedSpatialDrivingSession s,float speed)
        {
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);int ticks=0;
            while(s.ForwardSpeed<speed)
            {
                Require(ticks++<2400,"Reach "+speed+" m/s");
                s.Step(gas);
            }
            return ticks/120f;
        }
        // Largest angle between where the car points and where it goes.
        private static double Corner(RefinedAxleDifferential.Mode mode,bool assists,float speed,float degrees,out float endSpeed)
        {
            var s=Create(mode,assists);Accelerate(s,speed);double worst=0;
            for(int i=0;i<360;i++)
            {
                var from=s.Center;float limit=RefinedDrivingHandling.SteeringLimit(s.ForwardSpeed);
                s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<speed,steer:Math.Min(1,degrees/limit)));
                var move=s.Center-from;var h=s.Heading;
                double side=move.x*h.z-move.z*h.x,forward=move.x*h.x+move.z*h.z;
                worst=Math.Max(worst,Math.Abs(Math.Atan2(side,forward))*180/Math.PI);
            }
            endSpeed=s.ForwardSpeed;return worst;
        }
        public static void Run()
        {
            var modes=new[]{RefinedAxleDifferential.Mode.Open,RefinedAxleDifferential.Mode.LimitedSlip};
            var speeds=new[]{12f,12f,17.5f};var angles=new[]{11f,17f,11f};
            var slip=new double[12];var end=new float[12];
            var launch=new float[2];var stop=new float[2];
            Parallel.For(0,14,i=>
            {
                if(i<12)
                {
                    slip[i]=Corner(modes[i/6],i%6>=3,speeds[i%3],angles[i%3],out end[i]);
                    return;
                }
                int k=i-12;var s=Create(modes[1],k==1);
                launch[k]=Accelerate(s,10);Accelerate(s,15);
                var from=s.Center;var brake=new RefinedSpatialDrivingSession.Input(brake:true);
                for(int t=0;s.ForwardSpeed>.3f;t++){Require(t<1200,"Stop");s.Step(brake);}
                stop[k]=(s.Center-from).magnitude;
            });
            for(int i=0;i<12;i++)
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "VECTOR LAB CORNERING | {0} | assists {1} | {2} m/s {3} deg | slip {4:F1} deg | end {5:F1} m/s",
                    modes[i/6],i%6>=3?"on":"off",speeds[i%3],angles[i%3],slip[i],end[i]));
            Require(slip[6]>25&&slip[7]>60,"The scenario still provokes a spin without assists");
            for(int m=0;m<2;m++)
            {
                Require(slip[m*6+3]<5&&slip[m*6+4]<5,"Assists hold the car in a 12 m/s corner");
                Require(slip[m*6+5]<25,"Assists prevent a spin at top speed");
                Require(end[m*6+3]>11&&end[m*6+4]>9,"Assists keep driving through the corner");
            }
            Require(launch[1]<launch[0]+.2f&&stop[1]<stop[0]*1.08f,"Assists cost little in a straight line");
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "VECTOR LAB SPATIAL CORNERING PASS | 0-10 m/s {0:F2} -> {1:F2} s | 15 m/s stop {2:F1} -> {3:F1} m",
                launch[0],launch[1],stop[0],stop[1]));
        }
    }
}
