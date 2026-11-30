using System;

namespace VectorLab.Research
{
    // Experimental diagonal split hydraulic capacity model. It does not
    // integrate fluid dynamics, master-cylinder work or pressure transients.
    public static class SpatialBrakeHydraulics
    {
        public const double FrontShare=.6,MaximumLeakRate=.8,ImpactThreshold=500,FullImpactImpulse=2500;
        public readonly struct State
        {
            public readonly double Damage,LostFraction;
            public State(double damage,double lostFraction)
            {
                if(!(damage>=0&&damage<=1)||!(lostFraction>=0&&lostFraction<=1))
                    throw new ArgumentException("Invalid brake circuit state");
                Damage=damage;LostFraction=lostFraction;
            }
            public double Fill=>1-LostFraction;
            public double PressureFactor=>Fill*(1-Damage);
        }
        // FL/RR share A, FR/RL share B. Bias preserves the total
        // requested torque for four equal healthy unsaturated requests.
        public static int Circuit(int wheel)
        {
            if(wheel<0||wheel>=4)throw new ArgumentOutOfRangeException(nameof(wheel));
            return wheel==0||wheel==3?0:1;
        }
        public static double Bias(int wheel)
        {
            Circuit(wheel);
            return wheel<2?2*FrontShare:2*(1-FrontShare);
        }
        public static double RequestedTorque(int wheel,double request,State state)
        {
            if(!(request>=0&&request<=RefinedWheelRotation.MaximumTorque))
                throw new ArgumentException("Invalid hydraulic brake request");
            return Math.Min(RefinedWheelRotation.MaximumTorque,request*Bias(wheel))*state.PressureFactor;
        }
        public static double ImpactIncrement(double impulse)
        {
            if(!(impulse>=0)||double.IsInfinity(impulse))throw new ArgumentException("Invalid circuit impact");
            return Math.Max(0,Math.Min(1,(impulse-ImpactThreshold)/(FullImpactImpulse-ImpactThreshold)));
        }
        public static State Step(State previous,double damageIncrement,double demand,double dt)
        {
            if(!(damageIncrement>=0&&damageIncrement<=1)||!(demand>=0&&demand<=1)||!(dt>0&&dt<=1))
                throw new ArgumentException("Invalid brake circuit step");
            double damage=Math.Min(1,previous.Damage+damageIncrement);
            double fill=previous.Fill*Math.Exp(-MaximumLeakRate*damage*damage*(.15+.85*demand)*dt);
            return new State(damage,Math.Max(previous.LostFraction,Math.Min(1,1-fill)));
        }
    }
}
