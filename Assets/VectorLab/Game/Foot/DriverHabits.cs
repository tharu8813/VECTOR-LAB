using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What a driver does without thinking: goes along with the car in bends and when braking,
    // looks where the car goes and into the mirrors, and takes the gear lever.
    public sealed class DriverHabits
    {
        // Degrees for each m/s2, and at most.
        private const float Give=.95f,Most=5.5f;
        private const double Round=13;
        private Vector3 slow;
        private bool known;
        private float side,ahead,sideRate,aheadRate,look,down,gate=-1;
        private double clock,since=9;
        // Seconds until the finger is on the screen of the car.
        public const float TouchAfter=.34f;
        private double reach=9;
        public void Touch()=>reach=reach<TouchAfter+.45?Math.Min(reach,TouchAfter*.6):0;
        private float Reaching=>(float)(Ease(reach/TouchAfter)*(1-Ease((reach-TouchAfter-.16)/.42)));
        // The hand is on the lever, or no change is asked for.
        public bool LeverTaken=>since>.3;

        private static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // One look at something, from second a for d seconds.
        private static float Glance(double t,double a,double d)=>(float)(Ease((t-a)/.22)*(1-Ease((t-a-d)/.25)));
        // Held like this for a picture.
        public DriverBody? Shown;
        // Velocity over the ground and how the car stands; steering at the wheels in degrees to the right.
        public DriverBody Step(float dt,Vector3 velocity,Vector3 right,Vector3 forward,float steering,float lever)
        {
            if(Shown.HasValue)return Shown.Value;
            if(gate<0)gate=lever;if(lever!=gate){gate=lever;if(since>.75)since=0;}
            if(!known){slow=velocity;known=true;}
            if(dt>0)
            {
                since+=dt;reach+=dt;
                // Acceleration without the shaking of the car: how far the speed runs ahead of its own slow average.
                var pull=(velocity-slow)/.12f;float share=1-(float)Math.Exp(-dt/.12);slow+=(velocity-slow)*share;
                float wantSide=Mathf.Clamp(-Vector3.Dot(pull,right)*Give,-Most,Most),wantAhead=Mathf.Clamp(-Vector3.Dot(pull,forward)*Give*.7f,-Most*.45f,Most*.7f);
                for(float left=dt;left>1e-5f;left-=.01f)
                {
                    float h=Math.Min(left,.01f);sideRate+=((wantSide-side)*55-sideRate*9)*h;side+=sideRate*h;aheadRate+=((wantAhead-ahead)*55-aheadRate*9)*h;ahead+=aheadRate*h;
                }
                // Mirrors and instruments from time to time while driving, the way into a bend always, and over the shoulder in reverse.
                float speed=Vector3.Dot(velocity,forward),lookTo,downTo=0;
                if(speed<-.25f)lookTo=-58;
                else
                {
                    // Not in the middle of a bend.
                    if(speed>3&&Math.Abs(steering)<5)clock=(clock+dt)%Round;else clock=0;float left_=Glance(clock,3,.5),middle=Glance(clock,7.2,.45),dials=Glance(clock,10.6,.35);
                    lookTo=Mathf.Clamp(-steering*1.1f,-26,26)*(1-Math.Max(left_,middle))+34*left_-27*middle;downTo=13*dials+5*left_-5*middle;
                }
                lookTo-=30*Reaching*(speed<-.25f?0:1);downTo+=13*Reaching;
                float quick=1-(float)Math.Exp(-dt*(speed<-.25f?5:11));look+=(lookTo-look)*quick;down+=(downTo-down)*quick;
            }
            return new DriverBody{Side=side,Ahead=ahead,Look=look,Down=down,Lever=(float)(Ease(since/.3)*(1-Ease((since-.62)/.38))),Touch=Reaching};
        }
    }
}
