using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using VectorLab;
using VectorLab.Research;

internal static class Program
{
    private static int failures;
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.WriteLine("VECTOR LAB .NET RESEARCH HARNESS (math shim; NOT Unity validation)");
        Directory.CreateDirectory("Logs/ResearchHarness");
        // Independent fixtures execute even if an earlier fixture fails.
        // Run all Unity research fixtures separately, even on failure.
        // Longitudinal is run once in strict mode below after diagnostics.
        using(var results=new StreamWriter("Logs/ResearchHarness/fixture-results.csv"))
        {
            results.WriteLine("fixture,status,duration_ms");
            NodeBeamChecks.RunEach((name,check)=>
            {
                if(name==nameof(LongitudinalPowertrainChecks))return;
                int before=failures;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                Check(name,check);
                watch.Stop();
                results.WriteLine($"{name},{(failures==before?"PASS":"FAIL")},{watch.ElapsedMilliseconds}");
                results.Flush();
            });
        }
        // Diagnostic cases run before the assertion-driven suite so a
        // regression cannot prevent collection of later solver comparisons.
        using(var csv=new StreamWriter("Logs/ResearchHarness/longitudinal-summary.csv"))
        {
            csv.WriteLine("case,substeps,status,peak_ledger_relative,peak_raw_relative,min_gap_m,face_hits,face_loss_j,projection_j,material_j,drift_j,contact_j,crush_j,stage_sum_j,error,speed_m_s,frames,peak_penetration_m,peak_momentum_error_ns,broken_beams,energy_gate");
            foreach(string mode in new[]{"open","legacy","force","velocity","predictive"})
            foreach(int substeps in mode=="force"||mode=="predictive"?new[]{128,256,512,1024}:new[]{128,256})
                Check($"{mode}-{substeps}",()=>Diagnostic(csv,mode,substeps));
            foreach(int speed in new[]{6,8})
            foreach(string mode in new[]{"open","legacy","predictive"})
            foreach(int substeps in new[]{128,256})
                Check($"{mode}-{speed}mps-{substeps}",()=>Diagnostic(csv,mode,substeps,speed,speed==8?10:12));
        }
        Check("longitudinal-strict",LongitudinalPowertrainChecks.RunStrict);
        Console.WriteLine($"VECTOR LAB RESEARCH HARNESS | failures={failures}");
        return failures==0?0:1;
    }
    private static void Check(string name,Action action)
    {
        try { action();Console.WriteLine($"PASS {name}"); }
        catch(Exception ex){failures++;Console.Error.WriteLine($"FAIL {name}: {ex}");}
    }
    private static void Diagnostic(StreamWriter csv,string mode,int substeps,int speed=4,int frames=12)
    {
        var model=new CasedPowertrainChassis();
        var s=model.CreateLongitudinalImpactSolver(true,mode!="open",mode=="force",mode=="velocity",mode=="predictive");
        model.Launch(s,Vector3.forward*speed);
        Vector3 initialMomentum=s.Momentum();
        double peakPenetration=0,peakMomentumError=0;
        double initial=s.AppliedImpulseWork,peak=0,raw=0,gap=model.EngineReferenceGap(s);
        string name=speed==4?$"{mode}-{substeps}":$"{mode}-{speed}mps-{substeps}";
        try
        {
            using(var trace=new StreamWriter($"Logs/ResearchHarness/{name}.csv"))
            {
                trace.WriteLine("time_s,gap_m,energy_residual_j,raw_residual_j,projection_j,material_j,drift_j,contact_j,crush_j,face_hits,velocity_rows,force_rows,max_penetration_m");
                for(int k=0;k<=frames*substeps;k++)
                {
                    double e=s.EnergyBalanceResidual(),unadjusted=e+s.ContactProjectionEnergy;
                    gap=Math.Min(gap,model.EngineReferenceGap(s));
                    peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(unadjusted)/initial);
                    peakPenetration=Math.Max(peakPenetration,s.MaximumContactPenetration());
                    peakMomentumError=Math.Max(peakMomentumError,(s.Momentum()-initialMomentum-s.ExternalContactImpulse).magnitude);
                    if(k%substeps==0)
                        trace.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{model.EngineReferenceGap(s):R},{e:R},{unadjusted:R},{s.ContactProjectionEnergy:R},{s.ConstitutiveStageResidual:R},{s.DriftStageResidual:R},{s.ContactStageResidual:R},{s.CrushStageResidual:R},{s.FaceContactImpulseCount},{s.VelocityConstraintRows},{s.CoupledRestingRowCount},{s.MaximumContactPenetration():R}"));
                    if(k<frames*substeps)s.Step(1f/120/substeps,1,Vector3.zero);
                }
            }
            // The acceptance envelope is limited to these prescribed
            // localized fixtures, not arbitrary crash configurations.
            if(mode=="predictive"&&(substeps==128||substeps==256))
            {
                int broken=0;for(int i=0;i<s.BeamCount;i++)if(s.IsBroken(i))broken++;
                double gapLimit=speed==4?-.012:speed==6?-.018:-.025;
                if(!(peak<.02&&raw<.02&&gap>gapLimit&&s.FaceContactImpulseCount>0&&
                    peakMomentumError<1&&peakPenetration<.001&&broken==0&&
                    Math.Abs(s.StageResidualSum-s.EnergyBalanceResidual())<2))
                    throw new InvalidOperationException(FormattableString.Invariant(
                        $"Predictive envelope failed: ledger={peak:P4}, raw={raw:P4}, gap={gap:R}, momentum={peakMomentumError:R}, penetration={peakPenetration:R}, broken={broken}"));
                Console.WriteLine($"VECTOR LAB PREDICTIVE ENVELOPE PASS | {speed} m/s | {substeps} substeps");
            }
            WriteRow("RECORDED","");
            Console.WriteLine(FormattableString.Invariant($"DIAGNOSTIC {name} ledger={peak:P4} raw={raw:P4} gap={gap:F6} m stages={s.ConstitutiveStageResidual:F3}/{s.DriftStageResidual:F3}/{s.ContactStageResidual:F3}/{s.CrushStageResidual:F3} J | momentum={peakMomentumError:F3} Ns penetration={peakPenetration:F6} m"));
        }
        catch(Exception ex){WriteRow("ERROR",ex.Message);throw;}
        void WriteRow(string status,string error)
        {
            int broken=0;for(int i=0;i<s.BeamCount;i++)if(s.IsBroken(i))broken++;
            string gate=status=="ERROR"?"ERROR":peak<.02?"PASS":"FAIL";
            csv.WriteLine(FormattableString.Invariant($"{mode},{substeps},{status},{peak:R},{raw:R},{gap:R},{s.FaceContactImpulseCount},{s.FaceContactKineticLoss:R},{s.ContactProjectionEnergy:R},{s.ConstitutiveStageResidual:R},{s.DriftStageResidual:R},{s.ContactStageResidual:R},{s.CrushStageResidual:R},{s.StageResidualSum:R},\"{error.Replace("\"","\"\"")}\",{speed},{frames},{peakPenetration:R},{peakMomentumError:R},{broken},{gate}"));
            csv.Flush();
        }
    }
}
