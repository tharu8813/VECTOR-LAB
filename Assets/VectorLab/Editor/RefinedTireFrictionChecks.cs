using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedTireFrictionChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool Near(double a,double b,double tolerance=1e-8)=>Math.Abs(a-b)<=tolerance;
        public static void Run()
        {
            const double load=4000,radius=.33;
            RefinedTireFriction.Sample Tire(double forward,double lateral,double rim,double normal=load,double surface=1)=>
                RefinedTireFriction.Evaluate(forward,lateral,rim/radius,normal,radius,surface);
            var roll=Tire(20,0,20);
            Require(Near(roll.LongitudinalForce,0)&&roll.LateralForce==0&&Near(roll.ContactPower,0),"Free rolling force");
            var drive=Tire(10,0,12);var brake=Tire(10,0,0);
            Require(drive.LongitudinalForce>0&&drive.ReactionTorque<0&&brake.LongitudinalForce<0&&brake.ReactionTorque>0,"Drive/brake signs");
            Require(Near(drive.LongitudinalForce,load*RefinedTireFriction.LongitudinalMu)&&
                Near(brake.LongitudinalForce,-load*RefinedTireFriction.LongitudinalMu),"Pure longitudinal cap");
            var lateral=Tire(10,3,10);
            Require(Near(lateral.LateralForce,-load*RefinedTireFriction.LateralMu)&&Near(lateral.LongitudinalForce,0),"Pure lateral cap");
            var combined=Tire(10,3,12);
            Require(combined.LongitudinalForce>0&&combined.LateralForce<0&&
                combined.LongitudinalForce<drive.LongitudinalForce&&Math.Abs(combined.LateralForce)<Math.Abs(lateral.LateralForce),"Shared grip budget");
            Require(Near(combined.Utilization,1),"Combined saturation");
            var low=Tire(10,0,10.01);
            Require(low.LongitudinalForce>0&&low.Utilization<1,"Small slip linear response");
            var twice=Tire(10,0,10.01,load*2);
            Require(Near(twice.LongitudinalForce,2*low.LongitudinalForce),"Load scaling");
            var ice=Tire(10,3,12,load,.2);
            Require(Near(ice.LongitudinalForce,.2*combined.LongitudinalForce)&&Near(ice.LateralForce,.2*combined.LateralForce),"Surface grip scaling");
            Require(Tire(0,0,0).Utilization==0,"Stationary tire");
            Require(Tire(0,0,.1).LongitudinalForce>0&&Tire(0,.1,0).LateralForce<0,"Low-speed contact");
            var air=Tire(10,3,12,0);var free=Tire(10,3,12,load,0);
            Require(air.LongitudinalForce==0&&air.LateralForce==0&&air.ReactionTorque==0&&air.ContactPower==0&&
                free.LongitudinalForce==0&&free.LateralForce==0&&free.ReactionTorque==0&&free.ContactPower==0,"Unloaded/frictionless tire");
            var reverse=Tire(-10,3,-12);
            Require(Near(reverse.LongitudinalForce,-combined.LongitudinalForce)&&Near(reverse.LateralForce,combined.LateralForce)&&
                Near(reverse.ReactionTorque,-combined.ReactionTorque),"Reverse symmetry");
            double previous=0;
            for(int i=0;i<=100;i++)
            {
                double force=Tire(10,0,10+i*.02).LongitudinalForce;
                Require(force>=previous-1e-8,"Pure traction monotonicity");previous=force;
            }
            Directory.CreateDirectory("Logs/ResearchHarness");
            using var csv=new StreamWriter("Logs/ResearchHarness/refined-tire-friction.csv");
            csv.WriteLine("forward_m_s,lateral_m_s,rim_m_s,normal_n,surface,longitudinal_slip,lateral_slip,slip_angle_rad,longitudinal_n,lateral_n,reaction_nm,contact_power_w,utilization");
            int count=0;double maxEllipse=0,maxPower=0;
            foreach(double forward in new[]{-30.0,-10,-.01,0,.01,10,30})
            foreach(double side in new[]{-10.0,-.1,0,.1,10})
            foreach(double rim in new[]{-40.0,-10,-.01,0,.01,10,40})
            foreach(double normal in new[]{0.0,1000,4000,20000})
            foreach(double surface in new[]{0.0,.2,1,2})
            {
                var x=Tire(forward,side,rim,normal,surface);
                Require(Finite(x.LongitudinalSlip)&&Finite(x.LateralSlip)&&Finite(x.SlipAngle)&&
                    Finite(x.LongitudinalForce)&&Finite(x.LateralForce)&&Finite(x.ReactionTorque)&&
                    Finite(x.ContactPower)&&Finite(x.Utilization),"Nonfinite tire output");
                Require(x.Utilization>=0&&x.Utilization<=1&&x.ContactPower<=1e-8,"Contact passivity/budget");
                Require(Near(x.ReactionTorque,-x.LongitudinalForce*radius),"Wheel reaction torque");
                if(normal>0&&surface>0)
                {
                    double fx=x.LongitudinalForce/(normal*surface*RefinedTireFriction.LongitudinalMu);
                    double fy=x.LateralForce/(normal*surface*RefinedTireFriction.LateralMu);
                    double ellipse=fx*fx+fy*fy;
                    Require(ellipse<=1+1e-10,"Friction ellipse exceeded");maxEllipse=Math.Max(maxEllipse,ellipse);
                }
                else Require(x.LongitudinalForce==0&&x.LateralForce==0,"Contact with no grip");
                var mirror=Tire(-forward,-side,-rim,normal,surface);
                Require(Near(mirror.LongitudinalForce,-x.LongitudinalForce)&&Near(mirror.LateralForce,-x.LateralForce)&&
                    Near(mirror.ContactPower,x.ContactPower),"Signed slip symmetry");
                maxPower=Math.Max(maxPower,x.ContactPower);count++;
                csv.WriteLine(FormattableString.Invariant($"{forward:R},{side:R},{rim:R},{normal:R},{surface:R},{x.LongitudinalSlip:R},{x.LateralSlip:R},{x.SlipAngle:R},{x.LongitudinalForce:R},{x.LateralForce:R},{x.ReactionTorque:R},{x.ContactPower:R},{x.Utilization:R}"));
            }
            foreach(Action invalid in new Action[]{
                ()=>Tire(double.NaN,0,0),()=>Tire(0,double.PositiveInfinity,0),()=>Tire(0,0,0,-1),
                ()=>Tire(0,0,0,load,-1),()=>Tire(301,0,0),()=>RefinedTireFriction.Evaluate(0,0,0,load,0),
                ()=>RefinedTireFriction.Evaluate(0,0,2001,load)})
            {
                bool rejected=false;try{invalid();}catch(ArgumentException){rejected=true;}
                Require(rejected,"Invalid tire input accepted");
            }
            var tiny=Tire(10,3,12,double.Epsilon,double.Epsilon);
            Require(Finite(tiny.LongitudinalForce)&&Finite(tiny.LateralForce)&&Finite(tiny.ContactPower)&&Finite(tiny.Utilization),"Tiny grip robustness");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB TIRE FRICTION PASS | {count} signed operating points | max ellipse {maxEllipse:F10} | positive contact power {maxPower:F8} W | combined Fx {combined.LongitudinalForce:F2} N Fy {combined.LateralForce:F2} N"));
        }
    }
}
