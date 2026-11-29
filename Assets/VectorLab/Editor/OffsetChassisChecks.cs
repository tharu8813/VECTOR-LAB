using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class OffsetChassisChecks
    {
        private const float Step=1f/120f;
        private const int Substeps=32;
        private static readonly ResearchChassis.Zone Front=ResearchChassis.Zone.FrontCrush;
        private readonly struct Result
        {
            public readonly double Left,Right,LeftWork,RightWork,Yaw,PeakYaw,PeakResidual;
            public Result(double l,double r,double lw,double rw,double yaw,double peakYaw,double residual)
            {Left=l;Right=r;LeftWork=lw;RightWork=rw;Yaw=yaw;PeakYaw=peakYaw;PeakResidual=residual;}
        }

        internal static void Run()
        {
            var model=new ResearchChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var slow=Impact(model,true,3,Path.Combine(dir,"offset-left-3.csv"));
            var left=Impact(model,true,4,Path.Combine(dir,"offset-left-4.csv"));
            var right=Impact(model,false,4,Path.Combine(dir,"offset-right-4.csv"));
            Require(slow.Left>.18&&slow.Right<.025,"Low-speed crush localization");
            Require(left.Left>slow.Left+.08&&left.Left>left.Right+.25,"Speed-dependent asymmetric crush");
            Require(left.LeftWork>left.RightWork*10&&right.RightWork>right.LeftWork*10,"Work localization");
            Near(left.Left,.34474,.015,"Offset reference crush");
            Near(left.Right,.01294,.015,"Opposite rail reference crush");
            Near(left.Yaw,-17.701,1.5,"Left offset yaw reference");
            Near(left.Left,right.Right,.006,"Mirrored impacted rails");
            Near(left.Right,right.Left,.006,"Mirrored opposite rails");
            Near(left.Yaw,-right.Yaw,.5,"Mirrored yaw");
            Near(left.LeftWork,right.RightWork,150,"Mirrored work");
            Debug.Log($"VECTOR LAB OFFSET CHASSIS PASS | left/right {left.Left:F3}/{left.Right:F3} m | yaw {left.Yaw:F2} deg | energy residual {left.PeakResidual:P2}");
        }

        private static Result Impact(ResearchChassis model,bool left,float speed,string path)
        {
            var solver=model.CreateOffsetImpactSolver(left);
            model.Launch(solver,speed);
            double initial=.5*model.TotalMass*speed*speed;
            Vector3 initialMomentum=Vector3.forward*(model.TotalMass*speed);
            double peakResidual=0,peakYaw=0,priorWork=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,left_crush_m,right_crush_m,left_work_j,right_work_j,cabin_yaw_deg,cabin_max_abs_strain,mechanical_j,total_crush_work_j,contact_loss_j,energy_residual_j,external_impulse_x_ns,external_impulse_y_ns,external_impulse_z_ns,angular_momentum_y_kgm2s,max_penetration_m,box_impulses");
                for(int i=0;i<=48;i++)
                {
                    double work=solver.CrushAbsorbedWork();
                    double residual=solver.MechanicalEnergy()+work+solver.TotalContactKineticLoss-initial;
                    double yaw=model.CabinYawDegrees(solver);
                    float penetration=solver.MaximumContactPenetration();
                    peakResidual=Math.Max(peakResidual,Math.Abs(residual)/initial);
                    peakYaw=Math.Max(peakYaw,Math.Abs(yaw));
                    Require(work>=priorWork-1e-6,"Offset crush work decreased");
                    priorWork=work;
                    Require((solver.Momentum()-initialMomentum-solver.ExternalContactImpulse).magnitude<8,
                        "Offset vector momentum ledger");
                    Require(penetration<1e-4f,"Offset contact penetration");
                    Require(model.CabinMaxAbsStrain(solver)<.015f,"Offset cabin strain envelope");
                    for(int j=0;j<solver.BeamCount;j++) Require(!solver.IsBroken(j),"Unexpected fracture in low-speed fixture");
                    Vector3 impulse=solver.ExternalContactImpulse;
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{model.MeanSidePermanentCrush(solver,Front,true):R},{model.MeanSidePermanentCrush(solver,Front,false):R},{model.SideCrushWork(solver,Front,true):R},{model.SideCrushWork(solver,Front,false):R},{yaw:R},{model.CabinMaxAbsStrain(solver):R},{solver.MechanicalEnergy():R},{work:R},{solver.TotalContactKineticLoss:R},{residual:R},{impulse.x:R},{impulse.y:R},{impulse.z:R},{solver.AngularMomentum(Vector3.zero).y:R},{penetration:R},{solver.BoxContactImpulseCount}"));
                    if(i<48) solver.Step(Step,Substeps,Vector3.zero);
                }
            }
            Require(solver.BoxContactImpulseCount>0&&peakResidual<.05&&peakYaw>8,"Offset impact envelope");
            var result=new Result(model.MeanSidePermanentCrush(solver,Front,true),
                model.MeanSidePermanentCrush(solver,Front,false),model.SideCrushWork(solver,Front,true),
                model.SideCrushWork(solver,Front,false),model.CabinYawDegrees(solver),peakYaw,peakResidual);
            solver.Reset();
            Require(solver.BoxContactImpulseCount==0&&solver.CrushAbsorbedWork()==0&&
                solver.TotalContactKineticLoss==0&&Math.Abs(model.CabinYawDegrees(solver))<1e-5,"Offset reset");
            return result;
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
