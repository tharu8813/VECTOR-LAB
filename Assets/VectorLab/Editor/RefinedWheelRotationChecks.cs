using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedWheelRotationChecks
    {
        private const double Dt=RefinedWheelRotation.MaximumDt;
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Near(double a,double b,double tolerance=1e-8)=>Math.Abs(a-b)<=tolerance;
        public static void Run()
        {
            var wheel=new RefinedWheelRotation();
            double worstResidual=0,worstAngular=0,worstLinear=0;
            int count=0;
            Directory.CreateDirectory("Logs/ResearchHarness");
            using var csv=new StreamWriter("Logs/ResearchHarness/refined-wheel-rotation.csv");
            csv.WriteLine("scenario,tick,forward_m_s,lateral_m_s,angular_rad_s,rpm,drive_work_j,contact_loss_j,brake_loss_j,residual_j,longitudinal_impulse_ns,lateral_impulse_ns");
            RefinedWheelRotation.Tick Advance(string scenario,int index,double load,double grip,double drive,double brake)
            {
                double before=wheel.KineticEnergy,u=wheel.ForwardSpeed,v=wheel.LateralSpeed,w=wheel.AngularSpeed;
                var step=wheel.Step(Dt,load,grip,drive,brake);
                double residual=Math.Abs(wheel.KineticEnergy-before-step.DriveWork+step.ContactLoss+step.BrakeLoss);
                double angular=Math.Abs(wheel.Inertia*(wheel.AngularSpeed-w)-step.DriveAngularImpulse-step.BrakeAngularImpulse+wheel.Radius*step.LongitudinalImpulse);
                double linear=Math.Max(Math.Abs(wheel.EffectiveMass*(wheel.ForwardSpeed-u)-step.LongitudinalImpulse),
                    Math.Abs(wheel.EffectiveMass*(wheel.LateralSpeed-v)-step.LateralImpulse));
                Require(residual<1e-7&&Math.Abs(step.EnergyResidual)<1e-7&&angular<1e-8&&linear<1e-8,"Discrete momentum/energy balance");
                Require(step.ContactLoss>=-1e-7&&step.BrakeLoss>=-1e-7,"Passive contact/braking");
                if(load*grip>0)
                {
                    double fx=step.LongitudinalImpulse/(Dt*load*grip*RefinedTireFriction.LongitudinalMu);
                    double fy=step.LateralImpulse/(Dt*load*grip*RefinedTireFriction.LateralMu);
                    Require(fx*fx+fy*fy<=1+1e-10,"Impulse ellipse");
                }
                else Require(step.LongitudinalImpulse==0&&step.LateralImpulse==0,"Gripless impulse");
                worstResidual=Math.Max(worstResidual,residual);worstAngular=Math.Max(worstAngular,angular);
                worstLinear=Math.Max(worstLinear,linear);count++;
                csv.WriteLine(FormattableString.Invariant($"{scenario},{index},{wheel.ForwardSpeed:R},{wheel.LateralSpeed:R},{wheel.AngularSpeed:R},{wheel.Rpm:R},{step.DriveWork:R},{step.ContactLoss:R},{step.BrakeLoss:R},{step.EnergyResidual:R},{step.LongitudinalImpulse:R},{step.LateralImpulse:R}"));
                return step;
            }
            for(int i=0;i<480;i++)Advance("airborne-drive",i,0,1,24,0);
            Require(Near(wheel.AngularSpeed,20)&&wheel.ForwardSpeed==0&&Near(wheel.Rpm,20*60/(2*Math.PI)),"Airborne angular acceleration");
            for(int i=0;i<480;i++)Advance("airborne-brake",i,0,1,0,100);
            Require(wheel.AngularSpeed==0,"Brake crossed zero");
            wheel.Reset();
            for(int i=0;i<480;i++)Advance("traction",i,4000,1,400,0);
            Require(wheel.ForwardSpeed>1&&wheel.AngularSpeed>0,"Driven ground acceleration");
            double driven=wheel.ForwardSpeed;
            for(int i=0;i<960;i++)Advance("braking",i,4000,1,0,1000);
            Require(wheel.ForwardSpeed>=-1e-8&&wheel.ForwardSpeed<driven*.1&&Math.Abs(wheel.AngularSpeed)<.01,"Ground braking response");
            wheel.Reset(10,4,10/wheel.Radius);
            for(int i=0;i<480;i++)Advance("combined",i,4000,1,200,0);
            Require(wheel.LateralSpeed>=-1e-8&&wheel.LateralSpeed<.1&&wheel.ForwardSpeed>10,"Combined traction and lateral dissipation");
            wheel.Reset();
            for(int i=0;i<480;i++)Advance("reverse",i,4000,1,-400,0);
            Require(wheel.ForwardSpeed< -1&&wheel.AngularSpeed<0,"Reverse traction");
            for(int i=0;i<960;i++)Advance("reverse-braking",i,4000,1,0,1000);
            Require(wheel.ForwardSpeed<=1e-8&&Math.Abs(wheel.ForwardSpeed)<.2&&Math.Abs(wheel.AngularSpeed)<.01,"Reverse braking response");
            wheel.Reset(.001,.001,0);
            for(int i=0;i<120;i++)
            {
                double slip=wheel.Radius*wheel.AngularSpeed-wheel.ForwardSpeed;
                Advance("near-zero",i,20000,2,0,0);
                double after=wheel.Radius*wheel.AngularSpeed-wheel.ForwardSpeed;
                Require(slip*after>=-1e-14&&wheel.LateralSpeed>=-1e-12,"Contact overshot equilibrium");
            }
            double u0=wheel.ForwardSpeed,v0=wheel.LateralSpeed,w0=wheel.AngularSpeed;
            foreach(Action invalid in new Action[]{
                ()=>wheel.Step(Dt,4000,1,double.NaN,0),()=>wheel.Step(Dt,4000,1,0,-1),
                ()=>wheel.Step(Dt*2,4000,1,0,0),()=>wheel.Step(Dt,4000,-1,0,0),
                ()=>wheel.Reset(0,0,double.PositiveInfinity)})
            {
                bool rejected=false;try{invalid();}catch(ArgumentException){rejected=true;}
                Require(rejected&&wheel.ForwardSpeed==u0&&wheel.LateralSpeed==v0&&wheel.AngularSpeed==w0,"Invalid wheel input mutated state");
            }
            wheel.Reset();Require(wheel.KineticEnergy==0&&wheel.Rpm==0,"Wheel reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB WHEEL ROTATION PASS | {count} ticks | max energy residual {worstResidual:E3} J | angular residual {worstAngular:E3} Nms | linear residual {worstLinear:E3} Ns"));
        }
    }
}
