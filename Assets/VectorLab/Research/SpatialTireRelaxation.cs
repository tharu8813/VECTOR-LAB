using System;

namespace VectorLab.Research
{
    // Passive transient traction approximation. State is normalized delivered
    // force, not stored elastic energy. No delayed force may reverse slip,
    // violate the current friction ellipse, or do positive contact work.
    public struct SpatialTireRelaxation
    {
        public const double LongitudinalLength=.15,LateralLength=.25,MinimumSpeed=.5;
        public double Longitudinal {get;private set;}
        public double Lateral {get;private set;}
        public void Reset(){this=default;}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        private static double Normalize(double j,double cap)=>Clamp(j,-cap,cap)/cap;
        internal void CommitDelivered(double jx,double jy,double load,double surface,double dt)
        {
            double capX=load*RefinedTireFriction.LongitudinalMu*surface*dt;
            double capY=load*RefinedTireFriction.LateralMu*surface*dt;
            if(capX<=0||capY<=0){Reset();return;}
            Longitudinal=Normalize(jx,capX);Lateral=Normalize(jy,capY);
        }
        public SpatialCamberTraction.Impulses Step(double targetX,double targetY,double forward,double rim,double lateral,
            double load,double surface,double dt,double inverseMass,double rollingInverse)
        {
            if(!Finite(targetX)||!Finite(targetY)||!Finite(forward)||!Finite(rim)||!Finite(lateral)||
                !Finite(load)||load<0||load>RefinedUnsprungSuspension.MaxTireForce||
                !(surface>=0&&surface<=2)||!(dt>0&&dt<=1.0/120)||
                !Finite(inverseMass)||!Finite(rollingInverse)||inverseMass<=0||rollingInverse<inverseMass)
                throw new ArgumentException("Invalid tire relaxation operating point");
            double capX=load*RefinedTireFriction.LongitudinalMu*surface*dt;
            double capY=load*RefinedTireFriction.LateralMu*surface*dt;
            if(capX<=0||capY<=0){Reset();return default;}
            double speed=Math.Max(MinimumSpeed,Math.Max(Math.Abs(forward),Math.Abs(rim)));
            double ax=1-Math.Exp(-speed*dt/LongitudinalLength);
            double ay=1-Math.Exp(-speed*dt/LateralLength);
            double x=Longitudinal+(Normalize(targetX,capX)-Longitudinal)*ax;
            double y=Lateral+(Normalize(targetY,capY)-Lateral)*ay;
            double slip=rim-forward;
            // Reproject onto the current friction ellipse after independent
            // filtering and reject any component that would inject energy.
            if(x*slip<=0)x=0;
            if(y*lateral>=0)y=0;
            double norm=Math.Sqrt(x*x+y*y);
            if(norm>1){x/=norm;y/=norm;}
            double jx=Math.Sign(x)*Math.Min(Math.Abs(x*capX),Math.Abs(slip)/rollingInverse);
            double jy=Math.Sign(y)*Math.Min(Math.Abs(y*capY),Math.Abs(lateral)/inverseMass);
            // Remember delivered (not unconstrained) force, so a cap or
            // contact loss cannot accumulate a hidden impulse for later.
            Longitudinal=jx/capX;Lateral=jy/capY;
            return new SpatialCamberTraction.Impulses(jx,jy);
        }
    }

    // Synthetic sliding-grip hysteresis. A scalar reduces the existing
    // friction ellipse, never adds an impulse or stores mechanical energy.
    // At crawling speed the original static/low-speed solver is unchanged.
    public struct SpatialSlidingGrip
    {
        public const double MinimumFactor=.72,SlipStart=.18,SlipFull=.65;
        public const double LossTime=.045,RecoveryTime=.18;
        public double Sliding {get;private set;}
        public void Reset(){this=default;}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Smooth(double x)
        {
            x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);
        }
        // Read-only snapshot for controllers evaluated before the tire solve.
        // Do not advance hysteresis from speculative or cached assist queries.
        public double CurrentFactor(double forward,double lateral,double load,double surface)
        {
            if(!Finite(forward)||!Finite(lateral)||Math.Abs(forward)>300||Math.Abs(lateral)>300||
                !(load>=0&&load<=RefinedUnsprungSuspension.MaxTireForce)||!(surface>=0&&surface<=2))
                throw new ArgumentException("Invalid sliding grip sample");
            if(load==0||surface==0)return 1;
            double speedWeight=Smooth((Math.Max(Math.Abs(forward),Math.Abs(lateral))-2)/3);
            return 1-(1-MinimumFactor)*speedWeight*Sliding;
        }
        public double Step(double forward,double rim,double lateral,double load,double surface,double dt)
        {
            if(!Finite(forward)||!Finite(rim)||!Finite(lateral)||Math.Abs(forward)>300||
                Math.Abs(lateral)>300||Math.Abs(rim)>3000||!(load>=0&&load<=RefinedUnsprungSuspension.MaxTireForce)||
                !(surface>=0&&surface<=2)||!(dt>0&&dt<=1.0/120))
                throw new ArgumentException("Invalid sliding grip operating point");
            if(load==0||surface==0){Reset();return 1;}
            double scale=Math.Max(RefinedTireFriction.SpeedFloor,Math.Max(Math.Abs(forward),Math.Abs(rim)));
            double sx=(rim-forward)/scale,sy=lateral/scale;
            double speedWeight=Smooth((Math.Max(Math.Abs(forward),Math.Abs(lateral))-2)/3);
            double target=speedWeight*Smooth((Math.Sqrt(sx*sx+sy*sy)-SlipStart)/(SlipFull-SlipStart));
            double tau=target>Sliding?LossTime:RecoveryTime;
            Sliding+= (target-Sliding)*(1-Math.Exp(-dt/tau));
            Sliding=Math.Max(0,Math.Min(1,Sliding));
            return 1-(1-MinimumFactor)*speedWeight*Sliding;
        }
    }
}
