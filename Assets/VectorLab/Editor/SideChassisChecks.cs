using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SideChassisChecks
    {
        private const float Step=1f/120f;
        private readonly struct Result
        {
            public readonly double Intrusion,Opposite,Closure,Residual,ComTravel,LedgerResidual,Projection,RestingLoss;
            public Result(double intrusion,double opposite,double closure,double residual,double travel,double ledger,double projection,double resting)
            {Intrusion=intrusion;Opposite=opposite;Closure=closure;Residual=residual;ComTravel=travel;LedgerResidual=ledger;Projection=projection;RestingLoss=resting;}
        }

        internal static void Run()
        {
            var model=new ResearchChassis();
            GeometryChecks(model);
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var slow=Impact(model,true,3,128,Path.Combine(dir,"side-left-3-128.csv"));
            var coarse=Impact(model,true,4,32,Path.Combine(dir,"side-left-4-32.csv"));
            var left=Impact(model,true,4,128,Path.Combine(dir,"side-left-4-128.csv"));
            var right=Impact(model,false,4,128,Path.Combine(dir,"side-right-4-128.csv"));
            var swept=Impact(model,true,4,32,Path.Combine(dir,"side-left-4-32-ccd.csv"),true);
            Near(swept.Intrusion,coarse.Intrusion,.004,"CCD comparison geometry");
            Require(coarse.RestingLoss>100&&left.RestingLoss>20&&left.RestingLoss<coarse.RestingLoss*.5,
                "Resting constraint classification/refinement");
            Require(coarse.Projection>100&&left.Projection>0&&left.Projection<coarse.Projection*.5,
                "Projection energy refinement");
            Require(swept.LedgerResidual<.15&&Math.Abs(swept.Projection)<coarse.Projection*.2,
                "CCD comparison envelope");
            Near(slow.Intrusion,.03183,.004,"Slow intrusion reference");
            Near(left.Intrusion,.04116,.004,"Side intrusion reference");
            Near(left.Closure,.02487,.004,"Side width loss reference");
            Require(left.Intrusion>slow.Intrusion+.004&&left.Intrusion>left.Opposite*2,
                "Side deformation not localized or speed dependent.");
            Require(left.ComTravel>.15&&left.ComTravel>left.Intrusion*3,
                "Side translation diagnostic not exercised.");
            Near(left.Intrusion,right.Intrusion,.002,"Mirrored intrusion");
            Near(left.Closure,right.Closure,.002,"Mirrored width loss");
            Near(left.Intrusion,coarse.Intrusion,.002,"Intrusion convergence");
            Require(left.Residual<.04&&right.Residual<.04&&slow.Residual<.04&&
                left.Residual<coarse.Residual*.65,"Side energy refinement failed.");
            Debug.Log($"VECTOR LAB SIDE CHASSIS PASS | intrusion {left.Intrusion:F4} m | width loss {left.Closure:F4} m | energy residual {coarse.Residual:P2} -> {left.Residual:P2}");
        }

        private static void GeometryChecks(ResearchChassis model)
        {
            var rotation=Quaternion.Euler(23,37,-18);
            Vector3 offset=new Vector3(13,-6,9);
            Func<int,Vector3> rigid=i=>rotation*model.Node(i).Position+offset;
            foreach(bool left in new[]{true,false})
            {
                var initial=ResearchChassis.MeasureSideGeometry(i=>model.Node(i).Position,left,model.Width);
                var moved=ResearchChassis.MeasureSideGeometry(rigid,left,model.Width);
                Near(initial.PeakInward,0,1e-6,"Initial intrusion");
                Near(moved.PeakInward,0,1e-5,"Rigid transform intrusion");
                Near(moved.PeakWidthLoss,0,1e-5,"Rigid transform width loss");
            }
            Func<int,Vector3> distorted=i=>rotation*(model.Node(i).Position+
                (i==8||i==10?Vector3.right*.1f:Vector3.zero))+offset;
            var shape=ResearchChassis.MeasureSideGeometry(distorted,true,model.Width);
            Near(shape.LowerIntrusion,.1,1e-5,"Known lower intrusion");
            Near(shape.UpperIntrusion,.1,1e-5,"Known upper intrusion");
            Near(shape.PeakWidthLoss,.1,1e-5,"Known width loss");
        }

        private static Result Impact(ResearchChassis model,bool left,float speed,int substeps,string path,bool continuous=false)
        {
            var solver=model.CreateSideImpactSolver(left,trackEnergy:true,continuous:continuous);
            Vector3 startCom=model.CenterOfMass(solver);
            model.LaunchSide(solver,speed,left);
            Vector3 initialMomentum=Vector3.right*(left?-1:1)*model.TotalMass*speed;
            double initial=.5*model.TotalMass*speed*speed;
            double peak=0,opposite=0,closure=0,error=0,travel=0,priorWork=0,ledgerPeak=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,lower_intrusion_m,upper_intrusion_m,opposite_intrusion_m,lower_width_loss_m,upper_width_loss_m,com_x_m,com_y_m,com_z_m,cabin_yaw_deg,cabin_max_abs_strain,mechanical_j,crush_work_j,contact_loss_j,energy_residual_j,external_impulse_x_ns,external_impulse_y_ns,external_impulse_z_ns,max_penetration_m,ledger_residual_j,projection_energy_j,resting_normal_loss_j,unclassified_normal_loss_j,friction_loss_j,ccd_truncated_s");
                for(int i=0;i<=48;i++)
                {
                    var shape=model.MeasureSideDeformation(solver,left);
                    var other=model.MeasureSideDeformation(solver,!left);
                    Vector3 com=model.CenterOfMass(solver)-startCom;
                    Vector3 impulse=solver.ExternalContactImpulse;
                    double work=solver.CrushAbsorbedWork();
                    double residual=solver.MechanicalEnergy()+work+solver.TotalContactKineticLoss-initial;
                    double ledger=solver.EnergyBalanceResidual();
                    ledgerPeak=Math.Max(ledgerPeak,Math.Abs(ledger)/initial);
                    Require(Math.Abs(ledger-(residual-solver.ContactProjectionEnergy))<1,
                        "Side ledger identity");
                    Require(solver.RestingConstraintNormalLoss>=0&&solver.UnclassifiedContactNormalLoss>=-1e-5,
                        "Contact loss partition");
                    Require(solver.TruncatedSelfDriftTime==0,"Side CCD drift truncated");
                    peak=Math.Max(peak,shape.PeakInward);opposite=Math.Max(opposite,other.PeakInward);
                    closure=Math.Max(closure,shape.PeakWidthLoss);travel=Math.Max(travel,Math.Abs(com.x));
                    error=Math.Max(error,Math.Abs(residual)/initial);
                    Require(work>=priorWork-1e-6,"Nonmonotone side crush work");priorWork=work;
                    Require((solver.Momentum()-initialMomentum-impulse).magnitude<12,"Side momentum ledger");
                    float penetration=solver.MaximumContactPenetration();
                    Require(penetration<1e-4&&model.CabinMaxAbsStrain(solver)<.06,"Side geometry envelope");
                    for(int j=0;j<solver.BeamCount;j++) Require(!solver.IsBroken(j),"Unexpected low-speed side fracture");
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{shape.LowerIntrusion:R},{shape.UpperIntrusion:R},{other.PeakInward:R},{shape.LowerWidthLoss:R},{shape.UpperWidthLoss:R},{com.x:R},{com.y:R},{com.z:R},{model.CabinYawDegrees(solver):R},{model.CabinMaxAbsStrain(solver):R},{solver.MechanicalEnergy():R},{work:R},{solver.TotalContactKineticLoss:R},{residual:R},{impulse.x:R},{impulse.y:R},{impulse.z:R},{penetration:R},{ledger:R},{solver.ContactProjectionEnergy:R},{solver.RestingConstraintNormalLoss:R},{solver.UnclassifiedContactNormalLoss:R},{solver.ContactFrictionLoss:R},{solver.TruncatedSelfDriftTime:R}"));
                    if(i<48) solver.Step(Step,substeps,Vector3.zero);
                }
            }
            Require(solver.BoxContactImpulseCount>0&&error<.13,"Side contact or diagnostic envelope");
            double projection=solver.ContactProjectionEnergy,resting=solver.RestingConstraintNormalLoss;
            solver.Reset();
            Require(solver.BoxContactImpulseCount==0&&solver.CrushAbsorbedWork()==0&&
                model.MeasureSideDeformation(solver,left).PeakInward<1e-6&&
                (model.CenterOfMass(solver)-startCom).magnitude<1e-6,"Side reset");
            return new Result(peak,opposite,closure,error,travel,ledgerPeak,projection,resting);
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
