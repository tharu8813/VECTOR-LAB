using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class CasedPowertrainChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            var model=new CasedPowertrainChassis();
            Require(model.NodeCount==47&&model.BeamCount==186&&model.BendCount==9&&model.CrushCount==8,"Cased topology");
            double mass=0,engine=0,trans=0;int mounts=0;
            var pairs=new HashSet<long>();
            for(int i=0;i<model.NodeCount;i++)
            {
                var n=model.Node(i);mass+=n.Mass;Require(!n.Fixed,"Unexpected support");
                if(i>=CasedPowertrainChassis.EngineStart&&i<CasedPowertrainChassis.TransmissionStart)engine+=n.Mass;
                if(i>=CasedPowertrainChassis.TransmissionStart)trans+=n.Mass;
            }
            Near(mass,1500,.002,"Total mass");Near(engine,140,1e-5,"Engine mass");Near(trans,60,1e-5,"Transmission mass");
            for(int i=0;i<model.BeamCount;i++)
            {
                var b=model.Beam(i);Require(pairs.Add(Key(b.A,b.B)),"Duplicate casing beam");if(model.IsMount(i))mounts++;
            }
            for(int i=0;i<model.CrushCount;i++)
            {var q=model.Crush(i);Require(pairs.Add(Key(q.A,q.B)),"Parallel crush path");}
            Require(mounts==8,"Mount count");
            var free=model.CreateSolver();
            Near(model.EngineReferenceGap(free),.19,1e-5,"Initial engine gap");
            Near(model.ComponentCenter(free,true).z,1.65,1e-5,"Engine center");
            Near(model.ComponentCenter(free,false).z,.65,1e-5,"Transmission center");
            Spin();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var discrete=Strike(model,false,Path.Combine(dir,"cased-underbody-discrete.csv"));
            var swept=Strike(model,true,Path.Combine(dir,"cased-underbody-ccd.csv"));
            Near(discrete.Loss,swept.Loss,3,"Underbody contact loss parity");
            Near(discrete.Mount,swept.Mount,.006,"Underbody mount parity");
            Debug.Log($"VECTOR LAB CASED POWERTRAIN PASS | underbody loss {discrete.Loss:F3} J | peak mount strain {discrete.Mount:P3}");
        }
        private static void Spin()
        {
            var s=CasedPowertrainChassis.CreateIsolatedEngine();
            for(int i=0;i<8;i++)
                s.ApplyImpulse(i,Vector3.Cross(Vector3.forward*2,s.Position(i))*17.5f);
            Near(s.AppliedImpulseWork,24.668,.002,"Spin energy");
            Near(s.AngularMomentum(Vector3.zero).z,24.668,.002,"Spin momentum");
            for(int i=0;i<24;i++)s.Step(Step,128,Vector3.zero);
            Near(s.AngularMomentum(Vector3.zero).z,24.668,.05,"Conserved spin");
            Vector3 axis=s.Position(1)-s.Position(0);
            Near(Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,22.9182,.15,"Casing rotation");
            Require(s.Momentum().magnitude<.02&&Math.Abs(s.EnergyBalanceResidual())<.05,"Spin energy/translation");
            for(int i=0;i<s.BeamCount;i++)
                Require(!s.IsBroken(i),"Casing spin fracture");
        }
        private static (double Loss,double Mount) Strike(CasedPowertrainChassis model,bool ccd,string path)
        {
            var s=model.CreateSolver(true,ccd);
            model.Launch(s,Vector3.down*.5f);
            double mount=0,first=-1,peakResidual=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,engine_y_m,transmission_y_m,engine_reference_gap_m,mount_strain,broken_mounts,engine_angular_momentum_x,engine_angular_momentum_y,engine_angular_momentum_z,contact_loss_j,mechanical_j,damping_j,plastic_j,crush_work_j,energy_residual_j,external_impulse_y_ns");
                for(int i=0;i<=24;i++)
                {
                    double t=i*(double)Step,error=s.EnergyBalanceResidual();
                    if(first<0&&s.BoxContactImpulseCount>0)first=t;
                    mount=Math.Max(mount,model.MaxMountStrain(s));peakResidual=Math.Max(peakResidual,Math.Abs(error));
                    Require((s.Momentum()-Vector3.down*750-s.ExternalContactImpulse).magnitude<5,"Underbody momentum ledger");
                    Require(s.MaximumContactPenetration()<1e-4f&&s.TruncatedSelfDriftTime==0,"Underbody contact envelope");
                    for(int j=0;j<s.BeamCount;j++)Require(!s.IsBroken(j),"Unexpected mild strike fracture");
                    Vector3 angular=model.ComponentAngularMomentum(s,true);
                    csv.WriteLine(FormattableString.Invariant($"{t:R},{model.ComponentCenter(s,true).y:R},{model.ComponentCenter(s,false).y:R},{model.EngineReferenceGap(s):R},{model.MaxMountStrain(s):R},{model.BrokenMounts(s)},{angular.x:R},{angular.y:R},{angular.z:R},{s.TotalContactKineticLoss:R},{s.MechanicalEnergy():R},{s.AxialDampingLoss:R},{s.AxialPlasticLoss:R},{s.CrushAbsorbedWork():R},{error:R},{s.ExternalContactImpulse.y:R}"));
                    if(i<24)s.Step(Step,128,Vector3.zero);
                }
            }
            Near(first,.12,Step+.001,"First underbody contact");
            Require(s.BoxContactImpulseCount>0&&s.ExternalContactImpulse.y>0&&mount>.0001&&s.AxialDampingLoss>0&&
                peakResidual<5,"Underbody load transfer/energy");
            double loss=s.TotalContactKineticLoss;
            Require(loss>0,"Missing underbody loss");
            s.Reset();Require(s.TotalContactKineticLoss==0&&model.BrokenMounts(s)==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Casing reset");
            return(loss,mount);
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
