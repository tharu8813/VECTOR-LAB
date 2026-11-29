using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class UnderbodyFailureChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly int Broken,Attachments;
            public readonly double FirstHit,FirstFailure,LastFailure,Fracture,ContactLoss,Residual,Impulse,PeakForce;
            public Result(int broken,int attachments,double hit,double first,double last,double fracture,
                double contact,double residual,double impulse,double force)
            {Broken=broken;Attachments=attachments;FirstHit=hit;FirstFailure=first;LastFailure=last;
                Fracture=fracture;ContactLoss=contact;Residual=residual;Impulse=impulse;PeakForce=force;}
        }
        internal static void Run()
        {
            var model=new CasedPowertrainChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var control=Strike(model,20,false,Path.Combine(dir,"underbody-failure-free-20.csv"));
            var low=Strike(model,10,true,Path.Combine(dir,"underbody-failure-10.csv"));
            var high=Strike(model,20,true,Path.Combine(dir,"underbody-failure-20.csv"));
            Require(control.Broken==0&&control.Attachments==8&&control.FirstHit<0&&control.ContactLoss==0,
                "Free translation must not damage mounts");
            Require(low.Broken==0&&low.Attachments==8&&low.FirstHit>0&&low.ContactLoss>0,
                "Lower speed underbody retention");
            Require(high.Broken==4&&high.Attachments==4&&high.FirstFailure>high.FirstHit,
                "Contact-driven engine mount failure without complete detachment");
            Near(low.FirstHit,.006,Step+.001,"Lower speed first hit");
            Near(high.FirstHit,.003,Step+.001,"Higher speed first hit");
            Near(high.FirstFailure,.036328,.004,"First mount fracture");
            Near(high.LastFailure,.058333,.005,"Last mount fracture");
            Near(high.Fracture,16662.25,2000,"Mount fracture work");
            Near(high.Impulse,6291.86,800,"Obstacle impulse");
            Require(high.ContactLoss>low.ContactLoss*2&&high.PeakForce>low.PeakForce*1.5,
                "Impact severity response");
            Require(high.Residual<1000&&low.Residual<300&&control.Residual<50,"Energy error envelope");
            Debug.Log($"VECTOR LAB UNDERBODY FAILURE PASS | fractures {low.Broken}/{high.Broken} | first failure {high.FirstFailure:F6} s");
        }

        private static Result Strike(CasedPowertrainChassis model,float speed,bool obstacle,string path)
        {
            // Discrete localized engine-block strike, not normal driving.
            // No applied load, no gravity, no commanded release. Firewall
            // disabled to isolate this contact family from face contacts.
            var s=model.CreateSolver(underbodyObstacle:obstacle);
            model.Launch(s,Vector3.down*speed);
            Vector3 initial=s.Momentum();
            double firstHit=-1,firstFailure=-1,lastFailure=-1,error=0,peakForce=0;
            bool[] seen=new bool[s.BeamCount];
            using(var csv=new StreamWriter(path))
            using(var events=new StreamWriter(Path.ChangeExtension(path,"events.csv")))
            using(var contacts=new StreamWriter(Path.ChangeExtension(path,"contacts.csv")))
            {
                csv.WriteLine("time_s,broken_mounts,engine_attachments,engine_y_m,engine_p_y_ns,engine_gap_m,contact_loss_j,support_impulse_y_ns,impact_impulse_y_ns,fracture_j,damping_j,plastic_j,crush_j,mechanical_j,residual_j");
                events.WriteLine("time_s,beam,a,b,cause,strain,force_n,energy_j");
                contacts.WriteLine("time_s,node,impact_count,impact_x_ns,impact_y_ns,impact_z_ns,support_x_ns,support_y_ns,support_z_ns");
                for(int frame=0;frame<=8;frame++)
                {
                    double t=frame*(double)Step;
                    if(firstHit<0&&s.BoxContactImpulseCount>0)firstHit=t;
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        if(model.IsEngineAttachment(i))peakForce=Math.Max(peakForce,Math.Abs(s.BeamAxialForce(i)));
                        if(!s.IsBroken(i)||seen[i])continue;
                        seen[i]=true;
                        var b=model.Beam(i);var e=s.Failure(i);
                        Require(obstacle&&model.IsEngineAttachment(i)&&model.IsMount(i),"Unexpected fracture path");
                        Require(e.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                            Math.Abs(e.Strain)>=b.BreakStrain-1e-6,"Fracture was not strain-driven");
                        if(firstFailure<0)firstFailure=e.Time;
                        firstFailure=Math.Min(firstFailure,e.Time);lastFailure=Math.Max(lastFailure,e.Time);
                        events.WriteLine(FormattableString.Invariant($"{e.Time:R},{i},{b.A},{b.B},{e.Cause},{e.Strain:R},{e.AxialForce:R},{e.EnergyLoss:R}"));
                    }
                    Vector3 impact=Vector3.zero,support=Vector3.zero;long hits=0;
                    for(int i=0;i<s.NodeCount;i++)
                    {
                        Vector3 a=s.NodeStaticImpulse(i),b=s.NodeConstraintImpulse(i);
                        long count=s.NodeStaticHitCount(i);impact+=a;support+=b;hits+=count;
                        if(count>0||b.sqrMagnitude>0)
                        {
                            Require(i==31||i==32||i==35||i==36,"Obstacle reached non-target node");
                            contacts.WriteLine(FormattableString.Invariant($"{t:R},{i},{count},{a.x:R},{a.y:R},{a.z:R},{b.x:R},{b.y:R},{b.z:R}"));
                        }
                    }
                    Require(hits==s.ContactImpulseCount&&(impact-s.ContactImpulse).magnitude<3&&
                        (support-s.StaticConstraintImpulse).magnitude<3,"Per-node static impulse ledger");
                    Require((s.Momentum()-initial-s.ExternalContactImpulse).magnitude<20,"Impact momentum ledger");
                    Require(s.MaximumContactPenetration()<.003f&&s.SelfContactKineticLoss<.1,"Contact envelope");
                    error=Math.Max(error,Math.Abs(s.EnergyBalanceResidual()));
                    csv.WriteLine(FormattableString.Invariant($"{t:R},{model.BrokenMounts(s)},{model.EngineAttachmentCount(s)},{model.ComponentCenter(s,true).y:R},{model.ComponentMomentum(s,true).y:R},{model.EngineReferenceGap(s):R},{s.TotalContactKineticLoss:R},{support.y:R},{impact.y:R},{s.FractureEnergyLoss:R},{s.AxialDampingLoss:R},{s.AxialPlasticLoss:R},{s.CrushAbsorbedWork():R},{s.MechanicalEnergy():R},{s.EnergyBalanceResidual():R}"));
                    if(frame<8)
                    {
                        for(int sub=0;sub<128;sub++)
                        {
                            s.Step(Step/128,1,Vector3.zero);
                            if(firstHit<0&&s.BoxContactImpulseCount>0)firstHit=s.ElapsedTime;
                            for(int i=0;i<s.BeamCount;i++)if(model.IsEngineAttachment(i))
                                peakForce=Math.Max(peakForce,Math.Abs(s.BeamAxialForce(i)));
                        }
                    }
                }
            }
            Require(s.AppliedLoadWork==0&&s.GravityWork==0,"Unexpected external loading");
            double sum=0;for(int i=0;i<s.BeamCount;i++)sum+=s.Failure(i).EnergyLoss;
            Near(sum,s.FractureEnergyLoss,.02,"Fracture ledger");
            var result=new Result(model.BrokenMounts(s),model.EngineAttachmentCount(s),firstHit,firstFailure,lastFailure,
                s.FractureEnergyLoss,s.TotalContactKineticLoss,error,s.ExternalContactImpulse.y,peakForce);
            s.Reset();
            for(int i=0;i<s.NodeCount;i++)Require(s.NodeStaticHitCount(i)==0&&s.NodeStaticImpulse(i)==Vector3.zero&&
                s.NodeConstraintImpulse(i)==Vector3.zero,"Per-node contact reset");
            Require(model.BrokenMounts(s)==0&&model.EngineAttachmentCount(s)==8&&s.FractureEnergyLoss==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Impact reset");
            return result;
        }
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
