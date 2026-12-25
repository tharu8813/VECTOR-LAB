using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What there is to hear of each wheel, read from the car after every physics tick: how far
    // it slides, whether it touches, and the ticks at which it is struck by a kerb or an edge.
    // The sound, the subtitles and the log all take the same blow from here. Only reads.
    public sealed class DrivingSoundEvents
    {
        public struct Blow
        {
            // Tick of the session, wheel as in Corner, impulse taken up by the wheel in N s.
            public int Tick,Wheel;public double Impulse;
            public double Gain=>DrivingSoundEvents.Loudness(Impulse);
        }
        // Softer knocks belong to the noise of rolling. A wheel weighs 40 kg in this car, so this is .15 m/s within a tick.
        public const double Weakest=6,Hardest=90;
        // One edge is one blow while the tyre climbs it.
        public const int Rest=10;
        public static double Loudness(double impulse)=>!(impulse>=Weakest)?0:.10+.90*Math.Sqrt(Math.Min(1,(impulse-Weakest)/(Hardest-Weakest)));
        public readonly double[] Slide=new double[4],Contact=new double[4];
        // The jolt of each wheel within the last tick, N s, struck or not.
        public readonly double[] Jolt=new double[4];
        public int Count { get; private set; }
        public Blow this[int i]=>blows[i];
        private readonly Blow[] blows=new Blow[4];
        private readonly double[] speed=new double[4],usual=new double[4];
        private readonly int[] quiet=new int[4];
        private int ticks=-1;
        public void Reset(){ticks=-1;Count=0;for(int i=0;i<4;i++){Slide[i]=Contact[i]=Jolt[i]=usual[i]=0;quiet[i]=0;}}
        public void Step(RefinedSpatialDrivingSession session)
        {
            Count=0;if(session==null){Reset();return;}
            var rig=session.Rig;bool follows=session.Ticks==ticks+1;ticks=session.Ticks;
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;var slice=rig.LastTireSlice(c);
                bool on=!rig.IsWheelDetached(c)&&slice.Sampled&&slice.Attached&&slice.Load>200;
                double slip=0;
                if(on)
                {
                    // The same measure as for the marks and the smoke: nothing while the tyre holds, one when it slides altogether.
                    double rim=slice.Radius*slice.DrivenSpin,gone=Math.Sqrt((rim-slice.Forward)*(rim-slice.Forward)+slice.Lateral*slice.Lateral),
                        share=gone/Math.Max(RefinedTireFriction.SpeedFloor,Math.Max(Math.Abs(slice.Forward),Math.Abs(rim)));
                    slip=Unit((share-.14)/.36)*Unit((gone-.6)/1.4);
                }
                Slide[i]+=(slip-Slide[i])*(on?.25:1);Contact[i]=on?1:0;
                double up=rig.HubVelocity(c).y,jolt=follows&&!rig.IsWheelDetached(c)?Math.Abs(up-speed[i])*RefinedSpatialSuspension.WheelMass:0;speed[i]=up;Jolt[i]=jolt;
                if(quiet[i]>0)quiet[i]--;
                // Rough ground shakes the wheel all the time; only what stands out of that is a blow.
                if(jolt>Weakest&&jolt>3*usual[i]&&quiet[i]==0&&Math.Abs(session.ForwardSpeed)>.4f)
                {blows[Count++]=new Blow{Tick=ticks,Wheel=i,Impulse=jolt};quiet[i]=Rest;}
                usual[i]+=(jolt-usual[i])*.03;
            }
        }
        private static double Unit(double x)=>x>0?Math.Min(1,x):0;
    }
}
