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
}
