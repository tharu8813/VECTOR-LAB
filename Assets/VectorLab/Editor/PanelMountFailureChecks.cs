using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PanelMountFailureChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly int Broken;
            public readonly double First,Release,Fracture,Residual,PostReleaseMomentumError;
            public Result(int broken,double first,double release,double fracture,double residual,double post)
            {Broken=broken;First=first;Release=release;Fracture=fracture;Residual=residual;PostReleaseMomentumError=post;}
        }
        internal static void Run()
        {
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var strong=new PanelCoupon();
            var intermediate=new PanelCoupon(mountBreakStrain:.01f);
            var weak=new PanelCoupon(mountBreakStrain:.005f);
            var normal=Impact(strong,6,128,true,Path.Combine(dir,"panel-mount-standard.csv"));
            var open=Impact(weak,6,128,false,Path.Combine(dir,"panel-mount-open.csv"));
            var low=Impact(intermediate,3,128,true,Path.Combine(dir,"panel-mount-low.csv"));
            var partial=Impact(intermediate,6,128,true,Path.Combine(dir,"panel-mount-partial.csv"));
            var full=Impact(weak,6,128,true,Path.Combine(dir,"panel-mount-release.csv"));
            var fine=Impact(weak,6,256,true,Path.Combine(dir,"panel-mount-release-fine.csv"));
            Require(normal.Broken==0&&open.Broken==0&&low.Broken==0,"Unexpected control mount failure");
            Require(partial.Broken>0&&partial.Broken<24&&partial.Release<0,"Partial natural failure");
            Require(full.Broken==24&&fine.Broken==24&&full.Release>full.First&&fine.Release>fine.First,"Full natural release");
            Require(full.Fracture>0&&fine.Fracture>0,"Release fracture energy");
            Require(Math.Abs(full.First-fine.First)<.003,"First fracture refinement");
            Require(full.PostReleaseMomentumError<.05&&fine.PostReleaseMomentumError<.05,"Released assembly momentum");
            Debug.Log($"VECTOR LAB PANEL MOUNT FAILURE PASS | intact/partial/released 24/{24-partial.Broken}/0 | release {full.Release:F6}/{fine.Release:F6} s | fracture {full.Fracture:F3}/{fine.Fracture:F3} J");
        }
        private static Result Impact(PanelCoupon model,float speed,int substeps,bool contact,string path)
        {
            var s=model.CreateImpactSolver(contact);
            s.ApplyImpulse(PanelCoupon.StrikerIndex,Vector3.down*(speed*PanelCoupon.StrikerMass));
            double initial=s.AppliedImpulseWork,peak=0,raw=0,firstContact=-1,release=-1,postError=0;
            Vector3 releaseMomentum=Vector3.zero,releaseCenter=Vector3.zero;
            int previous=24;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,intact_mounts,panel_com_y_m,striker_y_m,fracture_j,plastic_j,contact_loss_j,ledger_j,raw_j,post_release_momentum_error_ns");
                for(int frame=0;frame<=90;frame++)
                {
                    int intact=model.IntactMounts(s);
                    Require(intact<=previous,"Mount failure reversed");previous=intact;
                    double time=s.ElapsedTime,e=s.EnergyBalanceResidual();
                    peak=Math.Max(peak,Math.Abs(e)/initial);
                    raw=Math.Max(raw,Math.Abs(e+s.ContactProjectionEnergy)/initial);
                    if(firstContact<0&&s.FaceContactImpulseCount>0)firstContact=time;
                    Vector3 center=Center(s);
                    if(intact==0&&release<0)
                    {
                        release=time;releaseMomentum=s.Momentum();releaseCenter=center;
                    }
                    if(release>=0)
                        postError=Math.Max(postError,(s.Momentum()-releaseMomentum).magnitude);
                    for(int i=0;i<model.MountStart;i++)Require(!s.IsBroken(i),"Panel skin fractured");
                    for(int i=PanelCoupon.AnchorStart;i<model.NodeCount;i++)
                        Require(s.Position(i)==model.Node(i).Position,"Anchor moved");
                    Require(s.MaximumContactPenetration()<.001,"Mount fixture penetration");
                    csv.WriteLine(FormattableString.Invariant($"{time:R},{intact},{center.y:R},{s.Position(PanelCoupon.StrikerIndex).y:R},{s.FractureEnergyLoss:R},{s.AxialPlasticLoss:R},{s.FaceContactKineticLoss:R},{e:R},{e+s.ContactProjectionEnergy:R},{postError:R}"));
                    if(frame<90)s.Step(Step,substeps,Vector3.zero);
                }
            }
            int broken=24-model.IntactMounts(s);
            double first=-1,last=-1,sum=0;
            using(var csv=new StreamWriter(Path.ChangeExtension(path,"events.csv")))
            {
                csv.WriteLine("beam,time_s,strain,axial_force_n,fracture_energy_j,cause");
                for(int i=model.MountStart;i<model.BeamCount;i++)
                {
                    var f=s.Failure(i);
                    if(!s.IsBroken(i))
                    {
                        Require(f.Cause==NodeBeamSolver.FailureCause.None,"Intact failure metadata");continue;
                    }
                    Require(f.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                        Math.Abs(f.Strain)+1e-7>=model.MountBreakStrain&&f.EnergyLoss>0,"Natural failure event");
                    Require(contact&&f.Time>=.2/speed-.001,"Failure before surface contact");
                    first=first<0?f.Time:Math.Min(first,f.Time);last=Math.Max(last,f.Time);sum+=f.EnergyLoss;
                    csv.WriteLine(FormattableString.Invariant($"{i},{f.Time:R},{f.Strain:R},{f.AxialForce:R},{f.EnergyLoss:R},{f.Cause}"));
                }
            }
            Require(Math.Abs(sum-s.FractureEnergyLoss)<.001,"Fracture ledger");
            Require(peak<.03&&raw<.03,"Mount failure energy envelope");
            if(contact)Require(firstContact>0&&s.FaceContactImpulseCount>0,"Missing striker contact");
            else Require(s.FaceContactImpulseCount==0&&broken==0,"Open mount control");
            if(release>=0)
            {
                Require(last<=release+1e-6&&release-last<=Step+.001,"Release event time");
                Require((Center(s)-releaseCenter).magnitude>.05,"Detached panel did not move");
            }
            Debug.Log($"VECTOR LAB PANEL MOUNT | {model.MountBreakStrain:P2} | {speed:F0} m/s {substeps} | contact {contact} | broken {broken} | first {first:F6} | release {release:F6} | fracture {sum:F3} J | ledger {peak:P3} | raw {raw:P3}");
            var result=new Result(broken,first,release,sum,peak,postError);
            s.Reset();
            Require(model.IntactMounts(s)==24&&s.FractureEnergyLoss==0&&s.FaceContactImpulseCount==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Natural mount reset");
            for(int i=model.MountStart;i<model.BeamCount;i++)
                Require(s.Failure(i).Cause==NodeBeamSolver.FailureCause.None,"Failure reset");
            return result;
        }
        private static Vector3 Center(NodeBeamSolver s)
        {
            Vector3 p=Vector3.zero;
            for(int i=0;i<PanelCoupon.PanelNodes;i++)p+=s.Position(i);
            return p/PanelCoupon.PanelNodes;
        }
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
