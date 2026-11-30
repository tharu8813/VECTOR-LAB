using System;

namespace VectorLab.Research
{
    // Ideal equal-torque open differential with an optional passive clutch.
    // No independent shaft inertia, gear mesh, backlash or engine reaction.
    public sealed class RefinedAxleDifferential
    {
        public enum Mode { Open, LimitedSlip, Locked }
        public Mode Kind { get; }
        public double ClutchTorque { get; }
        public bool TorqueSensitive { get; }
        public bool AsymmetricRamp { get; }
        public const double CoastTorqueGain=.10;
        public const double PreloadFraction=.30, AxleTorqueGain=.25;
        public RefinedAxleDifferential(Mode kind=Mode.Open,double clutchTorque=200,bool torqueSensitive=false,bool asymmetricRamp=false)
        {
            if((int)kind<0||(int)kind>2||!Finite(clutchTorque)||clutchTorque<0||clutchTorque>2000)
                throw new ArgumentException("Invalid differential");
            if(torqueSensitive&&kind!=Mode.LimitedSlip)throw new ArgumentException("Torque sensitivity requires LSD");
            if(asymmetricRamp&&!torqueSensitive)throw new ArgumentException("Asymmetric ramp requires torque-sensitive LSD");
            Kind=kind;ClutchTorque=clutchTorque;TorqueSensitive=torqueSensitive;AsymmetricRamp=asymmetricRamp;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public readonly struct Split
        {
            public readonly double Left,Right,Rejected;
            public Split(double left,double right,double rejected){Left=left;Right=right;Rejected=rejected;}
        }
        public Split Distribute(double axleTorque,bool leftConnected,bool rightConnected)
        {
            if(!Finite(axleTorque)||Math.Abs(axleTorque)>2*RefinedWheelRotation.MaximumTorque)
                throw new ArgumentException("Invalid axle torque");
            // Conservative broken-shaft policy: no input to this axle if
            // either shaft is disconnected. No invented torque on free wheel.
            return leftConnected&&rightConnected?new Split(axleTorque*.5,axleTorque*.5,0):new Split(0,0,axleTorque);
        }
        public readonly struct Coupling
        {
            public readonly double LeftSpeed,RightSpeed,LeftImpulse,Loss,Residual;
            public Coupling(double left,double right,double impulse,double loss,double residual)
            {LeftSpeed=left;RightSpeed=right;LeftImpulse=impulse;Loss=loss;Residual=residual;}
        }
        // Symmetric power/coast ramp based on committed axle input, not
        // requested engine torque. Cap never exceeds the nominal clutch.
        public double CouplingCapacity(double axleTorque,double carrierSpeed=0,double factor=1)
        {
            if(!Finite(axleTorque)||Math.Abs(axleTorque)>2*RefinedWheelRotation.MaximumTorque+1e-8||!Finite(carrierSpeed)||!(factor>=0&&factor<=1))
                throw new ArgumentException("Invalid delivered axle torque");
            if(Kind==Mode.Open)return 0;
            if(Kind==Mode.Locked)return double.PositiveInfinity;
            // Power direction, rather than torque sign alone, distinguishes
            // forward/reverse drive from backdrive. Blend around zero speed.
            double gain=AxleTorqueGain;
            if(AsymmetricRamp)
            {
                double coast=Math.Max(0,Math.Min(1,-Math.Sign(axleTorque)*carrierSpeed/2));
                gain+=(CoastTorqueGain-gain)*coast;
            }
            return factor*(TorqueSensitive?Math.Min(ClutchTorque,ClutchTorque*PreloadFraction+gain*Math.Abs(axleTorque)):ClutchTorque);
        }
        public Coupling Couple(double left,double right,double inertia,double dt,bool connected=true,double axleTorque=0,double carrierSpeed=0,double factor=1)
        {
            if(!Finite(left)||!Finite(right)||Math.Abs(left)>2000||Math.Abs(right)>2000||
                !Finite(inertia)||inertia<=0||!Finite(dt)||dt<=0||dt>1.0/480+1e-9)
                throw new ArgumentException("Invalid differential coupling");
            double capacity=CouplingCapacity(axleTorque,carrierSpeed,factor);
            if(!connected||Kind==Mode.Open)return new Coupling(left,right,0,0,0);
            double difference=right-left;
            // Exact impulse to equalize the two scalar speeds for equal inertia.
            // A bounded clutch may only reduce the mismatch, never overshoot.
            double target=difference*inertia*.5;
            double impulse=Kind==Mode.Locked?target:Math.Sign(target)*Math.Min(Math.Abs(target),capacity*dt);
            double l=left+impulse/inertia,r=right-impulse/inertia;
            double loss=impulse*difference-impulse*impulse/inertia;
            double residual=inertia*((l-left)+(r-right));
            if(!Finite(loss)||loss< -1e-8||!Finite(residual))throw new InvalidOperationException("Differential audit failed");
            return new Coupling(l,r,impulse,Math.Max(0,loss),residual);
        }
    }

    // Separate lumped friction-pack heat ledger. No new mechanical losses:
    // only the committed coupling work becomes heat, once per mechanical tick.
    public static class SpatialLsdCondition
    {
        public const double AmbientC=20,HeatCapacity=2500,FadeStartC=120,FadeEndC=260,MinimumThermalFactor=.4;
        public const double WearEnergy=5000000,MinimumWearFactor=.3;
        public readonly struct State
        {
            public readonly double Heat,Wear;
            public State(double heat,double wear)
            {
                if(!(heat>=0)||double.IsInfinity(heat)||!(wear>=0&&wear<=1))throw new ArgumentException("Invalid LSD condition");
                Heat=heat;Wear=wear;
            }
            public double TemperatureC=>AmbientC+Heat/HeatCapacity;
            public double Factor=>(1-(1-MinimumThermalFactor)*Math.Max(0,Math.Min(1,(TemperatureC-FadeStartC)/(FadeEndC-FadeStartC))))*
                (1-(1-MinimumWearFactor)*Wear);
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double Input,Cooled,Residual;
            public Result(State stored,double input,double cooled,double residual)
            {Stored=stored;Input=input;Cooled=cooled;Residual=residual;}
        }
        public static Result Step(State previous,double loss,double speed,double dt)
        {
            if(!(loss>=0)||double.IsInfinity(loss)||!(speed>=0&&speed<=300)||!(dt>0&&dt<=1))
                throw new ArgumentException("Invalid LSD thermal operating point");
            double hot=previous.Heat+loss;
            if(double.IsInfinity(hot))throw new ArgumentException("LSD heat overflow");
            double stored=hot*Math.Exp(-(12+2*Math.Min(30,speed))*dt/HeatCapacity);
            double cooled=hot-stored;
            double wear=Math.Min(1,previous.Wear+loss/WearEnergy);
            return new Result(new State(stored,wear),loss,cooled,(stored-previous.Heat)+cooled-loss);
        }
    }
}
