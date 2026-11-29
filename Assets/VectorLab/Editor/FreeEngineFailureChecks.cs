using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class FreeEngineFailureChecks
    {
        private const float H=1f/120/128;
        private readonly struct Result
        {
            public readonly int Attachments,Mounts;
            public readonly double Release,Fracture,PeakForce,Residual,Work;
            public Result(int attachments,int mounts,double release,double fracture,double force,double residual,double work)
            {Attachments=attachments;Mounts=mounts;Release=release;Fracture=fracture;PeakForce=force;Residual=residual;Work=work;}
        }
        internal static void Run()
        {
            var model=new CasedPowertrainChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var low=Pull(model,100000,36,Path.Combine(dir,"free-engine-pull-100kn.csv"));
            var middle=Pull(model,200000,9,Path.Combine(dir,"free-engine-pull-200kn.csv"));
            var high=Pull(model,400000,12,Path.Combine(dir,"free-engine-pull-400kn.csv"));
            Require(low.Attachments==8&&low.Mounts==0&&low.Fracture==0,"Free low-load retention");
            Require(middle.Attachments==4&&middle.Mounts==8&&middle.Release<0,
                "Failed chassis mounts are not complete engine separation");
            Require(high.Attachments==0&&high.Mounts>=4&&high.Release>0,"Free natural engine separation");
            Near(high.Release,.03515625,.003,"High release time");
            Require(high.Fracture>43000&&high.Fracture<65000&&high.PeakForce>60000,"High fracture/load envelope");
            Require(low.Residual<100&&high.Residual<1500,"Free pull energy envelope");
            Debug.Log($"VECTOR LAB FREE ENGINE FAILURE PASS | attachments {low.Attachments}/{middle.Attachments}/{high.Attachments} | release {high.Release:F6} s");
        }

        private static Result Pull(CasedPowertrainChassis model,float load,int frames,string path)
        {
            // All nodes free, no static ground/wall, no gravity. Firewall
            // and self contacts remain enabled; pull direction is away from
            // firewall. This is not a rearward intrusion or driving crash.
            var s=model.CreateSolver(firewall:true);
            for(int i=0;i<model.NodeCount;i++)Require(!model.Node(i).Fixed,"Unexpected anchor");
            double release=-1,peak=0,residual=0;var seen=new bool[s.BeamCount];
            using(var csv=new StreamWriter(path))
            using(var events=new StreamWriter(Path.ChangeExtension(path,"events.csv")))
            {
                csv.WriteLine("time_s,total_engine_pull_n,attachments,broken_mounts,engine_pz_ns,remaining_pz_ns,engine_gap_m,engine_angular_momentum_x,engine_angular_momentum_y,engine_angular_momentum_z,load_work_j,mechanical_j,damping_j,plastic_j,fracture_j,crush_work_j,contact_loss_j,ledger_residual_j");
                events.WriteLine("time_s,beam,a,b,is_engine_attachment,is_mount,cause,strain,force_n,energy_j");
                for(int k=0;k<frames*128;k++)
                {
                    float applied=release<0?load*Mathf.Min(1,(float)s.ElapsedTime/.02f):0;
                    model.SetBalancedEnginePull(s,applied);
                    s.Step(H,1,Vector3.zero);
                    int remaining=model.EngineAttachmentCount(s);
                    bool changed=false;
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        if(model.IsEngineAttachment(i))peak=Math.Max(peak,Math.Abs(s.BeamAxialForce(i)));
                        if(!s.IsBroken(i)||seen[i])continue;
                        seen[i]=true;changed=true;
                        var b=model.Beam(i);var e=s.Failure(i);
                        Require(model.IsEngineAttachment(i)||model.IsMount(i),"Unexpected nonattachment fracture");
                        Require(e.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                            Math.Abs(e.Strain)>=b.BreakStrain-1e-6,"Unexpected commanded failure");
                        events.WriteLine(FormattableString.Invariant($"{e.Time:R},{i},{b.A},{b.B},{model.IsEngineAttachment(i)},{model.IsMount(i)},{e.Cause},{e.Strain:R},{e.AxialForce:R},{e.EnergyLoss:R}"));
                    }
                    if(remaining==0&&release<0)release=s.ElapsedTime-H;
                    if(changed||(k+1)%128==0||release>=0)
                    {
                        Vector3 engine=model.ComponentMomentum(s,true),rest=s.Momentum()-engine;
                        Vector3 angular=model.ComponentAngularMomentum(s,true);
                        double error=s.EnergyBalanceResidual();
                        residual=Math.Max(residual,Math.Abs(error));
                        Require(s.Momentum().magnitude<5,"Balanced loading linear momentum");
                        Require(s.MaximumContactPenetration()<.003f,"Unexpected penetration");
                        Require(Math.Abs(error)<Math.Max(100,Math.Abs(s.AppliedLoadWork)*.02),"Free pull relative energy error");
                        csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{applied:R},{remaining},{model.BrokenMounts(s)},{engine.z:R},{rest.z:R},{model.EngineReferenceGap(s):R},{angular.x:R},{angular.y:R},{angular.z:R},{s.AppliedLoadWork:R},{s.MechanicalEnergy():R},{s.AxialDampingLoss:R},{s.AxialPlasticLoss:R},{s.FractureEnergyLoss:R},{s.CrushAbsorbedWork():R},{s.TotalContactKineticLoss:R},{error:R}"));
                    }
                    // Stop after a short free-drift observation. Continuing
                    // the synthetic pull after release would inject arbitrary energy.
                    if(release>=0&&s.ElapsedTime>release+.005)break;
                }
            }
            Require(s.TotalContactKineticLoss<.1&&s.ExternalContactImpulse==Vector3.zero,
                "Pull fixture must not be contaminated by impact");
            double fracture=0;
            for(int i=0;i<s.BeamCount;i++)fracture+=s.Failure(i).EnergyLoss;
            Near(fracture,s.FractureEnergyLoss,.02,"Failure ledger sum");
            if(load==400000)
            {
                double front=-1,rear=-1,coupling=-1;
                for(int i=0;i<s.BeamCount;i++)if(model.IsEngineAttachment(i))
                {
                    var b=model.Beam(i);var e=s.Failure(i);
                    Require(e.Cause==NodeBeamSolver.FailureCause.StrainLimit,"Missing natural attachment failure");
                    if(!model.IsMount(i))coupling=Math.Max(coupling,e.Time);
                    else if(b.A==CasedPowertrainChassis.EngineStart+4||b.A==CasedPowertrainChassis.EngineStart+5)
                        front=Math.Max(front,e.Time);
                    else rear=Math.Max(rear,e.Time);
                }
                Require(front>=0&&rear>front&&coupling>rear,"Expected staged failure");
            }
            var result=new Result(model.EngineAttachmentCount(s),model.BrokenMounts(s),release,
                s.FractureEnergyLoss,peak,residual,s.AppliedLoadWork);
            s.Reset();
            Require(model.EngineAttachmentCount(s)==8&&model.BrokenMounts(s)==0&&s.ElapsedTime==0&&
                s.FractureEnergyLoss==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Free failure reset");
            return result;
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
