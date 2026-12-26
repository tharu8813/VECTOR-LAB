using System;

namespace VectorLab.Research
{
    // How badly somebody is hurt, the player as well as the people of the town: what a blow costs,
    // how much it slows them down, and what makes it better. Nobody dies of it.
    public sealed class Wounds
    {
        public enum Grade { None, Light, Middle, Heavy, Out }
        // From that much health on; below the last one somebody is badly hurt, at nothing they pass out.
        public const double Sound=95,LightFrom=65,MiddleFrom=35;
        // Health a second: on the move, in the seat of a car or on a bench, and by a medicine.
        public const double Walking=.12,Resting=.55,Curing=2,Meal=6,Dose=30,Night=45;
        public double Health { get; private set; }=100;
        // As far as it gets better by itself: more than a bruise wants a doctor.
        public double Most { get; private set; }=100;
        // What a medicine still has to give.
        public double Working { get; private set; }
        // A car of 1.4 t at 50 km/h takes all there is; at 30 km/h somebody limps away.
        public static double Loss(double speed,double mass)
        {double heavy=mass/(mass+75)/.95;return Math.Max(5.5,100*Math.Pow(Math.Max(0,speed)*heavy/13.5,1.5));}
        public static Grade Of(double health)=>health>=Sound?Grade.None:health>=LightFrom?Grade.Light:health>=MiddleFrom?Grade.Middle:health>0?Grade.Heavy:Grade.Out;
        public Grade Now=>Of(Health);
        // 0 walks as ever, 1 drags the leg.
        public double Limp=>Lame(Health);
        private static double Lame(double health)=>Math.Max(0,Math.Min(1,(90-health)/50));
        public static double Slow(double limp)=>1-.55*limp;
        public bool Runs=>Health>=LightFrom;
        // Seconds before they try to get up.
        public static double Lies(Grade grade,double usual)=>grade==Grade.Heavy||grade==Grade.Out?usual+7.5:grade==Grade.Middle?usual+2.5:usual;
        // The least left: the people of the town never pass out. Heals: there is no doctor about, so it all gets better by itself.
        public Grade Strike(double loss,double least=0,bool heals=false)
        {
            Health=Math.Max(Math.Min(least,Health),Health-loss);
            if(!heals){var now=Now;Most=Math.Min(Most,now<=Grade.Light?100:now==Grade.Middle?LightFrom-.1:MiddleFrom-.1);}return Now;
        }
        // False once all is well.
        public bool Step(double dt,bool rests)
        {
            if(Health<=0)return true;double by=Math.Min(Working,Curing*dt);Working-=by;Health=Math.Max(Health,Math.Min(Most,Health+by+(rests?Resting:Walking)*dt));return Health<100;
        }
        public void Rest(double health){if(Health>0)Health=Math.Max(Health,Math.Min(Most,Health+health));}
        // What the doctor gave: a hurt leg gets well, one that is badly hurt better.
        public void Medicine(){Most=Now<=Grade.Middle?100:Math.Max(Most,LightFrom-.1);Working+=Dose;}
        public void Treat(double to){Health=Math.Max(Health,to);Most=100;}
        // Somebody who limps gets quickly over the hurt leg and lets the sound one carry them: 1 in the middle of the
        // step on the hurt one, -1 on the other. Side: 1 for the right leg, -1 for the left.
        public static double Sway(double stride,int side)=>Math.Cos(2*Math.PI*(stride-(side>0?.80:.30)));
        public static double Uneven(double stride,double limp,int side)=>1+.28*limp*Sway(stride,side);
    }
}
