using System;

namespace VectorLab.Game.Menu
{
    // Turns the camera behind the car a little towards where the car really goes, while it
    // slides, so that the way out of the bend stays in sight. Nothing while the tyres hold,
    // so in an ordinary bend the camera is fixed to the car. Stepped with the physics.
    public sealed class CameraLead
    {
        public const float Most=9,From=3,Share=.45f;
        // Degrees a second: a blow must not throw the view round.
        public const float Fastest=60;
        private float before,now;
        public void Reset(){before=now=0;}
        // Degrees to the right for a steady slide; speeds along the car and to its right, m/s.
        public static float Target(double forward,double right)
        {
            if(!(forward>0)||double.IsNaN(right)||double.IsInfinity(forward)||double.IsInfinity(right))return 0;
            double slip=Math.Atan2(right,forward)*180/Math.PI,size=Math.Abs(slip);
            // Slow, or already spinning: no help from here.
            double speed=Math.Max(0,Math.Min(1,(forward-5)/6)),spin=Math.Max(0,Math.Min(1,(65-size)/30));
            return(float)(Math.Sign(slip)*Math.Min(Most,Math.Max(0,size-From)*Share)*speed*spin);
        }
        public void Step(double forward,double right,float h)
        {
            before=now;if(!(h>0))return;
            float to=Target(forward,right),step=Fastest*h;now+=Math.Max(-step,Math.Min(step,to-now));
        }
        public float At(float share)=>before+(now-before)*Math.Max(0,Math.Min(1,share));
    }
    // When the car turns, the camera behind it comes round a little later, so its side shows in a bend
    // and the camera is felt to follow it. Only round the car: it never falls back or catches up along the road.
    public sealed class CameraSwing
    {
        // Seconds it is late, and degrees at most.
        public const float Late=.30f,Most=16;
        private bool ready;private double last;private float behind,before,now;
        public void Reset(){ready=false;behind=before=now=0;}
        public void Step(double forwardX,double forwardZ,float h)
        {
            before=now;if(!(h>0)||!(forwardX*forwardX+forwardZ*forwardZ>1e-6))return;
            double way=Math.Atan2(forwardX,forwardZ);if(!ready){ready=true;last=way;}
            float turned=(float)(Math.IEEERemainder(way-last,2*Math.PI)*180/Math.PI);last=way;
            // Set down somewhere else rather than turned.
            if(Math.Abs(turned)>20)turned=0;
            behind=(behind-turned)*(float)Math.Exp(-h/Late);
            // Never against a hard end, also when the car spins round.
            behind=Math.Max(-90,Math.Min(90,behind));now=(float)(Most*Math.Tanh(behind/Most));
        }
        // Degrees to the right.
        public float At(float share)=>before+(now-before)*Math.Max(0,Math.Min(1,share));
    }
}
