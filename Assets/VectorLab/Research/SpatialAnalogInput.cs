using System;

namespace VectorLab.Research
{
    // Pure normalization for the optional legacy controller adapter.
    public static class SpatialAnalogInput
    {
        public const float PedalDeadzone=.05f,SteeringDeadzone=.12f;
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        public static float Pedal(float raw)
        {
            if(!Finite(raw)||raw<=PedalDeadzone)return 0;
            return Math.Min(1,(raw-PedalDeadzone)/(1-PedalDeadzone));
        }
        public static float Steer(float raw)
        {
            if(!Finite(raw)||Math.Abs(raw)<=SteeringDeadzone)return 0;
            return Math.Sign(raw)*Math.Min(1,(Math.Abs(raw)-SteeringDeadzone)/(1-SteeringDeadzone));
        }
    }
}
