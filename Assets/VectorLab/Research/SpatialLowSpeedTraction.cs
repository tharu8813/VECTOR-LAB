using System;

namespace VectorLab.Research
{
    // Passive single-slice sticking approximation. Solve the two tangent
    // slip constraints then scale to the existing combined friction ellipse.
    // No velocity lock, extra impulse pass, or additional friction capacity.
    public static class SpatialLowSpeedTraction
    {
        public const double FullSpeed=.15,ExitSpeed=.6;
        public readonly struct Result
        {
            public readonly double Longitudinal,Lateral,Weight,Utilization;
            public readonly bool Saturated;
            public Result(double longitudinal,double lateral,double weight,double utilization,bool saturated)
            {Longitudinal=longitudinal;Lateral=lateral;Weight=weight;Utilization=utilization;Saturated=saturated;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public static Result Evaluate(double u,double rim,double v,double dynamicX,double dynamicY,
            double load,double surface,double dt,double inverse,double rollingInverse)
        {
            if(!Finite(u)||!Finite(rim)||!Finite(v)||!Finite(dynamicX)||!Finite(dynamicY)||
                !(load>=0&&load<=RefinedUnsprungSuspension.MaxTireForce)||!(surface>=0&&surface<=2)||
                !(dt>0&&dt<=1.0/120)||!Finite(inverse)||!Finite(rollingInverse)||inverse<=0||rollingInverse<inverse)
                throw new ArgumentException("Invalid low speed contact");
            double speed=Math.Max(Math.Abs(v),Math.Max(Math.Abs(u),Math.Abs(rim)));
            double t=Math.Max(0,Math.Min(1,(speed-FullSpeed)/(ExitSpeed-FullSpeed)));
            double weight=1-t*t*(3-2*t);
            if(weight==0)return new Result(dynamicX,dynamicY,0,0,false);
            double capX=load*surface*RefinedTireFriction.LongitudinalMu*dt;
            double capY=load*surface*RefinedTireFriction.LateralMu*dt;
            if(capX<=0||capY<=0)return default;
            double slip=rim-u;
            double x=slip/rollingInverse,y=-v/inverse;
            // Normalize demands using the common budget. Scale the full
            // vector so each component still moves toward zero slip.
            double nx=x/capX,ny=y/capY,norm=Math.Sqrt(nx*nx+ny*ny);
            bool saturated=norm>1;
            if(saturated)
            {
                // Tiny positive friction coefficients may overflow the
                // normalized demand; zero is a conservative finite limit.
                if(!Finite(norm)){x=y=0;}
                else{x/=norm;y/=norm;}
            }
            double jx=dynamicX+(x-dynamicX)*weight;
            double jy=dynamicY+(y-dynamicY)*weight;
            // Both input endpoints are passive and ellipse-bounded; convex
            // interpolation preserves those properties. Project again only
            // to absorb roundoff at the budget boundary.
            double utilization=Math.Sqrt((jx/capX)*(jx/capX)+(jy/capY)*(jy/capY));
            if(utilization>1){jx/=utilization;jy/=utilization;utilization=1;}
            return new Result(jx,jy,weight,utilization,saturated);
        }
    }
}
