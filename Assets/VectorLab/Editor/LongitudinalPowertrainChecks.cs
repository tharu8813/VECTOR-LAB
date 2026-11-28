using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class LongitudinalPowertrainChecks
    {
        private const float Step=1f/120;
        private const double EnergyGate=.02;
        private readonly struct Result
        {
            public readonly double Gap,MaxGap,Crush,FaceLoss,FirstHit,FirstFace,PeakResidual,RawResidual,Initial;
            public readonly long FaceHits;
            public readonly int Broken;
            public Result(double gap,double maxGap,double crush,double faceLoss,double firstHit,double firstFace,
                double peakResidual,double rawResidual,double initial,long faceHits,int broken)
            {Gap=gap;MaxGap=maxGap;Crush=crush;FaceLoss=faceLoss;FirstHit=firstHit;FirstFace=firstFace;
                PeakResidual=peakResidual;RawResidual=rawResidual;Initial=initial;FaceHits=faceHits;Broken=broken;}
            public double RelativeResidual=>PeakResidual/Initial;
        }

        // Normal research suite records the known unresolved persistent
        // contact energy gate instead of calling the fixture validated.
        internal static void Run()=>RunAll(false);
        // Explicit Unity -executeMethod entry point for quality gating.
        public static void RunStrict()=>RunAll(true);

        private static void RunAll(bool strict)
        {
            var model=new CasedPowertrainChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var wall3=Impact(model,3,false,true,24,128,Path.Combine(dir,"longitudinal-wall-3.csv"));
            var wall4=Impact(model,4,false,true,24,128,Path.Combine(dir,"longitudinal-wall-4.csv"));
            Require(wall3.FirstHit>0&&wall4.FirstHit>0&&wall3.FaceHits==0&&wall4.FaceHits==0,
                "Wall case must not imply firewall contact");
            Require(wall3.Crush>4000&&wall4.Crush>wall3.Crush*1.5&&
                wall4.MaxGap>.20&&wall3.RelativeResidual<EnergyGate&&wall4.RelativeResidual<EnergyGate,
                "Full-width wall baseline");
            var open=Impact(model,4,true,false,12,128,Path.Combine(dir,"longitudinal-block-open-4.csv"));
            var guarded=Impact(model,4,true,true,12,128,Path.Combine(dir,"longitudinal-block-firewall-4.csv"));
            var refined=Impact(model,4,true,true,12,256,Path.Combine(dir,"longitudinal-block-firewall-4-fine.csv"));
            Require(open.FaceHits==0&&open.Gap<-.05&&open.RelativeResidual<EnergyGate,"Open block baseline");
            Require(guarded.FaceHits>0&&guarded.FaceLoss>0&&guarded.FirstFace>guarded.FirstHit&&
                guarded.Gap>open.Gap+.04,"Firewall contact comparison");
            Require(refined.FaceHits>0&&refined.Gap>open.Gap+.04,"Refined contact comparison");
            var coupled=Impact(model,4,true,true,12,128,Path.Combine(dir,"longitudinal-block-coupled-4.csv"),true);
            var coupledFine=Impact(model,4,true,true,12,256,Path.Combine(dir,"longitudinal-block-coupled-4-fine.csv"),true);
            Require(coupled.FaceHits>0&&coupledFine.FaceHits>0&&coupled.Gap>open.Gap+.04&&
                coupledFine.Gap>open.Gap+.04,"Coupled contact comparison");
            var velocity=Impact(model,4,true,true,12,128,Path.Combine(dir,"longitudinal-block-velocity-4.csv"),true,true);
            var velocityFine=Impact(model,4,true,true,12,256,Path.Combine(dir,"longitudinal-block-velocity-4-fine.csv"),true,true);
            Require(velocity.FaceHits>0&&velocityFine.FaceHits>0&&velocity.Gap>open.Gap+.04&&
                velocityFine.Gap>open.Gap+.04,"Velocity contact comparison");
            // Keep the previous candidate's gate, evaluate the new option separately.
            bool forcePass=coupled.RelativeResidual<EnergyGate&&coupledFine.RelativeResidual<EnergyGate;
            bool velocityPass=velocity.RelativeResidual<EnergyGate&&velocityFine.RelativeResidual<EnergyGate;
            var predictive=Impact(model,4,true,true,12,128,Path.Combine(dir,"longitudinal-block-predictive-4.csv"),false,false,true);
            var predictiveFine=Impact(model,4,true,true,12,256,Path.Combine(dir,"longitudinal-block-predictive-4-fine.csv"),false,false,true);
            Require(predictive.FaceHits>0&&predictiveFine.FaceHits>0&&predictive.Gap>open.Gap+.04&&
                predictiveFine.Gap>open.Gap+.04,"Predictive contact comparison");
            bool predictivePass=predictive.RelativeResidual<EnergyGate&&predictiveFine.RelativeResidual<EnergyGate;
            // Preserve the 128/256 resolution requirement. Fine-only runs
            // are diagnostic, not a way to bypass a failed gate.
            bool energyPass=predictivePass;
            string report=FormattableString.Invariant(
                $"legacy_coarse_relative_residual={guarded.RelativeResidual:R}\nlegacy_fine_relative_residual={refined.RelativeResidual:R}\ncoarse_relative_residual={coupled.RelativeResidual:R}\nfine_relative_residual={coupledFine.RelativeResidual:R}\ncoarse_raw_relative_residual={coupled.RawResidual/coupled.Initial:R}\nfine_raw_relative_residual={coupledFine.RawResidual/coupledFine.Initial:R}\nvelocity_coarse_relative_residual={velocity.RelativeResidual:R}\nvelocity_fine_relative_residual={velocityFine.RelativeResidual:R}\nforce_energy_gate={(forcePass?"PASS":"FAIL")}\nvelocity_energy_gate={(velocityPass?"PASS":"FAIL")}\npredictive_coarse_relative_residual={predictive.RelativeResidual:R}\npredictive_fine_relative_residual={predictiveFine.RelativeResidual:R}\npredictive_coarse_raw_relative_residual={predictive.RawResidual/predictive.Initial:R}\npredictive_fine_raw_relative_residual={predictiveFine.RawResidual/predictiveFine.Initial:R}\nlimit={EnergyGate:R}\nenergy_gate={(energyPass?"PASS":"FAIL")}\n");
            File.WriteAllText(Path.Combine(dir,"longitudinal-energy-gate.txt"),report);
            Debug.Log($"VECTOR LAB LONGITUDINAL FIXTURES RECORDED | gap {open.Gap:F4} -> {guarded.Gap:F4} m | legacy residual {guarded.RelativeResidual:P3}/{refined.RelativeResidual:P3} | coupled residual {coupled.RelativeResidual:P3}/{coupledFine.RelativeResidual:P3}");
            if(!energyPass)
            {
                Debug.LogWarning("VECTOR LAB LONGITUDINAL ENERGY GATE FAIL: persistent face contact; do not claim validation.");
                if(strict)throw new InvalidOperationException("Persistent surface contact energy gate failed.");
            }
            else Debug.Log("VECTOR LAB LONGITUDINAL ENERGY GATE PASS");
        }

        private static Result Impact(CasedPowertrainChassis model,float speed,bool block,bool firewall,
            int frames,int substeps,string path,bool coupledResting=false,bool velocityResting=false,bool predictiveResting=false)
        {
            var s=model.CreateLongitudinalImpactSolver(block,firewall,coupledResting,velocityResting,predictiveResting);
            model.Launch(s,Vector3.forward*speed);
            Vector3 initialMomentum=s.Momentum();
            double initial=s.AppliedImpulseWork,peak=0,rawPeak=0,first=-1,firstFace=-1;
            double minGap=model.EngineReferenceGap(s),maxGap=minGap;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,engine_gap_m,engine_pz_ns,broken_mounts,attachments,face_impulses,face_loss_j,static_loss_j,self_loss_j,projection_j,crush_j,damping_j,plastic_j,fracture_j,mechanical_j,ledger_residual_j,raw_residual_j,external_impulse_z_ns,max_penetration_m,coupled_rows,coupled_acceleration_residual_m_s2,face_constraint_work_j,static_constraint_work_j,velocity_rows,velocity_residual_m_s,velocity_loss_j,velocity_support_z_ns,material_stage_j,drift_stage_j,contact_stage_j,crush_stage_j,stage_sum_j,predictive_target_max_m_s2");
                for(int frame=0;frame<=frames;frame++)
                {
                    double gap=model.EngineReferenceGap(s),residual=s.EnergyBalanceResidual();
                    double raw=residual+s.ContactProjectionEnergy;
                    Require(Math.Abs(s.StageResidualSum-residual)<2,"Stage ledger reconstruction");
                    peak=Math.Max(peak,Math.Abs(residual));rawPeak=Math.Max(rawPeak,Math.Abs(raw));
                    minGap=Math.Min(minGap,gap);maxGap=Math.Max(maxGap,gap);
                    Require((s.Momentum()-initialMomentum-s.ExternalContactImpulse).magnitude<30,"Longitudinal momentum ledger");
                    Require(s.MaximumContactPenetration()<.01f&&s.SelfContactKineticLoss<.1,"Longitudinal contact envelope");
                    for(int i=0;i<s.BeamCount;i++)Require(!s.IsBroken(i),"Unexpected low-speed fracture");
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{gap:R},{model.ComponentMomentum(s,true).z:R},{model.BrokenMounts(s)},{model.EngineAttachmentCount(s)},{s.FaceContactImpulseCount},{s.FaceContactKineticLoss:R},{s.ContactKineticLoss:R},{s.SelfContactKineticLoss:R},{s.ContactProjectionEnergy:R},{s.CrushAbsorbedWork():R},{s.AxialDampingLoss:R},{s.AxialPlasticLoss:R},{s.FractureEnergyLoss:R},{s.MechanicalEnergy():R},{residual:R},{raw:R},{s.ExternalContactImpulse.z:R},{s.MaximumContactPenetration():R},{s.CoupledRestingRowCount},{s.CoupledRestingMaxResidual:R},{s.FaceConstraintWork:R},{s.StaticConstraintWork:R},{s.VelocityConstraintRows},{s.VelocityConstraintMaxResidual:R},{s.VelocityConstraintKineticLoss:R},{s.VelocityConstraintSupportImpulse.z:R},{s.ConstitutiveStageResidual:R},{s.DriftStageResidual:R},{s.ContactStageResidual:R},{s.CrushStageResidual:R},{s.StageResidualSum:R},{s.PredictiveConstraintMaxTarget:R}"));
                    if(frame==frames)break;
                    for(int sub=0;sub<substeps;sub++)
                    {
                        s.Step(Step/substeps,1,Vector3.zero);
                        if(first<0&&s.ContactImpulseCount>0)first=s.ElapsedTime;
                        if(firstFace<0&&s.FaceContactImpulseCount>0)firstFace=s.ElapsedTime;
                        double e=s.EnergyBalanceResidual();
                        peak=Math.Max(peak,Math.Abs(e));
                        rawPeak=Math.Max(rawPeak,Math.Abs(e+s.ContactProjectionEnergy));
                        double g=model.EngineReferenceGap(s);minGap=Math.Min(minGap,g);maxGap=Math.Max(maxGap,g);
                    }
                }
            }
            Require(Math.Abs(first-(block?.06:.15)/speed)<Step,"Initial contact time");
            Require(s.AppliedLoadWork==0&&s.GravityWork==0,"Unexpected load");
            var result=new Result(minGap,maxGap,s.CrushAbsorbedWork(),s.FaceContactKineticLoss,first,firstFace,
                peak,rawPeak,initial,s.FaceContactImpulseCount,model.BrokenMounts(s));
            s.Reset();
            Require(model.EngineAttachmentCount(s)==8&&s.FaceContactImpulseCount==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Longitudinal reset");
            return result;
        }

        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
