using System;

namespace VectorLab.Research
{
    // Pure normalization for the optional legacy controller adapter.
    public static class SpatialAnalogInput
    {
        public const float PedalDeadzone=.05f,SteeringDeadzone=.12f;
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        public static float Pedal(float raw,float deadzone=PedalDeadzone)
        {
            if(!Finite(raw)||!Finite(deadzone)||deadzone<0||deadzone>=1||raw<=deadzone)return 0;
            return Math.Min(1,(raw-deadzone)/(1-deadzone));
        }
        public static float Steer(float raw,float deadzone=SteeringDeadzone)
        {
            if(!Finite(raw)||!Finite(deadzone)||deadzone<0||deadzone>=1||Math.Abs(raw)<=deadzone)return 0;
            return Math.Sign(raw)*Math.Min(1,(Math.Abs(raw)-deadzone)/(1-deadzone));
        }
    }
}
