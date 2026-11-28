using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class EngineReleaseChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            // Explicit fracture must conserve momentum and account for
            // released elastic energy without adding a second impulse.
            var coupon=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(Vector3.zero,2),
                new NodeBeamSolver.NodeSpec(Vector3.right,2)},
                new[]{new NodeBeamSolver.BeamSpec(0,1,2000,0,.3f,.9f,0,0)},trackEnergy:true);
            coupon.ApplyImpulse(1,Vector3.right*2);
            coupon.Step(Step,32,Vector3.zero);
            double before=coupon.MechanicalEnergy(),residual=coupon.EnergyBalanceResidual();
            Vector3 momentum=coupon.Momentum();
            Require(coupon.BreakBeam(0)&&!coupon.BreakBeam(0),"Idempotent release");
            Near(coupon.FractureEnergyLoss,before-coupon.MechanicalEnergy(),1e-5,"Release elastic energy");
            Near(coupon.EnergyBalanceResidual(),residual,1e-5,"Release ledger");
            Require(coupon.Momentum()==momentum,"Release impulse injected");
            coupon.Reset();Require(!coupon.IsBroken(0)&&coupon.FractureEnergyLoss==0,"Release reset");

            var model=new CasedPowertrainChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var control=RunFixture(model,false,Path.Combine(dir,"engine-release-open.csv"));
            var protectedRun=RunFixture(model,true,Path.Combine(dir,"engine-release-firewall.csv"));
            Near(control.Gap,-.093333,.002,"Open reference gap");
            Near(control.Momentum,-280,.05,"Open engine momentum");
            Require(control.Hits==0,"Open reference face contacts");
            Require(protectedRun.Hits>0&&protectedRun.Loss>0&&protectedRun.Momentum>control.Momentum+30,
                "Firewall must transfer released-engine impulse");
            Require(protectedRun.Gap>control.Gap+.03,"Firewall relative gap improvement");
            Debug.Log($"VECTOR LAB ENGINE RELEASE PASS | gap {control.Gap:F4} -> {protectedRun.Gap:F4} m | engine momentum {control.Momentum:F2} -> {protectedRun.Momentum:F2} N*s");
        }
        private static (double Gap,double Momentum,long Hits,double Loss) RunFixture(
            CasedPowertrainChassis model,bool firewall,string path)
        {
            // Discrete, deliberately modest relative speed. Avoid claiming
            // unified CCD handles all persistent deforming-face contacts.
            var s=model.CreateSolver(firewall:firewall);
            Require(model.EngineAttachmentCount(s)==8&&model.BrokenMounts(s)==0,"Initial engine attachments");
            Require(model.ReleaseEngine(s)==8&&model.ReleaseEngine(s)==0&&
                model.EngineAttachmentCount(s)==0&&model.BrokenMounts(s)==4,"Controlled release topology");
            Require(s.FractureEnergyLoss<1e-5,"Unstrained release energy");
            model.ImpulseEngine(s,Vector3.back*2);
            Near(s.AppliedImpulseWork,280,.01,"Engine impulse energy");
            double maxResidual=0,minGap=model.EngineReferenceGap(s);
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,engine_z_m,transmission_z_m,engine_gap_m,engine_pz_ns,rest_pz_ns,engine_attachments,broken_mounts,face_impulses,face_loss_j,self_loss_j,mechanical_j,fracture_j,damping_j,ledger_residual_j,penetration_m");
                for(int i=0;i<=17;i++)
                {
                    double error=s.EnergyBalanceResidual();
                    minGap=Math.Min(minGap,model.EngineReferenceGap(s));
                    maxResidual=Math.Max(maxResidual,Math.Abs(error));
                    Vector3 engine=model.ComponentMomentum(s,true),rest=s.Momentum()-engine;
                    Require((s.Momentum()-Vector3.back*280).magnitude<1,"Released engine momentum");
                    Require(s.MaximumContactPenetration()<.003f,"Released engine penetration");
                    Require(model.EngineAttachmentCount(s)==0&&model.BrokenMounts(s)==4,"Unexpected attachment state");
                    for(int j=0;j<s.BeamCount;j++)
                    {
                        var b=model.Beam(j);
                        bool a=b.A>=CasedPowertrainChassis.EngineStart&&b.A<CasedPowertrainChassis.TransmissionStart;
                        bool z=b.B>=CasedPowertrainChassis.EngineStart&&b.B<CasedPowertrainChassis.TransmissionStart;
                        Require(s.IsBroken(j)==(a!=z),"Unexpected additional fracture");
                    }
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{model.ComponentCenter(s,true).z:R},{model.ComponentCenter(s,false).z:R},{model.EngineReferenceGap(s):R},{engine.z:R},{rest.z:R},{model.EngineAttachmentCount(s)},{model.BrokenMounts(s)},{s.FaceContactImpulseCount},{s.FaceContactKineticLoss:R},{s.SelfContactKineticLoss:R},{s.MechanicalEnergy():R},{s.FractureEnergyLoss:R},{s.AxialDampingLoss:R},{error:R},{s.MaximumContactPenetration():R}"));
                    if(i<17)s.Step(Step,128,Vector3.zero);
                }
            }
            Require(maxResidual<20&&s.SelfContactKineticLoss<.1,"Release comparison energy/contact envelope");
            var result=(minGap,(double)model.ComponentMomentum(s,true).z,s.FaceContactImpulseCount,s.FaceContactKineticLoss);
            s.Reset();
            Require(model.EngineAttachmentCount(s)==8&&model.BrokenMounts(s)==0&&s.FaceContactImpulseCount==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Release restores mounts and ledger");
            return result;
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
