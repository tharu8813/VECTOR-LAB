using System;

namespace VectorLab.Research
{
    // Alternating passive contact/brake impulses at low speed. A single
    // cumulative ellipse path-length budget and a single absolute brake
    // budget are shared across passes. Not an exact complementarity solve.
    public static class SpatialLowSpeedBrakeCoupling
    {
        public const int Passes=8;
        public readonly struct Result
        {
            public readonly double Longitudinal,Lateral,Spin,BrakeImpulse,ContactLoss,BrakeLoss,FrictionUsed,BrakeUsed;
            public Result(double x,double y,double spin,double brake,double contactLoss,double brakeLoss,double frictionUsed,double brakeUsed)
            {Longitudinal=x;Lateral=y;Spin=spin;BrakeImpulse=brake;ContactLoss=contactLoss;BrakeLoss=brakeLoss;FrictionUsed=frictionUsed;BrakeUsed=brakeUsed;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static Result Evaluate(double u,double v,double w,double baselineX,double baselineY,
            double radius,double inertia,double inverse,double capX,double capY,double brakeBudget,double weight)
        {
            if(!Finite(u)||!Finite(v)||!Finite(w)||!Finite(baselineX)||!Finite(baselineY)||
                !(radius>0)||!Finite(radius)||!(inertia>0)||!Finite(inertia)||!(inverse>0)||!Finite(inverse)||
                !(capX>0)||!Finite(capX)||!(capY>0)||!Finite(capY)||!(brakeBudget>=0)||!Finite(brakeBudget)||!(weight>=0&&weight<=1))
                throw new ArgumentException("Invalid low speed coupled contact");
            double rolling=inverse+radius*radius/inertia;
            double jx=0,jy=0,b=0,contactLoss=0,brakeLoss=0,frictionUsed=0,brakeUsed=0;
            void Contact(double x,double y)
            {
                double slip=radius*w-u;
                // Each increment is passive and does not overshoot slip.
                x=Math.Sign(x)==Math.Sign(slip)?Math.Sign(x)*Math.Min(Math.Abs(x),Math.Abs(slip)/rolling):0;
                y=Math.Sign(y)==-Math.Sign(v)?Math.Sign(y)*Math.Min(Math.Abs(y),Math.Abs(v)/inverse):0;
                double norm=Math.Sqrt((x/capX)*(x/capX)+(y/capY)*(y/capY));
                double available=Math.Max(0,1-frictionUsed);
                if(!Finite(norm))return;
                if(norm>available){x*=available/norm;y*=available/norm;norm=available;}
                contactLoss+=x*slip-y*v-.5*(rolling*x*x+inverse*y*y);
                u+=inverse*x;v+=inverse*y;w-=radius*x/inertia;
                jx+=x;jy+=y;frictionUsed+=norm;
            }
            void Brake(double allowance)
            {
                double impulse=-Math.Sign(w)*Math.Min(Math.Min(Math.Max(0,brakeBudget-brakeUsed),allowance),Math.Abs(w)*inertia);
                double next=w+impulse/inertia;
                brakeLoss+=.5*inertia*(w*w-next*next);
                w=next;b+=impulse;brakeUsed+=Math.Abs(impulse);
            }
            Contact(baselineX*(1-weight),baselineY*(1-weight));
            Brake(brakeBudget*(1-weight));
            // The remaining fraction of each budget is consumed by
            // alternating passes; no extra capacity is created.
            double phaseLimit=brakeBudget-brakeUsed;
            for(int i=0;i<Passes;i++)
            {
                Contact(weight*(radius*w-u)/rolling,-weight*v/inverse);
                Brake(i==Passes-1?brakeBudget:phaseLimit/Passes);
            }
            return new Result(jx,jy,w,b,contactLoss,brakeLoss,frictionUsed,brakeUsed);
        }
    }
}
