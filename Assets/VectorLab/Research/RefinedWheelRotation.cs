using System;

namespace VectorLab.Research
{
    // Isolated wheel spin and horizontal effective-mass coupon. This is
    // deliberately not yet a force adapter for the deformable chassis.
    public sealed class RefinedWheelRotation
    {
        public const double DefaultInertia=1.2,DefaultEffectiveMass=375;
        public const double MaximumTorque=5000,MaximumDt=1.0/480;
        public double Inertia { get; }
        public double EffectiveMass { get; }
        public double Radius { get; }
        public double AngularSpeed { get; private set; }
        public double ForwardSpeed { get; private set; }
        public double LateralSpeed { get; private set; }
        public double KineticEnergy=>Energy(ForwardSpeed,LateralSpeed,AngularSpeed);
        public double Rpm=>AngularSpeed*60/(2*Math.PI);
        public readonly struct Tick
        {
            public readonly double LongitudinalImpulse,LateralImpulse,DriveAngularImpulse,BrakeAngularImpulse;
            public readonly double DriveWork,ContactLoss,BrakeLoss,EnergyResidual;
            public Tick(double jx,double jy,double drive,double brake,double work,double contact,double loss,double residual)
            {LongitudinalImpulse=jx;LateralImpulse=jy;DriveAngularImpulse=drive;BrakeAngularImpulse=brake;
                DriveWork=work;ContactLoss=contact;BrakeLoss=loss;EnergyResidual=residual;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private double Energy(double u,double v,double w)=>.5*EffectiveMass*(u*u+v*v)+.5*Inertia*w*w;
        public RefinedWheelRotation(double inertia=DefaultInertia,double effectiveMass=DefaultEffectiveMass,
            double radius=RefinedUnsprungSuspension.Radius)
        {
            if(!Finite(inertia)||inertia<.1||inertia>20||!Finite(effectiveMass)||effectiveMass<10||effectiveMass>2000||
                !Finite(radius)||radius<.05||radius>1.5)throw new ArgumentException("Invalid wheel coupon parameters");
            Inertia=inertia;EffectiveMass=effectiveMass;Radius=radius;
        }
        public void Reset(double forward=0,double lateral=0,double angular=0)
        {
            ValidateState(forward,lateral,angular);
            ForwardSpeed=forward;LateralSpeed=lateral;AngularSpeed=angular;
        }
        private static void ValidateState(double u,double v,double w)
        {
            if(!Finite(u)||!Finite(v)||!Finite(w)||Math.Abs(u)>300||Math.Abs(v)>300||Math.Abs(w)>2000)
                throw new ArgumentException("Wheel state outside research range");
        }
        // Operator splitting: drive, contact, then brake. Clamp contact
        // impulses to the exact no-slip impulse of each relative DOF so
        // explicit integration cannot cross zero and inject energy.
        // Independent clamps only reduce demand within the friction ellipse.
        public Tick Step(double dt,double normalLoad,double surface,double driveTorque,double brakeTorque)
        {
            if(!Finite(dt)||dt<=0||dt>MaximumDt||!Finite(driveTorque)||Math.Abs(driveTorque)>MaximumTorque||
                !Finite(brakeTorque)||brakeTorque<0||brakeTorque>MaximumTorque)
                throw new ArgumentException("Invalid wheel tick");
            double u=ForwardSpeed,v=LateralSpeed,w=AngularSpeed;
            double initial=Energy(u,v,w);
            double drive=driveTorque*dt;
            w+=drive/Inertia;
            ValidateState(u,v,w);
            double driven=Energy(u,v,w);
            var tire=RefinedTireFriction.Evaluate(u,v,w,normalLoad,Radius,surface);
            double slip=Radius*w-u;
            double inverse=1/EffectiveMass+Radius*Radius/Inertia;
            double jx=tire.LongitudinalForce*dt,jy=tire.LateralForce*dt;
            jx=Math.Sign(jx)*Math.Min(Math.Abs(jx),Math.Abs(slip)/inverse);
            jy=Math.Sign(jy)*Math.Min(Math.Abs(jy),Math.Abs(v)*EffectiveMass);
            u+=jx/EffectiveMass;v+=jy/EffectiveMass;w-=jx*Radius/Inertia;
            double contacted=Energy(u,v,w);
            double brake=-Math.Sign(w)*Math.Min(brakeTorque*dt,Math.Abs(w)*Inertia);
            w+=brake/Inertia;
            // Exact zero for a fully stopped wheel; no sign reversal.
            if(Math.Abs(w)<1e-12)w=0;
            ValidateState(u,v,w);
            double final=Energy(u,v,w);
            double work=driven-initial,contactLoss=driven-contacted,brakeLoss=contacted-final;
            double residual=final-initial-work+contactLoss+brakeLoss;
            if(!Finite(final)||contactLoss< -1e-7||brakeLoss< -1e-7||!Finite(residual))
                throw new InvalidOperationException("Wheel energy audit failed");
            ForwardSpeed=u;LateralSpeed=v;AngularSpeed=w;
            return new Tick(jx,jy,drive,brake,work,contactLoss,brakeLoss,residual);
        }
    }
}
