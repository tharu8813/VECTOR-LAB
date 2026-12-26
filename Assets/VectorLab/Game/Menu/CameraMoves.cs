using System;
using UnityEngine;

namespace VectorLab.Game.Menu
{
    // From one view of the car to another, round it and not through it. Works in the car's
    // own frame, so that nothing trails behind a moving car: with no change under way the
    // view is exactly the one asked for.
    public sealed class CameraMoves
    {
        // To the right of the car, up and ahead, metres.
        public struct View
        {
            public Vector3 Eye,Look;public float Fov;
            public View(Vector3 eye,Vector3 look,float fov){Eye=eye;Look=look;Fov=fov;}
        }
        private static readonly Vector3 Pivot=new Vector3(0,.6f,0);
        private View from;private float clock,length;
        public bool Busy=>clock<length;
        // Most of the way is behind it.
        public bool Arriving=>clock>length*.62f;
        public void Stop(){clock=length=0;}
        public void Begin(View start,float seconds){from=start;clock=0;hurry=1;length=Math.Max(0,seconds);}
        // The player wants to drive: the rest of the way in a moment.
        public void Hurry(float seconds=.45f)
        {
            float left=length-clock;if(left<=seconds)return;
            // The same place on the way, reached with the clock running faster from here on.
            hurry=Math.Max(hurry,left/seconds);
        }
        private float hurry=1;
        public View Step(View to,float dt)
        {
            if(!Busy){hurry=1;return to;}
            clock+=Math.Max(0,Math.Min(.05f,dt))*hurry;if(!Busy){hurry=1;return to;}
            return Between(from,to,UiMotion.Smooth(clock/length));
        }
        public static View Between(View a,View b,float t)
        {
            if(t<=0)return a;if(t>=1)return b;
            var p=a.Eye-Pivot;var q=b.Eye-Pivot;
            double Flat(Vector3 v)=>Math.Sqrt(v.x*v.x+v.z*v.z);
            double fp=Flat(p),fq=Flat(q),ap=Math.Atan2(p.x,p.z),aq=Math.Atan2(q.x,q.z);
            // Straight above there is no direction; take the other one's.
            if(fp<.01)ap=aq;if(fq<.01)aq=ap;
            double turn=Math.IEEERemainder(aq-ap,2*Math.PI),at=ap+turn*t,flat=fp+(fq-fp)*t;
            var eye=Pivot+new Vector3((float)(Math.Sin(at)*flat),p.y+(q.y-p.y)*t,(float)(Math.Cos(at)*flat));
            return new View(eye,a.Look+(b.Look-a.Look)*t,a.Fov+(b.Fov-a.Fov)*t);
        }
        // Into the car's frame and out of it; heading is level and of length one.
        public static View Into(Vector3 eye,Vector3 look,float fov,Vector3 centre,Vector3 heading)
        {
            Vector3 In(Vector3 p){p-=centre;return new Vector3(p.x*heading.z-p.z*heading.x,p.y,p.x*heading.x+p.z*heading.z);}
            return new View(In(eye),In(look),fov);
        }
        public static void OutOf(View v,Vector3 centre,Vector3 heading,out Vector3 eye,out Vector3 look)
        {
            Vector3 Out(Vector3 p)=>centre+new Vector3(p.x*heading.z+p.z*heading.x,p.y,-p.x*heading.x+p.z*heading.z);
            eye=Out(v.Eye);look=Out(v.Look);
        }
    }
}
