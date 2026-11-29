using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class RoofDropChecks
    {
        private const float Step=1f/120;
        private static readonly Vector3 Gravity=Vector3.down*9.81f;
        private readonly struct Result
        {
            public readonly double First,HeightLoss,InclinationChange,AngularPeak,Loss,Residual;
            public Result(double first,double height,double angle,double angular,double loss,double residual)
            {First=first;HeightLoss=height;InclinationChange=angle;AngularPeak=angular;Loss=loss;Residual=residual;}
        }
        internal static void Run()
        {
            var spin=new RoofDropFixture(150,1);
            var free=spin.CreateSolver(false);
            Vector3 com=spin.Chassis.CenterOfMass(free);
            spin.LaunchSpin(free,1);
            Near(free.AppliedImpulseWork,540.675,.02,"Initial spin energy");
            Require(free.Momentum().magnitude<.01f,"Initial spin linear momentum");
            Vector3 angular=free.AngularMomentum(com);
            Near(angular.z,1081.35,.1,"Initial angular momentum");
            for(int i=0;i<12;i++)free.Step(Step,64,Gravity);
            Vector3 moved=spin.Chassis.CenterOfMass(free);
            Near(moved.y-com.y,-.04905,.001,"Free fall COM");
            Require((free.AngularMomentum(moved)-angular).magnitude<2,"Free flight angular momentum");
            Require(free.ExternalContactImpulse.magnitude==0&&Math.Abs(free.EnergyBalanceResidual())<5,"Free flight ledger");

            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var low=Drop(180,.2f,0,Path.Combine(dir,"roof-inverted-20cm.csv"));
            var high=Drop(180,.5f,0,Path.Combine(dir,"roof-inverted-50cm.csv"));
            var left=Drop(150,.2f,0,Path.Combine(dir,"roof-tilted-left.csv"));
            var right=Drop(-150,.2f,0,Path.Combine(dir,"roof-tilted-right.csv"));
            var rotating=Drop(150,.2f,1,Path.Combine(dir,"roof-initial-spin.csv"));
            Near(low.First,Math.Sqrt(2*.2/9.81),Step+.001,"Low drop time");
            Near(high.First,Math.Sqrt(2*.5/9.81),Step+.001,"High drop time");
            Near(low.HeightLoss,.010085,.003,"Inverted low height loss");
            Near(high.HeightLoss,.014913,.004,"Inverted high height loss");
            Require(high.HeightLoss>low.HeightLoss+.002&&high.Loss>low.Loss*1.5,"Height sensitivity");
            Near(left.HeightLoss,.020819,.005,"Tilted height loss");
            Near(left.HeightLoss,right.HeightLoss,.003,"Mirror height loss");
            Near(left.Loss,right.Loss,150,"Mirror loss");
            Near(left.AngularPeak,right.AngularPeak,100,"Mirror angular response");
            Require(left.AngularPeak>1000&&left.InclinationChange>15&&rotating.AngularPeak>1000,"Rotation response");
            Debug.Log($"VECTOR LAB ROOF DROP PASS | height loss {low.HeightLoss:F4}/{high.HeightLoss:F4} m | tilted angular momentum {left.AngularPeak:F1}");
        }

        private static Result Drop(float angle,float gap,float spin,string path)
        {
            var model=new RoofDropFixture(angle,gap);
            var s=model.CreateSolver();
            model.LaunchSpin(s,spin);
            Vector3 startMomentum=s.Momentum();
            double first=-1,loss=0,inc=0,angular=0,residual=0,height=0;
            float startAngle=model.CabinInclination(s);
            Near(startAngle,Math.Abs(angle),.05,"Initial inclination");
            double initialClearance=double.PositiveInfinity;
            for(int i=0;i<s.NodeCount;i++)initialClearance=Math.Min(initialClearance,s.Position(i).y-model.Node(i).Radius);
            Near(initialClearance,gap,1e-5,"Initial ground clearance");
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,com_x_m,com_y_m,com_z_m,inclination_deg,pillar_height_loss_m,angular_momentum_x,angular_momentum_y,angular_momentum_z,mechanical_j,gravity_work_j,initial_impulse_work_j,crush_work_j,contact_loss_j,projection_j,ledger_residual_j,ground_impulse_y_ns,constraint_count");
                for(int i=0;i<=120;i++)
                {
                    double time=i*(double)Step;
                    Vector3 com=model.Chassis.CenterOfMass(s),l=s.AngularMomentum(com);
                    double tilt=model.CabinInclination(s);
                    double h=model.MaxCabinHeightLoss(s);
                    double e=s.EnergyBalanceResidual();
                    if(first<0&&s.ContactImpulseCount>0)first=time;
                    height=Math.Max(height,h);inc=Math.Max(inc,Math.Abs(tilt-startAngle));
                    angular=Math.Max(angular,Math.Abs(l.z));residual=Math.Max(residual,Math.Abs(e));
                    loss=s.TotalContactKineticLoss;
                    Require((s.Momentum()-startMomentum-Gravity*(model.Chassis.TotalMass*(float)time)-s.ExternalContactImpulse).magnitude<25,
                        "Roof drop momentum ledger");
                    Require(s.MaximumContactPenetration()<1e-4f,"Ground penetration");
                    Require(model.Chassis.CabinMaxAbsStrain(s)<.06f,"Roof drop strain envelope");
                    for(int j=0;j<s.BeamCount;j++)Require(!s.IsBroken(j),"Unexpected low-height fracture");
                    csv.WriteLine(FormattableString.Invariant($"{time:R},{com.x:R},{com.y:R},{com.z:R},{tilt:R},{h:R},{l.x:R},{l.y:R},{l.z:R},{s.MechanicalEnergy():R},{s.GravityWork:R},{s.AppliedImpulseWork:R},{s.CrushAbsorbedWork():R},{loss:R},{s.ContactProjectionEnergy:R},{e:R},{s.ExternalContactImpulse.y:R},{s.StaticConstraintCount}"));
                    if(i<120)s.Step(Step,64,Gravity);
                }
            }
            Require(first>0&&loss>1000&&residual<100&&s.StaticConstraintCount>0,"Roof drop energy/contact envelope");
            s.Reset();
            Require(s.TotalContactKineticLoss==0&&s.StaticConstraintCount==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6&&model.MaxCabinHeightLoss(s)<1e-6,"Roof drop reset");
            return new Result(first,height,inc,angular,loss,residual);
        }
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
